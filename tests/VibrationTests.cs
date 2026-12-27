using System;
using System.Diagnostics;
using System.Threading;
using System.IO;
using System.IO.MemoryMappedFiles;
partial class AGA {
 static void Verify(bool condition,string name){
  if(!condition)throw new Exception(name);
  Console.WriteLine("PASS "+name);
 }
 sealed class SimPad:Devices {
  public override bool Telemetry(Feed f,double now){return false;}
  public override bool Pad(int slot,out State state){state=new State();return slot==0;}
  public override string Open(uint port){return "Simulated";}
  public override bool Write(uint port,double value){throw new Exception("No axis writes");}
 }
 public static void VibrationChecks(){
  var e=new Effects(new[]{100,100,100,40,0,30});
  var all=new Effects(new[]{100,100,100,100,100,100});
  var off=new Effects(new int[6]);
  var m=new HapticMix();double l=0,h=0;
  var probe=new Feed{speed=100,gear=3,driveSlip=.25,slipFx=.99,gas=1};
  for(int n=0;n<30;n++)m.Frame(probe,e,n*.01,1,out l,out h);
  Verify(l>.9&&h<.15,"rear wheelspin stays on low motor");
  probe.driveSlip=0;probe.brake=.65;probe.brakeSlip=.25;probe.gas=0;
  for(int n=30;n<60;n++)m.Frame(probe,e,n*.01,1,out l,out h);
  Verify(l<.1&&h>.75,"negative slip under braking goes to high motor");
  probe.brakeSlip=0;
  for(int n=60;n<95;n++)m.Frame(probe,e,n*.01,1,out l,out h);
  Verify(l<.01&&h<.01,"brake pedal and unsigned FFB alone stay quiet");
  probe.frontRad=.10;
  for(int n=95;n<115;n++)m.Frame(probe,e,n*.01,1,out l,out h);
  Verify(h>.8&&l<.01,"stronger front axle warning");
  m.Reset();probe=new Feed{speed=270,gear=6,roadFx=.24};
  for(int n=0;n<300;n++){
   probe.verticalG=(n%2)*.09;
   m.Frame(probe,e,n*.01,1,out l,out h);
   if(l!=0||h!=0)throw new Exception("steady road noise");
  }
  Verify(true,"no steady background vibration at 100% master");
  probe.roadFx=.96;m.Frame(probe,e,3,1,out l,out h);
  Verify(h>.07,"sharp road event");
  for(int n=301;n<400;n++)m.Frame(probe,e,n*.01,1,out l,out h);
  Verify(h<.01&&l<.01,"constant high road signal cannot latch");
  probe.roadFx=0;m.Frame(probe,e,4,1,out l,out h);
  probe.roadFx=.96;m.Frame(probe,e,4.01,1,out l,out h);
  Verify(h>.07,"next impact rearmed");
  m.Reset();
  var f=new Feed{speed=90,gear=2,spin=.15,driveSlip=.15};
  for(int i=0;i<40;i++)m.Frame(f,e,i*.01,1,out l,out h);
  Verify(Math.Abs(l-Math.Sqrt(.14))<.002,"boost 14% to 37% at full master");
  f.spin=f.driveSlip=0;f.frontRad=.18;m.Reset();m.Frame(f,e,.5,1,out l,out h);
  Verify(h>.4&&l==0,"front washout high motor");
  f.frontRad=0;f.rearRad=.26;m.Reset();m.Frame(f,e,.6,1,out l,out h);
  Verify(l>.3&&h==0,"rear slide low motor");
  f.rearRad=0;f.abs=true;m.Reset();m.Frame(f,e,1,1,out l,out h);
  double top=h;
  for(int i=1;i<=6;i++)m.Frame(f,e,1+i*.01,1,out l,out h);
  Verify(h<top,"ABS pulses");
  f.abs=false;f.locked=true;m.Reset();m.Frame(f,e,2,1,out l,out h);
  Verify(h>.5&&l<.15,"lockup strongly favours right motor");
  f.locked=false;f.kerbFx=.4;m.Reset();m.Frame(f,e,2.1,1,out l,out h);
  Verify(h>l&&l>0,"kerb impact");
  f.kerbFx=0;m.Reset();m.Frame(f,e,2.2,1,out l,out h);f.verticalG=.46;m.Frame(f,e,2.21,1,out l,out h);
  Verify(h>0&&l>0,"road bump");
  m.Reset();m.Frame(f,e,3,1,out l,out h);Verify(l==0&&h==0,"no shift on entry");
  f.gear=1;m.Frame(f,e,3.01,1,out l,out h);f.gear=3;m.Frame(f,e,3.02,1,out l,out h);
  Verify(l>.2,"gear change through neutral");
  m.Reset();f.rpm=7980;f.limit=8000;f.gas=.9;m.Frame(f,e,4,1,out l,out h);
  Verify(l==0&&h==0,"engine silent by default");
  m.Frame(f,all,4.01,1,out l,out h);Verify(l>0,"redline");
  f.abs=true;f.kerbFx=1;f.roadFx=1;f.slipFx=1;
  for(int j=0;j<80;j++)m.Frame(f,all,5+j*.01,.75,out l,out h);
  Verify(l<=.75&&h<=.75&&l>.7&&h>.7,"master limits mixed signals");
  m.Reset();m.Frame(f,off,6,1,out l,out h);Verify(l==0&&h==0,"effect mute");
  string name="VibrationTest"+Guid.NewGuid().ToString("N");
  using(var map=MemoryMappedFile.CreateNew(name,800))
  using(var v=map.CreateViewAccessor())
  using(var feed=new Feed{name=name}){
   v.Write(16,4);v.Write(20,5800);v.Write(588,7600);v.Write(28,72f);v.Write(576,20f);
   v.Write(672,1);v.Write(8,.6f);v.Write(640,-.9f);v.Write(656,.1f);v.Write(792,.48f);
   var d=new Devices();d.Telemetry(feed,0);v.Write(0,1);
   Verify(d.Telemetry(feed,.01)&&feed.locked&&feed.tcActive&&feed.brakeSlip>.89&&feed.driveSlip==0&&feed.gear==4&&feed.rpm==5800&&feed.limit==7600&&feed.frontRad>.04&&feed.roadFx>.4,"physics page");
  }
  Verify(FourMotors.Unique(1,4,2)&&!FourMotors.Unique(2,4,2)&&!FourMotors.Unique(1,5,2)&&!FourMotors.Unique(1,1,2),"four motor slot ambiguity");
  int xWrites=0,fourWrites=0;double gripL=0,gripR=0;
  Action<int,double,double> gripOutput=(slot,a,b)=>{xWrites++;gripL=a;gripR=b;};
  using(var route=new FourMotors(gripOutput,(a,b,c,d)=>{fourWrites++;})){
   route.Send(0,.51,.28,0,0,true);
   Verify(xWrites==1&&gripL==.51&&gripR==.28&&fourWrites==0,"no WGI for ordinary rumble with trigger sliders on");
   route.Send(0,.21,.72,.8,0,true);
   Verify(xWrites==2&&gripL==.21&&gripR==.72&&fourWrites==1,"grips when WGI silently ignores ABS");
   route.Send(0,.75,.06,0,.6,true);
   Verify(xWrites==3&&gripL==.75&&gripR==.06&&fourWrites==2,"grips when WGI silently ignores spin");
   route.Send(0,.66,.44,.001,0,true);
   Verify(xWrites==4&&fourWrites==2&&gripL==.66,"grips after trigger release");
  }
  using(var route=new FourMotors(gripOutput,(a,b,c,d)=>{throw new InvalidOperationException();})){
   Verify(!route.Send(0,.55,.45,0,.6,true)&&gripL==.55&&gripR==.45&&route.triggerErrors==1,"XInput survives WGI exception");
  }
  var trigger=new TriggerMix();
  var signal=new Feed{speed=80,brake=.7,abs=true};
  double lt,rt;
  trigger.Frame(signal,e,0,1,out lt,out rt);Verify(lt>.3&&lt<=.8&&rt==0,"ABS only on LT");
  double peakLT=lt;
  trigger.Frame(signal,e,.045,1,out lt,out rt);Verify(lt<peakLT,"ABS pulse trough");
  signal.abs=false;signal.brakeSlip=.08;
  trigger.Frame(signal,e,.08,1,out lt,out rt);double early=lt;
  signal.brakeSlip=.2;trigger.Frame(signal,e,.11,1,out lt,out rt);
  Verify(early>0&&lt>early&&rt==0,"lock approach ramps LT");
  signal.locked=true;trigger.Frame(signal,e,.15,1,out lt,out rt);Verify(lt>.74&&rt==0,"lock strong LT");
  signal.brake=0;signal.locked=false;signal.gas=.9;signal.driveSlip=.5;
  trigger.Frame(signal,e,.18,1,out lt,out rt);Verify(rt>.4&&rt<=.60&&lt==0,"spin only on RT");
  signal.driveSlip=0;signal.tcActive=true;
  trigger.Frame(signal,e,.25,1,out lt,out rt);Verify(rt>.5&&lt==0,"TC on RT");
  trigger.Frame(signal,e,.31,1,out lt,out rt);Verify(rt<.25&&lt==0,"TC pulse trough");
  trigger.Frame(signal,e,.35,0,out lt,out rt);Verify(rt==0&&lt==0,"zero trigger master");
  var triggersOff=new Effects(new[]{100,100,100,40,0,30,0,0});
  trigger.Frame(signal,triggersOff,.4,1,out lt,out rt);Verify(rt==0&&lt==0,"independent RT mute");
  signal.brake=.8;signal.abs=true;trigger.Frame(signal,triggersOff,.45,1,out lt,out rt);Verify(rt==0&&lt==0,"independent LT mute");
  var r=new Reading{online=true,connected=true,found=true,feed=f,slot=0};
  Action<int,double,double> send=(slot,a,b)=>{l=a;h=b;};
  Action quiet=()=>{l=h=0;};
  using(var loop=new HapticLoop(send,quiet)){
   loop.Configure(80,e);loop.Permit(10);loop.Tick(r,0,true,false);
   Verify(l>0&&h>0,"live rumble");
   Verify(loop.lowCommand>0&&loop.highCommand>0,"requested levels in diagnostics");
   loop.Tick(r,.01,false,false);Verify(l==0&&h==0&&loop.lowCommand==0&&loop.highCommand==0,"pause silences motors");
   loop.Tick(r,.02,true,false);loop.Tick(r,.12,true,false);
   Verify(l==0&&h==0,"stale data silences motors");
   r.time=1;loop.Tick(r,1,true,false);loop.Tick(r,1.01,true,true);
   Verify(l==0&&h==0,"binding and sweep silence motors");
   loop.Configure(0,e);loop.Tick(r,1.02,true,false);Verify(l==0&&h==0,"zero master");
   loop.Test(0,1.03);loop.Tick(r,1.03,true,false);Verify(!loop.Testing,"test blocked while driving");
   r.online=r.connected=false;loop.Test(0,2);loop.Tick(r,r.time=2,false,false);
   Verify(l==.8&&h==0,"test left without vJoy");
   loop.Tick(r,r.time=2.9,false,false);Verify(h==.8&&l==0,"test right");
   loop.Tick(r,r.time=3.8,false,false);Verify(h==.8&&l==.8,"test both");
   loop.Tick(r,r.time=4.5,false,false);Verify(l==0&&h==0&&!loop.Testing,"test ends");
   loop.Test(0,4.6,true);loop.Tick(r,r.time=4.6,false,false);
   Verify(loop.ltCommand==80&&loop.rtCommand==0&&l==0&&h==0,"trigger test left isolated");
   loop.Tick(r,r.time=5.5,false,false);Verify(loop.ltCommand==0&&loop.rtCommand==80&&l==0&&h==0,"trigger test right isolated");
   loop.Tick(r,r.time=6.3,false,false);Verify(loop.ltCommand==80&&loop.rtCommand==80&&l==0&&h==0,"trigger test both isolated");
   r.online=true;loop.Tick(r,r.time=6.31,true,false);
   Verify(!loop.Testing&&loop.ltCommand==0&&loop.rtCommand==0,"movement cancels trigger test");
   r.online=false;
   r.online=r.connected=true;r.feed=signal;r.slot=0;loop.Configure(100,e);loop.Permit(10);
   loop.Tick(r,r.time=7,true,false);Verify(loop.ltCommand>0&&loop.rtCommand==0,"ABS reaches LT through drive loop");
   loop.Tick(r,7.15,true,false);Verify(loop.ltCommand==0&&loop.rtCommand==0,"stale input clears triggers");
   r.online=false;
   loop.Test(0,5);loop.Tick(r,r.time=5,false,false);r.found=false;loop.Tick(r,5.01,false,false);
   Verify(l==0&&h==0&&!loop.Testing,"disconnect cancels test");
  }
  int frames=0;var timer=Stopwatch.StartNew();
  timeBeginPeriod(1);
  try{
   using(var pump=new Pump(new SimPad(),timer,new Tuning{drift=new[]{100,50,40},degrees=32}))
   using(var loop=new HapticLoop((slot,a,b)=>Interlocked.Increment(ref frames),quiet)){
    pump.Start();for(int i=0;i<100&&pump.latest==null;i++)Thread.Sleep(5);
    loop.Test(0,timer.Elapsed.TotalSeconds);loop.Start(pump,new SceneWatcher(timer),timer);
    Thread.Sleep(1050);Verify(frames>=85&&frames<=120,"independent loop, "+frames+" ticks in 1.05 s");
   }
  }finally{timeEndPeriod(1);}
 }
}
class VibrationTests{static int Main(){try{AGA.VibrationChecks();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}}
