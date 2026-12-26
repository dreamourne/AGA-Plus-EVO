using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
partial class AGA {
 partial class Feed {public void SimulatePacket(double t){first=false;changed=t;gas=1;}}
 sealed class Fake:Devices {
  public volatile byte lt;public volatile bool simulate;
  public volatile bool unplug,fail,pause,live;
  public volatile int writes,x=16000;
  public double value;
  public override bool Pad(int i,out State s){s=new State{x=(short)x,lt=lt,rt=(byte)(simulate?255:0)};return (i==0&&!unplug)||i==1;}
  public override bool Telemetry(Feed f,double t){if(pause)Thread.Sleep(350);if(simulate)f.SimulatePacket(t);return live;}
  public override string Open(uint port){return null;}
  public override bool Write(uint port,double v){value=v;writes++;return !fail;}
  public override void Release(uint port){}
 }
 static void CheckRT(bool ok,string label){if(!ok)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static bool WaitFor(Func<bool> ok,int ms=1300){
  Stopwatch t=Stopwatch.StartNew();do{if(ok())return true;Thread.Sleep(10);}while(t.ElapsedMilliseconds<ms);return false;
 }
 public static int RunRT(){
  try{
   Settings();timeBeginPeriod(1);
   if(Environment.GetEnvironmentVariable("AGA_DEVICE_CHECK")=="1")Console.WriteLine("Read-only vJoy status: "+Devices.CheckDevice(1));
   var fake=new Fake();var clock=Stopwatch.StartNew();
   Func<Tuning> options=()=>new Tuning{degrees=32,enabled=true,drift=new[]{100,50,40},port=-1,device=1};
   using(var pump=new Pump(fake,clock,options())){
    pump.Start();CheckRT(WaitFor(()=>pump.latest!=null&&pump.latest.value>.15),"filtered steering with UI inactive");
    int writes=fake.writes;Thread.Sleep(1100);
    Console.WriteLine("Fake device Hz "+pump.latest.hz+" mean ms "+pump.latest.processMs+" max gap "+pump.latest.maxGap);
    CheckRT(fake.writes-writes>50,"independent output");
    fake.unplug=true;
    CheckRT(WaitFor(()=>!pump.latest.found&&pump.latest.slot==0&&pump.latest.value==0),"disconnect neutral and slot pin");
    fake.unplug=false;CheckRT(WaitFor(()=>pump.latest.found),"reconnect pad");
    fake.fail=true;CheckRT(WaitFor(()=>!pump.latest.connected),"failed write detected");fake.fail=false;
    CheckRT(WaitFor(()=>pump.latest.connected&&pump.latest.reconnects>0,3000),"automatic vJoy retry");
    WaitFor(()=>fake.value>.1);fake.pause=true;CheckRT(WaitFor(()=>fake.value==0,320),"watchdog neutral");fake.pause=false;
    CheckRT(WaitFor(()=>pump.latest.stalls>0),"stall diagnostics");
    fake.x=0;double recovered=clock.Elapsed.TotalSeconds;
    CheckRT(WaitFor(()=>pump.latest.raw==0&&pump.latest.time>recovered+.05&&clock.Elapsed.TotalSeconds-pump.latest.time<.05),"fresh centred input after stall");
    var c=options();c.action=1;c.until=clock.Elapsed.TotalSeconds+.09;c.command=1;pump.config=c;
    CheckRT(WaitFor(()=>fake.value==1),"test pulse");CheckRT(WaitFor(()=>pump.latest.cancelled==1&&fake.value<.9),"pulse expires without UI");
    fake.live=true;c=options();c.action=2;c.until=clock.Elapsed.TotalSeconds+1;c.command=1;pump.config=c;
    CheckRT(WaitFor(()=>pump.latest.cancelled==2&&fake.value!=1),"no binding on live track");
    fake.x=-22000;fake.simulate=true;
    c=options();c.action=3;c.automatic=true;c.command=.68;c.until=clock.Elapsed.TotalSeconds+2;pump.config=c;
    CheckRT(WaitFor(()=>fake.value==.68),"automatic axis ignores stick and throttle while stationary");
    fake.lt=100;CheckRT(WaitFor(()=>pump.latest.cancelled==3&&fake.value!=.68),"brake interrupts automatic output");
    fake.lt=0;fake.simulate=false;
    foreach(var mode in new[]{Drive.Default,Drive.Drift}){
     c=options();c.drive=mode;c.scale=.515;pump.config=c;
     CheckRT(WaitFor(()=>pump.latest.normal<-.25&&pump.latest.scale==.515&&Math.Abs(pump.latest.value-pump.latest.normal*.515)<1e-10),"range "+mode);
     c=options();c.drive=mode;pump.config=c;
     CheckRT(WaitFor(()=>pump.latest.scale==1&&pump.latest.value==pump.latest.normal),"bypass "+mode);
    }
    c=options();c.scale=.72;c.enabled=false;pump.config=c;
    CheckRT(WaitFor(()=>pump.latest.value==fake.x/32768.0&&pump.latest.scale==1),"direct passthrough");
    c=options();c.port=1;pump.config=c;CheckRT(WaitFor(()=>pump.latest.slot==1),"explicit controller selection");
   }
   CheckRT(fake.value==0,"shutdown neutral");
   string old=root;
   root=Path.Combine(old,"Recovery"+Guid.NewGuid().ToString("N"))+Path.DirectorySeparatorChar;
   Directory.CreateDirectory(root);ValidateSettings();
   string data=File.ReadAllText(root+"AGA.ini");AtomicText(root+"AGA.ini","Rate=NaN");ValidateSettings();
   CheckRT(File.ReadAllText(root+"AGA.ini")==data&&recovery.Contains("backup"),"corrupt INI recovered from backup");
   File.WriteAllText(root+"Plus.ini","bad");ValidateSettings();CheckRT(recovery.Contains("defaults"),"recover defaults");root=old;recovery="";
   using(var f=new PanelForm(false))f.ProbeUI();
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}finally{timeEndPeriod(1);}
 }
 partial class PanelForm {
  public void ProbeUI(){
   StartPosition=FormStartPosition.Manual;Location=new Point(-5000,-5000);ShowInTaskbar=false;Show();timer.Stop();
   var fake=new Fake();pump=new Pump(fake,watch,CaptureTuning(0));pump.Start();Thread.Sleep(100);
   TickLoop(null,EventArgs.Empty);OpenDiagnostics();diagnostics.Location=new Point(-5000,-5000);
   CheckRT(output&&readouts.Length==12&&readouts[1].Text.Contains("Connected"),"UI pump and diagnostics");
   string text=ReportText(pump.latest,watch.Elapsed.TotalSeconds);
   CheckRT(!text.Contains(root)&&!text.Contains(Environment.UserName)&&text.Contains("Processing time"),"local report");
   using(var image=new Bitmap(diagnostics.Width,diagnostics.Height)){diagnostics.DrawToBitmap(image,diagnostics.ClientRectangle);image.Save("diagnostics.png");}
   diagnostics.Close();Close();
  }
 }
}
class RT{[STAThread]static int Main(){return AGA.RunRT();}}

