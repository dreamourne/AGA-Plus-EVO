using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.MemoryMappedFiles;
using Microsoft.Win32;
partial class AGA {
 partial class PanelForm {
  Adapt adapt=new Adapt();HapticLoop feedback=new HapticLoop();Trace trace=new Trace();
  CheckBox autoGeo,traction,top,startup;
  VibrationLabel rumble;
  // Retain the existing vibration gate while deriving its state from the level.

  NotifyIcon tray;
  Label carText,geoText,checkText,tally,linkText;
  Level power,alpha;
  string car="",candidate="",linked="";
  int seen;
  double nextCar,prevVal,nextPlot,offline;
  Dictionary<string,int> baseline=new Dictionary<string,int>();
  bool loaded,ready;
  string options=Path.Combine(root,"Plus.ini");
  const string runKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
  string FileFor(string model){return Path.Combine(root,"Cars",BitConverter.ToString(System.Text.Encoding.UTF8.GetBytes(model)).Replace("-","")+".txt");}
  public void TestLinks(){
   string dummy="unit_"+Guid.NewGuid().ToString("N");
   string f=FileFor(dummy);Directory.CreateDirectory(Path.Combine(root,"Cars"));
   try{File.WriteAllText(f,"EVO Original");SwitchCar(dummy);if(rate!=.5||cap!=18)throw new Exception("link");SwitchCar("");if(rate!=.4||cap!=90)throw new Exception("restore");}
   finally{File.Delete(f);}
  }
  string priorPreset="";
  void Snapshot(){priorPreset=currentPreset;baseline.Clear();foreach(var item in values)baseline[item.Key]=item.Value.n;}
  void SwitchCar(string next){
   if(next==car)return;sessionVersion++;slide.Reset();
   if(loaded){foreach(var item in baseline)values[item.Key].Put(item.Value);loaded=false;ShowPreset(priorPreset);}
   car=next;adapt=new Adapt();linked="";
   if(car!=""&&File.Exists(FileFor(car)))Attempt(()=>{
    string preset=File.ReadAllText(FileFor(car)).Trim();
    if(!names.Items.Contains(preset))throw new Exception(L("Missing preset: ")+preset);
    Snapshot();ApplyPreset(Path.Combine(dir,preset+".ini"));linked=preset;loaded=true;names.SelectedItem=preset;
   });
   carText.Text=car==""?"Car  /  waiting for live EVO":car;
   linkText.Text=linked==""?"Using current settings":"Profile: "+linked;
  }
  void Remember(){
   if(!ready)return;
   Attempt(()=>Atomic(options,new[]{autoGeo.Checked.ToString(),traction.Checked.ToString(),"True",(power.Value>0).ToString(),power.Value.ToString(),alpha.Value.ToString(),top.Checked.ToString(),autoCal.Checked.ToString(),rangeSwitch.Checked.ToString()}));
  }
  void BuildPlus(CheckBox pin){
   top=pin;Text="AGA Plus   /   EVO";ClientSize=new Size(602,590);
   Card p=side=new Card{Bounds=new Rectangle(300,0,302,590),BackColor=Color.FromArgb(29,34,43)};Controls.Add(p);
   Txt(p,"LIVE   /   EVO",5,true);
   carText=Txt(p,"Car  /  waiting for live EVO",31,false);carText.ForeColor=Color.MediumAquamarine;carText.AutoEllipsis=true;
   linkText=Txt(p,"Using current settings",54,false);
   Btn(pages[1],"Link selected preset",18,390,166,()=>Attempt(()=>{
    if(car==""||names.SelectedIndex<0){info.Text="Select a preset and enter a live car";return;}
    string n=names.Text;
    if(MessageBox.Show(this,car+" → "+n+"?","AGA Plus",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    Directory.CreateDirectory(Path.Combine(root,"Cars"));AtomicText(FileFor(car),n);
    string current=car;SwitchCar("");SwitchCar(current);
   }));
   Btn(pages[1],"Unlink",190,390,94,()=>Attempt(()=>{
    if(car=="")return;
    string current=car;File.Delete(FileFor(car));SwitchCar("");SwitchCar(current);
   }));
   autoGeo=Check(preferences,"Auto wheelbase and steering lock",139,false);
   traction=Check(preferences,"Adapt to front tyre slip",163,false);
   geoText=Txt(p,"",188,false);
   trace.Bounds=new Rectangle(18,220,266,112);p.Controls.Add(trace);
   Label a=Txt(p,"Stick",336,true);a.Width=68;a.ForeColor=Color.LightSkyBlue;
   a=Txt(p,"Output",336,true);a.Left=96;a.Width=76;a.ForeColor=Color.MediumAquamarine;
   a=Txt(p,"Self-steer",336,true);a.Left=190;a.Width=104;a.ForeColor=Color.SandyBrown;
   checkText=Txt(p,"Waiting for a slide",360,false);
   tally=Txt(p,"",382,false);
   rumble=new VibrationLabel{Top=409,TextAlign=ContentAlignment.MiddleLeft};p.Controls.Add(rumble);
   power=new Level{Bounds=new Rectangle(182,407,105,26),Maximum=100,Value=100};p.Controls.Add(power);
   mixer=(SoftButton)Btn(p,"",308,611,31,delegate{using(var dialog=EffectDialog())dialog.ShowDialog(this);});
   mixer.mixer=true;mixer.Height=31;
   rumble.Cursor=Cursors.Hand;rumble.Click+=delegate{mixer.PerformClick();};
   alpha=new Level{Minimum=45,Maximum=100,Value=100};preferences.Controls.Add(alpha);
   Btn(p,"Hide to tray",154,470,130,Hide);
   Action restore=()=>{Show();WindowState=FormWindowState.Normal;Activate();};
   tray=new NotifyIcon{Text=Build,Icon=this.Icon,Visible=true};
   tray.DoubleClick+=delegate{restore();};tray.ContextMenuStrip=new ContextMenuStrip();
   tray.ContextMenuStrip.Items.Add("Open AGA Plus",null,delegate{restore();});
   tray.ContextMenuStrip.Items.Add("Exit",null,delegate{Close();});
   Resize+=delegate{if(WindowState==FormWindowState.Minimized)Hide();};
   startup=Check(preferences,"Enable EVO auto-start",503,false);
   Func<bool> enabled=()=>OwnWatcher(Registry.GetValue(@"HKEY_CURRENT_USER\"+runKey,"AGAPlusAlphaWatcher",null));
   Action caption=()=>startup.Checked=enabled();
   caption();
   startup.Click+=delegate{Attempt(()=>{
    bool on=enabled();
    using(RegistryKey key=Registry.CurrentUser.CreateSubKey(runKey)){
     if(!on&&key.GetValue("AGAPlusAlphaWatcher")!=null)throw new Exception(L("Another AGA Plus copy owns startup."));
     if(on)key.DeleteValue("AGAPlusAlphaWatcher",false);
     else key.SetValue("AGAPlusAlphaWatcher","\""+Application.ExecutablePath+"\" watch");
    }
    if(!on)Process.Start(Application.ExecutablePath,"watch").Dispose();
    info.Text=on?"Auto-start disabled":"Watcher enabled";
   });caption();};
   Btn(p,"Compact view",18,535,266,()=>Compact(true));
   expand=Btn(this,"Expand",204,551,68,()=>Compact(false));expand.Visible=false;
   if(File.Exists(options)){
    string[] opt=File.ReadAllLines(options);int x;
    if(opt.Length>=7){
     if(opt.Length>=9)rangeSwitch.Checked=opt[8]=="True";
     if(opt.Length>=8)autoCal.Checked=opt[7]=="True";
     autoGeo.Checked=opt[0]=="True";traction.Checked=opt[1]=="True";
     if(int.TryParse(opt[4],out x))power.Value=opt[3]=="True"?(int)C(x,0,100):0;
     if(int.TryParse(opt[5],out x))alpha.Value=(int)C(x,45,100);
     pin.Checked=opt[6]=="True";
    }
   }
   Action numbers=delegate{rumble.Checked=power.Value>0;rumble.Text="Vibration "+power.Value+"%";opacityLabel.Text="Opacity "+alpha.Value+"%";};
   numbers();alpha.ValueChanged+=delegate{numbers();};power.ValueChanged+=delegate{numbers();};
   Opacity=alpha.Value*.01;
   alpha.ValueChanged+=delegate{Opacity=alpha.Value*.01;Remember();};
   power.ValueChanged+=delegate{Remember();};
   foreach(CheckBox box in new[]{autoGeo,traction,pin,autoCal,rangeSwitch})box.CheckedChanged+=delegate{Remember();};
   rangeSwitch.CheckedChanged+=delegate{if(!rangeSwitch.Checked&&sweep.Busy)CancelAction("Range disabled");};
   autoCal.AutoCheck=false;
   autoCal.Click+=delegate{
    if(autoCal.Checked){autoCal.Checked=false;return;}
    if(MessageBox.Show(preferences,L("On an uncalibrated car the virtual steering axis will turn fully right and return to centre while stationary. Enable this in both modes?"),Build,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)autoCal.Checked=true;
   };
   FormClosed+=delegate{DisposePlus();};ready=true;
  }
  Button expand;
  void Compact(bool small){compact=small;side.Visible=!small;expand.Visible=small;info.Width=small?219:311;FitWindow();}
  public void DisposePlus(){StopDevices();if(tray!=null){tray.Visible=false;tray.Dispose();tray=null;feedback.Dispose();}}
  readonly CarLock calibration=new CarLock(Path.Combine(root,"SteeringLocks"));
  string LockSource(){return !autoGeo.Checked?"manual":calibration.degrees==0?"fallback":calibration.unsaved?"session":"saved";}
  readonly AutoLock sweep=new AutoLock();
  CheckBox autoCal,rangeSwitch;
  bool NeedsRange(){return rangeSwitch.Checked&&(calibration.range==0||sweep.Forced(calibration));}
  double EffectiveRange(){
   return rangeSwitch.Checked&&autoGeo.Checked&&calibration.range>0&&calibration.key!=""&&seen>=3&&
    calibration.model==candidate&&!calibration.armed&&!sweep.Busy?calibration.range:1;
  }
  string RangeText(){
   return !rangeSwitch.Checked?"Off":!autoGeo.Checked?"Manual":calibration.range==0?"Pending":
    calibration.range.ToString("0.0%")+(calibration.rangeIO?" (session)":"");
  }
  double nextLiveCheck;
  string checkedCar="";
  uint checkedPid,otherPid;
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
  bool LivePlayer(double t){
   uint pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
   if(pid==0||pid==otherPid)return false;
   if(checkedPid!=pid){
    checkedPid=0;otherPid=pid;
    try{
     using(var game=Process.GetProcessById((int)pid)){
      if(!game.ProcessName.Equals("AssettoCorsaEVO",StringComparison.OrdinalIgnoreCase))return false;
     }
    }catch(Exception){return false;}
    checkedPid=pid;otherPid=0;nextLiveCheck=0;
   }
   if(t>=nextLiveCheck){checkedCar=ReadCar();nextLiveCheck=t+.05;}
   return checkedCar!=""&&checkedCar==calibration.model;
  }
  double AutoAxis(double t,bool active,State st,double raw,double normal,double actualAxis){
   bool allowed=active&&output&&autoCal.Checked&&autoGeo.Checked&&t-bind>=9.2&&
    calibration.key!=""&&(calibration.degrees==0||NeedsRange())&&!calibration.armed&&seen>=3&&candidate==calibration.model&&
    feed.speed<.15&&Math.Abs(feed.z)<.05&&Math.Abs(feed.x)<.05&&Math.Abs(feed.yaw)<.05&&LivePlayer(t);
   return sweep.Step(calibration,t,feed.Packet,allowed,feed.speed,feed.gas,st.rt,raw,st.y/32768.0,normal,feed.centered,feed.lockSample,rangeSwitch.Checked,actualAxis,BrakePressed(st,feed));
  }
  Label lockStatus,lockPrompt;
  string candidateId="",lastDisplay="",lastPlayer="";
  void Recalibrate(){
   if(calibration.armed){calibration.Cancel();return;}
   if(autoCal.Checked&&rangeSwitch.Checked&&calibration.degrees>0){
    if(feed.speed>=.15)return;
    sweep.RequestRange(calibration);lastEvent="Range requested";return;
   }
   if(autoCal.Checked&&calibration.degrees==0&&sweep.Skipped){
    if(feed.speed>=.15)return;
    sweep.Retry();lastEvent="Retry requested";return;
   }
   calibration.Arm();
  }
  Button recalibrate;
  void LockUI(bool ok,bool active,double t){
   bool live=ok&&seen>=3&&calibration.key!="";
   bool readyNow=live&&output&&active&&autoGeo.Checked&&feed.speed<1&&t-bind>=9.2;
   recalibrate.Enabled=readyNow&&!sweep.Busy;
   if(!readyNow)calibration.Cancel();
   recalibrate.Text=calibration.armed?"Cancel calibration":autoCal.Checked&&rangeSwitch.Checked&&calibration.degrees>0?"Recheck range":autoCal.Checked&&calibration.degrees==0&&sweep.Skipped?"Retry auto calibration":"Recalibrate steering";
   if((recalibrate.Text=="Retry auto calibration"||recalibrate.Text=="Recheck range")&&feed.speed>=.15)recalibrate.Enabled=false;
   string status=LockSource();
   lockStatus.Text=rangeSwitch.Checked?String.Format("{0:F2}° {1}  /  Range {2}",Lock(),status,RangeText()):String.Format("Steering lock   /   {0:F2}°   {1}",Lock(),status);
   bool warn=ok&&autoGeo.Checked&&(status=="fallback"||status=="session"||calibration.aliasError);
   geoText.Text=warn?(status=="fallback"?"Lock not calibrated   /   See EVO":calibration.unsaved?"Lock not saved   /   See EVO":"Car ID not saved   /   See EVO"):
    String.Format("{0:F2} m  /  {1:F2}° {3}  /  Slip {2:0%}",WB(),Lock(),Gain(),status);
   if(sweep.Busy)geoText.Text=lockStatus.Text=sweep.Status+"  "+sweep.progress+"%";
   lockStatus.ForeColor=geoText.ForeColor=warn?Color.FromArgb(255,185,79):race?Color.WhiteSmoke:Color.LightGray;
   lockPrompt.Text=sweep.Busy?"Press brake to cancel":!autoGeo.Checked?"Enable auto wheelbase and lock":
    !ok?"Waiting for live EVO":!live?(calibration.ambiguous?"Waiting for unique car ID":"Identifying car…"):
    !output?"vJoy unavailable. See Diagnostics":!active?"Enable assist and connect pad":
    calibration.unsaved||calibration.rangeIO?"Save failed. Check folder access":
    calibration.aliasError?"Check SteeringLocks folder access":
    rangeSwitch.Checked&&!autoCal.Checked&&calibration.range==0&&!calibration.armed?"Enable Auto Calibration for range":
    calibration.degrees>0&&!calibration.armed&&!NeedsRange()?(rangeSwitch.Checked?(sweep.Skipped&&sweep.reason!=""&&sweep.reason!="Saved"&&sweep.reason!="Driving detected"?sweep.reason:"Range saved per car"):"Press Recalibrate while stopped"):
    feed.speed>=1?"Stop to calibrate steering":
    autoCal.Checked&&!calibration.armed?(sweep.Skipped?(sweep.reason==""?lastEvent:sweep.reason):
     feed.length<=0||double.IsNaN(feed.wheelAngle)?"Waiting for wheel geometry":
     !feed.centered?"Centre wheels   /   "+feed.wheelAngle.ToString("0.00")+"°":
     feed.gas>=.01?"Release throttle":"Focus EVO and leave stick centred"):
    calibration.Measuring?"Measuring… keep holding":
    calibration.Confirm?"Release, then repeat full lock":"Hold full right for 2 seconds";
  }
  void IdentifyCar(string display,string id){
   // A display-name change can arrive before the next player-controller record.
   if(display!=""&&lastDisplay!=""&&display!=lastDisplay&&id==lastPlayer)id="";
   string s=display==""?id:display;
   seen=candidate==s&&candidateId==id?seen+1:1;candidate=s;candidateId=id;
   if(s!=calibration.model||(id!=""&&calibration.key!=id))calibration.Select("");
   if(seen<3)return;
   calibration.Identify(s,id);
   if(display!=""&&id!=""){lastDisplay=display;lastPlayer=id;}
   if(feed.speed<4)SwitchCar(s);
  }
  string pendingSpawn="";
  int spawnCount;
  void UpdatePlus(bool ok,bool active,double t,double dt,double raw){
   if(!ok){calibration.Cancel();offline+=dt;if(offline>2){calibration.Select("");SwitchCar("");candidate=candidateId="";seen=0;}return;}
   offline=0;
   if(t>=nextCar){
    string token,display=ReadCar(),id=SessionLog.Poll(display,out token);
    nextCar=t+(seen<3||display!=candidate?.2:.5);
    if(display!=""&&display!=candidate){calibration.Select("");seen=0;}
    if(id!=null){
     IdentifyCar(display,id);
     spawnCount=token==pendingSpawn?spawnCount+1:1;pendingSpawn=token;
     if(seen>=3&&spawnCount>=3&&display!=""&&id!=""&&id==calibration.key&&display==calibration.model)
      sweep.OnSpawn(token,feed.speed);
    }
   }

   if(((!autoCal.Checked&&!rangeSwitch.Checked)||calibration.armed)&&active&&output&&autoGeo.Checked&&seen>=3&&candidate==calibration.model&&t-bind>=9.2)
    calibration.Observe(t,feed.Packet,feed.speed,raw,prevVal,feed.lockSample);
   else calibration.Cancel();
  }
  void Report(double t,double dt,double raw,double val,bool active,bool ok){
   prevVal=val;

   feedback.Permit(active&&output&&t-bind>=9?t+.15:0);
   if(t>=nextPlot){
    nextPlot=t+.05;trace.Add(raw,val,active?model.assistPart:0);rim.Set(val);Readouts(raw,val,active?model.assistPart:0,feed.speed,ok);
    LockUI(ok,active,t);
    checkText.Text=active?String.Format("{0}   {1:+0.0;-0.0;0}°",adapt.status,adapt.rear):"No active steering correction";
    tally.Text=String.Format("Opposing {0:F1} s   /   Same {1:F1} s",adapt.match,adapt.conflict);
   }
  }
  double WB(){return autoGeo.Checked&&adapt.wb>0?adapt.wb:wheel;}
  double Lock(){return autoGeo.Checked&&calibration.degrees>0?calibration.degrees:angle;}
  double Gain(){return traction.Checked?adapt.grip:1;}
 }
 static int VerifyPlus(){
  using(var m=MemoryMappedFile.CreateNew(null,3200))
  using(var g=m.CreateViewAccessor()){
   g.Write(4,2);byte[] b=System.Text.Encoding.ASCII.GetBytes("Test GT");g.WriteArray(3086,b,0,b.Length);
   if(Car(g)!="Test GT")return 11;g.Write(4,3);if(Car(g)!="")return 12;
  }
  string n="Test_Aga_"+Guid.NewGuid();
  using(var m=MemoryMappedFile.CreateNew(n,800))
  using(var g=m.CreateViewAccessor())
  using(var f=new Feed{name=n}){
   for(int i=0;i<4;i++){
    g.Write(420+i*12,i%2==0?-.8f:.8f);g.Write(428+i*12,i<2?2.72f:0f);
    g.Write(516+i*12,i<2?.5f:0f);g.Write(524+i*12,i<2?.8660254f:1f);
   }
   g.Write(640,.3f);g.Write(644,.3f);g.Write(676,1);
   f.Read(0);g.Write(0,2);if(!f.Read(.02))return 13;
   Adapt a=new Adapt();for(int i=0;i<200;i++)a.Update(f,.01,true,true);
   if(Math.Abs(a.wb-2.72)>.01||Math.Abs(f.lockSample-30)>.1)return 14;
   f.z=25;f.x=5;for(int i=0;i<200;i++)a.Update(f,.01,true,true);
   if(a.grip<.85||a.grip>.86)return 15;
   a.Check(-.1,.01,25);a.Check(.1,.01,25);if(a.match==0||a.conflict==0)return 16;
   if(f.Read(.5))return 17;
  }
  if(SessionLog.Extract("Creating player car controller for 1122334455667788-0123456789abcdef Loaded car 1122334455667788-0123456789abcdef (test_gt)")!="test_gt")return 18;
  Console.WriteLine("Local log: "+SessionLog.Latest(true));
  Console.WriteLine("PASS car ID, pause, geometry, lock, tyre slip, countersteer signs, stale data");return 0;
 }
}
