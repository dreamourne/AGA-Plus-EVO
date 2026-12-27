// Steering adaptation of Advanced Gamepad Assist 1.5.5, Adam D. (MIT, see LICENSE.txt)
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;

partial class AGA {
 [ThreadStatic] static double dynamicLimit=.5, targetSlip=1;
 [ThreadStatic] static double wheel=2.6, angle=32, slip=7, dead=.08, rate=.5, increase=0, response=.37, damping=.37, counter=.2, cap=18, sideSign=1, yawSign=1;
 static int pad=-1;
 static uint id=1;
 static string root=AppDomain.CurrentDomain.BaseDirectory;
 static void Settings(){
  ValidateSettings();
  foreach(string line in File.ReadAllLines(root+"AGA.ini")){
   if(line.Trim()=="" || line.StartsWith("#"))continue;
   string[] p=line.Split('=');
   double v=double.Parse(p[1],CultureInfo.InvariantCulture);
   if(double.IsNaN(v)||double.IsInfinity(v))throw new Exception(line);
   switch(p[0].Trim()){
    case "LockDeg": angle=C(v,10,65);break;
    case "Wheelbase": wheel=C(v,1.5,4);break;
    case "DynamicLimit": dynamicLimit=U(v);break;
    case "TargetSlip": targetSlip=C(v,.9,1.2);break;
    case "SlipDeg": slip=C(v,2,20);break;
    case "DeadZone": dead=C(v,0,.5);break;
    case "Rate": rate=C(v,.1,2);break;
    case "RateIncrease": increase=C(v,-1,1);break;
    case "Response": response=U(v);break;
    case "Damping": damping=U(v);break;
    case "Counter": counter=U(v);break;
    case "MaxSelfDeg": cap=C(v,0,90);break;
    case "SideSign": sideSign=v<0?-1:1;break;
    case "YawSign": yawSign=v<0?-1:1;break;
    case "Pad": pad=(int)C(v,-1,3);break;
    case "VJoy": id=(uint)C(v,1,16);break;
    default: throw new Exception(line);
   }
  }
 }
 static double C(double x,double a,double b){return Math.Min(b,Math.Max(a,x));}
 static double U(double x){return C(x,0,1);}
 static double Mix(double a,double b,double t){return a+(b-a)*t;}
 static double Smooth(double x,double y,double dt,double r,double linear,double range){
  double l=linear*linear,d=Math.Abs(y-x)/range;
  double step=dt*(d*(1-l)+l)*r*.5/(1-1/(l+1/.75));
  return x+Math.Sign(y-x)*Math.Min(d,step)*range;
 }
 double steer,absSteer,self,indicator,limit=angle,assistPart;
 double Step(double x,double dt,double z,double vx,double yaw,double brake,bool live){
  return Step(x,dt,z,vx,yaw,brake,live,wheel,angle,slip);
 }
 double Step(double x,double dt,double z,double vx,double yaw,double brake,bool live,double wheel,double angle,double slip){
  assistPart=0;
  x=Math.Sign(x)*U((Math.Abs(x)-dead)/(1-dead));
  if(!live){z=vx=yaw=brake=0;}
  double r=rate*Math.Pow(angle/Math.Min(65/(Math.Max(z,8)-7.3)+3.5,angle),increase);
  if(Math.Abs(x)<Math.Abs(steer)&&r<.5)r=r*.5+.25;
  steer=Smooth(steer,x,dt,7*r,.13,2);
  absSteer=Smooth(absSteer,Math.Abs(x),dt,7*r,.13,2);
  double fade=U((z*2.5/wheel-2)/4);
  if(fade==0){self=indicator=0;limit=angle;return steer;}
  // AC convention: positive lateral velocity to the left, stick right positive.
  double front=Math.Atan2(vx+yaw*wheel*.5,z)*180/Math.PI;
  double rear=Math.Atan2(vx-yaw*wheel*.5,z)*180/Math.PI;
  double correction=-Math.Sign(rear)*Math.Pow(U(Math.Abs(rear)/72),2-Math.Log10(1+9*response))*72;
  double force=(C(correction,-cap,cap)+yaw*damping*4.5)/angle;
  self=Smooth(self,C(force,-1,1),dt,7,.13,2);
  int s=Math.Sign(steer);
  double inward=slip*targetSlip-C(s*front,-angle-15,slip*targetSlip*(.4+.35*dynamicLimit)*(1-.1*brake));
  double raw=s*rear<0?U((Math.Abs(rear)-4.5)/5.5):0;
  double ret=Mix(.8,.3,U((Math.Abs(front-rear)-2)/8));
  indicator=Smooth(indicator,raw,dt,12*(raw<indicator?ret:1),1,1);
  double mult=Mix((2+U(-s*rear/30))/3,1,counter);
  double opposite=slip*targetSlip*(counter*mult*.7+.1)-s*rear;
  double target=Mix(C(inward,0,angle),C(opposite,0,angle),indicator*U((z*2.5/wheel-10)/10));
  limit=Smooth(limit,target,dt,11,.01,angle);
  double result=C(Mix(steer,steer*limit/angle+self*fade*(1-absSteer),fade),-1,1);
  assistPart=result-C(Mix(steer,steer*limit/angle,fade),-1,1);
  return result;
 }
 [StructLayout(LayoutKind.Sequential)] struct State {
  public uint packet; public ushort buttons; public byte lt,rt; public short x,y,rx,ry;
 }
 [DllImport("xinput1_4.dll")] static extern uint XInputGetState(uint index,out State state);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr LoadLibrary(string path);
 const string dll="vJoyInterface.dll";
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)] static extern bool AcquireVJD(uint device);
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)] static extern void RelinquishVJD(uint device);
 [DllImport(dll,CallingConvention=CallingConvention.Cdecl)] static extern bool SetAxis(int value,uint device,uint axis);
 static bool Connect(){
  var issue=Devices.CheckDevice(id);
  if(issue!=null){Console.WriteLine(issue);return false;}
  if(!AcquireVJD(id)){Console.WriteLine("vJoy занят или отключён.");return false;}
  return true;
 }
 static int Axis(double val){return (int)Math.Round(16384+C(val,-1,1)*16383);}
 partial class Feed:IDisposable{
  MemoryMappedFile file; MemoryMappedViewAccessor view;
  int last; double changed=-10,retry; bool first=true;
  public double speed,z,x,yaw,brake;
  public void Dispose(){
   if(view!=null)view.Dispose(); if(file!=null)file.Dispose();
   view=null;file=null;first=true;changed=-10;
  }
  public string name=@"Local\acevo_pmf_physics"; public bool Read(double now){
   if(view==null){
    if(now<retry)return false;
    retry=now+1;
    try{
     file=MemoryMappedFile.OpenExisting(name,MemoryMappedFileRights.Read);
     view=file.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read);
    }catch(FileNotFoundException){Dispose();return false;}
   }
   if(view.Capacity<580){Dispose();return false;}
   int p=view.ReadInt32(0);
   speed=view.ReadSingle(28);brake=view.ReadSingle(8);
   yaw=view.ReadSingle(300)*yawSign;x=view.ReadSingle(568)*sideSign;z=view.ReadSingle(576);
   if(first){first=false;last=p;return false;}
   if(last!=p){last=p;changed=now;Extra();}
   if(now-changed>1){Dispose();return false;}
   return now-changed<.2 && speed>=0 && speed<650 && brake>=0 && brake<=1.01 &&
    Math.Abs(yaw)<15 && Math.Abs(Math.Sqrt(x*x+z*z)*3.6-speed)<Math.Max(4,speed*.1);
  }
 }
 static volatile bool stop;
 static System.Threading.EventWaitHandle raiseWindow;
 static int SingleWindow(string[] args){
  bool first;
  using(var signal=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.AutoReset,@"Local\AGAPlusAlpha130Show",out first)){
   if(!first){signal.Set();return 0;}
   raiseWindow=signal;
   try{
    using(var gate=Updates.LockFolder(10000)){
     if(gate==null)return 2;
     return Window(args);
    }
   }finally{raiseWindow=null;}
  }
 }
 [STAThread]
 static int Main(string[] args){
  if(args.Length==4&&(args[0]=="apply-release"||args[0]=="restart-release"))return Updates.Apply(args);
  if(args.Length==0)return SingleWindow(args);
  if(args.Length>0 && args[0]=="verify")return VerifyPlus();
  if(args.Length>0 && args[0]=="watch")return Watch();
  if(args[0]=="check" || args[0]=="preview" || args[0]=="presets")return Window(args);
  bool output=false;
  try{
   if(args.Length>0 && args[0]=="test")return Test();
   Settings();
   Console.CancelKeyPress+=(s,e)=>{e.Cancel=true;stop=true;};
   output=args.Length==0 && Connect();
   Console.WriteLine(output?"vJoy X #"+id:"MONITOR / без вывода");
   Console.WriteLine("F — фильтр без коррекции, A — ассистент, B — прямой ввод, Q — выход. Клавиши в этом окне.");
   int mode=2,slot=pad;
   AGA model=new AGA();
   Stopwatch clock=Stopwatch.StartNew();
   double prev=0,display=0,bind=-100;
   using(Feed feed=new Feed()){
    while(!stop){
     if(!Console.IsInputRedirected&&Console.KeyAvailable){
      ConsoleKey key=Console.ReadKey(true).Key;
      if(key==ConsoleKey.Q)break;
      if(key==ConsoleKey.T && output){bind=clock.Elapsed.TotalSeconds;Console.WriteLine("\nBIND: через 8 секунд ось X отклонится вправо на 1 секунду.");}
      if(key==ConsoleKey.B)mode=0;
      if(key==ConsoleKey.F)mode=1;
      if(key==ConsoleKey.A)mode=2;
     }
     double now=clock.Elapsed.TotalSeconds,dt=C(now-prev,0,.04);prev=now;
     bool ok=feed.Read(now);
     State st=new State();
     if(slot<0)for(int i=0;i<4;i++)if(XInputGetState((uint)i,out st)==0){slot=i;break;}
     bool found=slot>=0&&XInputGetState((uint)slot,out st)==0;
     double input=found?st.x/32768.0:0;
     if(!found){slot=pad;model=new AGA();}
     double val=model.Step(input,dt,feed.z,feed.x,feed.yaw,feed.brake,found&&ok&&mode==2);
     if(mode==0)val=input;
     if(now-bind<9)val=now-bind<8?0:1;
     if(output&&!SetAxis(Axis(val),id,0x30))throw new Exception("Ошибка оси X vJoy");
     if(now>=display){
      Console.Write("\r{0} {1} {2}  {3,5:0} km/h  X {4,6:F2} -> {5,6:F2}  lateral {6,6:F2} yaw {7,6:F2}    ",
       found?"Pad "+slot:"NO PAD",ok?"EVO":"---",mode==0?"RAW":mode==1||!ok?"FILTER":"ASSIST",ok?feed.speed:0,input,val,ok?feed.x:0,ok?feed.yaw:0);
      display=now+.1;
      if(args.Length>0&&args[0]=="probe")break;
     }
     Thread.Sleep(4);
    }
   }
   return 0;
  }catch(Exception ex){Console.WriteLine(ex.Message);return 1;}
  finally{if(output){SetAxis(16384,id,0x30);RelinquishVJD(id);}}
 }
 static int Test(){
  AGA a=new AGA(),b=new AGA();
  double v=0,w=0;
  for(int i=0;i<1500;i++){
   double x=i<300?1:i<600?0:Math.Sin(i*.04),z=i<100?-5:30,l=i<300?0:6;
   v=a.Step(x,.005,z,l,.1,0,true);w=b.Step(-x,.005,z,-l,-.1,0,true);
   if(!(Math.Abs(v+w)<1e-8&&Math.Abs(v)<=1))return 1;
   if(i==99&&v<.99||i==299&&!(v>.15&&v<.3)||i==599&&v>=-.02)return 2;
  }
  for(int n=0;n<500;n++)v=a.Step(0,.005,30,6,.1,0,false);
  if(v!=0||Axis(0)!=16384||Axis(-1)!=1||Axis(1)!=32767)return 3;
  string testName="AGA_test_"+Guid.NewGuid().ToString();
  using(var m=MemoryMappedFile.CreateNew(testName,580))
  using(var view=m.CreateViewAccessor())
  using(var feed=new Feed()){
   feed.name=testName;
   view.Write(28,72f);view.Write(576,20f);view.Write(568,1f);view.Write(300,.5f);
   if(feed.Read(0))return 4;
   view.Write(0,1);
   if(!feed.Read(.01)||feed.x!=1||feed.yaw!=.5||feed.z!=20||feed.Read(.3))return 5;
   view.Write(0,2);view.Write(568,float.NaN);
   if(feed.Read(.31))return 6;
  }
  Console.WriteLine("PASS: shared memory, stale packet, NaN");
  Console.WriteLine("PASS: steering, symmetry, reverse, limit, correction, dropout, axis");return 0;
 }
}
