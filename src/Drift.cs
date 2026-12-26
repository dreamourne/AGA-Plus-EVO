using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;
partial class AGA {
 enum Drive { Default,Drift }
 // Separate state and settings. The original Step remains the sole Default path.
 static double Steering(AGA model,Slide slide,Drive drive,double raw,double dt,double z,double vx,double yaw,double brake,bool active,double wb,double maxWheel,double tyre){
  double val=model.Step(raw,dt,z,vx,yaw,brake,active,wb,maxWheel,tyre);
  if(drive==Drive.Default)return val;
  return slide.Run(model,val,raw,dt,z,vx,yaw,wb,maxWheel,tyre,active);
 }
 class Slide {
  public Slide Copy(){return (Slide)MemberwiseClone();}
  public static readonly string[] keys={"AngleHold","TransitionSpeed","SpinProtection"};
  public static readonly string[] labels={"Angle hold","Transition speed","Spin protection"};
  public static readonly int[] defaults={100,50,40};
  public int[] p=(int[])defaults.Clone();
  public double rear,blend,target;
  public bool valid;
  double hand,correction,below,above,velocity,neutral,settled,trim,weight;
  const double Rad=Math.PI/180;
  public double front,baseSteer,request,outputDeg,manual;
  double lateral,steerRate,lastX,lastBeta,courseRate;
  // Steady-state front force estimate, normalized to axle normal load.
  // tan(alpha_peak) = 3 mu Fz/C. Invert the unsaturated brush curve.
  static double RollingSlip(double force,double peakDeg){
   double u=C(force,-.96,.96);
   return Math.Sign(u)*Math.Atan(Math.Tan(peakDeg*Rad)*(1-Math.Pow(1-Math.Abs(u),1.0/3)))/Rad;
  }
  // Exact critically damped response over dt. Units are road-wheel degrees.
  double Rack(double goal,double hz,double dt,double limit){
   double x=correction-goal,k=steerRate+hz*x,e=Math.Exp(-hz*dt);
   double next=goal+(x+k*dt)*e;
   steerRate=(steerRate-hz*k*dt)*e;
   correction=C(next,-limit,limit);
   if(next!=correction)steerRate=0;
   return correction;
  }

