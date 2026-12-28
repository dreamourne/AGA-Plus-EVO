using System;
using System.IO;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;
partial class AGA {
 partial class PanelForm {
  Form diagnostics;
  Label[] readouts;
  Label axisHelp;
  ComboBox padSelect,joySelect;
  double redraw;
  string[] Names(){return new[]{"Gamepad","vJoy X","EVO telemetry","Car","Steering lock","Input / output","Loop rate","Processing time","Longest interval","Recovery","Last event","Configuration"};}
  string[] Metrics(Reading r,double t){
   if(r==null)return new[]{"Waiting","Waiting","Waiting","—","—","—","—","—","—","—","—",recovery==""?"OK":recovery};
   double age=r.age<0?-1:r.age+Math.Max(0,t-r.time)*1000;
   return new[]{
    r.slot<0?"Searching":("XInput "+r.slot+(r.found?"   /   Connected":"   /   Disconnected")),
    "#"+id+"   /   "+r.status,
    (t-r.time>.15?"Stalled":r.online?"Live":enable.Checked?"Offline / filter only":"Offline / direct")+(age<0?"":"   ·   "+age.ToString("0")+" ms"),
    calibration.model.Length>0?calibration.model:"Waiting for car",
    Lock().ToString("0.00")+"°   /   "+LockSource()+(sweep.Busy?"   /   Measuring":r.online?"   /   Wheels "+r.feed.wheelAngle.ToString("0.00")+"°":""),
    r.raw.ToString("0%")+" / "+r.value.ToString("0%")+"   ·   Range "+RangeText()+(r.connected?"":"   (monitor)"),
    r.hz>0?r.hz.ToString("0.0")+" Hz":"Sampling…",
    r.hz>0?r.processMs.ToString("0.000")+" ms   /   cycle mean":"Sampling…",
    r.maxGap.ToString("0.00")+" ms   /   "+r.stalls+" over 100 ms",
    r.reconnects+" reconnects   /   "+r.errors+" errors",
    lastEvent+"   ·   "+r.problem,recovery==""?"OK":recovery
   };
  }
  string ReportText(Reading r,double t){
   var b=new StringBuilder();
   b.AppendLine(Build+"   /   Windows x64");
   b.AppendLine("vJoy = "+Hardware.versions);
   b.AppendLine("Visible XInput slots = "+inventory.Slots);
   b.AppendLine("Pad selection = "+(pad<0?"Auto":pad.ToString())+" / session = "+SessionPad());
   b.AppendLine(feedback.OutputStats);
   b.AppendLine("Requested motors L/R = "+feedback.lowCommand+"% / "+feedback.highCommand+"%");
   b.AppendLine("Requested LT/RT = "+feedback.ltCommand+"% / "+feedback.rtCommand+"% (WGI status "+feedback.TriggerStatus+")");
   b.AppendLine("Vibration master = "+power.Value+"% / Grip, ABS, kerb, shift, engine, road, LT, RT = "+string.Join(", ",gains));
   b.AppendLine("Mode = "+(enable.Checked?Current.ToString():"Direct"));
   b.AppendLine("Auto Calibration = "+autoCal.Checked);
   b.AppendLine("Car key = "+calibration.key);
   var names=Names();var values=Metrics(r,t);
   if(r!=null&&r.status.StartsWith("Busy:"))values[1]="#"+id+"   /   Busy in another app";
   b.AppendLine("Range correction = "+RangeText());
   if(r!=null)b.AppendLine(String.Format(CultureInfo.InvariantCulture,"Steering {0:F4}, scale {1:F3}, output {2:F4}",r.normal,r.scale,r.value));
   b.AppendLine("EVO page = "+scene);
   b.AppendLine("Lock check = "+sweep.reason);
   b.AppendLine("Calibration state = "+lockPrompt.Text);
   if(r!=null&&r.online)b.AppendLine("Road wheel angle = "+r.feed.wheelAngle.ToString("0.00")+" deg, centred = "+r.feed.centered);
   for(int i=0;i<names.Length;i++)b.AppendLine(names[i]+" = "+values[i]);
   b.AppendLine("Processing time excludes game, display and USB latency.");
   return b.ToString();
  }
  Button DiagnosticButton(Form f,string text,int x,int y,int w,Action click){
   var b=new StepButton{Text=L(text),Bounds=new Rectangle(x,y,w,34),BackColor=surface,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
   b.FlatAppearance.BorderColor=edge;b.Click+=delegate{Attempt(click);};f.Controls.Add(b);return b;
  }
  void PreviewReport(){
   string contents=ReportText(pump==null?null:pump.latest,watch.Elapsed.TotalSeconds);
   using(Form f=new Form{Text=L("Preview   /   Local report"),BackColor=ink,ForeColor=Color.White,ClientSize=new Size(580,462),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
    f.Controls.Add(new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,Text=contents,Font=new Font("Consolas",10),BackColor=surface,ForeColor=Color.White,Bounds=new Rectangle(15,15,550,380)});
    DiagnosticButton(f,"Save report…",15,409,260,delegate{
     using(var dialog=new SaveFileDialog{Filter="Text (*.txt)|*.txt",FileName="AGA-Plus-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".txt"}){
      if(dialog.ShowDialog(f)==DialogResult.OK){File.WriteAllText(dialog.FileName,contents,Encoding.UTF8);f.Close();}
     }
    });
    DiagnosticButton(f,"Cancel",294,409,271,f.Close);f.ShowDialog(diagnostics);
   }
  }
  Form PadGuide(){
   var f=Dialog(530,378);
   f.Text=T("Gamepad setup","Настройка геймпада");
   Line(f,16,30,true).Text=T("Xbox / DualShock 4 / DualSense","Xbox / DualShock 4 / DualSense");
   Line(f,56,80,false).Text=T(
    "Xbox pads use XInput directly. For PS4 or PS5, use one mapper that exposes a virtual Xbox controller to AGA Plus. Native PlayStation input is not supported.",
    "Xbox работает через XInput. Для PS4 или PS5 нужен один эмулятор, который показывает AGA Plus виртуальный геймпад Xbox. Прямого подключения PlayStation пока нет.");
   Line(f,142,83,false).Text=T(
    "1. Park the car. Move the left stick and check both bars. If several inputs appear, choose one and click Apply devices. vJoy is the steering output, separate from the pad.",
    "1. Остановитесь. Отклоните левый стик и проверьте полосы. Если входов несколько, выберите нужный и нажмите «Применить». vJoy нужен отдельно для вывода руля.");
   Line(f,228,85,false).Text=T(
    "2. Test vibration while parked. Expect left, right, then both. The test runs at 80% even if muted. For PlayStation, rumble depends on the mapper and connection. Adaptive triggers are not supported.",
    "2. На месте включите тест вибрации. Слева, справа, затем оба мотора на 80% даже при нулевой силе. На PS отдача зависит от эмулятора и подключения. Адаптивные курки не поддерживаются.");
   ActionButton(f,24,322,481,f.Close).Text=T("Close","Закрыть");
   return f;
  }
  void PadHelp(){using(var guide=PadGuide())guide.ShowDialog(diagnostics);}
  bool Stopped(){
   var r=pump==null?null:pump.latest;
   if((scene==Page.Drive&&(r==null||!r.online||watch.Elapsed.TotalSeconds-r.time>.12))||(r!=null&&r.online&&r.feed.speed>.15)){MessageBox.Show(diagnostics,L("Stop the car first."),Build);return false;}
   return true;
  }
  void ApplyDevices(){
   if(!Stopped()||sweep.Busy||calibration.armed||watch.Elapsed.TotalSeconds-bind<9)return;
   var input=Pick(padSelect);var outputChoice=Pick(joySelect);
   int nextPad=padSelect.Visible&&input!=null?input.key:pad;
   uint nextId=joySelect.Visible&&outputChoice!=null?(uint)outputChoice.key:id;
   if(nextId!=id&&outputChoice.busy)return;
   if(nextPad==pad&&nextId==id)return;
   if(!advancedDevices&&((nextPad!=pad&&nextPad>=0&&(inventory.mask&(1<<nextPad))==0)||
      (nextId!=id&&(axes.available&(1<<(int)nextId))==0)))return;
   CancelAction("Devices selected");
   int oldPad=pad;uint oldId=id;
   pad=nextPad;id=nextId;
   try{
    string path=root+"AGA.ini";
    var lines=new System.Collections.Generic.List<string>(File.ReadAllLines(path));
    lines.RemoveAll(l=>l.StartsWith("Pad=")||l.StartsWith("VJoy="));
    lines.Add("Pad="+pad);lines.Add("VJoy="+id);
    Atomic(path,lines);recoveryPad.Reset();retryVersion++;resetVersion++;
   }catch{pad=oldPad;id=oldId;throw;} ShowChoices(inventory.mask,true);
  }
 }
}
