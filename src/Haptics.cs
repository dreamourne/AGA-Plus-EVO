using System;
using System.Diagnostics;
using System.Threading;

partial class AGA {
 // Optional telemetry is sampled after the existing steering read. Never
 // invalidate a steering packet if a vibration channel is unavailable.
 partial class Feed {
  public double frontRad,rearRad,kerbFx,roadFx,slipFx,absFx,verticalG;
  public int gear,rpm,limit;
  public bool locked,tcActive;
  // Signed wheel slip, separate from the magnitude used by steering.
  public double driveSlip,brakeSlip;
  public void ReadEffects(){
   gear=rpm=limit=0;locked=tcActive=false;driveSlip=brakeSlip=0;
   frontRad=rearRad=kerbFx=roadFx=slipFx=absFx=verticalG=0;
   if(view==null||view.Capacity<800)return;
   try{
    if(view.ReadInt32(0)!=Packet)return;
    int g=view.ReadInt32(16),rev=view.ReadInt32(20),max=view.ReadInt32(588);
    double fa=.5*(Signal(656,1.6)+Signal(660,1.6));
    double ra=.5*(Signal(664,1.6)+Signal(668,1.6));
    bool stoppedWheel=false;
    double positive=0,negative=0;
    for(int i=0;i<4;i++){
     double ratio=view.ReadSingle(640+4*i);
     if(!(Math.Abs(ratio)<=5))continue;
     positive=Math.Max(positive,ratio);
     negative=Math.Max(negative,-ratio);
     if(brake>.12&&speed>15&&z>3&&ratio<-.45&&Math.Abs(view.ReadSingle(104+4*i))<2)stoppedWheel=true;
    }
    double k=Signal(784,1.2),s=Signal(788,1.2),r=Signal(792,1.2),a=Signal(796,1.2);
    double vertical=view.ReadSingle(48);bool tc=view.ReadInt32(672)==1;
    if(view.ReadInt32(0)!=Packet)return;
    gear=g>=0&&g<=15?g:1;
    rpm=rev>=0&&rev<=30000?rev:0;limit=max>=2500&&max<=30000?max:0;
    tcActive=tc;driveSlip=positive;brakeSlip=negative;
    frontRad=fa;rearRad=ra;locked=stoppedWheel;
    kerbFx=k;slipFx=s;roadFx=r;absFx=a;
    verticalG=Math.Abs(vertical)<12?vertical:0;
   }catch(Exception){ /* unsupported telemetry keeps optional channels silent */ }
  }
 }
 sealed class Effects {
  public readonly double grip,abs,kerb,shift,engine,road,lt,rt;
  public Effects(int[] a){
   grip=a[0]*.01;abs=a[1]*.01;kerb=a[2]*.01;
   shift=a[3]*.01;engine=a[4]*.01;road=a[5]*.01;
   lt=a.Length>6?a[6]*.01:.8;rt=a.Length>7?a[7]*.01:.6;
  }
 }
 sealed class HapticMix {
  int lastGear=-1;
  double shiftAt=-1,prevG,bumpAt=-1,bumpLevel,low,high,prev=-1;
  bool roadReady;
  bool primed;
  public void Reset(){lastGear=-1;shiftAt=prev=-1;primed=false;low=high=bumpLevel=0;bumpAt=-1;roadReady=false;}
  static double Boost(double v){return v>0?Math.Sqrt(U(v)):0;}
  static double Sum(double a,double b){return 1-(1-U(a))*(1-U(b));}
  static double Smooth(double now,double goal,double dt){
   return now+(goal-now)*(1-Math.Exp(-dt/(goal>now?.012:.042)));
  }
  public void Frame(Feed f,Effects e,double t,double power,out double left,out double right){
   if(prev>=0&&(t-prev>.1||t<prev))Reset();
   double dt=prev<0?.01:C(t-prev,.001,.04);prev=t;
   double speed=U((f.speed-5)/12);
   // Longitudinal slip has direction. The global slip vibration does not.
   // Use that channel for strength only after the tyres identify the event.
   bool braking=f.brake>.04||f.locked||f.abs;
   double front=Boost((f.frontRad-.045)/.083);
   double rear=Boost((f.rearRad-.055)/.28);
   double traction=braking?0:Boost((f.driveSlip-.08)*2);
   double slip=traction>0?Math.Max(traction,Boost(f.slipFx)*U((f.driveSlip-.08)/.09)):0;
   double drag=braking?Boost((f.brakeSlip-.055)/.23):0;
   double l=e.grip*speed*Math.Max(slip,.85*rear);
   double h=e.grip*speed*Math.Max(front,.12*slip);
   double abs=Math.Max(Boost(f.absFx),f.abs?1:0);
   if(abs>0){
    double beat=.5+.5*Math.Cos(t*2*Math.PI*11);
    h=Sum(h,e.abs*abs*(.22+.78*beat));l=Sum(l,e.abs*abs*.25*beat);
   }else if(braking){
    // Smooth right-side build-up on braking, with a definite stop at lock.
    double brakeCue=f.locked?1:.90*drag;
    h=Math.Max(h,e.grip*speed*brakeCue);
    l=Sum(l,e.grip*speed*(f.locked?.23:.09*drag));
   }
   double kerb=Boost(f.kerbFx)*e.kerb;
   h=Sum(h,kerb);l=Sum(l,.65*kerb);
   // High-frequency baseline noise must not keep either motor running.
   // Require a distinct rise, a quiet interval and a minimum gap between hits.
   double delta=primed?Math.Abs(f.verticalG-prevG):0;
   if(f.roadFx<.32&&delta<.11)roadReady=true;
   if(primed&&roadReady&&(f.roadFx>.56||delta>.205)){
    roadReady=false;
    if(t-bumpAt>=.19){
     bumpAt=t;
     bumpLevel=.32+.68*U(Math.Max((f.roadFx-.56)/.44,(delta-.205)/.27));
    }
   }
   prevG=f.verticalG;primed=true;
   double road=e.road*speed*bumpLevel*U(1-(t-bumpAt)/.050)*(1-kerb);
   h=Sum(h,road*.65);l=Sum(l,road*.42);
   // Ignore neutral between two engaged gears. No thump on first packet.
   if(f.gear>=2){
    if(lastGear>=2&&lastGear!=f.gear)shiftAt=t;
    lastGear=f.gear;
   }else if(f.gear==0)lastGear=-1;
   if(shiftAt>=0&&t-shiftAt<.09){
    double kick=e.shift*U(1-(t-shiftAt)/.09)*(braking?.55:1);
    l=Sum(l,kick);h=Sum(h,.6*kick);
   }
   if(e.engine>0&&f.limit>0&&f.rpm>0){
    double rpm=U((double)f.rpm/f.limit);
    double rev=rpm>=.985&&f.gas>.7?(t%.12<.06?1:.1):rpm*rpm*.46;
    l=Sum(l,e.engine*rev);h=Sum(h,e.engine*rev*.40);
   }
   low=Smooth(low,l,dt);high=Smooth(high,h,dt);
   left=U(low)*U(power);right=U(high)*U(power);
  }
 }
 // No steering writes. Input is the most recent immutable pump snapshot.
 sealed class HapticLoop:IDisposable {
  readonly FourMotors motors=new FourMotors();
  readonly TriggerMix triggers=new TriggerMix();
  readonly HapticMix mix=new HapticMix();
  readonly ManualResetEvent quit=new ManualResetEvent(false);
  readonly Action<int,double,double> send;
  readonly Action stop;
  Thread thread;
  volatile Effects effects;
  volatile int strength;
  long permittedUntil;
  int test=-1,slot=-1;
  double testAt;
  volatile int phase;
  public volatile int lowCommand,highCommand,ltCommand,rtCommand;
  public string OutputStats{get{return "XInput grip frames = "+motors.gripFrames+" / LT-RT frames = "+motors.triggerFrames+" / LT-RT errors = "+motors.triggerErrors;}}
  public int TriggerStatus{get{return motors.status;}}
  public bool TriggerTest{get{return Volatile.Read(ref test)>=4;}}
  void Output(int pad,double a,double b,double lt=0,double rt=0){
   lowCommand=(int)Math.Round(100*a);highCommand=(int)Math.Round(100*b);
   bool sent=true;
   var config=effects;
   bool useTriggers=phase>=4||(phase==0&&config!=null&&(config.lt>0||config.rt>0));
   if(send!=null)send(pad,a,b);else sent=motors.Send(pad,a,b,lt,rt,useTriggers);
   ltCommand=sent?(int)Math.Round(100*lt):0;rtCommand=sent?(int)Math.Round(100*rt):0;
  }
  public int Phase{get{return phase;}}
  public bool Testing{get{return test>=0;}}
  public HapticLoop(){stop=motors.Stop;}
  public HapticLoop(Action<int,double,double> output,Action silence){send=output;stop=silence;}
  public void Configure(int master,Effects levels){effects=levels;strength=master;}
  public void Permit(double until){Interlocked.Exchange(ref permittedUntil,(long)(until*1000));}
  public void Stop(){Permit(0);CancelTest();}
  public void CancelTest(){Interlocked.Exchange(ref test,-1);}
  public void Test(int pad,double t,bool trigger=false){testAt=t;Interlocked.Exchange(ref test,pad+(trigger?4:0));}
  void Quiet(){triggers.Reset();lowCommand=highCommand=ltCommand=rtCommand=0;if(slot>=0)stop();slot=-1;mix.Reset();phase=0;}
  public void Tick(Reading r,double now,bool drive,bool blocked){
   int target=Volatile.Read(ref test);
   if(r==null||!r.found||r.slot<0||r.slot>3||now-r.time>.12||blocked){
    CancelTest();Quiet();return;
   }
   if(slot!=r.slot)Quiet();
   if(send==null)motors.Scan(r.slot,now);
   if(target>=0){
    bool trigger=target>=4;
    if(trigger){target-=4;if(send==null&&TriggerStatus!=1){CancelTest();Quiet();return;}}
    double t=now-testAt;
    if(t<0||t>=2.4||target!=r.slot||(r.online&&r.feed.speed>.15)||(drive&&!r.online)){
     CancelTest();Quiet();return;
    }
    slot=r.slot;mix.Reset();triggers.Reset();phase=(trigger?4:1)+(int)(t/.80);
    double gain=t%.80<.56?.80:0;
    if(trigger)Output(slot,0,0,phase==5?0:gain,phase==4?0:gain);
    else Output(slot,phase==2?0:gain,phase==1?0:gain);
    return;
   }
   if(phase!=0)Quiet();
   int level=strength;var config=effects;
   if(!drive||!r.online||!r.connected||r.age<0||r.age+(now-r.time)*1000>100||
      !(r.feed.speed>5)||level<=0||config==null||now*1000>=Interlocked.Read(ref permittedUntil)){
    Quiet();return;
   }
   double a,b;slot=r.slot;
   mix.Frame(r.feed,config,now,level*.01,out a,out b);
   double lt,rt;triggers.Frame(r.feed,config,now,level*.01,out lt,out rt);
   Output(slot,a,b,lt,rt);
  }
  public void Start(Pump pump,SceneWatcher nav,Stopwatch timer){
   thread=new Thread(delegate(){
    try{
     while(!quit.WaitOne(0)){
      double now=timer.Elapsed.TotalSeconds;
      try{
       var c=pump.config;
       Tick(pump.latest,now,nav.Current(now).page==Page.Drive&&(c.enabled||Testing),c.action!=0);
      }catch(Exception){CancelTest();Quiet();}
      quit.WaitOne(Math.Max(1,10-(int)((timer.Elapsed.TotalSeconds-now)*1000)));
     }
    }finally{Quiet();motors.Dispose();}
   }){Name="AGA vibration",IsBackground=true};
   thread.Start();
  }
  public void Dispose(){
   quit.Set();
   if(thread==null)motors.Dispose();
   if(thread==null||thread.Join(500))quit.Dispose();
  }
 }
}