  bool engaged;
  public void Reset(){
   rear=blend=hand=correction=below=above=velocity=0;
   manual=front=baseSteer=request=outputDeg=lateral=steerRate=0;
   engaged=valid=false;Release();
  }
  void Release(){target=neutral=settled=trim=weight=0;}
  static double Ease(double x){x=U(x);return x*x*(3-2*x);}
  static double Follow(double a,double b,double hz,double dt){return Mix(a,b,1-Math.Exp(-hz*dt));}
  public double Run(AGA grip,double normal,double raw,double dt,double z,double vx,double yaw,double wb,double maxWheel,double tyre,bool live){
   if(!live||z<=2){
    Reset();return normal;
   }
   if(dt<=0)return normal;
   // Match the rear axle and sign convention used by Grip.
   double observed=Math.Atan2(vx-yaw*wb*.5,z)*180/Math.PI;
   if(!valid){lastX=vx;lastBeta=Math.Atan2(vx,z);courseRate=yaw;front=Math.Atan2(vx+yaw*wb*.5,z)/Rad;hand=grip.steer;rear=observed;valid=true;}
   double last=rear;
   rear=Follow(last,observed,36,dt);
   velocity=Follow(velocity,C((rear-last)/dt,-220,220),20,dt);
   double a=Math.Abs(rear),speed=p[1]*.01,hold=p[0]*.01;
   double input=Math.Sign(raw)*U((Math.Abs(raw)-dead)/(1-dead));
   double push=Math.Abs(input);
   above=a>=8&&z>=6?above+dt:0;
   below=(a<5||z<4)?below+dt:0;
   if(above>=.055)engaged=true;
   if(below>.22)engaged=false;
   double desired=Ease((z-2)/4);
   blend=Follow(blend,desired,desired>blend?24:7,dt);
   if(blend<.0001&&desired==0)blend=0;
   if(blend>.9999&&desired==1)blend=1;
   if(blend==0){hand=grip.steer;lastX=vx;lastBeta=Math.Atan2(vx,z);courseRate=yaw;front=Math.Atan2(vx+yaw*wb*.5,z)/Rad;correction=steerRate=lateral=baseSteer=request=0;outputDeg=normal*maxWheel;Release();return normal;}
   // Require a settled slide and a released stick before latching. A deliberate
   // override, crossing through centre or losing speed cancels the old target.
   if(!engaged||hold==0||push>.52||z<4||a<6||target*rear<0||a>72)Release();
   else if(target==0){
    neutral=push<.09?neutral+dt:0;
    settled=a>=11&&a<=57&&Math.Abs(velocity)<24?settled+dt:0;
    if(neutral>=.075&&settled>=.14-.09*speed){
     target=rear;trim=weight=0;
    }
   }
   hand=Follow(hand,input,12+23*speed,dt);
   double freedom=Mix(C(slip*targetSlip/maxWheel,.18,1),1,Ease(a/13));
   double driver=hand*Mix(1,freedom,Ease((z-2)/8));
   // Positive local lateral velocity is left, positive joystick is right.
   // At constant sideslip the front wheels still need a nonzero angle.
   double direction=Math.Atan2(vx+yaw*wb*.5,z)/Rad;
   front=Follow(front,direction,64,dt);
   double dv=C((vx-lastX)/dt,-80,80);
   lastX=vx;
   double bodyBeta=Math.Atan2(vx,z);
   courseRate=Follow(courseRate,yaw+C((bodyBeta-lastBeta)/dt,-4,4),5,dt);
   lastBeta=bodyBeta;
   double load=-(yaw*z+dv)/(9.81*Math.Max(.65,Math.Cos(front*Rad)));
   lateral=Follow(lateral,C(load,-5,5),5,dt);
   double peak=C(tyre,3,14);
   double slipDemand=RollingSlip(lateral,peak);
   double amount=Ease((a-4)/10)*Ease((z-3)/3);
   manual=Ease((push-.18)/.42);
   double assist=amount*hold*(1-manual);
   baseSteer=C(-front+slipDemand,-maxWheel,maxWheel)*amount*Ease(hold/.7)*(1-manual);
   double adjust=0;
   if(target!=0){
    double nudge=Math.Sign(input)*Math.Max(0,push-.045);
    target=Math.Sign(target)*C(Math.Abs(target)+Math.Sign(target)*nudge*46*dt,8,57);
    weight=Follow(weight,1,10+18*speed,dt);
    double error=target-rear;
    // Adjust tyre slip within a limited force range. Stop integrating at lock.
    double slope=.21*error+11*(yaw-courseRate);
    double wanted=baseSteer+assist*(slope+trim);
    if(push<.09&&a<54&&Math.Abs(velocity)<36&&
       ((Math.Abs(wanted)<maxWheel&&Math.Abs(slope+trim)<peak)||trim*error<0))
     trim=C(trim+error*dt*.15,-peak*.55,peak*.55);
    else trim=Follow(trim,0,2,dt);
    adjust=assist*weight*C(slope+trim,-peak,peak);
   }
   driver*=1-.74*assist;
   double growth=Math.Max(0,Math.Sign(rear)*velocity);
   double edge=C(maxWheel+5,27,55);
   double risk=Ease((a+Math.Min(8,growth*.07)-edge+6)/12)*Ease((Math.Sign(rear)*velocity+35)/30);
   double protect=risk*p[2]*.01*(1-manual);
   request=Mix(C(baseSteer+adjust,-maxWheel,maxWheel),-Math.Sign(rear)*maxWheel,protect);
   double hz=45+42*speed+11*protect+16*manual;
   double rack=Rack(request,hz,dt,maxWheel);
   double adjusted=C(driver+rack*(1-manual)/maxWheel,-1,1);
   grip.assistPart=Mix(grip.assistPart,adjusted-driver,blend);
   double result=C(Mix(normal,adjusted,blend),-1,1);
   outputDeg=result*maxWheel;
   return result;
  }
 }
 partial class PanelForm {
  Slide slide=new Slide();
  Slider[] driftBars=new Slider[3];
  Card driftPanel;
  CheckBox driftSwitch;
  Label driftState,driftMeter,currentAngle,heldAngle;
  string driftFile=Path.Combine(root,"AngleHold.ini");
  Drive Current {get{return driftSwitch.Checked&&enable.Checked?Drive.Drift:Drive.Default;}}
  // Local, bounded in-memory history. No disk activity until explicitly saved.
  readonly Queue<KeyValuePair<double,string>> history=new Queue<KeyValuePair<double,string>>();
  double nextSample;
  static string CsvSignal(double value){
   return double.IsNaN(value)||double.IsInfinity(value)?"":value.ToString("0.#####",CultureInfo.InvariantCulture);
  }
  void SampleLab(double now,double stick,double result,double normal=0,double scale=1){
   if(now<nextSample)return;
   nextSample=now+.04;
   string line=String.Format(CultureInfo.InvariantCulture,
    "{0:F3},{1},{2:F2},{3:F3},{4:F3},{5:F3},{6:F3},{7:F2},{8:F2},{9},{10:F2},{11:F2},{12:F3},{13:F2},{14:F2},{15:F2},{16},{17},{18}",
    now,Current,feed.speed,stick,feed.z,feed.x,feed.yaw,slide.front,slide.rear,
    slide.target==0?"":slide.target.ToString("F2",CultureInfo.InvariantCulture),
    slide.baseSteer,slide.request,result,slide.outputDeg,Lock(),slide.blend,slide.p[0],slide.p[1],slide.p[2]);
   line+=","+CsvSignal(feed.gas*100)+","+CsvSignal(feed.brake*100)+","+CsvSignal(feed.rearLeft)+","+CsvSignal(feed.rearRight)+","+CsvSignal(slide.manual)+","+calibration.model+","+LockSource()+","+CsvSignal(normal)+","+CsvSignal(scale);
   history.Enqueue(new KeyValuePair<double,string>(now,line));
   while(history.Count>750||history.Peek().Key<now-30)history.Dequeue();
  }
  void ExportLab(){
   if(history.Count==0){info.Text="No drift data yet";return;}
   string name="Drift-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".csv";
   var lines=new List<string>{"seconds,mode,kmh,stick,forward_ms,left_ms,yaw_rad_s,front_path_deg,rear_path_deg,held_deg,base_deg,rack_target_deg,axis,estimated_output_deg,lock_deg,blend,hold_pct,speed_pct,spin_pct,throttle_pct,brake_pct,rear_left_slip_ratio,rear_right_slip_ratio,manual_blend,car_id,lock_source,pre_range_axis,range_scale"};
   foreach(var item in history)lines.Add(item.Value);
   File.WriteAllLines(Path.Combine(root,name),lines);
   info.Text="Saved "+name;
  }

