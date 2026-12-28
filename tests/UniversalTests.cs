using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
partial class AGA {
 static double expectedLock=57.73;
 static void Assert(bool ok,string reason){if(!ok)throw new Exception(reason);}
 static void OnSlope(){
  float[] points={4054.844f,568.719f,4798.786f,4053.266f,568.8129f,4798.555f,4055.195f,568.7989f,4796.361f,4053.635f,568.8741f,4796.132f};
  float[] dir={.1503771f,.08824095f,-.9846828f,.1484056f,.08453965f,-.9853064f,.1490121f,.02107154f,-.9886109f,.1434419f,.009264133f,-.9896154f};
  string name="TestSlope"+Guid.NewGuid().ToString("N");
  using(var map=System.IO.MemoryMappedFiles.MemoryMappedFile.CreateNew(name,800))
  using(var v=map.CreateViewAccessor())
  using(var f=new Feed{name=name}){
   v.WriteArray(420,points,0,12);v.WriteArray(516,dir,0,12);
   f.Read(0);v.Write(0,1);
   Assert(f.Read(.01)&&f.centered&&f.wheelAngle<.2,"Ferrari centre");
   double centre=f.wheelAngle;
   var car=new CarLock(name);car.Select("Ferrari 288 GTO");var a=new AutoLock();double axis=0;
   for(int j=2;j<450;j++){
    double rad=axis*34.4*Math.PI/180;
    for(int i=0;i<6;i+=3){
     v.Write(516+i*4,(float)(dir[i]*Math.Cos(rad)-dir[i+2]*Math.Sin(rad)));
     v.Write(524+i*4,(float)(dir[i]*Math.Sin(rad)+dir[i+2]*Math.Cos(rad)));
    }
    v.Write(0,j);double t=j*.01;
    Assert(f.Read(t),"physics");axis=a.Step(car,t,j,true,0,0,0,0,0,0,f.centered,f.lockSample);
   }
   Assert(f.centered&&Math.Abs(car.degrees-34.4)<.5,"slope lock and return");
   Console.WriteLine("PASS Ferrari road-plane centre {0:F2}, synthetic sweep {1:F2}",centre,car.degrees);
  }
 }
 static void RangeTests(){
  foreach(int hz in new[]{25,50,100}){
   foreach(double range in new[]{.35,.51,.72,.87,.966,1}){
    var dir="RangeTest"+Guid.NewGuid().ToString("N");
    var car=new CarLock(dir);car.Select("Test car");
    if(hz==50)car.SaveFirst(32);
    var auto=new AutoLock();double output=0,lag=0;int rising=0,falling=0;
    for(int frame=0;frame<hz*6;frame++){
     double deg=Math.Min(1,lag/range)*32;
     lag=output;
     output=auto.Step(car,frame/(double)hz,frame,true,0,0,0,0,0,0,deg<2,deg,true,output);
     if(lag>.06&&lag<.94){
      if(output>lag){Assert(Math.Abs((output-lag)*hz-1/2.1)<.01,"linear rise");rising++;}
      else {Assert(output<lag&&lag-output<=1.43/hz,"continuous return");falling++;}
     }
    }
    Assert(rising>hz*1.7&&falling>hz*.5,"smooth travel");
    Assert(car.degrees==32&&Math.Abs(car.range-range)<.01&&output==0,"range error "+car.range+" vs "+range+" @ "+hz);
    double saved=car.range;
    car.Identify("Test car","test_model");
    car=new CarLock(dir);car.Select("Test car");
    Assert(Math.Abs(car.range-saved)<.00001,"reload and migrate");
    auto.RequestRange(car);
    for(int j=0;j<90;j++)auto.Step(car,8+j*.02,j,true,0,0,0,j>65?.3:0,0,0,true,10,true,.2,j>65);
    Assert(Math.Abs(car.range-saved)<.00001,"preserve on abort");
    car.Select("Different car");Assert(car.range==0,"isolate car");
   }
  }
  var bad=new RangeFit();
  for(double d=.06;d<.96;d+=.01)bad.Add(d,d*d*40);
  Assert(bad.Estimate(40)==0,"nonlinear");
  Assert(new RangeFit().Estimate(40)==0,"empty");
  Console.WriteLine("PASS range calibration, 25/50/100 Hz, delay, old locks, aliases, restart, cancellation, bad curves");
 }
 static void SimulateAuto(){
  RangeTests();
  OnSlope();
  string dir="AutoTest-"+Guid.NewGuid().ToString("N");
  foreach(string scenario in new[]{"ok","gas","trigger","stick","vertical","move","loss","gap","stale","noise","noCentre","disabled","known","change","manual","movingFirst","noGasData","noAngle","lateGas","noRamp","brake","brakeReturn"}){
   CarLock car=new CarLock(dir);car.Select(scenario);
   if(scenario=="known"){car.SaveFirst(37);car=new CarLock(dir);car.Select(scenario);}
   if(scenario=="manual")car.Arm();
   AutoLock a=new AutoLock();double axis=0,peak=0;bool active=false;
   for(int i=0;i<600;i++){
    bool abort=i==125;
    bool allowed=scenario!="disabled"&&!(abort&&scenario=="loss");
    if(scenario=="change"&&abort)car.Select("another");
    double speed=(abort&&scenario=="move")||(i<50&&scenario=="movingFirst")?.6:0;
    double gas=scenario=="noGasData"?double.NaN:(abort&&scenario=="gas")||(i==310&&scenario=="lateGas")?.2:0;
    double stick=abort&&scenario=="stick"?-.4:0;
    double angle=scenario=="noAngle"?0:axis*(scenario=="noise"?40+i%2:41.35);
    if(scenario=="noRamp"&&axis>0)angle=42;
    double time=i*.01+(scenario=="gap"&&i>=125?.21:0);
    axis=a.Step(car,time,scenario=="stale"&&i>100?100:i,allowed,speed,gas,abort&&scenario=="trigger"?25:0,stick,abort&&scenario=="vertical"?.5:0,stick,axis<.03&&(scenario!="noCentre"||i<120),angle,false,0,(abort&&scenario=="brake")||(scenario=="brakeReturn"&&i==340));
    if(stick!=0)Assert(a.Busy&&axis>0,"ignore stick during sweep");
    if(i==125&&new[]{"brake","move","loss","gap","change"}.Contains(scenario))Assert(axis==0,"instant release "+scenario);
    peak=Math.Max(peak,axis);active|=a.Busy;
    if(i<225&&scenario=="ok")Assert(car.degrees==0,"premature write");
   }
   Assert(axis==0&&!a.Busy,"return "+scenario);
   if(new[]{"ok","gas","trigger","stick","vertical","lateGas"}.Contains(scenario)){
    Assert(peak==1&&car.degrees==41.35,"save");
    var next=new CarLock(dir);next.Select("ok");Assert(next.degrees==41.35,"restart");
   }else if(scenario=="known")Assert(!active&&car.degrees==37,"known");
   else{
    Assert(car.degrees==0,"must not save "+scenario);
    if(new[]{"manual","disabled","movingFirst","noGasData"}.Contains(scenario))Assert(!active,"must not start "+scenario);
   }
  }
  Console.WriteLine("PASS 22 automatic sweep scenarios");
  string a1="[2026-12-25 17:08:26.123] Creating player car controller for 0123456789abcdef-0123456789abcdef";
  string a2=a1.Replace("26.123","39.110");
  string first=SessionLog.SpawnToken(a1),second=SessionLog.SpawnToken(a1+"\n"+a2);
  Assert(first!=""&&second!=first&&SessionLog.SpawnToken(a1+"\nother")==first,"player timestamp");
  foreach(int hz in new[]{25,50,100}){
   var x=new CarLock(dir);x.Select("entry"+hz);var sweep=new AutoLock();
   sweep.OnSpawn(first,0);
   sweep.Step(x,0,0,true,6,0,0,0,0,0,true,0);
   sweep.OnSpawn(first,0);
   Assert(sweep.Skipped,"no new attempt on normal stop");
   if(hz==25)sweep.Retry();else sweep.OnSpawn(second,0);
   double command=0;bool probe=false,ramp=false,full=false;
   for(int i=1;i<=hz*5;i++){
    double t=(double)i/hz;
    command=sweep.Step(x,t,i,true,i==2?.9:0,0,0,0,0,0,command<.02,command*38);
    if(command>0&&command<.1)probe=true;
    if(command>=.33&&command<.40&&probe)ramp=true;
    if(command==1&&ramp)full=true;
   }
   Assert(full&&command==0&&x.degrees==38,"new spawn");
   sweep.OnSpawn("third",0);
   for(int j=1;j<100;j++)Assert(sweep.Step(x,5+j*.02,1000+j,true,0,0,0,0,0,0,true,0)==0,"saved car");
  }
  Console.WriteLine("PASS same car respawn / no retry on stop / probe, partial, full, centre / 25 50 100 Hz");
 }
 [STAThread] public static int UniversalTest(){
  try{
   SimulateAuto();
   string log="Loaded car 0123456789abcdef-0123456789abcdef (ks_toyota_supra_mkiv) Creating player car controller for 0123456789abcdef-0123456789abcdef";
   string id=SessionLog.Extract(log),name="Toyota Supra MKIV";
   root=Path.Combine(root,"Fixtures"+Guid.NewGuid().ToString("N"))+Path.DirectorySeparatorChar;
   Directory.CreateDirectory(Path.Combine(root,"SteeringLocks"));
   File.WriteAllText(Path.Combine(root,"SteeringLocks/lock-ks_toyota_supra_mkiv.txt"),"57.73");
   Assert(id=="ks_toyota_supra_mkiv"&&name=="Toyota Supra MKIV","session");
   Assert(SessionLog.Extract(log+"onSetPlayerCurrentCarCommand: Set new car")== "","loading");
   Settings();
   using(var f=new PanelForm(false))f.TestIdentification(name,id);
   using(var f=new PanelForm(false))f.SetAutomatic(false);
   using(var f=new PanelForm(false))f.CheckAutoOff();
   var seed=new CarLock(Path.Combine(root,"SteeringLocks"));seed.Select(name);Assert(seed.degrees==expectedLock,"name restart");
   seed.Select(id);Assert(seed.degrees==expectedLock,"id restart");
   Console.WriteLine("PASS player log fixture, calibration UI, restart");
   string dir="LockTest-"+Guid.NewGuid().ToString("N");
   var x=new CarLock(dir);
   double t=0;int p=0;
   Action<double,double,double,int> hold=(speed,axis,v,kind)=>{
    for(int i=0;i<120;i++)x.Observe(t+=.01,kind==1?1:++p,speed,axis,axis,v+(kind==2?i%2:0));
   };
   x.Identify("Example GT","ks_example_gt");
   hold(2,1,42,0);hold(0,1,42,1);hold(0,-1,45,2);hold(0,.85,40,0);hold(0,1,double.NaN,0);hold(0,1,77,0);
   Assert(x.degrees==0,"reject");
   hold(0,-1,39,0);Assert(x.degrees==39,"left");
   hold(0,1,44,0);Assert(x.degrees==39,"accidental overwrite");
   x.Arm();hold(0,1,44,0);Assert(x.Confirm&&x.degrees==39,"confirmation");
   hold(0,1,44,0);Assert(x.degrees==39,"no release");
   hold(0,0,0,0);hold(0,1,44,0);Assert(x.degrees==44&&!x.armed,"repeat");
   x.Arm();hold(0,-1,30,0);hold(3,0,0,0);Assert(!x.armed&&x.degrees==44,"cancel");
   x=new CarLock(dir);x.Select("Example GT");Assert(x.degrees==44,"alias");
   x.Identify("Example GT","ks_example_gt_2");Assert(x.degrees==0,"duplicate name");
   hold(0,1,33,0);x.Select("Example GT");Assert(x.ambiguous&&x.degrees==0,"no guessing");
   x.Select("ks_example_gt");Assert(x.degrees==44,"original ID");
   x.Select("ks_example_gt_2");Assert(x.degrees==33,"second ID");
   x.Select("New Name");hold(0,1,55,0);x.Identify("New Name","ks_new");x=new CarLock(dir);x.Select("ks_new");Assert(x.degrees==55,"migration");
   File.WriteAllText(Path.Combine(dir,"lock-ks_new.txt"),"NaN");x=new CarLock(dir);x.Select("New Name");Assert(x.degrees==0,"bad file");
   Console.WriteLine("PASS moving, stale, noisy, partial, invalid, left/right, cancel, repeat, auto-save, aliases, ambiguous trims, migration, corrupt");
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
 }
 partial class PanelForm {
  public void SetAutomatic(bool value){autoCal.Checked=value;Remember();}
  public void CheckAutoOff(){Assert(!autoCal.Checked&&autoGeo.Checked&&rangeSwitch.Checked,"persist toggle");SetAutomatic(true);}
  public void TestIdentification(string display,string id){
   // Exercise manual arming explicitly, independent of the first-run default.
   autoCal.Checked=false;
   for(int i=0;i<3;i++)IdentifyCar(display,id);
   Assert(Lock()==expectedLock&&LockSource()=="saved","UI saved");
   output=true;LockUI(true,true,20);Assert(recalibrate.Enabled,"recalibrate");
   Recalibrate();LockUI(true,true,20);Assert(calibration.armed&&Lock()==expectedLock,"arm");
   Recalibrate();Assert(!calibration.armed&&Lock()==expectedLock,"cancel");
   calibration.SaveRange(.515);rangeSwitch.Checked=true;
   Assert(EffectiveRange()==.515,"UI range applied");
   rangeSwitch.Checked=false;Assert(EffectiveRange()==1,"UI range disabled");
   rangeSwitch.Checked=true;Remember();
   for(int i=0;i<3;i++)IdentifyCar("Other GT",id);
   LockUI(true,true,21);Assert(LockSource()=="fallback"&&geoText.Text.Contains("not calibrated")&&calibration.key=="Other GT","stale previous ID warning");
   output=false;
  }
 }
}
class Runner{[STAThread]static int Main(){return AGA.UniversalTest();}}

