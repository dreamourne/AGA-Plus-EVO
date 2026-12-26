using System.Runtime.InteropServices;
using System;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Text;

partial class AGA {
 // ACE physics: coordinates FL, FR, RL, RR. Use only validated geometry.
 partial class Feed {
  public int Packet {get{return last;}}
  public double length,lockSample,spin,frontSpin,rumble;
  public bool abs,centered;
  public double gas=double.NaN,rearLeft=double.NaN,rearRight=double.NaN;
  double Distance(int a,int b){
   double s=0;
   for(int i=0;i<12;i+=4){double d=view.ReadSingle(420+a*12+i)-view.ReadSingle(420+b*12+i);s+=d*d;}
   return Math.Sqrt(s);
  }
  struct Vec {
   public double x,y,z;
   public Vec(double a,double b,double c){x=a;y=b;z=c;}
   public double Dot(Vec b){return x*b.x+y*b.y+z*b.z;}
   public static Vec operator -(Vec a,Vec b){return new Vec(a.x-b.x,a.y-b.y,a.z-b.z);}
   public Vec Cross(Vec b){return new Vec(y*b.z-z*b.y,z*b.x-x*b.z,x*b.y-y*b.x);}
  }
  Vec Vector(int offset){return new Vec(view.ReadSingle(offset),view.ReadSingle(offset+4),view.ReadSingle(offset+8));}
  // Remove vertical pitch from each heading using the plane of the four contact points.
  static double Between(Vec a,Vec b,Vec n){
   double nn=n.Dot(n),aa=a.Dot(a),bb=b.Dot(b);
   if(!(nn>1&&aa>.8&&aa<1.2&&bb>.8&&bb<1.2))return double.NaN;
   double an=a.Dot(n),bn=b.Dot(n);
   aa-=an*an/nn;bb-=bn*bn/nn;
   if(!(aa>.65&&bb>.65))return double.NaN;
   return Math.Acos(C((a.Dot(b)-an*bn/nn)/Math.Sqrt(aa*bb),-1,1))*180/Math.PI;
  }
  public double wheelAngle;
  double Signal(int offset,double max){
   double value=Math.Abs(view.ReadSingle(offset));return value<=max?value:0;
  }
  void Extra(){
   // Signed longitudinal slip, AC EVO FL/FR/RL/RR. Do not use Signal(): it takes abs.
   double pedal=view.ReadSingle(4);
   gas=pedal>=0&&pedal<=1.01?U(pedal):double.NaN;
   rearLeft=view.Capacity>=656?view.ReadSingle(648):double.NaN;
   rearRight=view.Capacity>=656?view.ReadSingle(652):double.NaN;
   double a=Distance(0,2),b=Distance(1,3),w=Distance(0,1),r=Distance(2,3);
   length=a>1.7&&a<3.9&&Math.Abs(a-b)<.09&&w>1&&w<2.5&&r>1&&r<2.5?(a+b)/2:0;
   Vec n=(Vector(420)-Vector(456)).Cross(Vector(432)-Vector(444));
   Vec fl=Vector(516),fr=Vector(528),rl=Vector(540),rr=Vector(552);
   double l=Between(fl,rl,n),h=Between(fr,rr,n),front=Between(fl,fr,n),rear=Between(rl,rr,n);
   wheelAngle=(l+h)/2;
   centered=length>0&&l<4&&h<4&&front<6&&rear<6;
   lockSample=length>0&&l>3&&h>3&&l<78&&h<78&&Math.Abs(l-h)<24&&front<26&&rear<6?wheelAngle:0;
   spin=frontSpin=rumble=0;abs=false;
   if(view.Capacity>=680){
    frontSpin=(Signal(640,5)+Signal(644,5))/2;
    spin=Math.Max(frontSpin,(Signal(648,5)+Signal(652,5))/2);
    abs=view.ReadInt32(676)==1;
   }
   if(view.Capacity>=800)rumble=Math.Max(Signal(784,1),Math.Max(Signal(788,1),Signal(796,1)));
  }
 }
 static string Car(MemoryMappedViewAccessor g){
  if(g.Capacity<3122 || g.ReadInt32(4)!=2 || g.ReadInt64(8)!=g.ReadInt64(24)||g.ReadInt64(16)!=g.ReadInt64(32))return "";
  byte[] b=new byte[33];g.ReadArray(3086,b,0,b.Length);
  int n=Array.IndexOf(b,(byte)0);if(n<2)return "";
  string s=Encoding.UTF8.GetString(b,0,n).Trim();
  return System.Text.RegularExpressions.Regex.IsMatch(s,@"^[\p{L}\d][\p{L}\d _./()+-]{1,31}$")?s:"";
 }
 static string ReadCar(){
  try{
   using(var f=MemoryMappedFile.OpenExisting(@"Local\acevo_pmf_graphics",MemoryMappedFileRights.Read))
   using(var g=f.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read))return Car(g);
  }catch(IOException){return "";}catch(UnauthorizedAccessException){return "";}
 }
 class CarLock {
  public double range;
  public bool rangeIO;
  string RangePath(string id){return Path.Combine(folder,"range-"+Token(id)+".txt");}
  double LoadRange(string id,double angle){
   if(!Valid(angle))return 0;
   string[] parts=Read(RangePath(id)).Split('|');double d,k;
   return parts.Length==2&&double.TryParse(parts[0],NumberStyles.Float,CultureInfo.InvariantCulture,out d)
    &&double.TryParse(parts[1],NumberStyles.Float,CultureInfo.InvariantCulture,out k)
    &&Math.Abs(d-angle)<.01&&k>=.35&&k<=1?k:0;
  }
  public void SaveRange(double k){
   if(key==""||!Valid(degrees)||!(k>=.35&&k<=1))return;
   range=k;rangeIO=true;
   try{Write(RangePath(key),degrees.ToString("F2",CultureInfo.InvariantCulture)+"|"+k.ToString("F3",CultureInfo.InvariantCulture));rangeIO=false;}
   catch(IOException){}catch(UnauthorizedAccessException){}
  }

  readonly string folder;
  public string model="",key="";
  public double degrees;
  public bool unsaved,armed,ambiguous,aliasError;
  public bool Measuring {get{return count>0&&!done;}}
  public bool Confirm {get{return proposed>0;}}
  int packet,count,side;
  double start,last,low,high,sum,proposed;
  bool done,released;
  public CarLock(string dir){folder=dir;}
  static string Token(string s){
   return System.Text.RegularExpressions.Regex.IsMatch(s,@"^[a-zA-Z0-9_-]+$")?s:"~"+BitConverter.ToString(Encoding.UTF8.GetBytes(s)).Replace("-","");
  }
  string FileName(string id){return Path.Combine(folder,"lock-"+Token(id)+".txt");}
  static bool Valid(double d){return d>10&&d<65;}
  static string Read(string path){
   try{return File.ReadAllText(path).Trim();}catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
   return "";
  }
  static void Write(string path,string text){
   Directory.CreateDirectory(Path.GetDirectoryName(path));
   string temp=path+".tmp";
   File.WriteAllText(temp,text);
   if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
  }
  double Load(string id){
   double d;
   return double.TryParse(Read(FileName(id)),NumberStyles.Float,CultureInfo.InvariantCulture,out d)&&Valid(d)?d:0;
  }
  string previousId="";
  public void Select(string name){Identify(name,"");}
  public void Identify(string name,string id){
   if(model==name&&previousId==id)return;
   string oldKey=key;
   previousId=id;model=name;ambiguous=aliasError=false;
   key=id!=""?id:name;
   try{
    if(name!=""){
     string path=Path.Combine(folder,"alias-"+Token(name.ToLowerInvariant())+".txt");
     string known=Read(path);
     if(known!=""&&!System.Text.RegularExpressions.Regex.IsMatch(known,@"^[a-zA-Z0-9_-]{2,90}$"))known="!";
     if(id!=""&&known!=""&&known!=id)known="!";
     ambiguous=known=="!";
     if(id==""){
      if(ambiguous)key="";
      else if(known!="")key=known;
     }else{
      if(!ambiguous&&known==""&&name!=id&&!File.Exists(FileName(id))){
       double legacy=Load(name);
       if(Valid(legacy)){
        Write(FileName(id),legacy.ToString("F2",CultureInfo.InvariantCulture));
        if(LoadRange(name,legacy)>0)Write(RangePath(id),Read(RangePath(name)));
       }
      }
      string mapping=ambiguous?"!":id;
      if(Read(path)!=mapping)Write(path,mapping);
     }
    }
   }catch(IOException){aliasError=true;}catch(UnauthorizedAccessException){aliasError=true;}
   if(oldKey==key)return;
   Cancel();degrees=range=0;rangeIO=unsaved=false;
   if(key=="")return;
   try{degrees=Load(key);range=LoadRange(key,degrees);}catch(IOException){aliasError=true;}catch(UnauthorizedAccessException){aliasError=true;}
  }
  public void Arm(){Cancel();armed=key!="";}
  public void Cancel(){armed=false;proposed=0;released=false;Reset();}
  public void Reset(){count=side=0;done=false;}
  public void Observe(double t,int frame,double speed,double raw,double axis,double sample){
   if(speed>=1){Cancel();return;}
   if(Math.Abs(raw)<.2)released=true;
   if(key==""||(degrees>0&&!armed)||(proposed>0&&!released)||!(speed>=0&&Math.Abs(axis)>=.98&&raw*axis>=.94&&Valid(sample))){Reset();return;}
   int direction=Math.Sign(axis);
   if(direction!=side||t-last>.15)Reset();
   if(done||(count>0&&frame==packet))return;
   if(count==0||sample<high-.45||sample>low+.45){
    count=0;sum=0;low=high=sample;start=t;side=direction;
   }
   packet=frame;last=t;count++;sum+=sample;
   low=Math.Min(low,sample);high=Math.Max(high,sample);
   if(count<15||t-start<.75)return;
   done=true;
   double value=Math.Round(sum/count,2);
   if(!Valid(value))return;
   if(degrees>0&&Math.Abs(value-degrees)>3&&(proposed==0||Math.Abs(proposed-value)>.75)){
    proposed=value;released=false;return;
   }
   Cancel();
   if(!unsaved&&value==degrees)return;
   Store(value);
  }
  public void SaveFirst(double value){
   if(key!=""&&degrees==0&&!armed&&Valid(value))Store(value);
  }
  void Store(double value){
   range=0;rangeIO=false;degrees=value;unsaved=true;
   try{
    Write(FileName(key),value.ToString("F2",CultureInfo.InvariantCulture));
    unsaved=false;
   }catch(IOException){}catch(UnauthorizedAccessException){}
  }
 }

 // Temporary vJoy override only during the first stationary measurement.
 class AutoLock {
  string model="",key="";
  int frame,count;
  double idle=-1,start,stable,lastPacket=-1,low,high,sum,measured,returnAt,centerSince;
  bool returning;
  double partialAngle;
  RangeFit fit;
  bool sampling;
  string forcedKey="";
  public bool Forced(CarLock car){return forcedKey!=""&&forcedKey==car.key;}
  public void RequestRange(CarLock car){Retry();forcedKey=car.key;}
  string lastSpawn="";
  double movingSince=-1;
  public void Retry(){
   if(Busy)return;
   Stop();Skipped=false;lastPacket=movingSince=-1;reason="";
  }
  public void OnSpawn(string token,double speed){
   if(token==""||token==lastSpawn)return;
   bool first=lastSpawn=="";
   lastSpawn=token;
   if(first||Busy||speed>=.15)return;
   Retry();
  }
  public string reason="";
  public int progress;
  public bool Busy {get;private set;}
  public bool Skipped {get;private set;}
  public string Status {get{return !Busy?"":returning?"Returning to centre…":"Auto-calibrating steering…";}}
  public void Stop(){
   if(Busy){Skipped=true;forcedKey="";}
   progress=0;
   Busy=false;idle=-1;returning=false;count=0;
  }
  // Constant velocity with short quadratic blends at both ends.
  static double Ramp(double t,double length){
   double blend=.10;
   if(t<=0)return 0;
   if(t>=length)return 1;
   if(t<blend)return .5*t*t/(blend*(length-blend));
   if(t>length-blend)return 1-Ramp(length-t,length);
   return (t-.5*blend)/(length-blend);
  }
  public double Step(CarLock car,double t,int packet,bool allowed,double speed,double gas,int trigger,double stick,double vertical,double normal,bool centered,double sample,bool measureRange=false,double actualAxis=0,bool brake=false){
   if(!measureRange||!Forced(car)||speed>=.15||car.armed)forcedKey="";
   if(car.model!=""&&model!=car.model){
    bool interrupted=Busy;Stop();model=car.model;Skipped=interrupted;lastPacket=movingSince=-1;reason=interrupted?"Car changed":"";
   }
   // Spawn physics can report a brief velocity spike. Never start until fully still.
   if(car.model!=""&&speed>.5){
    if(movingSince<0)movingSince=t;
    if(!Skipped&&(t-movingSince>=.35||speed>=5||trigger>3||gas>=.01)){
     Skipped=true;reason="Driving detected";
    }
   }else movingSince=-1;
   if(Busy&&key!=car.key){reason="Car changed";Stop();return normal;}
   bool fresh=packet!=frame||lastPacket<0;
   bool gap=lastPacket>=0&&t-lastPacket>.10;
   if(fresh){frame=packet;lastPacket=t;}
   if(Busy&&brake){reason="Brake pressed";Stop();return normal;}
   if(!allowed||Skipped||(car.degrees>0&&(!measureRange||(car.range>0&&!Forced(car))))||car.key==""||car.armed||gap||(Busy&&measureRange!=sampling)||
      !(speed>=0&&speed<.15&&gas>=0&&gas<=1.01&&(Busy||(!brake&&gas<.01&&trigger<=3&&Math.Abs(stick)<.06&&Math.Abs(vertical)<.09&&Math.Abs(normal)<.035)))){
    if(Busy)reason=!allowed?"Focus, device or vehicle state":gap?"Stale packet":speed>=.15?"Car moved":trigger>3||gas>=.01?"Throttle":"Stick moved";
    Stop();return normal;
   }
   if(!Busy){
    if(!centered){idle=-1;return normal;}
    if(idle<0)idle=t;
    if(t-idle<.8||!fresh)return normal;
    sampling=measureRange;fit=measureRange?new RangeFit():null;
    Busy=true;start=t;key=car.key;partialAngle=0;reason="";
   }
   double elapsed=t-start;
   double duration=sampling?2.20:1.65;
   progress=returning?90+(int)(10*U((t-returnAt)/.9)):(int)Math.Min(89,90*elapsed/(duration+.65));
   if(returning&&t-returnAt>1.5){reason="No return to centre";Stop();return normal;}
   if(!returning){
    if(elapsed>=duration+1.35){reason="No stable lock";Stop();return normal;}
    double command=Ramp(elapsed,duration);
    if(sampling&&fresh)fit.Add(actualAxis,sample);
    if(command<=.35&&fresh&&sample>3&&(partialAngle==0||sample<partialAngle))partialAngle=sample;
    if(command>.35&&partialAngle==0){reason="No wheel response at 35%";Stop();return normal;}
    if(elapsed<duration)return command;
    if(elapsed>=duration+.20&&fresh){
     if(!(sample>10&&sample<65))count=0;
     else{
      if(count==0||sample<high-.45||sample>low+.45){low=high=sample;count=0;sum=0;stable=t;}
      low=Math.Min(low,sample);high=Math.Max(high,sample);sum+=sample;count++;
      if(count>=15&&t-stable>=.45){
       measured=Math.Round(sum/count,2);
       if(partialAngle==0||partialAngle>measured*.88){reason="No progressive wheel movement";Stop();return normal;}
       returnAt=t;returning=true;centerSince=-1;
      }
     }
    }
    if(!returning)return 1;
   }
   if(t-returnAt<.80)return 1-Ramp(t-returnAt,.80);
   if(fresh){
    if(!centered)centerSince=-1;
    else if(centerSince<0)centerSince=t;
    else if(t-centerSince>=.12){
     Stop();
     if(car.degrees>0&&Math.Abs(car.degrees-measured)>Math.Max(1,car.degrees*.035)){
      reason="Lock changed. Recalibrate";return 0;
     }
     car.SaveFirst(measured);
     if(sampling){
      double k=fit.Estimate(measured);
      if(k==0){reason="Range uncertain. Full axis";return 0;}
      car.SaveRange(k);
     }
     reason=car.unsaved||car.rangeIO?"Write failed":"Saved";
    }
   }
   return 0;
  }
 }

 class Adapt {
  public Adapt Copy(){return (Adapt)MemberwiseClone();}
  public double wb,grip=1,rear,match,conflict,hold;
  public string status="Waiting for a slide";
  public void Update(Feed f,double dt,bool geometry,bool traction){
   if(geometry&&f.length>0&&f.speed<15){
    hold+=dt;if(hold>.5)wb=wb==0?f.length:Mix(wb,f.length,dt*.5);
   }else hold=0;
   // Combined braking/traction reduces lateral reserve. Never increase above preset.
   double loss=traction&&f.z>7?Math.Max(f.abs?.65:0,U((f.frontSpin-.045)/.18)):0;
   grip=Mix(grip,1-.15*loss,U(dt*(loss>0?4:1.5)));
   rear=Math.Atan2(f.x-f.yaw*.5*(geometry&&wb>0?wb:wheel),Math.Max(.1,f.z))*180/Math.PI;
  }
  public void Check(double part,double dt,double z){
   if(z<8||Math.Abs(rear)<5||Math.Abs(part)<.025){status="Waiting for a slide";return;}
   if(part*rear<0){match+=dt;status="Opposes rear slip";}else{conflict+=dt;status="Same direction as slip";}
  }
 }
 [StructLayout(LayoutKind.Sequential)] struct Motors {public ushort left,right;}
 [DllImport("xinput1_4.dll")]static extern uint XInputSetState(uint index,ref Motors data);
 class Feedback:IDisposable {
  int active=-1;
  System.Threading.Timer guard;
  public Feedback(){guard=new System.Threading.Timer(delegate(object o){Stop();},null,-1,-1);}
  public void Stop(){lock(this){if(active<0)return;Motors m=new Motors();XInputSetState((uint)active,ref m);active=-1;}}
  public void Send(int slot,double low,double high){
   lock(this){
    if(slot!=active)Stop();
    if(slot<0||Math.Max(low,high)<.01){Stop();return;}
    Motors m=new Motors{left=(ushort)(U(low)*65535),right=(ushort)(U(high)*65535)};
    if(XInputSetState((uint)slot,ref m)==0){active=slot;guard.Change(200,-1);}
   }
  }
  public void Dispose(){Stop();guard.Dispose();}
 }
 class Trace:Control {
  float[,] samples=new float[3,180];int next;
  Color[] palette={Color.LightSkyBlue,Color.MediumAquamarine,Color.SandyBrown};
  public Trace(){DoubleBuffered=true;BackColor=Color.FromArgb(17,22,30);}
  public void Add(double input,double output,double delta){
   samples[0,next]=(float)input;samples[1,next]=(float)output;samples[2,next]=(float)delta;next=(next+1)%180;Invalidate();
  }
  protected override void OnPaint(PaintEventArgs e){
   Graphics g=e.Graphics;float mid=Height/2f;
   palette=ChartColors();Box(g,new Rectangle(0,0,Width-1,Height-1),race?ink:surface,edge,race?2:14);
   using(var pen=new Pen(Hex(race?0x303237:0x44505b))){
   for(int j=1;j<6;j++)g.DrawLine(pen,Width*j/6,0,Width*j/6,Height);
   for(int j=1;j<4;j++)g.DrawLine(pen,0,Height*j/4,Width,Height*j/4);}
   
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   for(int k=0;k<3;k++)using(Pen p=new Pen(palette[k],2.1f)){
    PointF[] line=new PointF[180];
    for(int i=0;i<180;i++)line[i]=new PointF(i*(Width-1)/179f,mid-(mid-4)*samples[k,(i+next)%180]);
    g.DrawLines(p,line);
   }
  }
 }
 static int Watch(){
  bool first;
  using(var m=new System.Threading.Mutex(true,@"Local\AGAPlusAlphaWatch",out first)){
   if(!first)return 0;
   using(NotifyIcon icon=new NotifyIcon{Text="AGA Plus / waiting for EVO",Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),Visible=true})
   using(Timer poll=new Timer{Interval=2500}){
    bool running=false;
    ContextMenuStrip menu=new ContextMenuStrip();menu.Items.Add("Stop watching EVO",null,delegate{Application.ExitThread();});icon.ContextMenuStrip=menu;
    poll.Tick+=delegate{
     if(!OwnWatcher(Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run","AGAPlusAlphaWatcher",null))){Application.ExitThread();return;}
     bool found=Running("AssettoCorsaEVO");
     if(found&&!running&&!Running("AGA")&&!Running("AGAPlus")){
      Process.Start(new ProcessStartInfo(Application.ExecutablePath){WorkingDirectory=root,UseShellExecute=false}).Dispose();
     }
     running=found;
    };
    poll.Start();Application.Run();icon.Visible=false;
   }
   return 0;
  }
 }
 static bool Running(string name){
  Process[] ps=Process.GetProcessesByName(name);foreach(Process p in ps)p.Dispose();return ps.Length>(name=="AGAPlus"?1:0);
 }
}