  void BuildDrift(){
   driftSwitch=Check(main,"Drift",108,false);
   driftPanel=new Card{drift=true,Visible=false,Bounds=new Rectangle(0,0,364,706)};
   Controls.Add(driftPanel);
   Panel p=driftPanel;
   foreach(var row in new[]{Tuple.Create("Drift telemetry",39),Tuple.Create("Drift settings",206),Tuple.Create("Session data",558)}){
    var h=Txt(p,row.Item1,row.Item2,true);h.AutoSize=true;h.Tag="heading";
   }
   driftState=Txt(p,"",66,false);driftState.Width=316;driftState.Left=25;
   for(int k=0;k<2;k++){
    Label caption=Txt(p,k==0?"Current angle":"Held angle",130,false);
    caption.Bounds=new Rectangle(24+k*163,97,151,22);caption.Tag="muted";
    caption.TextAlign=ContentAlignment.MiddleCenter;
    Label value=Txt(p,"—",155,true);
    value.Bounds=new Rectangle(caption.Left,119,151,36);value.Tag="angle";
    value.TextAlign=ContentAlignment.MiddleCenter;
    if(k==0)currentAngle=value;else heldAngle=value;
   }
   driftMeter=Txt(p,"",163,false);driftMeter.Left=25;driftMeter.Width=317;driftMeter.Tag="muted";
   var pedals=Txt(p,"Steering, throttle, brake and rear slip",588,false);
   pedals.Left=25;pedals.Width=315;pedals.Tag="muted";
   Btn(p,"Save last 30 s to CSV",25,637,314,()=>Attempt(ExportLab)).Height=34;
   if(File.Exists(driftFile))Attempt(()=>{
    foreach(string line in File.ReadAllLines(driftFile)){
     string[] kv=line.Split('=');int k=Array.IndexOf(Slide.keys,kv[0]),n;
     if(k>=0&&kv.Length==2&&int.TryParse(kv[1],out n))slide.p[k]=(int)C(n,0,100);
    }
   });
   for(int i=0;i<3;i++){
    int j=i;
    Slider bar=new Slider{key="Slide"+i,Text=Slide.labels[i],unit="%",scale=100,low=0,high=100,n=slide.p[i],Bounds=new Rectangle(26,245+i*67,312,44)};
    bar.set=delegate(double v){slide.p[j]=bar.n;};
    driftBars[i]=bar;p.Controls.Add(bar);
   }
   Btn(p,"Reset drift",25,475,148,delegate{for(int i=0;i<3;i++)driftBars[i].Put(Slide.defaults[i]);info.Text="Drift defaults restored";}).Height=30;
   Btn(p,"Save drift",184,475,155,()=>Attempt(()=>{SaveDrift();info.Text="Drift settings saved";})).Height=30;
   driftSwitch.CheckedChanged+=delegate{ChangeDrive();};
   enable.CheckedChanged+=delegate{
    if(!enable.Checked&&driftSwitch.Checked)driftSwitch.Checked=false;
    else ChangeDrive();
   };
  }
  void ChangeDrive(){
   resetVersion++;
   slide.Reset();
   driftSwitch.Enabled=enable.Checked;
   ShowDrive(false);
   FitWindow();
  }
  void ModeCaption(){
   string caption=enable.Checked?Current.ToString():"Off";
   generalTitle.Text="General   /   "+caption;
   modeStatus.Text="Driving mode   /   "+caption;
  }
  void SaveDrift(){
   var lines=new List<string>();
   for(int i=0;i<slide.p.Length;i++)lines.Add(Slide.keys[i]+"="+slide.p[i]);
   Atomic(driftFile,lines);
  }
  void ShowDrive(bool live){
   bool ready=live&&slide.valid;
   bool locked=ready&&slide.target!=0;
   driftState.Text=!live?"Waiting for live EVO and gamepad":
    !ready?"Waiting for forward motion":slide.p[0]==0?"Angle hold off":slide.manual>.45?"Manual steering":locked?"Holding angle":
    "Waiting for a steady slide";
   currentAngle.Text=ready?AngleText(slide.rear):"—";
   heldAngle.Text=locked?AngleText(slide.target):"—";
   driftMeter.Text=ready?"Base "+AngleText(slide.baseSteer)+"    /    Est. wheels "+AngleText(slide.outputDeg):"Release the stick in a steady slide.";
  }
  static string AngleText(double v){return v.ToString("+0.0;-0.0;0.0",CultureInfo.InvariantCulture)+"°";}
 }
}
