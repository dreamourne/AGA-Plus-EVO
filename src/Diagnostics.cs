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
   var b=new Button{Text=L(text),Bounds=new Rectangle(x,y,w,34),BackColor=surface,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand};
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
    "1. Park the car. Select the XInput slot in Diagnostics and apply devices. Move the left stick and check the Stick graph. vJoy is the steering output, separate from the pad.",
    "1. Остановитесь. В диагностике выберите слот XInput и примените настройки. Отклоните левый стик и проверьте график. vJoy нужен отдельно для вывода руля.");
   Line(f,228,85,false).Text=T(
    "2. Test vibration while parked. Expect left, right, then both. The test runs at 80% even if muted. For PlayStation, rumble depends on the mapper and connection. Adaptive triggers are not supported.",
    "2. На месте включите тест вибрации. Слева, справа, затем оба мотора на 80% даже при нулевой силе. На PS отдача зависит от эмулятора и подключения. Адаптивные курки не поддерживаются.");
   ActionButton(f,24,322,481,f.Close).Text=T("Close","Закрыть");
   return f;
  }
  void PadHelp(){using(var guide=PadGuide())guide.ShowDialog(diagnostics);}
  void OpenDiagnostics(){
   if(diagnostics!=null&&!diagnostics.IsDisposed){diagnostics.Activate();return;}
   Form f=diagnostics=new Form{Text=Build+"   /   "+L("Diagnostics"),Icon=Icon,BackColor=ink,ForeColor=Color.White,Font=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel),
    FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(548,606),AutoScroll=true};
   f.Controls.Add(new Label{Text=L("DIAGNOSTICS    /    LIVE"),Font=new Font("Segoe UI",13,FontStyle.Bold),ForeColor=hot,Bounds=new Rectangle(18,14,290,29)});
   DiagnosticButton(f,T("Setup wizard","Мастер настройки"),322,7,206,delegate{f.Close();OpenSetup();});
   var names=Names();readouts=new Label[names.Length];
   for(int i=0;i<names.Length;i++){
    int y=50+28*i;
    f.Controls.Add(new Label{Text=L(names[i]),ForeColor=muted,Bounds=new Rectangle(20,y,155,26),TextAlign=ContentAlignment.MiddleLeft});
    readouts[i]=new Label{BackColor=surface,Bounds=new Rectangle(180,y,348,26),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};
    f.Controls.Add(readouts[i]);
   }
   f.Controls.Add(new Label{Text=T("  Timing covers AGA only. Review the report before sharing.","  Задержка только AGA. Проверьте отчёт перед отправкой."),Bounds=new Rectangle(12,393,520,27),ForeColor=muted});
   padSelect=new ComboBox{Bounds=new Rectangle(20,427,169,30),DropDownStyle=ComboBoxStyle.DropDownList};
   joySelect=new ComboBox{Bounds=new Rectangle(199,427,129,30),DropDownStyle=ComboBoxStyle.DropDownList};
   padSelect.Items.Add(L("Auto · first slot"));for(int i=0;i<4;i++)padSelect.Items.Add("XInput "+i);
   for(int i=1;i<=16;i++)joySelect.Items.Add("vJoy X #"+i);
   padSelect.SelectedIndex=pad+1;joySelect.SelectedIndex=(int)id-1;
   f.Controls.AddRange(new Control[]{padSelect,joySelect});
   DiagnosticButton(f,"Apply devices",339,424,189,ApplyDevices);
   DiagnosticButton(f,"Reconnect vJoy",20,470,247,delegate{if(!Stopped())return;CancelAction("Manual reconnect");retryVersion++;});
   DiagnosticButton(f,"Preview report…",278,470,250,PreviewReport);
   axisHelp=new Label{Bounds=new Rectangle(20,510,512,57),ForeColor=hot};
   f.Controls.Add(axisHelp);
   DiagnosticButton(f,T("Find axes","Найти оси"),20,564,158,delegate{
    if(!Stopped()||sweep.Busy||watch.Elapsed.TotalSeconds-bind<9)return;
    Hardware.Scan();RefreshSlots();
   });
   DiagnosticButton(f,T("Get vJoy","Скачать vJoy"),187,564,158,delegate{OpenPage(DriverPage);});
   DiagnosticButton(f,T("Pad help","Геймпад"),354,564,174,PadHelp);
   AddMotorTest(f);RefreshSlots();
   f.ClientSize=new Size(Math.Min(548,Screen.FromControl(this).WorkingArea.Width-25),Math.Min(659,Screen.FromControl(this).WorkingArea.Height-55));
   redraw=0;DiagnosticsTick(pump==null?null:pump.latest,watch.Elapsed.TotalSeconds);f.Show(this);
  }
  void RefreshSlots(){
   var ready=Hardware.slots.Split(',');
   int selected=joySelect.SelectedIndex;
   joySelect.DropDownWidth=175;
   for(int i=1;i<=16;i++){
    bool found=Array.Exists(ready,s=>s.Trim()==i.ToString());
    joySelect.Items[i-1]="vJoy X #"+i+(found?" OK":"");
   }
   joySelect.SelectedIndex=selected;
  }
  bool Stopped(){
   var r=pump==null?null:pump.latest;
   if((scene==Page.Drive&&(r==null||!r.online||watch.Elapsed.TotalSeconds-r.time>.12))||(r!=null&&r.online&&r.feed.speed>.15)){MessageBox.Show(diagnostics,L("Stop the car first."),Build);return false;}
   return true;
  }
  void ApplyDevices(){
   if(!Stopped())return;
   CancelAction("Devices selected");
   int oldPad=pad;uint oldId=id;
   pad=padSelect.SelectedIndex-1;id=(uint)joySelect.SelectedIndex+1;
   try{
    string path=root+"AGA.ini";
    var lines=new System.Collections.Generic.List<string>(File.ReadAllLines(path));
    lines.RemoveAll(l=>l.StartsWith("Pad=")||l.StartsWith("VJoy="));
    lines.Add("Pad="+pad);lines.Add("VJoy="+id);
    Atomic(path,lines);recoveryPad.Reset();retryVersion++;resetVersion++;
   }catch{pad=oldPad;id=oldId;throw;}
  }
  void DiagnosticsTick(Reading r,double t){
   if(diagnostics==null||diagnostics.IsDisposed||t<redraw)return;
   axisHelp.Text=(r==null?T("Waiting for device status","Ожидание состояния устройств"):L(Hardware.Advice(r.status)))+"\n"+(r!=null&&r.status=="Driver mismatch"?Hardware.versions:T("Find axes marks usable IDs with OK. Park before changing.","Поиск отметит оси меткой OK. Меняйте только на стоянке."));
   var detected=inventory;
   if(r!=null&&(!r.found||PadInventory.Only(detected.mask)<0&&detected.mask!=0))
    axisHelp.Text=detected.Hint(r)+"\nXInput   /   "+detected.Slots+(detected.tools==""?"":"    "+detected.tools);
   else if(r!=null&&r.connected)axisHelp.Text=BindAdvice(r,t)+"\nXInput   /   "+detected.Slots;
   UpdateTest(r,t);
   redraw=t+.15;string[] text=Metrics(r,t);
   if(r!=null&&r.found&&detected.name!=""&&PadInventory.Only(detected.mask)==r.slot)text[0]="XInput "+r.slot+"   /   "+detected.name;
   for(int i=0;i<text.Length;i++)readouts[i].Text="  "+(i==3?text[i]:L(text[i]));
  }
 }
}
