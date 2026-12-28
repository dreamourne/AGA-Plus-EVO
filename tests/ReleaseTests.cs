using System;
using System.IO;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;
using System.Drawing;
partial class AGA {
 static void Expect(bool success,string name){if(!success)throw new Exception(name);Console.WriteLine("PASS "+name);}
 sealed class Missing:Devices {
  public int writes;
  public override string Open(uint port){return "Missing vJoy x64 DLL";}
  public override bool Pad(int port,out State state){state=new State();return false;}
  public override bool Telemetry(Feed feed,double t){return false;}
  public override bool Write(uint port,double value){writes++;return false;}
 }
 public static void CheckRelease(){
  Application.EnableVisualStyles();
  string before=root;
  root=Path.Combine(before,"Тест без настроек")+Path.DirectorySeparatorChar;
  Directory.CreateDirectory(root);
  string newsDir=Directory.CreateDirectory(Path.Combine(root,"News")).FullName;
  string marker=Path.Combine(newsDir,"Update-installed.txt");
  Expect(!ReleaseNotice.Pending(newsDir,"1.4.1"),"clean install skips changelog");
  File.WriteAllText(marker,"v1.4.1");
  Expect(ReleaseNotice.Pending(newsDir,"1.4.1"),"successful update schedules changelog");
  Expect(!ReleaseNotice.Pending(newsDir,"1.4.0"),"rollback skips newer notes");
  ReleaseNotice.Mark(newsDir,"1.4.1");
  Expect(!ReleaseNotice.Pending(newsDir,"1.4.1")&&File.ReadAllText(marker)=="v1.4.1","once per version and rollback marker intact");
  File.WriteAllText(marker,"v1.4.2");
  Expect(ReleaseNotice.Pending(newsDir,"1.4.2"),"next release shows its own notes");
  File.WriteAllText(Path.Combine(newsDir,"Welcome.rc2"),"1");
  File.WriteAllText(Path.Combine(newsDir,"VERSION.txt"),"AGA Plus 1.4.2 / Windows x64");
  Expect(ReleaseNotice.Pending(newsDir,"1.4.3"),"manual EXE upgrade detected");
  Expect(PrepareFolder()==null,"writable folder");Expect(recovery==""&&pad==-1&&id==1,"clean start, Unicode path");
  Expect(File.ReadAllLines(root+"Plus.ini")[7]=="True"&&File.ReadAllLines(root+"Plus.ini")[8]=="True","auto calibration and correction on by default");
  Expect(File.ReadAllLines(root+"Plus.ini")[4]=="100"&&File.ReadAllLines(root+"Vibration.ini")[4]=="0","new vibration defaults");
  AtomicText(root+"Vibration.ini","bogus");ValidateSettings();
  Expect(File.ReadAllLines(root+"Vibration.ini").Length==6,"repair damaged vibration settings");
  AtomicText(root+"Theme.ini","Motorsport");
  Directory.CreateDirectory(root+"SteeringLocks");
  AtomicText(root+@"SteeringLocks\test.txt","36");
  ResetPreferences();
  Expect(File.ReadAllText(root+"Theme.ini").Trim()=="Teal"&&File.ReadAllText(root+@"SteeringLocks\test.txt")=="36"&&Directory.GetDirectories(root,"Backup-*").Length==1,"backup and reset preserves calibration");
  Expect(Hardware.FindAxes(i=>i==3||i==16?null:"Busy")=="3, 16","scan skips busy IDs");
  Expect(Hardware.FindAxes(i=>"Missing vJoy x64 DLL")==""&&Hardware.Advice("Missing vJoy x64 DLL").Contains("Install"),"missing vJoy guidance");
  root=before+"nonexistent-AGA-"+Guid.NewGuid().ToString("N")+Path.DirectorySeparatorChar;
  Expect(PrepareFolder()!=null,"unavailable directory stops startup");
  root=before;Settings();
  var mock=new Missing();
  using(var pump=new Pump(mock,Stopwatch.StartNew(),new Tuning{drift=new[]{100,50,40},degrees=32})){
   pump.Start();
   for(int i=0;i<120&&pump.latest==null;i++)Thread.Sleep(10);
   var reading=pump.latest;
   Expect(reading!=null&&!reading.connected&&!reading.found&&reading.status=="Missing vJoy x64 DLL"&&mock.writes==0,"monitor without pad and vJoy");
  }
  var originalCulture=Thread.CurrentThread.CurrentUICulture;
  Thread.CurrentThread.CurrentUICulture=new System.Globalization.CultureInfo("ru-RU");
  var defaults=File.ReadAllLines(root+"Plus.ini");
  File.WriteAllLines(root+"Plus.ini",new ArraySegment<string>(defaults,0,7));
  using(var legacy=new PanelForm(false))legacy.TestLegacyProfile();
  File.WriteAllLines(root+"Plus.ini",defaults);
  using(var panel=new PanelForm(false))panel.TestSetup();
  Thread.CurrentThread.CurrentUICulture=originalCulture;
  Expect(!File.Exists(root+"Welcome.rc2"),"cancel welcome without devices");
  using(var f=new PanelForm(false))f.TestPages();
  using(var f=new PanelForm(false))f.CheckDisplay();
  Settings();using(var f=new PanelForm(false))f.Persistence();
 }
 static void Screenshot(Form f,string name){
  Application.DoEvents();
  using(var b=new Bitmap(f.ClientSize.Width,f.ClientSize.Height)){
   using(var full=new Bitmap(f.Width,f.Height)){
    f.DrawToBitmap(full,new Rectangle(0,0,f.Width,f.Height));
    Point origin=f.PointToScreen(Point.Empty);
    using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(full,f.Left-origin.X,f.Top-origin.Y);
   }
   b.Save(name+".png",System.Drawing.Imaging.ImageFormat.Png);
  }
 }
 partial class PanelForm {
  public void TestLegacyProfile(){
   Expect(!autoCal.Checked&&File.ReadAllLines(root+"Plus.ini").Length==7,"legacy profile keeps previous manual calibration mode");
  }
  public void TestSetup(){
   Expect(english,"English first run on Russian Windows UI culture");
   var tracker=new PadRecovery();
   var scan=new PadInventory{mask=1,neutralMask=1};
   var reading=new Reading{found=true,slot=0,connected=true,status="Connected"};
   Action<int,double,int,bool> observe=delegate(int selected,double when,int mask,bool safe){
    reading.time=scan.time=when;scan.mask=scan.neutralMask=mask;
    tracker.Observe(selected,reading,scan,when,safe);
   };
   observe(-1,1,1,true);reading.found=false;
   observe(-1,2,2,false);observe(-1,5,2,false);
   Expect(tracker.Port(-1)==-1,"no slot change during driving");
   observe(-1,6,6,true);observe(-1,9,6,true);
   Expect(tracker.Port(-1)==-1,"ambiguous pads remain unselected");
   observe(-1,10,2,true);observe(-1,12,2,true);
   Expect(tracker.Port(-1)==1&&tracker.Port(0)==0,"automatic slot recovery and manual priority");
   tracker.Reset();reading.found=true;observe(-1,13,3,true);
   reading.found=false;observe(-1,14,2,true);observe(-1,17,2,true);
   Expect(tracker.Port(-1)==-1,"do not take over previously connected second pad");
   tracker.Reset();reading.found=true;observe(-1,18,1,true);
   reading.found=false;observe(-1,19,2,true);reading.time=scan.time=22;scan.neutralMask=0;
   tracker.Observe(-1,reading,scan,22,true);
   Expect(tracker.Port(-1)==-1&&!PadRecovery.Neutral(new State{x=short.MinValue}),"non-neutral replacement rejected");
   foreach(bool en in new[]{true,false}){
    english=en;
    var input=new Reading{slot=-1,status="Missing vJoy x64 DLL"};
    inventory=new PadInventory();
    using(var form=BuildSetup(delegate{input.time=watch.Elapsed.TotalSeconds;return input;})){
     form.StartPosition=FormStartPosition.Manual;form.Location=new Point(-5000,-5000);form.ShowInTaskbar=false;form.Show();
     var next=(Button)form.Controls["NextStep"];var tick=(Action)form.Tag;
     var action=(Button)form.Controls["StepAction"];
     var xl=(DeviceLight)form.Controls["InputLight"];var vl=(DeviceLight)form.Controls["OutputLight"];
     Expect(!xl.Online&&!vl.Online,"both missing devices red");
     input.connected=true;tick();Expect(!xl.Online&&vl.Online,"vJoy only");
     input.connected=false;tick();
     string suffix=en?"":"-ru";
     Screenshot(form,"welcome"+suffix);
     input.found=true;input.slot=0;inventory.mask=1;inventory.name="Xbox Wireless Controller";tick();
     Expect(xl.Online&&!vl.Online,"XInput only");
     Screenshot(form,"pad-ready"+suffix);
     next.PerformClick();Screenshot(form,"driver"+suffix);
     next.PerformClick();tick();
     Expect(!next.Enabled,"binding locked without vJoy");
     input.connected=true;input.status="Connected";tick();
     Expect(xl.Online&&vl.Online,"both devices green");
     input.raw=.7;input.value=-.4;tick();input.raw=-.7;input.value=-.42;tick();
     Screenshot(form,"steering-test"+suffix);
     input.raw=input.value=0;tick();Thread.Sleep(300);tick();
     Expect(!next.Enabled,"wrong direction cannot pass");
     input.raw=.8;input.value=.64;tick();
     Expect(!next.Enabled,"centre required");
     input.raw=input.value=0;tick();Thread.Sleep(300);tick();
     Expect(next.Enabled,"paired left right and centre unlock next step");
     Screenshot(form,"ready-bind"+suffix);
     next.PerformClick();Screenshot(form,"bind"+suffix);
     Expect(!action.Enabled,"no bind outside settings");
     input.connected=false;tick();
     Expect(xl.Online&&!vl.Online,"vJoy disconnect updates light on binding page");
     Expect(!action.Enabled,"lost vJoy stops wizard binding");
     next.PerformClick();Screenshot(form,"setup-calibration"+suffix);
     Expect(autoCal.Checked,"wizard defaults to auto calibration without a prompt");
     action.PerformClick();tick();
     Expect(!autoCal.Checked&&File.ReadAllLines(root+"Plus.ini")[7]=="False","wizard saves opt-out");
     action.PerformClick();tick();
     Expect(autoCal.Checked&&File.ReadAllLines(root+"Plus.ini")[7]=="True","wizard enables without confirmation");
     form.Close();
    }
    using(var help=VJoyGuide()){
     help.StartPosition=FormStartPosition.Manual;help.Location=new Point(-5000,-5000);help.Show();
     Screenshot(help,en?"vjoy-install":"vjoy-install-ru");
     help.Close();
    }
    using(var guide=SetupMovie()){
     guide.StartPosition=FormStartPosition.Manual;guide.Location=new Point(-5000,-5000);guide.Show();
     TutorialCanvas canvas=null;Button forward=null;
     foreach(Control child in guide.Controls){
      if(child is TutorialCanvas)canvas=(TutorialCanvas)child;
      if(child is Button&&child.Left==145)forward=(Button)child;
     }
     var buffered=typeof(Control).GetProperty("DoubleBuffered",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
     Expect(canvas!=null&&forward!=null&&(bool)buffered.GetValue(canvas,null),"tutorial uses buffered rendering");
     int frames=0;
     // Off-screen windows may not receive WM_PAINT. Count timer invalidations
     // and explicitly render each frame for the test.
     canvas.Invalidated+=delegate{frames++;};
     for(int page=0;page<6;page++){
      int start=frames;
      using(var frame=new Bitmap(canvas.Width,canvas.Height)){
       for(int i=0;i<4;i++){Thread.Sleep(40);Application.DoEvents();canvas.DrawToBitmap(frame,canvas.ClientRectangle);}
      }
      Expect(frames>=start+2,"tutorial animated page "+page+" "+(en?"EN":"RU"));
      if(page==0){
       Thread.Sleep(4100);Application.DoEvents();
       foreach(Control child in guide.Controls)if(child is Button&&child.Left==24)
        Expect(!child.Enabled,"first tutorial page stays after animation");
       foreach(Control child in guide.Controls)if(child is Button&&child.Left==266)((Button)child).PerformClick();
       int beforeReplay=frames;Thread.Sleep(80);Application.DoEvents();
       Expect(frames>beforeReplay,"replay starts animation again");
      }
      Expect(forward.Enabled==(page<5),"manual navigation stops at last step");
      Screenshot(guide,(en?"movie":"movie-ru")+(page==0?"":"-"+page));
      forward.PerformClick();
     }
     guide.Close();
    }
   }
   english=true;
  }
  public void TestPages(){
   string tag="[2026-12-25 12:30:00.500] [gameface] [info] ";
   string hud=tag+"goTo hud.html coui://uiresources/ingame.html  //  main/main ";
   var nav=new Navigation();
   nav.Line(tag+"goTo ingame.html coui://uiresources/hud.html  //  garage-freeroam/main main/main true false");
   nav.Line("Creating player car controller for test");
   Expect(nav.page==Page.Garage&&nav.entry==0,"previous HUD URL and controller in garage");
   nav.Line(hud+"garage-freeroam/main true false");
   Expect(nav.page==Page.Drive&&nav.entry>0,"Drive from garage");
   nav.Line(tag+"PauseMenu Show");
   Expect(nav.page==Page.Pause&&nav.entry==0,"pause stops measurement");
   nav.Line(hud+"pause true false");
   Expect(nav.page==Page.Drive&&nav.entry==0,"resume is not spawn");
   nav.Line(tag+"Loading page hud.html  transition: true");
   nav.Line(tag+"Init: menuState updated /hud.html freeroam-map main - full path: freeroam-map");
   Expect(nav.page!=Page.Drive&&nav.entry==0,"map cannot trigger sweep");
   nav.Line(hud+"pitlane/main true false");
   Expect(nav.entry>0,"Drive from pits");
   nav.Line("onSetPlayerCurrentCarCommand: Set new car");
   Expect(nav.page==Page.Garage&&nav.entry==0,"vehicle change invalidates HUD");
   nav.Line(hud+"main/main false false");
   Expect(nav.entry==0,"HUD refresh does not rearm");
   nav.Line(tag+"goTo settings.html coui://uiresources/menu.html  //  settings/video main/main true false");
   Expect(nav.page==Page.Settings&&nav.entry==0,"explicit settings page");
   var r=new Reading{online=true};
   feed=new Feed();bool active=true;
   var state=new SceneWatcher.Reading{page=Page.Drive,entry=DateTime.Now.Ticks,revision=1};
   ApplyPage(state,ref active,2,r);
   Expect(active&&permitUntil>2,"recent Drive grants limited window");
   calibration.model=calibration.key="fake";
   for(int i=1;i<95;i++)sweep.Step(calibration,2+i*.01,i,true,0,0,0,0,0,0,true,0);
   Expect(sweep.Busy,"simulated sweep started");
   ApplyPage(new SceneWatcher.Reading{page=Page.Pause,revision=2},ref active,3,r);
   Expect(!active&&!sweep.Busy&&permitUntil==0,"pause cancels active sweep");
   active=true;ApplyPage(state,ref active,4,r);
   Expect(permitUntil==0,"same log record cannot grant twice");
   state.entry=DateTime.Now.AddMinutes(-2).Ticks;state.revision++;
   ApplyPage(state,ref active,5,r);
   Expect(permitUntil==0,"old Drive record blocked");
   bind=5;ApplyPage(new SceneWatcher.Reading(),ref active,6,r);
   Expect(!active&&bind<0,"unknown scene cancels binding");
  }
  public void Persistence(){
   Expect(gains[6]==74&&gains[7]==39,"trigger settings after restart");
   Expect(!english&&power.Value==57&&rumble.Checked&&!traction.Checked&&rangeSwitch.Checked&&!autoCal.Checked,"language, vibration and preferences after restart");
   DisposePlus();
  }
  public void CheckDisplay(){
   StartPosition=FormStartPosition.Manual;Location=new Point(-5000,-5000);ShowInTaskbar=false;Show();timer.Stop();
   Expect(english,"English main UI by default");
   var idle=new CursorIdle();var point=new Point(10,10);
   Expect(!idle.Hide(0,true,point,false)&&!idle.Hide(1.49,true,point,false)&&idle.Hide(1.51,true,point,false),"cursor timer");
   point.X++;Expect(!idle.Hide(1.52,true,point,false)&&idle.Hide(3.1,true,point,false)&&!idle.Hide(3.11,false,point,false),"mouse movement and focus loss");
   ChangeLanguage(false);
   Expect(!EnglishPreference()&&L("Steering setup")=="Настройка руля","Russian language selection persisted");
   ChangeLanguage(true);
   Expect(EnglishPreference()&&L("Steering setup")=="Steering setup","English language selection persisted");
   Expect(quick.Items.Count==7&&themes.Items.Count==2,"six presets and palette only");
   foreach(var key in new[]{"Stable","Loose","Drift","Author's Preference","EVO Original","AC Test"}){
    quick.SelectedItem=key;UseQuick();
    Expect(quick.Text==key&&names.Text==key&&Current==Drive.Default,"apply "+key);
   }
   power.Value=75;Expect(rumble.Checked,"vibration on");power.Value=0;Expect(!rumble.Checked,"vibration off");
   power.Value=100;
   Expect(mixer.Left>power.Right && mixer.Parent==side,"main vibration shortcut");
   Expect(rangeSwitch.Checked&&autoGeo.Checked&&traction.Checked&&autoCal.Checked,"advanced defaults");
   Choose(2);
   Expect(!quickCalibration.Enabled,"EVO button blocked offline");
   Expect(!liveCalibration.Enabled,"telemetry shortcut blocked offline");
   recalibrate.Enabled=true;
   foreach(string title in new[]{"Recheck range","Retry auto calibration","Cancel calibration","Recalibrate steering"}){
    recalibrate.Text=title;
    Expect(quickCalibration.Enabled&&quickCalibration.Text==title&&hint.GetToolTip(quickCalibration)==hint.GetToolTip(recalibrate),"EVO mirror "+title);
    Expect(liveCalibration.Enabled&&hint.GetToolTip(liveCalibration)==hint.GetToolTip(recalibrate),"live shortcut mirrors "+title);
    if(title=="Recheck range")Expect(liveCalibration.Text=="Recalibrate range","range shortcut label");
   }
   calibration.Select("testEvoCar");
   scene=Page.Garage;quickCalibration.PerformClick();Expect(!calibration.armed,"manual calibration blocked in garage");
   scene=Page.Drive;autoCal.Checked=false;
   quickCalibration.PerformClick();Expect(calibration.armed,"manual calibration from EVO");
   quickCalibration.PerformClick();Expect(!calibration.armed,"cancel from EVO");scene=Page.Unknown;
   Choose(0);liveCalibration.PerformClick();Expect(!calibration.armed,"live shortcut blocked outside Drive");
   scene=Page.Drive;liveCalibration.PerformClick();Expect(calibration.armed,"live shortcut starts measurement from Assist");
   liveCalibration.PerformClick();Expect(!calibration.armed,"live shortcut cancels measurement");
   autoCal.Checked=true;calibration.degrees=32;seen=3;output=true;feed.speed=10;
   LockUI(true,true,20);
   Expect(!liveCalibration.Enabled,"range shortcut blocked in motion");
   feed.speed=0;LockUI(true,true,20);
   Expect(liveCalibration.Enabled&&liveCalibration.Text=="Recalibrate range","range shortcut available while parked");
   liveCalibration.PerformClick();
   Expect(sweep.Forced(calibration),"range measurement requested for current car");
   autoCal.Checked=false;
   scene=Page.Unknown;Choose(2);
   calibration.Select("");
   recalibrate.Enabled=false;Expect(!quickCalibration.Enabled,"disabled again");
   foreach(string mode in new[]{"teal","race","presets","extra"}){
    Choose(0);Demo(mode);Screenshot(this,mode);
   }
   foreach(bool en in new[]{true,false}){
    english=en;RefreshLanguage();Demo(en?"teal":"race");
    Readouts(0,0,0,0,true);reading.Text="Pad 0    /    0 km/h    /    0% → 0%";
    recalibrate.Text="Recheck range";recalibrate.Enabled=true;
    Screenshot(this,en?"live-range":"live-range-ru");recalibrate.Enabled=false;
   }
   english=true;RefreshLanguage();
   Choose(0);Demo("drift");Screenshot(this,"drift");
   Choose(0);english=false;RefreshLanguage();Demo("drift");Screenshot(this,"drift-ru");
   driftSwitch.Checked=false;Demo("race");Screenshot(this,"race-ru");
   foreach(bool en in new[]{true,false}){
    ChangeLanguage(en);Skin(!en,false);OpenPreferences();preferences.Location=new Point(-5000,-5000);
    Expect(!expanded&&!autoGeo.Visible&&autoCal.Visible,"advanced initially collapsed");
    Screenshot(preferences,en?"settings":"settings-ru");
    using(var news=NewsDialog()){
     news.StartPosition=FormStartPosition.Manual;news.Location=new Point(-5000,-5000);
     news.Shown+=delegate{news.BeginInvoke(new Action(delegate{
      Screenshot(news,en?"whats-new":"whats-new-ru");news.AcceptButton.PerformClick();
     }));};
     Expect(news.ShowDialog(preferences)==DialogResult.OK,"release notes "+(en?"EN":"RU"));
    }
    more.PerformClick();Expect(expanded&&rangeSwitch.Visible&&traction.Visible&&autoGeo.Visible,"advanced opens");
    Screenshot(preferences,en?"advanced":"advanced-ru");
    updateTag="v1.4.2";
    int requests=0;foreach(int target in new[]{-2,-1,228,24,330}){
     using(var offer=UpdateDialog(updateTag)){
      offer.StartPosition=FormStartPosition.Manual;offer.Location=new Point(-5000,-5000);
      offer.Shown+=delegate{offer.BeginInvoke(new Action(delegate{
       if(target==-2){offer.CancelButton.PerformClick();return;}
       if(target<0){Screenshot(offer,en?"update":"update-ru");offer.Close();return;}
       foreach(Control c in offer.Controls)if(c is Button&&c.Left==target){((Button)c).PerformClick();return;}
       offer.Close();
      }));};
      var result=offer.ShowDialog(preferences);
      DecideUpdate(result,delegate{requests++;});
      Expect(requests==(target==330?1:0),"GitHub button consent "+target);
      if(target==24)Expect(IsSkipped(updateTag)&&!IsSkipped("v1.4.3"),"skip one version only");
     }
    }
    updateState=0;updateTag=null;UpdateCaption();
    using(var guide=PadGuide()){
     guide.StartPosition=FormStartPosition.Manual;guide.Location=new Point(-5000,-5000);guide.Show();
     Screenshot(guide,en?"pad":"pad-ru");
    }
    using(var effects=EffectDialog()){
     effects.StartPosition=FormStartPosition.Manual;effects.Location=new Point(-5000,-5000);effects.Show();
     foreach(Control c in effects.Controls)if(c is Level)((Level)c).Value=13;
     foreach(Control c in effects.Controls)if(c is Button&&c.Left==24)((Button)c).PerformClick();
     foreach(Control c in effects.Controls)if(c is Level&&c.Top>=455){
      Expect(((Level)c).Value==(c.Top==455?80:60),"trigger default "+c.Top);
     }
     Screenshot(effects,en?"effects":"effects-ru");
     foreach(Control c in effects.Controls)if(c is Level){
      if(c.Top==133)((Level)c).Value=83;
      if(c.Top==455)((Level)c).Value=74;
      if(c.Top==498)((Level)c).Value=39;
     }
     foreach(Control c in effects.Controls)if(c is Button&&c.Left==340){((Button)c).PerformClick();break;}
     Expect(gains[6]==74&&gains[7]==39&&File.ReadAllLines(root+"Triggers.ini")[1]=="39"&&File.ReadAllLines(root+"Vibration.ini").Length==6,"save trigger gains without changing six-line RC1 format");
     Expect(power.Value==100&&gains[3]==40&&gains[4]==0&&gains[5]==30&&gains[0]==83&&File.ReadAllLines(root+"Vibration.ini")[0]=="83","effect save");
    }
    preferences.Close();Expect(!preferences.IsDisposed&&!preferences.Visible,"settings reusable");
   }
   HelpCheck();
   foreach(bool lang in new[]{true,false}){
    english=lang;RefreshLanguage();Audit();
    Compact(false);driftSwitch.Checked=true;Choose(0);
    foreach(bool theme in new[]{true,false}){
     Skin(theme,false);
     foreach(int percent in new[]{100,125,150}){
      var bounds=new Rectangle(0,0,192000/percent,104000/percent);
      FitWindow(bounds);PerformLayout();
      if(Width>bounds.Width||Height>bounds.Height||DisplayRectangle.Width<(theme?1552:1092)||DisplayRectangle.Height<706)
       throw new Exception("Unreachable panel "+percent+" "+DisplayRectangle);
     }
    }
    FitWindow();driftSwitch.Checked=false;Choose(2);
    recalibrate.Text="Recheck range";recalibrate.Enabled=true;lockStatus.Text="32.00° saved  /  Range 72.0%";lockPrompt.Text="Range saved per car";
    carText.Text="Mazda MX-5 Cup    /    Demo";connection.Text="vJoy #1   /   Connected";info.Text="Preview   /   Sample data";reading.Text="Pad 0    /    0 km/h    /    0% → 0%";
    stats[0].Text="32.00°";stats[1].Text="72.0%";stats[2].Text="2.60 m";stats[3].Text="Ready";stats[4].Text=T("On","Вкл.");
    Screenshot(this,english?"EVO-range":"EVO-range-ru");recalibrate.Enabled=false;
    OpenDiagnostics();diagnostics.Location=new Point(-5000,-5000);
    string viewSuffix=english?"":"-ru";
    var previousInventory=inventory;int savedPad=pad;uint savedId=id;
    try{
     pad=-1;id=1;
     inventory=new PadInventory();
     axes=new AxisList();
     var demo=new Reading{slot=-1,status="Missing vJoy x64 DLL",feed=new Feed(),problem="None",age=-1};
     Action refreshView=delegate{redraw=0;demo.time=watch.Elapsed.TotalSeconds;DiagnosticsTick(demo,demo.time);};
     refreshView();
     Expect(!padSelect.Visible&&!joySelect.Visible&&!applySelection.Visible&&!padLamp.Online&&!axisLamp.Online,"no phantom devices "+viewSuffix);
     Screenshot(diagnostics,"missing"+viewSuffix);
     inventory=new PadInventory{mask=4,name="Xbox Wireless Controller"};
     demo.slot=2;demo.found=true;demo.raw=-.42;demo.value=-.38;demo.connected=true;demo.status="Connected";
     refreshView();
     Expect(padLamp.Online&&axisLamp.Online&&!padSelect.Visible&&!joySelect.Visible&&padName.Text.Contains("Xbox"),"single device pair "+viewSuffix);
     Screenshot(diagnostics,"health"+viewSuffix);
     inventory=new PadInventory{mask=10,name="Ambiguous"};demo.slot=1;
     axes=AxisList.Read(i=>i==1||i==12?null:i==8||i==9?"Busy: example":i==4?"X axis missing":"Device not configured",i=>i==8);
     refreshView();
     Expect(padSelect.Visible&&joySelect.Visible&&padSelect.Items.Count==3&&joySelect.Items.Count==3&&!padName.Text.Contains("Ambiguous"),"sparse device lists filter missing axes "+viewSuffix);
     joySelect.SelectedIndex=1;SelectionState();
     Expect(Pick(joySelect).busy&&!applySelection.Enabled,"busy axis cannot be applied "+viewSuffix);
     refreshView();Screenshot(diagnostics,"busy"+viewSuffix);
     joySelect.SelectedIndex=2;padSelect.SelectedIndex=2;SelectionState();
     Expect(Pick(joySelect).key==12&&Pick(padSelect).key==3&&applySelection.Enabled,"sparse ID mapping "+viewSuffix);
     refreshView();Screenshot(diagnostics,"multiple"+viewSuffix);
     var profilePath=Path.Combine(root,"AGA.ini");
     var original=File.Exists(profilePath)?File.ReadAllBytes(profilePath):null;
     try{
      File.WriteAllLines(profilePath,new[]{"Pad=-1","VJoy=1","Rate=0.42"});
      ApplyDevices();
      var written=File.ReadAllLines(profilePath);
      Expect(pad==3&&id==12&&Array.IndexOf(written,"Pad=3")>=0&&Array.IndexOf(written,"VJoy=12")>=0&&Array.IndexOf(written,"Rate=0.42")>=0,"save true IDs without losing tuning "+viewSuffix);
     }finally{
      if(original!=null)File.WriteAllBytes(profilePath,original);else File.Delete(profilePath);
      pad=-1;id=1;
     }
     SwitchDetail(true);refreshView();
     Expect(joySelect.Items.Count==16&&padSelect.Items.Count==5&&readouts[5].Visible&&!liveBars.Visible,"manual overrides in advanced only "+viewSuffix);
     Screenshot(diagnostics,"advanced-devices"+viewSuffix);
     SwitchDetail(false);demo.connected=false;demo.status="X axis missing";inventory=new PadInventory{mask=2};axes=new AxisList{available=1<<12};refreshView();
     Expect(joySelect.Visible&&Pick(joySelect)==null&&!applySelection.Enabled&&id==1,"different saved output needs explicit choice "+viewSuffix);
     Screenshot(diagnostics,"other-axis"+viewSuffix);
     redraw=0;DiagnosticsTick(demo,demo.time+1);
     Expect(!padLamp.Online&&!axisLamp.Online,"stale signal not green "+viewSuffix);
    }finally{inventory=previousInventory;pad=savedPad;id=savedId;diagnostics.Close();}
    Console.WriteLine("PASS virtual work areas 100/125/150% "+(english?"EN":"RU"));
   }
   power.Value=57;traction.Checked=false;ChangeLanguage(false);
   Close();
  }
 }
}
class ReleaseTests{[STAThread]static int Main(){try{AGA.CheckRelease();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}}
