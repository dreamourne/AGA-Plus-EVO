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
  Expect(PrepareFolder()==null,"writable folder");Expect(recovery==""&&pad==-1&&id==1,"clean start, Unicode path");
  Expect(File.ReadAllLines(root+"Plus.ini")[7]=="False"&&File.ReadAllLines(root+"Plus.ini")[8]=="True","auto motion opt-in, correction enabled");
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
  Welcome(delegate(Form form){
   Expect(english,"English first run on Russian Windows UI culture");
   form.StartPosition=FormStartPosition.Manual;form.Location=new Point(-5000,-5000);form.ShowInTaskbar=false;form.Show();
   foreach(Control c in form.Controls)if(c is CheckBox&&c.Enabled)throw new Exception("Auto enabled without devices");
   for(int i=0;i<2;i++){
    Screenshot(form,english?"welcome":"welcome-ru");
    foreach(Control c in form.Controls)if(c is Button&&c.Left==360)((Button)c).PerformClick();
   }
   form.Close();
  });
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
   Expect(rangeSwitch.Checked&&autoGeo.Checked&&traction.Checked&&!autoCal.Checked,"advanced defaults");
   Choose(2);
   Expect(!quickCalibration.Enabled,"EVO button blocked offline");
   recalibrate.Enabled=true;
   foreach(string title in new[]{"Recheck range","Retry auto calibration","Cancel calibration","Recalibrate steering"}){
    recalibrate.Text=title;
    Expect(quickCalibration.Enabled&&quickCalibration.Text==title&&hint.GetToolTip(quickCalibration)==hint.GetToolTip(recalibrate),"EVO mirror "+title);
   }
   calibration.Select("testEvoCar");
   scene=Page.Garage;quickCalibration.PerformClick();Expect(!calibration.armed,"manual calibration blocked in garage");
   scene=Page.Drive;autoCal.Checked=false;
   quickCalibration.PerformClick();Expect(calibration.armed,"manual calibration from EVO");
   quickCalibration.PerformClick();Expect(!calibration.armed,"cancel from EVO");scene=Page.Unknown;
   calibration.Select("");
   recalibrate.Enabled=false;Expect(!quickCalibration.Enabled,"disabled again");
   foreach(string mode in new[]{"teal","race","presets","extra"}){
    Choose(0);Demo(mode);Screenshot(this,mode);
   }
   Choose(0);Demo("drift");Screenshot(this,"drift");
   Choose(0);english=false;RefreshLanguage();Demo("drift");Screenshot(this,"drift-ru");
   driftSwitch.Checked=false;Demo("race");Screenshot(this,"race-ru");
   foreach(bool en in new[]{true,false}){
    ChangeLanguage(en);Skin(!en,false);OpenPreferences();preferences.Location=new Point(-5000,-5000);
    Expect(!expanded&&!autoGeo.Visible&&autoCal.Visible,"advanced initially collapsed");
    Screenshot(preferences,en?"settings":"settings-ru");
    more.PerformClick();Expect(expanded&&rangeSwitch.Visible&&traction.Visible&&autoGeo.Visible,"advanced opens");
    Screenshot(preferences,en?"advanced":"advanced-ru");
    updateTag="v1.4.2";
    using(var ready=ReadyDialog(updateTag)){
     ready.StartPosition=FormStartPosition.Manual;ready.Location=new Point(-5000,-5000);
     ready.Shown+=delegate{ready.BeginInvoke(new Action(delegate{
      Screenshot(ready,en?"ready":"ready-ru");
     }));};
     var elapsed=System.Diagnostics.Stopwatch.StartNew();
     Expect(ready.ShowDialog(preferences)==DialogResult.OK&&elapsed.ElapsedMilliseconds>=1950,"automatic restart notice "+(en?"EN":"RU"));
    }
    int requests=0;
    foreach(int target in new[]{-2,-1,206,24,329}){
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
      Expect(requests==(target==329?1:0),"download consent "+target);
      if(target==24)Expect(IsSkipped(updateTag)&&!IsSkipped("v1.4.3"),"skip one version only");
     }
    }
    updateState=3;updateHash="test";UpdateCaption();
    File.WriteAllText(root+Updates.Stage,"test");
    updateCheck.PerformClick();
    Expect(updateState==5&&updateHash==null&&!File.Exists(root+Updates.Stage),"cancel pending installation");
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
    Screenshot(diagnostics,english?"health":"health-ru");diagnostics.Close();
    Console.WriteLine("PASS virtual work areas 100/125/150% "+(english?"EN":"RU"));
   }
   power.Value=57;traction.Checked=false;ChangeLanguage(false);
   Close();
  }
 }
}
class ReleaseTests{[STAThread]static int Main(){try{AGA.CheckRelease();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}}




