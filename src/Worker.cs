using System;
using System.IO;
using System.Threading;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Reflection;
[assembly:AssemblyVersion("1.4.1.0")]
[assembly:AssemblyFileVersion("1.4.1.0")]
#if UPDATE_TEST
[assembly:AssemblyInformationalVersion("1.4.1-test.1")]
#else
[assembly:AssemblyInformationalVersion("1.4.1")]
#endif
[assembly:AssemblyProduct("AGA Plus")]
partial class AGA {
#if UPDATE_TEST
 const string Build="AGA Plus 1.4.1 Test";
#else
 const string Build="AGA Plus 1.4.1";
#endif
 partial class Feed {
  public double Age(double t){return first?-1:(t-changed)*1000;}
  public Feed Snapshot(){var f=(Feed)MemberwiseClone();f.file=null;f.view=null;return f;}
 }
 // All tuning globals are thread-local. Never read UI controls from the device thread.
 sealed class Tuning {
  readonly double[] vars={dynamicLimit,targetSlip,wheel,angle,slip,dead,rate,increase,response,damping,counter,cap,sideSign,yawSign};
  public int[] drift;
  public bool enabled,geometry,traction,automatic;
  public Drive drive;
  public double degrees,until,command,scale=1;
  public int reset,session,port=pad,retry,action;
  public uint device=id;
  public void Apply(){
   dynamicLimit=vars[0];targetSlip=vars[1];wheel=vars[2];angle=vars[3];slip=vars[4];dead=vars[5];rate=vars[6];increase=vars[7];
   response=vars[8];damping=vars[9];counter=vars[10];cap=vars[11];sideSign=vars[12];yawSign=vars[13];
  }
 }
 sealed class Reading {
  public double scale=1;
  public double time,raw,normal,value,self,hz,processMs,maxGap,age;
  public bool online,connected,found;
  public int slot,stalls,errors,cancelled,reconnects;
  public string status,problem;
  public State state;
  public Feed feed;
  public Slide slide;
  public Adapt adapt;
 }
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)]static extern bool vJoyEnabled();
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)]static extern int GetVJDStatus(uint port);
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)]static extern bool GetVJDAxisExist(uint port,uint usage);
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)]static extern int GetOwnerPid(uint port);
 class Devices {

  public virtual bool Pad(int port,out State state){return XInputGetState((uint)port,out state)==0;}
  public virtual bool Telemetry(Feed f,double now){bool live=f.Read(now);if(live)f.ReadEffects();return live;}
  public static string CheckDevice(uint port){
   string error=Hardware.Driver();
   if(error!=null)return error;
   int status=GetVJDStatus(port);
   if(status==2){
    try{int pid=GetOwnerPid(port);using(var owner=Process.GetProcessById(pid))return "Busy: "+owner.ProcessName+" ("+pid+")";}
    catch(Exception){return "Busy in another app";}
   }
   if(status==3)return "Device not configured";
   if(status==4)return "Device status unknown";
   if(!GetVJDAxisExist(port,0x30))return "X axis missing";
   return null;
  }
  public virtual string Open(uint port){
   string result=CheckDevice(port);
   return result??(AcquireVJD(port)?null:"Acquire failed");
  }
  public virtual bool Write(uint port,double value){return SetAxis(Axis(value),port,0x30);}
  public virtual void Release(uint port){RelinquishVJD(port);}
 }
 static bool BrakePressed(State st,Feed feed){return st.lt>=24||feed.brake>=.08;}
 sealed class Pump:IDisposable {
  public volatile Tuning config;
  public volatile Reading latest;
  readonly Devices io;
  readonly Stopwatch clock;
  readonly Thread thread;
  readonly ManualResetEvent quit=new ManualResetEvent(false);
  readonly object gate=new object();
  readonly Feed feed=new Feed();
  Timer guard;
  uint device;
  bool output,wasPad,opened;
  volatile bool tripped;
  int slot=-1,retry,requested=-2,reset,session,errors,stalls,reconnects,cancelled,frames;
  double lastWrite,prev,nextTry,window,cpu,maxGap,avg,hz,nextPublish,nextPad;
  string status="Starting",problem="None";
  AGA model=new AGA();
  Slide slide=new Slide();
  Adapt adapt=new Adapt();
  public Pump(Devices d,Stopwatch timer,Tuning initial){
   config=initial;io=d;clock=timer;
   thread=new Thread(Run){Name="AGA input",IsBackground=true};
  }
  public void Start(){guard=new Timer(Watch,null,50,50);thread.Start();}
  void Watch(object o){
   if(!Monitor.TryEnter(gate))return;
   try{
    if(output&&!tripped&&clock.Elapsed.TotalSeconds-lastWrite>.15){
     tripped=true;io.Write(device,0);
    }
   }catch(Exception){tripped=true;}finally{Monitor.Exit(gate);}
  }
  void Drop(){
   lock(gate){
    if(!output)return;
    output=false;
    try{io.Write(device,0);}catch(Exception){}
    try{io.Release(device);}catch(Exception){}
   }
  }
  void Fail(string why,double t){Drop();problem=status=why;errors++;nextTry=t+2;Reset();}
  void Reset(){model=new AGA();slide=new Slide();adapt=new Adapt();}
  void Recover(Tuning c,double t){
   if(c.device!=device||c.retry!=retry){
    Drop();device=c.device;retry=c.retry;nextTry=0;Reset();
   }
   if(output||t<nextTry)return;
   nextTry=t+2;
   string result=io.Open(device);
   if(result!=null){status=result;return;}
   lock(gate){
    output=true;lastWrite=t;tripped=false;
    if(!io.Write(device,0)){Fail("Neutral write failed",t);return;}
   }
   if(opened)reconnects++;
   opened=true;status="Connected";Reset();
  }
  bool GetPad(Tuning c,double t,out State state){
   state=new State();
   if(requested!=c.port){requested=c.port;slot=requested;Reset();nextPad=0;}
   if(t<nextPad)return false;
   if(slot<0){
    for(int j=0;j<4;j++)if(io.Pad(j,out state)){slot=j;return true;}
   }else if(io.Pad(slot,out state))return true;
   nextPad=t+.25;return false;
  }
  void Tick(Tuning c,double t){
   c.Apply();
   double gap=t-prev;prev=t;
   maxGap=Math.Max(maxGap,gap*1000);
   double dt=C(gap,0,.04);
   if(gap>.1||tripped){Reset();stalls++;problem="Loop gap";tripped=false;}
   Recover(c,t);
   bool online=false;
   try{online=io.Telemetry(feed,t);}catch(Exception ex){feed.Dispose();problem="Telemetry "+ex.GetType().Name;errors++;}
   State st;
   bool found=GetPad(c,t,out st);
   if(found!=wasPad||session!=c.session){Reset();session=c.session;wasPad=found;}
   if(reset!=c.reset){slide.Reset();reset=c.reset;}
   double raw=found?st.x/32768.0:0;
   bool live=found&&online&&c.enabled;
   if(live)adapt.Update(feed,dt,c.geometry,c.traction);
   else {adapt.grip=1;adapt.hold=0;}
   slide.p=c.drift;
   double wb=c.geometry&&adapt.wb>0?adapt.wb:wheel;
   double input=c.automatic&&c.action!=0&&c.action!=cancelled&&!BrakePressed(st,feed)?0:raw;
   double normal=Steering(model,slide,c.drive,input,dt,feed.z,feed.x,feed.yaw,feed.brake,live,wb,c.degrees,slip*(c.traction?adapt.grip:1));
   if(!c.enabled)normal=raw;
   if(live)adapt.Check(model.assistPart,dt,feed.z);
   double scale=live&&c.action==0&&c.scale>=.35&&c.scale<=1?c.scale:1;
   double value=found?normal*scale:0;
   if(c.action!=0&&c.action!=cancelled){
    bool safe=found&&output&&c.enabled&&t<=c.until&&gap<.1;
    if(c.automatic)safe=safe&&live&&feed.Age(t)>=0&&feed.Age(t)<=100&&feed.speed<.15&&feed.gas>=0&&feed.gas<=1.01&&!BrakePressed(st,feed)&&Math.Abs(feed.z)<.05&&Math.Abs(feed.x)<.05&&Math.Abs(feed.yaw)<.05;
    else safe=safe&&!online&&Math.Abs(raw)<.06&&Math.Abs(st.y/32768.0)<.09&&st.rt<=3;
    if(safe)value=c.command;
    else {cancelled=c.action;problem=t>c.until?"UI timeout":"Axis action cancelled";}
   }
   if(output){
    lock(gate){
     if(tripped||clock.Elapsed.TotalSeconds-t>.1||quit.WaitOne(0)){value=0;if(c.action!=0)cancelled=c.action;}
     if(!io.Write(device,value)){if(c.action!=0)cancelled=c.action;Fail("Axis write failed",t);}
     lastWrite=clock.Elapsed.TotalSeconds;
    }
   }
   frames++;cpu+=clock.Elapsed.TotalSeconds-t;
   if(t-window>=1){hz=frames/(t-window);avg=cpu*1000/frames;frames=0;cpu=0;window=t;}
   if(t>=nextPublish){
    nextPublish=t+.009;
    latest=new Reading{time=t,scale=scale,raw=raw,value=value,normal=normal,self=model.assistPart,online=online,found=found,
     connected=output,slot=slot,state=st,feed=feed.Snapshot(),slide=slide.Copy(),adapt=adapt.Copy(),hz=hz,
     processMs=avg,maxGap=maxGap,age=feed.Age(t),stalls=stalls,errors=errors,status=status,problem=problem,
     cancelled=cancelled,reconnects=reconnects};
   }
  }
  void Run(){
   prev=window=clock.Elapsed.TotalSeconds;
   try{
    while(!quit.WaitOne(0)){
     double now=clock.Elapsed.TotalSeconds;
     try{Tick(config,now);}
     catch(Exception e){Fail(e.GetType().Name,now);latest=new Reading{time=now,slot=slot,status=status,problem=problem,errors=errors,age=-1,feed=new Feed(),slide=new Slide(),adapt=new Adapt()};quit.WaitOne(200);}
     quit.WaitOne(wasPad&&output&&latest!=null&&latest.online&&config.action==0?1:Math.Max(1,5-(int)((clock.Elapsed.TotalSeconds-now)*1000)));
    }
   }finally{Drop();feed.Dispose();}
  }
  public void Dispose(){quit.Set();if(guard!=null)guard.Dispose();if(thread.Join(1500))quit.Dispose();}
 }
}
