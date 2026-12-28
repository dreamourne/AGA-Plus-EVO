using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Text;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Threading;

partial class AGA {
 static class Updates {
  public const string Repo="dreamourne/AGA-Plus-EVO";
  const int Limit=32*1024*1024;
  public const string Target="AGAPlus.exe",Helper="AGAPlus.Update.exe",Stage="AGAPlus.next";
  public sealed class Asset {
   public string name{get;set;} public string digest{get;set;}
   public long size{get;set;} public string browser_download_url{get;set;}
  }
  public sealed class Release {
   public string tag_name{get;set;} public bool? draft{get;set;} public bool? prerelease{get;set;}
   public Asset[] assets{get;set;}
  }
  public static string Installed {get{return FileVersionInfo.GetVersionInfo(Application.ExecutablePath).ProductVersion;}}
  public static bool Newer(string tag,string current){
   if(!Regex.IsMatch(tag??"",@"\Av(0|[1-9]\d{0,4})\.(0|[1-9]\d{0,4})\.(0|[1-9]\d{0,4})\z"))return false;
   var next=new Version(tag.Substring(1));var local=new Version(current.Split('-')[0]);
   var basis=new Version(local.Major,local.Minor,local.Build);
   return next>basis||next==basis&&current.Contains("-");
  }
  public static Asset Select(Release r,string current){
   if(r==null||r.draft!=false||r.prerelease!=false||!Newer(r.tag_name,current))return null;
   string name="AGA-Plus-"+r.tag_name+"-Portable.zip";
   var a=r.assets.Single(x=>x.name==name);
   if(a.size<=0||a.size>Limit||!Regex.IsMatch(a.digest??"",@"\Asha256:[0-9a-fA-F]{64}\z")||
      a.browser_download_url!="https://github.com/"+Repo+"/releases/download/"+r.tag_name+"/"+name)throw new InvalidDataException();
   return a;
  }
  static byte[] Read(Stream input,int max){
   using(var output=new MemoryStream()){
    byte[] b=new byte[65536];int count;
    while((count=input.Read(b,0,b.Length))>0){
     if(output.Length+count>max)throw new InvalidDataException();
     output.Write(b,0,count);
    }
    return output.ToArray();
   }
  }
  static byte[] Get(string url,int limit){
   for(int redirect=0;redirect<4;redirect++){
    var uri=new Uri(url);
    if(uri.Scheme!="https"||!uri.IsDefaultPort||!new[]{"api.github.com","github.com","release-assets.githubusercontent.com","objects.githubusercontent.com"}.Contains(uri.Host))throw new InvalidDataException();
    var req=(HttpWebRequest)WebRequest.Create(uri);
    req.UserAgent="AGA-Plus-EVO/"+Installed;req.AllowAutoRedirect=false;
    req.Timeout=12000;req.ReadWriteTimeout=15000;
    using(var response=(HttpWebResponse)req.GetResponse()){
     if((int)response.StatusCode>=300&&(int)response.StatusCode<400){
      url=new Uri(uri,response.Headers["Location"]).AbsoluteUri;continue;
     }
     if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>limit)throw new InvalidDataException();
     using(var stream=response.GetResponseStream())return Read(stream,limit);
    }
   }
   throw new InvalidDataException();
  }
  public static Release Latest(){
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
   var json=Get("https://api.github.com/repos/"+Repo+"/releases/latest",1024*1024);
   return new JavaScriptSerializer().Deserialize<Release>(Encoding.UTF8.GetString(json));
  }
  public static string Hash(byte[] data){
   using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(data)).Replace("-","").ToLowerInvariant();
  }
  public static byte[] Extract(Asset a,byte[] data){
   if(data.LongLength!=a.size||!String.Equals("sha256:"+Hash(data),a.digest,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
   using(var archive=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read)){
    var entry=archive.Entries.Single(x=>x.FullName.Replace('\\','/')=="AGA-Plus/"+Target);
    if(entry.Length<1024||entry.Length>Limit)throw new InvalidDataException();
    using(var stream=entry.Open())return Read(stream,Limit);
   }
  }
  public static byte[] Download(Asset a){return Extract(a,Get(a.browser_download_url,(int)a.size));}
  public static void Verify(string path,string tag,string hash){
   var version=FileVersionInfo.GetVersionInfo(path);
   if(version.ProductName!="AGA Plus"||"v"+version.ProductVersion!=tag||Hash(File.ReadAllBytes(path))!=hash)throw new InvalidDataException();
  }
  public static void StageFile(byte[] exe,string tag,string hash){
   string tmp=root+Stage+"-"+Guid.NewGuid().ToString("N")+".exe";
   try{
    File.WriteAllBytes(tmp,exe);Verify(tmp,tag,hash);
    if(File.Exists(root+Stage))File.Replace(tmp,root+Stage,null);else File.Move(tmp,root+Stage);
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  // Coordinate with a rapid relaunch without blocking other portable folders.
  sealed class FolderLock:IDisposable{
   readonly Mutex gate;
   public FolderLock(Mutex gate){this.gate=gate;}
   public void Dispose(){gate.ReleaseMutex();gate.Dispose();}
  }
  public static IDisposable LockFolder(int timeout){
   var key=Hash(Encoding.UTF8.GetBytes(Path.GetFullPath(root).ToUpperInvariant()));
   var gate=new Mutex(false,@"Local\AGAPlusInstall-"+key);
   try{if(gate.WaitOne(timeout))return new FolderLock(gate);}catch(AbandonedMutexException){return new FolderLock(gate);}
   gate.Dispose();return null;
  }
  public static void BackupProfile(){
   string backup=root+"Backup-update-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,8);
   string tmp=backup+".tmp";
   try{
   using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
   using(var archive=new ZipArchive(output,ZipArchiveMode.Create)){
   foreach(string folder in new[]{"","presets","Cars","SteeringLocks"}){
    string from=Path.Combine(root,folder);
    if(!Directory.Exists(from))continue;
    if((File.GetAttributes(from)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked profile directory");

    foreach(string path in Directory.GetFiles(from)){
     string name=Path.GetFileName(path);
     if(folder==""&&!name.EndsWith(".ini",StringComparison.OrdinalIgnoreCase)&&!name.EndsWith(".ini.bak",StringComparison.OrdinalIgnoreCase)&&name!="Update-skip.txt"&&name!="Updates.off"&&name!="Welcome.rc2"&&name!="VERSION.txt")continue;
     if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException("Linked profile file");
     var entry=archive.CreateEntry(folder==""?name:folder+"/"+name);
     using(var input=File.OpenRead(path))
     using(var target=entry.Open())input.CopyTo(target);
    }
   }
   }
   File.Move(tmp,backup+".zip");
   }finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  public static void DetectRollback(){
   string marker=root+"Update-installed.txt";
   if(!File.Exists(marker)||!string.Equals(Application.ExecutablePath,root+Target,StringComparison.OrdinalIgnoreCase))return;
   if(!Newer(File.ReadAllText(marker).Trim(),Installed))return;
   AtomicText(root+"Updates.off","rollback");
   File.Delete(marker);
  }
  public static void Launch(string tag,string hash,bool restart=false){
   if(!String.Equals(Application.ExecutablePath,root+Target,StringComparison.OrdinalIgnoreCase)||!Newer(tag,Installed))throw new InvalidOperationException();
   File.Copy(root+Target,root+Helper,false);
   using(var p=Process.GetCurrentProcess())
    Process.Start(new ProcessStartInfo(root+Helper,(restart?"restart-release ":"apply-release ")+p.Id+" "+tag+" "+hash){UseShellExecute=false,WorkingDirectory=root}).Dispose();
  }
  public static int Apply(string[] args){
   try{
    if(!String.Equals(Application.ExecutablePath,root+Helper,StringComparison.OrdinalIgnoreCase)||!Newer(args[2],Installed))return 1;
    int parent=int.Parse(args[1]);
    try{using(var p=Process.GetProcessById(parent))if(!p.WaitForExit(30000))throw new TimeoutException();}catch(ArgumentException){}
    using(var gate=LockFolder(1000)){
    if(gate==null)throw new IOException("Application reopened");
    if(Hash(File.ReadAllBytes(root+Helper))!=Hash(File.ReadAllBytes(root+Target)))throw new InvalidDataException();
    Verify(root+Stage,args[2],args[3]);
    BackupProfile();
    using(var staged=new FileStream(root+Stage,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete)){
     if(Hash(Read(staged,Limit))!=args[3])throw new InvalidDataException();
    }
    File.Replace(root+Stage,root+Target,root+"AGAPlus.previous.exe");
    // The executable has already been committed. Metadata errors must not trigger another install.
    try{
     AtomicText(root+"Update-installed.txt",args[2]);
     if(File.Exists(root+"Update-error.txt"))File.Delete(root+"Update-error.txt");
     AtomicText(root+"VERSION.txt","AGA Plus "+args[2].Substring(1)+" / Windows x64\r\nSHA256 AGAPlus.exe "+args[3]);
    }catch(IOException){}catch(UnauthorizedAccessException){}
    }
    if(args[0]=="restart-release"){
     var start=new ProcessStartInfo(root+Target){UseShellExecute=false,WorkingDirectory=root};
#if UPDATE_TEST
     start.Arguments="check";
     using(var child=Process.Start(start)){
      if(!child.WaitForExit(20000)||child.ExitCode!=0)throw new IOException("Restart failed");
      File.WriteAllText(root+"restart-ok.txt",args[2]);
     }
#else
     Process.Start(start).Dispose();
#endif
    }
    return 0;
   }catch(Exception ex){
    try{File.WriteAllText(root+"Update-error.txt",DateTime.UtcNow.ToString("o")+" "+ex.GetType().Name+" "+ex.HResult.ToString("X8"));}catch{}
    return 3;
   }
  }
 }
 partial class PanelForm {
  CheckBox updateSwitch;
  Button updateCheck;
  int updateState;
  string updateTag,updateHash;
  Updates.Asset offeredAsset;
  bool promptPending,readyPending,restartAfterUpdate;
  readonly System.Windows.Forms.Timer promptTimer=new System.Windows.Forms.Timer{Interval=750};
  void UpdateCaption(){
   updateSwitch.Text=T("Check for updates at startup","Проверять обновления при запуске");
   updateCheck.Enabled=updateState!=1&&updateState!=6;
   updateCheck.Text=updateState==1?T("Checking GitHub…","Проверка GitHub…"):
    updateState==2?T("Up to date / Check again","Обновлений нет / Проверить"):
    updateState==3?updateTag+T(" / Cancel installation"," / Отменить установку"):
    updateState==4?T("Update failed / Retry","Ошибка обновления / Повторить"):
    updateState==5?T("Review update ","Обновление ")+updateTag:
    updateState==6?T("Downloading ","Загрузка ")+updateTag:T("Check for updates","Проверить обновления");
  }
  Form UpdateDialog(string tag){
   var f=Dialog(510,252);
   f.Text=T("AGA Plus update","Обновление AGA Plus");
   f.StartPosition=FormStartPosition.CenterParent;
   Line(f,19,30,true).Text=T("New version available   /   ","Доступна новая версия   /   ")+tag;
   Line(f,52,27,false).Text=T("Installed   /   ","Установлена   /   ")+Updates.Installed;
   Line(f,85,66,false).Text=T(
    "After the download, AGA Plus will back up your settings, install the update and restart automatically. The restart waits until you leave the track.",
    "После загрузки AGA Plus сохранит копию настроек, установит обновление и перезапустится автоматически. Во время заезда перезапуск откладывается.");
   var notes=new LinkLabel{Text=T("Release notes on GitHub","Что нового на GitHub"),AutoSize=true,Left=24,Top=154,LinkColor=hot,ActiveLinkColor=System.Drawing.Color.White,VisitedLinkColor=hot};
   notes.LinkClicked+=delegate{OpenPage("https://github.com/"+Updates.Repo+"/releases/tag/"+tag);};f.Controls.Add(notes);
   var later=ActionButton(f,206,195,113,delegate{f.DialogResult=DialogResult.Cancel;});
   later.Text=T("Later","Позже");later.DialogResult=DialogResult.Cancel;
   f.CancelButton=later;f.ActiveControl=later;
   var skip=ActionButton(f,24,195,172,delegate{f.DialogResult=DialogResult.Ignore;});
   skip.Text=T("Skip this version","Пропустить версию");
   var yes=ActionButton(f,329,195,156,delegate{f.DialogResult=DialogResult.Yes;});
   yes.Text=T("Update","Обновить");yes.FlatAppearance.BorderColor=hot;
   return f;
  }
  bool IsSkipped(string tag){
   string file=root+"Update-skip.txt";
   return File.Exists(file)&&File.ReadAllText(file).Trim()==tag;
  }
  void DecideUpdate(DialogResult result,Action download){
   if(result==DialogResult.Ignore)AtomicText(root+"Update-skip.txt",updateTag);
   if(result==DialogResult.Yes)download();
  }
  Form ReadyDialog(string tag){
   var f=Dialog(510,100);
   f.Text=T("AGA Plus update","Обновление AGA Plus");
   f.StartPosition=FormStartPosition.CenterParent;
   f.ControlBox=false;
   Line(f,18,28,true).Text=T("Done! Restarting now...","Готово! Перезапускаем AGA Plus...");
   Line(f,51,30,false).Text="AGA Plus   /   "+tag;
   var delay=new System.Windows.Forms.Timer{Interval=2000};
   f.Shown+=delegate{delay.Start();};
   delay.Tick+=delegate{delay.Stop();f.DialogResult=DialogResult.OK;};
   f.Disposed+=delegate{delay.Dispose();};
   return f;
  }
  bool SafeToRestart(){
   if(scene==Page.Drive||scene==Page.Loading||sweep.Busy||calibration.armed)return false;
   var r=pump==null?null:pump.latest;
   return !(r!=null&&r.online&&r.feed.speed>.15);
  }
  void OfferUpdate(){
   if(updateState!=5||offeredAsset==null)return;
   promptPending=false;promptTimer.Stop();
   using(var f=UpdateDialog(updateTag)){
    var choice=f.ShowDialog(preferences.Visible?preferences:(Form)this);
    Attempt(()=>DecideUpdate(choice,DownloadApproved));
   }
  }
  void BuildUpdates(){
   bool enabled=false;
   try{Updates.DetectRollback();enabled=!File.Exists(root+"Updates.off");}catch(IOException){}catch(UnauthorizedAccessException){}
   if(File.Exists(root+"Update-error.txt"))updateState=4;
   updateSwitch=Check(preferences,"",0,enabled);
   newsButton=Btn(preferences,"",22,0,350,delegate{ShowNews(preferences);});
   updateCheck=Btn(preferences,"",22,0,350,delegate{
    if(updateState==3){
     readyPending=false;updateHash=null;updateState=5;UpdateCaption();
     Attempt(()=>File.Delete(root+Updates.Stage));return;
    }
    if(updateState==5){OfferUpdate();return;}
    CheckUpdates(true);
   });
   updateSwitch.Click+=delegate{Attempt(delegate{
    bool requested=updateSwitch.Checked;try{
     if(requested)File.Delete(root+"Updates.off");else AtomicText(root+"Updates.off","off");
    }catch{updateSwitch.Checked=!requested;throw;}
    if(!requested){promptPending=false;if(!readyPending)promptTimer.Stop();}
    else if(updateState!=5)CheckUpdates(false);
   });};
   promptTimer.Tick+=delegate{
    if(newsTimer.Enabled&&!readyPending)return;
    if(!readyPending&&(!promptPending||!updateSwitch.Checked)){promptTimer.Stop();return;}
    if(setup!=null&&setup.Visible)return;
    if(!Visible||WindowState==FormWindowState.Minimized||(!ContainsFocus&&!preferences.ContainsFocus))return;
    if(!SafeToRestart())return;
    if(readyPending){
     readyPending=false;promptTimer.Stop();
     if(updateState!=3||updateHash==null)return;
     using(var f=ReadyDialog(updateTag)){
      var result=f.ShowDialog(preferences.Visible?preferences:(Form)this);
      if(IsDisposed||Disposing||updateState!=3||updateHash==null)return;
      if(result!=DialogResult.OK||!SafeToRestart()){
       readyPending=true;promptTimer.Start();return;
      }
     }
     restartAfterUpdate=true;
     Close();
     return;
    }
    OfferUpdate();
   };
   Disposed+=delegate{promptTimer.Dispose();};
  }
  public void StartUpdates(){
   StartNews();
   try{
    string helper=root+Updates.Helper;
    if(File.Exists(helper)&&new[]{root+Updates.Target,root+"AGAPlus.previous.exe"}.Any(f=>File.Exists(f)&&Updates.Hash(File.ReadAllBytes(f))==Updates.Hash(File.ReadAllBytes(helper))))File.Delete(helper);
   }catch(IOException){}catch(UnauthorizedAccessException){}
   FormClosed+=delegate{
    if(updateState==3&&updateHash!=null){
     try{Updates.Launch(updateTag,updateHash,restartAfterUpdate);}catch(Exception ex){
      try{File.WriteAllText(root+"Update-error.txt",ex.GetType().Name+" "+ex.HResult.ToString("X8"));}catch{}
     }
    }
   };
   Shown+=delegate{if(updateSwitch.Checked&&updateState!=4)CheckUpdates(false);};
  }
  void CheckUpdates(bool manual){
   if(updateState==1||updateState==3||updateState==6)return;
   updateState=1;UpdateCaption();
   ThreadPool.QueueUserWorkItem(delegate{
    string tag=null;Updates.Asset asset=null;int state=4;bool show=false;
    try{
     var release=Updates.Latest();asset=Updates.Select(release,Updates.Installed);
     if(asset==null){state=2;if(File.Exists(root+"Update-error.txt"))File.Delete(root+"Update-error.txt");}
     else{tag=release.tag_name;show=manual||!IsSkipped(tag);state=5;}
    }catch(Exception){state=4;}
    try{BeginInvoke(new Action(delegate{
     updateState=state;updateTag=tag;offeredAsset=asset;UpdateCaption();
     if(state!=5||!show)return;
     if(manual){OfferUpdate();return;}
     if(updateSwitch.Checked){promptPending=true;promptTimer.Start();}
    }));}catch(InvalidOperationException){}
   });
  }
  void DownloadApproved(){
   var asset=offeredAsset;string tag=updateTag;
   updateState=6;UpdateCaption();
   ThreadPool.QueueUserWorkItem(delegate{
    string hash=null;
    try{
     var bytes=Updates.Download(asset);
     var digest=Updates.Hash(bytes);
     Updates.StageFile(bytes,tag,digest);
     hash=digest;
    }catch(Exception){hash=null;}
    try{BeginInvoke(new Action(delegate{
     updateHash=hash;updateState=hash==null?4:3;UpdateCaption();
     if(hash!=null){readyPending=true;promptTimer.Start();}
    }));}catch(InvalidOperationException){}
   });
  }
 }
}
