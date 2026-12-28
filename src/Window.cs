using System;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.IO;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Collections.Generic;

partial class AGA {
 [DllImport("winmm")] static extern uint timeBeginPeriod(uint t);
 [DllImport("winmm")] static extern uint timeEndPeriod(uint t);
 [DllImport("winmm")] static extern uint joyGetPos(uint i,[Out] uint[] pos);
 static Exception PrepareFolder(){
  try{
   using(File.Create(root+"write-"+Guid.NewGuid().ToString("N"),1,FileOptions.DeleteOnClose)){}
   Settings();return null;
  }catch(Exception e){return e;}
 }
 static int Window(string[] args){

  try{
   Application.EnableVisualStyles();
   Exception exStart=PrepareFolder();
   if(exStart!=null){
    if(args.Length==0)MessageBox.Show("Extract the ZIP to a writable folder, e.g. Documents. Check access to INI files.\nРаспакуйте ZIP в доступную для записи папку, например Документы. Проверьте доступ к INI.\n"+exStart.Message,Build);
    return 2;
   }

   bool test=args.Length>0 && args[0]=="check";
   
   using(PanelForm f=new PanelForm(false)){
    try{
    if(args.Length>0&&args[0]=="presets"){
     f.ApplyPreset(root+@"Presets\AC Test.ini");
     if(rate!=.4||increase!=.1||targetSlip!=1||counter!=.5||dynamicLimit!=.4||response!=.35||cap!=90||damping!=.5)return 6;
     f.ApplyPreset(root+@"Presets\EVO Original.ini");if(rate!=.5||cap!=18)return 7;
     f.ApplyPreset(root+@"Presets\AC Test.ini");
     if(rate!=.4||increase!=.1||targetSlip!=1||counter!=.5||dynamicLimit!=.4||response!=.35||cap!=90||damping!=.5)return 8;
     f.TestLinks();Console.WriteLine("PASS: linked preset + restore, AC Test / EVO Original / AC Test");return 0;
    }
    if(test){
     Console.WriteLine("Sliders: "+f.values.Count);
     return 0;
    }
    if(args.Length>0){
     f.StartPosition=FormStartPosition.Manual;f.Location=new Point(-5000,-5000);f.ShowInTaskbar=false;f.Show();Application.DoEvents();f.TickLoop(null,EventArgs.Empty);if(args.Length>2)f.Demo(args[2]);Application.DoEvents();using(Bitmap b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,new Rectangle(0,0,f.Width,f.Height));b.Save(args[1]);}return 0;
    }
    timeBeginPeriod(1);
    try{f.StartDevices();
     if(!File.Exists(root+"Welcome.rc2"))f.Shown+=delegate{f.BeginInvoke(new Action(f.OpenSetup));};
     f.StartUpdates();Application.Run(f);}finally{timeEndPeriod(1);} }finally{f.DisposePlus();}
   }
   return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex.Message);if(args.Length==0)MessageBox.Show(ex.Message);return 1;}

 }
 sealed class Toggle:CheckBox {
  public Toggle(){DoubleBuffered=true;Cursor=Cursors.Hand;}
  protected override void OnPaint(PaintEventArgs e){
   Graphics g=e.Graphics;
   g.Clear(surface);int y=Height/2-8;
   Box(g,new Rectangle(0,y,33,16),Checked?hot:surface,Checked?hot:muted,race?2:16);
   using(var b=new SolidBrush(Checked?ink:muted)){
    if(race)g.FillRectangle(b,Checked?19:3,y+3,11,10);else g.FillEllipse(b,Checked?19:3,y+3,11,11);
   }
   Caption(g,Text,Font,new Rectangle(40,0,Width-40,Height),Enabled?ForeColor:muted,TextFormatFlags.Left);
   FocusMark(this,g);
  }
  protected override void OnCheckedChanged(EventArgs e){base.OnCheckedChanged(e);Invalidate();}
 }
 class Slider:Control {
  public int low,high,n;
  public double scale;
  public Action<double> set;
  public Action modified;
  public string unit,key;
  int origin,start;
  public Slider(){DoubleBuffered=true;Cursor=Cursors.SizeWE;TabStop=true;}
  public void Put(int i){n=(int)C(i,low,high);set(n/scale);if(modified!=null)modified();Invalidate();}
  string Format(){return (key=="RateIncrease"&&n>0?"+":"")+(n/scale*(unit=="%"?100:1)).ToString(key=="TargetSlip"||unit=="°"?"0.0":"0.##",CultureInfo.InvariantCulture);}
  protected override void OnPaint(PaintEventArgs e){
   e.Graphics.Clear(surface);
   Rail(e.Graphics,8,Height-7,Width-16,(n-low)/(double)(high-low),hot);
   Caption(e.Graphics,Text,Font,new Rectangle(13,0,Width-90,Height-12),ForeColor,TextFormatFlags.Left);
   Caption(e.Graphics,Format()+unit,Font,new Rectangle(Width-88,0,73,Height-12),hot,TextFormatFlags.Right);
   FocusMark(this,e.Graphics);
  }
  protected override void OnMouseDown(MouseEventArgs e){
   Focus();origin=e.X;start=n;
   if((ModifierKeys&Keys.Control)!=0){
    TextBox edit=new TextBox{Text=Format(),Dock=DockStyle.Fill,TextAlign=HorizontalAlignment.Center};
    Controls.Add(edit);edit.Focus();edit.SelectAll();
    edit.KeyDown+=(s,k)=>{
     if(k.KeyCode==Keys.Enter){
      double d;
      if(!double.TryParse(edit.Text.Replace(',','.'),NumberStyles.Float,CultureInfo.InvariantCulture,out d)||double.IsNaN(d))return;
      Put((int)C(Math.Round(d*scale/(unit=="%"?100:1)),low,high));
     }else if(k.KeyCode!=Keys.Escape)return;
     k.SuppressKeyPress=true;Focus();
    };
    edit.LostFocus+=delegate{edit.Dispose();};return;
   }
   Capture=true;OnMouseMove(e);
  }
  protected override void OnMouseMove(MouseEventArgs e){
   if(Capture&&e.Button==MouseButtons.Left)Put((int)Math.Round((ModifierKeys&Keys.Shift)!=0?start+(e.X-origin)*(high-low)/(Width*8.0):low+(e.X-8.0)*(high-low)/(Width-16)));
  }
  protected override void OnMouseUp(MouseEventArgs e){Capture=false;Invalidate();}
  protected override bool ProcessCmdKey(ref Message m,Keys k){
   if(k==Keys.Left||k==Keys.Right){Put(n+(k==Keys.Left?-1:1));return true;}return base.ProcessCmdKey(ref m,k);
  }
 }
 partial class PanelForm:Form {
  public Dictionary<string,Slider> values=new Dictionary<string,Slider>();
  Label reading,info;
  Timer timer=new Timer();
  Feed feed=new Feed();
  Stopwatch watch=Stopwatch.StartNew();
  double prev,refresh,bind=-20;
  bool output;
  int slot=pad;
  AGA model=new AGA();
  Label modeStatus, generalTitle;
  Panel[] pages=new Panel[3];
  Button[] tabs=new Button[3];
  ListBox names;
  TextBox name;
  string dir=Path.Combine(root,"Presets");
  CheckBox enable;
  Panel main;
  Color dark=Color.FromArgb(39,45,55),accent=Color.FromArgb(28,105,110);
  Label Txt(Control p,string text,int y,bool bold){
   Label l=new DisplayLabel{Text=text,Bounds=new Rectangle(18,y,272,22),TextAlign=ContentAlignment.MiddleLeft};
   if(bold)l.Font=new Font(Font,FontStyle.Bold);
   p.Controls.Add(l);return l;
  }
  Button Btn(Control p,string text,int x,int y,int width,Action click){
   Button b=new SoftButton{Text=text,Bounds=new Rectangle(x,y,width,24),FlatStyle=FlatStyle.Flat,BackColor=Color.FromArgb(61,74,90),ForeColor=Color.White};
   b.Cursor=Cursors.Hand;b.FlatAppearance.MouseOverBackColor=Color.FromArgb(53,101,118);b.FlatAppearance.BorderSize=0;b.Click+=delegate{click();};p.Controls.Add(b);return b;
  }
  CheckBox Check(Control p,string text,int y,bool on){
   CheckBox c=new Toggle{Text=text,Bounds=new Rectangle(28,y,250,24),Checked=on,FlatStyle=FlatStyle.Flat};
   c.FlatAppearance.CheckedBackColor=accent;p.Controls.Add(c);return c;
  }
  Slider Row(Control p,int y,string key,string title,int min,int max,double scale,double initial,string unit,Action<double> update){
   Slider bar=new Slider{Text=title,key=key,low=min,high=max,scale=scale,unit=unit,set=update,Bounds=new Rectangle(28,y,244,23)};
   bar.n=(int)C(Math.Round(initial*scale),min,max);
   p.Controls.Add(bar);values[key]=bar;return bar;
  }
  void Save(string path){
   List<string> lines=new List<string>();
   foreach(var kv in values)lines.Add(kv.Key+"="+(kv.Value.n/kv.Value.scale).ToString(CultureInfo.InvariantCulture));
   if(path==root+"AGA.ini")lines.AddRange(new[]{"SideSign="+sideSign,"YawSign="+yawSign,"Pad="+pad,"VJoy="+id});
   Atomic(path,lines);
  }
  public void Choose(int i){
   for(int j=0;j<pages.Length;j++){pages[j].Visible=i==j;currentTab=i;((SoftButton)tabs[j]).active=i==j;tabs[j].Invalidate();}
  }
  void RefreshNames(string selected){
   names.Items.Clear();Directory.CreateDirectory(dir);
   foreach(string file in Directory.GetFiles(dir,"*.ini"))names.Items.Add(Path.GetFileNameWithoutExtension(file));
   names.SelectedItem=selected;FillQuickPresets();
  }
  public void ApplyPreset(string path){
   Dictionary<Slider,int> next=new Dictionary<Slider,int>();
   foreach(string line in File.ReadAllLines(path)){
    string[] pair=line.Split('=');Slider b;
    if(!values.TryGetValue(pair[0],out b))continue;
    double v=double.Parse(pair[1],CultureInfo.InvariantCulture)*b.scale;
    if(!(v>=b.low&&v<=b.high))throw new Exception(pair[0]);
    next[b]=(int)Math.Round(v);
   }
   if(next.Count!=values.Count)throw new Exception(L("Incomplete preset"));
   foreach(var item in next)item.Key.Put(item.Value);
   ShowPreset(Path.GetFileNameWithoutExtension(path));
  }
  void Attempt(Action a){try{a();}catch(Exception e){MessageBox.Show(this,e.Message,"AGA");}}
  public PanelForm(bool connected){
   output=connected; Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath); Text="AGA Plus";BackColor=dark;ForeColor=Color.WhiteSmoke;
   Font=new Font("Segoe UI",9);AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(300,590);
   FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
   for(int i=0;i<tabs.Length;i++){
    int j=i;tabs[i]=Btn(this,new[]{"Assist","Presets","EVO"}[i],i*100,0,100,()=>Choose(j));
    pages[i]=new Card{Bounds=new Rectangle(0,27,300,467)};Controls.Add(pages[i]);
   }
   main=pages[0];Panel presets=pages[1],extra=pages[2];
   generalTitle=Txt(main,"General",4,true);
   enable=Check(main,"Enable Advanced Gamepad Assist",26,true);
   Txt(main,"Steering input:",142,true);
   Row(main,166,"Rate","Steering rate",10,100,100,rate,"%",v=>rate=v);
   Row(main,193,"RateIncrease","Steering rate at speed",-50,50,100,increase,"%",v=>increase=v);
   Row(main,220,"TargetSlip","Target slip angle",900,1200,1000,targetSlip,"%",v=>targetSlip=v);
   Row(main,247,"Counter","Countersteer response",0,100,100,counter,"%",v=>counter=v);
   Row(main,274,"DynamicLimit","Dynamic steering limit",0,100,100,dynamicLimit,"%",v=>dynamicLimit=v);
   Txt(main,"Self-steer force:",309,true);
   Row(main,334,"Response","Response",0,100,100,response,"%",v=>response=v);
   Row(main,361,"MaxSelfDeg","Max angle",0,900,10,cap,"°",v=>cap=v);
   Row(main,388,"Damping","Damping",0,100,100,damping,"%",v=>damping=v);
   Txt(main,"Hold Shift for fine adjustments.",418,false);Txt(main,"Ctrl-click to enter a value.",438,false);
   Txt(presets,"Steering presets",10,true);
   names=new ListBox{Bounds=new Rectangle(28,42,244,186),BackColor=Color.FromArgb(25,31,40),ForeColor=Color.White,BorderStyle=BorderStyle.None};
   presets.Controls.Add(names);
   name=new TextBox{Bounds=new Rectangle(28,298,244,24),MaxLength=48};
   presets.Controls.Add(name);
   names.SelectedIndexChanged+=delegate{name.Text=names.Text;};
   loadPreset=()=>Attempt(()=>{
    if(names.SelectedIndex<0)return;
    ApplyPreset(Path.Combine(dir,names.Text+".ini"));Save(root+"AGA.ini");Choose(0);info.Text="Loaded: "+names.Text;
   });
   Btn(presets,"Load and apply",28,230,244,loadPreset);names.DoubleClick+=delegate{loadPreset();};
   Txt(presets,"Save current settings as",270,true);
   Btn(presets,"Save preset",28,330,244,()=>Attempt(()=>{
    string n=name.Text.Trim();
    if(n.Length==0||n.IndexOfAny(Path.GetInvalidFileNameChars())>=0||n.EndsWith("."))throw new Exception(L("Enter a valid name."));
    string path=Path.Combine(dir,n+".ini");
    if(File.Exists(path)&&MessageBox.Show(this,L("Replace ")+n+"?","AGA",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    Save(path);RefreshNames(n);ShowPreset(n);info.Text="Saved preset: "+n;
   }));
   RefreshNames("");
   Txt(extra,"Steering setup",6,true);
   Row(extra,36,"DeadZone","Deadzone",0,50,100,dead,"%",v=>dead=v);
   Row(extra,63,"SlipDeg","Base slip angle",20,200,10,slip,"°",v=>slip=v);
   Row(extra,90,"LockDeg","Steering lock",100,650,10,angle,"°",v=>angle=v);
   Row(extra,117,"Wheelbase","Wheelbase",150,400,100,wheel," m",v=>wheel=v);
   CheckBox pin=Check(preferences,"Always on top",156,false);pin.CheckedChanged+=delegate{TopMost=pin.Checked;};
   modeStatus=Txt(extra,"Driving mode   /   Default",194,true);
   connection=Txt(extra,"Checking vJoy…",234,true);connection.AutoEllipsis=true;
   binding=Btn(extra,"Bind steering axis",28,266,244,BindClick);
   binding.Enabled=false;
   Btn(extra,"Diagnostics",28,398,244,OpenDiagnostics);
   Btn(extra,"Settings",28,397,244,OpenPreferences);
   autoCal=Check(preferences,"Auto Calibration",284,false);
   rangeSwitch=Check(preferences,"Steering Range Correction",310,false);
   lockStatus=Txt(extra,"Steering lock",341,true);
   lockPrompt=Txt(extra,"Waiting for live EVO",369,false);
   recalibrate=Btn(preferences,"Recalibrate steering",28,397,244,ManualMeasure);
   recalibrate.Enabled=false;
   quickCalibration=Btn(extra,recalibrate.Text,28,399,244,delegate{
    if(recalibrate.Enabled)ManualMeasure();
   });
   quickCalibration.Enabled=false;
   recalibrate.EnabledChanged+=delegate{quickCalibration.Enabled=recalibrate.Enabled;};
   recalibrate.TextChanged+=delegate{quickCalibration.Text=recalibrate.Text;};
   Btn(this,"Save settings",28,496,244,()=>Attempt(()=>{Save(root+"AGA.ini");SaveDrift();info.Text="Settings saved";}));
   reading=Txt(this,"Waiting for input",525,false);info=Txt(this,output?"vJoy X #"+id:"Monitor only",550,false);
   BuildPlus(pin);BuildDrift();LayoutTheme();Choose(0);BuildPreferences();HelpSetup();
   info.TextChanged+=delegate{if(info.Text.StartsWith("Saved")||info.Text.Contains("saved")||info.Text.StartsWith("Loaded"))noticeUntil=watch.Elapsed.TotalSeconds+2;};
   if(recovery!=""){info.Text="Settings restored. See Diagnostics";noticeUntil=8;}
   timer.Interval=15;timer.Tick+=TickLoop;timer.Tick+=delegate{DetectPads();};timer.Tick+=delegate{CursorTick();UpdateVehicle();};Shown+=delegate{timer.Start();};
   FormClosed+=delegate{timer.Dispose();StopDevices();feed.Dispose();};
  }
  Button binding,quickCalibration;
  Label connection;
  Pump pump;
  int resetVersion,sessionVersion,retryVersion,actionId;
  string lastEvent="Ready";

  Tuning CaptureTuning(double t){
   return new Tuning{port=SessionPad(),enabled=enable.Checked,geometry=autoGeo.Checked,traction=traction.Checked,
    scale=EffectiveRange(),degrees=Lock(),drive=Current,drift=(int[])slide.p.Clone(),reset=resetVersion,session=sessionVersion,
    retry=retryVersion,until=t+.09};
  }
  public void StartDevices(){
   observer=new SceneWatcher(watch);observer.Start();
   pump=new Pump(new Devices(),watch,CaptureTuning(watch.Elapsed.TotalSeconds));pump.Start();feedback.Start(pump,observer,watch);
  }
  void StopDevices(){ feedback.Stop();if(observer!=null)observer.Stop();

   if(pump!=null){pump.Dispose();pump=null;}
  }
  void BindClick(){
   if(watch.Elapsed.TotalSeconds-bind<9){CancelAction("Binding cancelled");return;}
   if(!output||!enable.Checked||sweep.Busy)return;
   if(MessageBox.Show(this,L("Only in EVO axis assignment, outside a live drive. Start an 8 second countdown? Press Esc in AGA Plus to cancel."),"vJoy X",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   if(observer==null||observer.Current(watch.Elapsed.TotalSeconds).page!=Page.Settings)return;
   actionId++;bind=watch.Elapsed.TotalSeconds;
  }
  void CancelAction(string reason){
   bind=-20;sweep.Stop();calibration.Cancel();lastEvent=reason;
   if(pump!=null)pump.config=CaptureTuning(watch.Elapsed.TotalSeconds);
  }
  public void TickLoop(object sender,EventArgs e){
   try{
    if(raiseWindow!=null&&raiseWindow.WaitOne(0)){Show();WindowState=FormWindowState.Normal;Activate();BringToFront();}
    double t=watch.Elapsed.TotalSeconds,dt=C(t-prev,0,.08);prev=t;
    if(pump==null)return;
    Reading r=pump.latest;
    if(r==null)return;
    bool stale=t-r.time>.12;
    bool ok=r.online&&!stale,found=r.found&&!stale,active=ok&&found&&enable.Checked;
    output=r.connected&&!stale;slot=r.slot;feed=r.feed;adapt=r.adapt;model.assistPart=r.self;
    int[] tuning=slide.p;slide=r.slide.Copy();slide.p=tuning;
    if(stale||(actionId>0&&r.cancelled==actionId&&(sweep.Busy||t-bind<9)))
     CancelAction(stale?"Loop stalled":r.problem);
    SceneTick(ref active,t,r);
    UpdatePlus(ok,active,t,dt,r.raw);
    bool before=sweep.Busy;
    double requested=AutoAxis(t,active&&(sweep.Busy||t<permitUntil),r.state,r.raw,r.normal,r.value);
    if(sweep.Busy&&!before){actionId++;lastEvent="Measuring lock";}
    if(!sweep.Busy&&before)lastEvent=sweep.reason;
    if(t-bind<9&&(!output||!found||!enable.Checked||r.online||Math.Abs(r.raw)>.06||r.state.rt>3))CancelAction("Binding interrupted");
    Tuning next=CaptureTuning(t);
    if(sweep.Busy||t-bind<9){
     next.action=actionId;next.automatic=sweep.Busy;
     next.command=sweep.Busy?requested:(t-bind<8?0:1);
    }
    pump.config=next;
    if(active&&t-bind>=9&&Current==Drive.Drift&&slide.valid)SampleLab(t,r.raw,r.value,r.normal,r.scale);
    Report(t,dt,r.raw,r.value,active,ok);
    if(t>=refresh){
     if(Current==Drive.Drift)ShowDrive(active);
     reading.Text=String.Format("{0}  /  {1}  /  {2:0%} → {3:0%}",found?"Pad "+slot:"No pad",ok?"EVO "+feed.speed.ToString("0")+" km/h":"No EVO",r.raw,r.value);
     connection.Text="vJoy #"+id+"   /   "+r.status;
     binding.Enabled=scene==Page.Settings&&output&&found&&enable.Checked&&!sweep.Busy&&!ok;
     binding.Text=t-bind<9?"Cancel binding":"Bind steering axis";
     if(t-bind<9)info.Text="Binding   "+Math.Ceiling(9-t+bind)+" s   /   Esc to cancel";
     else if(stale)info.Text="Input loop stalled";
     else if(!output)info.Text="Monitor   /   "+r.status;
     else if(!found)info.Text=slot<0?"Waiting for gamepad":"Reconnect pad "+slot+" or select slot";
     else if(scene!=Page.Unknown&&scene!=Page.Drive)info.Text="EVO   /   "+PageName();
     else if(!ok)info.Text=enable.Checked?"EVO offline   /   Filter only":"Assist off   /   Direct input";
     else if(sweep.Busy)info.Text=sweep.Status;
     else if(t>noticeUntil)info.Text="vJoy X #"+id+"   /   "+(enable.Checked?Current.ToString():"Direct")+"   /   "+r.hz.ToString("0")+" Hz";
     DiagnosticsTick(r,t);
     refresh=t+.09;
    }
   }catch(Exception ex){
    CancelAction("UI "+ex.GetType().Name);info.Text=lastEvent;feedback.Stop();
   }
  }
  double noticeUntil;
 }
}


