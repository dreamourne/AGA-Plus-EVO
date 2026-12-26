using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
partial class AGA {
 enum Page { Unknown, Menu, Garage, Settings, Pause, Map, Loading, Drive }
 sealed class Navigation {
  public Page page;
  public long entry;
  public int revision;
  public bool fresh;
  bool resuming;
  public void Leave(Page next){
   if(page!=next)revision++;
   page=next;fresh=false;entry=0;if(next!=Page.Loading)resuming=false;
  }
  public void Line(string line){
   const string tag="] [gameface] [info] ";
   int at=line.IndexOf(tag,StringComparison.Ordinal);
   if(at<0){
    if(line.Contains("onSetPlayerCurrentCarCommand: Set new car"))Leave(Page.Garage);
    return;
   }
   string s=line.Substring(at+tag.Length).TrimEnd();
   if(s=="HudPauseMenu: Resume"){resuming=true;return;}
   if(s.StartsWith("goTo ",StringComparison.Ordinal)){
    int split=s.IndexOf("  //",StringComparison.Ordinal);
    if(split<0){Leave(Page.Unknown);return;}
    string[] parts=s.Substring(split+4).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
    string dest=parts.Length>0?parts[0]:"",from=parts.Length>1?parts[1]:"";
    string file=s.Split(' ')[1].TrimStart('/');
    if(file=="hud.html"&&dest=="main/main"&&from!=""&&s.Contains(" coui://uiresources/")){
     if(page==Page.Drive)return;
     page=Page.Drive;revision++;resuming=false;
     DateTime time=DateTime.MinValue;
     fresh=(from=="garage-freeroam/main"||from=="pitlane/main"||from.StartsWith("multiplayer/serverlist")||from=="singleplayer/main")&&
      DateTime.TryParseExact(line.Split(']')[0].TrimStart('['),"yyyy-MM-dd HH:mm:ss.fff",CultureInfo.InvariantCulture,DateTimeStyles.AssumeLocal,out time);
     entry=fresh?time.Ticks:0;
    }else Leave(dest=="pause"?Page.Pause:dest.StartsWith("freeroam-map")?Page.Map:
     dest.StartsWith("garage")||dest.StartsWith("pitlane")?Page.Garage:
     file=="settings.html"&&(dest.StartsWith("settings/")||dest=="main/main")?Page.Settings:Page.Menu);
   }else if(s.StartsWith("Loading page ")||s.Contains("goto_loadingpage"))Leave(Page.Loading);
   else if(s.StartsWith("PauseMenu Show"))Leave(Page.Pause);
   else if(s.Contains("GotoGarage")||s.StartsWith("rootpage Garage")||s.StartsWith("rootpage VehicleSelection"))Leave(Page.Garage);
   else if(s.StartsWith("HudPauseMenu: Exit")||s.StartsWith("rootpage MainMenu"))Leave(Page.Menu);
   else if(s.StartsWith("Init: menuState updated ")){
    if(resuming&&page==Page.Loading&&s.StartsWith("Init: menuState updated /hud.html pause main - full path: pause")){
     Leave(Page.Drive);return;
    }
    resuming=false;
    if(page==Page.Drive&&!s.StartsWith("Init: menuState updated /hud.html main main - full path: main/main"))Leave(Page.Menu);
    if(page==Page.Settings&&!s.Contains("/settings.html "))Leave(Page.Menu);
   }
  }
 }
 sealed class SceneWatcher {
  public sealed class Reading {
   public Page page;
   public long entry;
   public int revision;
   public double at;
  }
  volatile Reading last=new Reading();
  volatile bool stopped;
  readonly Stopwatch clock;
  public SceneWatcher(Stopwatch timer){clock=timer;}
  public Reading Current(double now){
   Reading r=last;
   return now-r.at>.3?new Reading():r;
  }
  public void Start(){new Thread(Run){IsBackground=true,Name="EVO page monitor"}.Start();}
  public void Stop(){stopped=true;}
  string CurrentLog(){
   string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"Saved Games\ACE\Logs");
   DateTime start=DateTime.MinValue;
   foreach(var p in Process.GetProcessesByName("AssettoCorsaEVO"))using(p){
    if(start!=DateTime.MinValue)return null;
    start=p.StartTime.ToUniversalTime();
   }
   if(start==DateTime.MinValue)return null;
   FileInfo newest=null;
   foreach(var f in new DirectoryInfo(folder).GetFiles("log-*.txt"))
    if(f.CreationTimeUtc>=start.AddSeconds(-1)&&(newest==null||f.CreationTimeUtc>newest.CreationTimeUtc))newest=f;
   return newest==null?null:newest.FullName;
  }
  void Run(){
   while(!stopped){
    try{
     string path=CurrentLog();
     if(path!=null)Follow(path);
    }catch(Exception){ /* Missing log or process. Reacquire without retaining permission. */ }
    last=new Reading();
    Thread.Sleep(250);
   }
  }
  void Follow(string path){
   var nav=new Navigation();
   double check=0;
   byte[] buffer=new byte[65536];
   string partialLine="";
   using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    while(!stopped){
     double now=clock.Elapsed.TotalSeconds;
     if(now>=check){if(CurrentLog()!=path)return;check=now+.5;}
     if(file.Length<file.Position)return;
     int count=file.Read(buffer,0,buffer.Length);
     if(count>0){
      string data=partialLine+Encoding.UTF8.GetString(buffer,0,count);
      int begin=0,end;
      while((end=data.IndexOf('\n',begin))>=0){
       nav.Line(data.Substring(begin,end-begin));begin=end+1;
      }
      partialLine=data.Substring(begin);
      if(partialLine.Length>1048576)return;
      continue;
     }
     // EVO flushes 4 KiB blocks, often ending halfway through a line.
     // Only complete records above can change the navigation state.
     last=new Reading{page=nav.page,entry=nav.entry,revision=nav.revision,at=now};

     Thread.Sleep(40);
    }
   }
  }
 }
 partial class PanelForm {
  SceneWatcher observer;
  Page scene;
  int revision;
  long usedEntry;
  double permitUntil;
  string PageName(){
   switch(scene){
    case Page.Pause:return T("Pause","Пауза");
    case Page.Map:return T("Map","Карта");
    case Page.Loading:return T("Loading","Загрузка");
    case Page.Settings:return T("Settings","Настройки");
    case Page.Garage:return T("Garage / pits","Гараж / боксы");
    case Page.Menu:return T("Menu","Меню");
    case Page.Drive:return T("Drive","Заезд");
    default:return T("Unconfirmed","Нет данных");
   }
  }
  void SceneTick(ref bool active,double t,Reading r){
   if(observer==null){active=false;return;}
   ApplyPage(observer.Current(t),ref active,t,r);
  }
  void ApplyPage(SceneWatcher.Reading state,ref bool active,double t,Reading r){
   if(scene!=state.page||revision!=state.revision){
    scene=state.page;revision=state.revision;permitUntil=0;
    CancelAction("EVO / "+scene);
    // Discard a pending manual range request even when the sweep has not started.
    sweep.Step(calibration,t,feed.Packet,false,0,0,0,0,0,0,false,0);
    if(scene==Page.Drive&&state.entry!=0&&state.entry!=usedEntry){
     usedEntry=state.entry;
     double age=(DateTime.Now.Ticks-state.entry)/(double)TimeSpan.TicksPerSecond;
     if(age>=-1&&age<20){
      permitUntil=t+20-age;
      sweep.Retry();
     }
    }
   }
   if(scene!=Page.Drive)active=false;
   if(r.online&&(feed.speed>=5||(feed.speed>.5&&(feed.gas>=.01||r.state.rt>3))))permitUntil=0;
   if(t-bind<9&&scene!=Page.Settings)CancelAction("Left settings");
  }
  void ManualMeasure(){
   double now=watch.Elapsed.TotalSeconds;
   if(scene!=Page.Drive||(observer!=null&&observer.Current(now).page!=Page.Drive))return;
   permitUntil=now+20;
   if(autoCal.Checked&&calibration.degrees==0&&!calibration.armed){sweep.Retry();return;}
   Recalibrate();
  }
 }
}
