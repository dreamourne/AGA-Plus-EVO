using System;
using System.IO;
using System.Net;
using System.Text;
using System.Diagnostics;
using System.Windows.Forms;
using System.Security.Cryptography;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Threading;

partial class AGA {
 static class Updates {
  public const string Repo="dreamourne/AGA-Plus-EVO";
  public sealed class Release {
   public string tag_name{get;set;} public bool? draft{get;set;} public bool? prerelease{get;set;}
  }
  public static string Installed {get{return FileVersionInfo.GetVersionInfo(Application.ExecutablePath).ProductVersion;}}
  public static bool Newer(string tag,string current){
   if(!Regex.IsMatch(tag??"",@"\Av(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\z"))return false;
   var next=new Version(tag.Substring(1));var local=new Version(current.Split('-')[0]);
   var basis=new Version(local.Major,local.Minor,local.Build);
   return next>basis||next==basis&&current.Contains("-");
  }
  public const string PageUrl="https://github.com/"+Repo+"/releases/latest";
  public static string Available(Release r,string current){
   return r!=null&&r.draft==false&&r.prerelease==false&&Newer(r.tag_name,current)?r.tag_name:null;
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
  public static Release Latest(){
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
   var req=(HttpWebRequest)WebRequest.Create("https://api.github.com/repos/"+Repo+"/releases/latest");
   req.UserAgent="AGA-Plus-EVO/"+Installed;
   req.AllowAutoRedirect=false;req.Timeout=12000;req.ReadWriteTimeout=15000;
   const int limit=1024*1024;
   using(var response=(HttpWebResponse)req.GetResponse()){
    if(response.StatusCode!=HttpStatusCode.OK||response.ContentLength>limit)throw new InvalidDataException();
    using(var stream=response.GetResponseStream())
     return new JavaScriptSerializer().Deserialize<Release>(Encoding.UTF8.GetString(Read(stream,limit)));
   }
  }
  public static string Hash(byte[] data){
   using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(data)).Replace("-","").ToLowerInvariant();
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
 }
 partial class PanelForm {
  CheckBox updateSwitch;
  Button updateCheck;
  int updateState;
  string updateTag;
  bool promptPending;
  readonly System.Windows.Forms.Timer promptTimer=new System.Windows.Forms.Timer{Interval=750};
  void UpdateCaption(){
   updateSwitch.Text=T("Check for updates at startup","Проверять обновления при запуске");
   updateCheck.Enabled=updateState!=1;
   updateCheck.Text=updateState==1?T("Checking GitHub…","Проверка GitHub…"):
    updateState==2?T("Up to date / Check again","Обновлений нет / Проверить"):
    updateState==4?T("Check failed / Retry","Сбой проверки / Повторить"):
    updateState==5?T("View update ","Посмотреть обновление ")+updateTag:T("Check for updates","Проверить обновления");
  }
  Form UpdateDialog(string tag){
   var f=Dialog(540,182);
   f.Text=T("AGA Plus update","Обновление AGA Plus");
   f.StartPosition=FormStartPosition.CenterParent;
   Line(f,15,30,true).Text=T("New version available!","Доступна новая версия!");
   Line(f,49,29,false).Text=T("Get the update on GitHub.","Скачайте обновление на GitHub.");
   Line(f,80,26,false).Text="AGA Plus   "+Updates.Installed+"  →  "+tag;
   var skip=ActionButton(f,24,126,194,delegate{f.DialogResult=DialogResult.Ignore;});
   skip.Text=T("Skip this version","Пропустить версию");
   var later=ActionButton(f,228,126,92,delegate{f.DialogResult=DialogResult.Cancel;});
   later.Text=T("Later","Позже");later.DialogResult=DialogResult.Cancel;
   f.CancelButton=later;f.ActiveControl=later;
   var yes=ActionButton(f,330,126,186,delegate{f.DialogResult=DialogResult.Yes;});
   yes.Text=T("Open GitHub","Перейти на GitHub");yes.FlatAppearance.BorderColor=hot;
   return f;
  }
  bool SafeToNotify(){
   if(scene==Page.Drive||scene==Page.Loading||sweep.Busy||calibration.armed)return false;
   var r=pump==null?null:pump.latest;
   return !(r!=null&&r.online&&r.feed.speed>.15);
  }
  bool IsSkipped(string tag){
   string file=root+"Update-skip.txt";
   return File.Exists(file)&&File.ReadAllText(file).Trim()==tag;
  }
  void DecideUpdate(DialogResult result,Action open){
   if(result==DialogResult.Ignore)AtomicText(root+"Update-skip.txt",updateTag);
   if(result==DialogResult.Yes)open();
  }
  void OfferUpdate(){
   if(updateState!=5||updateTag==null)return;
   promptPending=false;promptTimer.Stop();
   using(var f=UpdateDialog(updateTag)){
    var choice=f.ShowDialog(preferences.Visible?preferences:(Form)this);
    Attempt(()=>DecideUpdate(choice,()=>OpenPage(Updates.PageUrl)));
   }
  }
  void BuildUpdates(){
   updateSwitch=Check(preferences,"",0,!File.Exists(root+"Updates.off"));
   newsButton=Btn(preferences,"",22,0,350,delegate{ShowNews(preferences);});
   updateCheck=Btn(preferences,"",22,0,350,delegate{
    if(updateState==5)OfferUpdate();else CheckUpdates(true);
   });
   updateSwitch.Click+=delegate{Attempt(delegate{
    bool requested=updateSwitch.Checked;try{
     if(requested)File.Delete(root+"Updates.off");else AtomicText(root+"Updates.off","off");
    }catch{updateSwitch.Checked=!requested;throw;}
    if(!requested){promptPending=false;promptTimer.Stop();}
    else CheckUpdates(false);
   });};
   promptTimer.Tick+=delegate{
    if(!promptPending||!updateSwitch.Checked){promptTimer.Stop();return;}
    if(newsTimer.Enabled||(setup!=null&&setup.Visible)||!Visible||WindowState==FormWindowState.Minimized)return;
    if((ContainsFocus||preferences.ContainsFocus)&&SafeToNotify())OfferUpdate();
   };
   Disposed+=delegate{promptTimer.Dispose();};
  }
  public void StartUpdates(){
   StartNews();
   Shown+=delegate{if(updateSwitch.Checked)CheckUpdates(false);};
  }
  void CheckUpdates(bool manual){
   if(updateState==1)return;
   updateState=1;UpdateCaption();
   ThreadPool.QueueUserWorkItem(delegate{
    string tag=null;int state=4;bool show=false;
    try{
     tag=Updates.Available(Updates.Latest(),Updates.Installed);
     state=tag==null?2:5;

     show=manual||!IsSkipped(tag);
    }catch(Exception){}
    try{BeginInvoke(new Action(delegate{
     updateState=state;updateTag=tag;UpdateCaption();
     if(state!=5||!show)return;
     if(manual){OfferUpdate();return;}
     if(updateSwitch.Checked){promptPending=true;promptTimer.Start();}
    }));}catch(InvalidOperationException){}
   });
  }
 }
}


