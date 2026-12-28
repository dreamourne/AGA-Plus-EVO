using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
partial class AGA {
 partial class PanelForm {
  Form setup;
  sealed class DeviceLight:Control {
   public bool Online {get;private set;}
   public DeviceLight(){DoubleBuffered=true;BackColor=surface;TabStop=false;AccessibleRole=AccessibleRole.StaticText;}
   public void ShowState(bool online,string label,string status){
    string caption=label+"   /   "+status;
    if(Online==online&&Text==caption)return;
    Online=online;Text=caption;AccessibleName=caption;Invalidate();
   }
   protected override void OnPaint(PaintEventArgs e){
    var g=e.Graphics;
    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    Color c=Online?Color.FromArgb(87,225,152):Color.FromArgb(255,111,112);
    using(var ring=new SolidBrush(Color.FromArgb(45,c)))
    using(var dot=new SolidBrush(c)){
     g.FillEllipse(ring,10,9,20,20);g.FillEllipse(dot,14,13,12,12);
    }
    TextRenderer.DrawText(g,Text,Font,new Rectangle(38,0,Width-42,Height),Color.WhiteSmoke,
     TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
   }
  }
  sealed class StepButton:Button {
   protected override void OnPaint(PaintEventArgs e){
    if(Enabled){base.OnPaint(e);return;}
    e.Graphics.Clear(surface);
    ControlPaint.DrawBorder(e.Graphics,ClientRectangle,edge,ButtonBorderStyle.Solid);
    TextRenderer.DrawText(e.Graphics,Text,Font,ClientRectangle,Color.FromArgb(169,183,193),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
   }
  }
  static Button WizardButton(Form f,int x,int y,int w,Action click){
   var b=new StepButton{Bounds=new Rectangle(x,y,w,35),FlatStyle=FlatStyle.Flat,BackColor=surface,ForeColor=Color.White,Cursor=Cursors.Hand};
   b.FlatAppearance.BorderColor=edge;b.Click+=delegate{click();};f.Controls.Add(b);return b;
  }
  public void OpenSetup(){
   if(setup!=null&&!setup.IsDisposed){setup.Activate();return;}
   setup=BuildSetup();setup.Show(this);
  }
  string BindAdvice(Reading r,double t){
   if(t-bind<9)return T("Switch to EVO and click Steering. Keep hands off the pad.","В EVO нажмите назначение руля. Не трогайте геймпад.")+"   "+Math.Ceiling(9-t+bind)+" s";
   if(r==null||t-r.time>.12)return T("Waiting for fresh device data.","Ожидание данных устройств.");
   if(!r.found)return inventory.Hint(r);
   if(!r.connected)return L(Hardware.Advice(r.status));
   if(!enable.Checked)return T("Turn on Assist first.","Сначала включите ассистент.");
   if(r.online||scene!=Page.Settings||sweep.Busy)return T("Open EVO control settings from the main menu, outside a drive.","Откройте управление из главного меню EVO вне заезда.");
   if(!PadRecovery.Neutral(r.state))return T("Centre the stick and release the triggers and buttons.","Отпустите стик, курки и кнопки.");
   return T("Ready for assignment. Check the result inside EVO.","Можно назначать ось. Проверьте результат в EVO.");
  }
  Form BuildSetup(Func<Reading> preview=null){
   var f=Dialog(570,585);
   f.StartPosition=FormStartPosition.CenterParent;
   var step=Line(f,18,26,true);step.Width=380;
   var header=Line(f,56,39,false);header.Width=520;
   header.Font=new Font("Segoe UI",22,FontStyle.Bold,GraphicsUnit.Pixel);
   var desc=Line(f,104,90,false);desc.Width=522;
   var state=Line(f,201,62,true);state.Width=522;state.BackColor=surface;
   state.Padding=new Padding(10,7,6,0);state.AutoEllipsis=true;
   var tip=Line(f,275,76,false);tip.Width=522;
   var tick=new Timer{Interval=65};
   int page=0;
   var test=new SteeringCheck();
   var meters=new AxisMeter{Bounds=new Rectangle(24,154,522,108)};
   f.Controls.Add(meters);
   Action refresh=null;
   var language=WizardButton(f,420,12,126,delegate{ChangeLanguage(!english);refresh();});
   var action=WizardButton(f,24,355,253,delegate{
    if(page==0){OpenPage(Path.Combine(Environment.SystemDirectory,"joy.cpl"));return;}
    if(page==1){using(var help=VJoyGuide())help.ShowDialog(f);return;}
    if(page==2){if(!enable.Checked)enable.Checked=true;else OpenPage(Path.Combine(Environment.SystemDirectory,"joy.cpl"));return;}
    if(page==3){
     if(watch.Elapsed.TotalSeconds-bind<9){CancelAction("Binding cancelled");return;}
     var live=pump==null?null:pump.latest;
     if(test.Ready&&binding.Enabled&&live!=null&&live.connected&&live.found&&!live.online&&watch.Elapsed.TotalSeconds-live.time<.12&&PadRecovery.Neutral(live.state))BindClick();
     return;
    }
    if(page==4&&!DriveInProgress(pump==null?null:pump.latest)&&watch.Elapsed.TotalSeconds-bind>=9){autoCal.Checked=!autoCal.Checked;refresh();}
   });
   var devices=WizardButton(f,288,355,258,delegate{OpenDiagnostics();});
   bool playing=false;
   var video=WizardButton(f,24,401,253,delegate{
    playing=true;
    try{using(var guide=SetupMovie())guide.ShowDialog(f);}
    finally{playing=false;if(!f.IsDisposed)refresh();}
   });
   var later=WizardButton(f,288,401,258,delegate{f.Close();});
   var back=WizardButton(f,24,478,154,delegate{if(page>0)page--;refresh();});
   var next=WizardButton(f,191,478,355,delegate{
    if(page==2&&!test.Ready)return;
    if(page<4){page++;refresh();return;}
    Attempt(delegate{AtomicText(root+"Welcome.rc2","1");f.Close();});
   });
   next.BackColor=hot;next.ForeColor=ink;
   foreach(Control c in f.Controls)if(c.Top>=56)c.Top+=50;
   var inputLight=new DeviceLight{Name="InputLight",Bounds=new Rectangle(24,56,253,38)};
   var outputLight=new DeviceLight{Name="OutputLight",Bounds=new Rectangle(288,56,258,38)};
   f.Controls.AddRange(new Control[]{inputLight,outputLight});
   refresh=delegate{
    var r=preview!=null?preview():pump==null?null:pump.latest;double t=watch.Elapsed.TotalSeconds;
    bool fresh=r!=null&&t-r.time<.12,found=fresh&&r.found,connected=fresh&&r.connected;
    string pending=T("No data","Нет данных"),okText=T("Connected","Подключено");
    inputLight.ShowState(found,found?"XInput "+r.slot:"XInput",!fresh?pending:found?okText:T("No controller","Нет геймпада"));
    outputLight.ShowState(connected,"vJoy X #"+id,!fresh?pending:connected?okText:
     (r.status??"").StartsWith("Busy")?T("Busy","Занято"):
     r.status=="Missing vJoy x64 DLL"?T("DLL missing","Нет DLL"):T("Unavailable","Недоступно"));
    bool busy=t-bind<9;
    var a=inventory;
    test.Observe(r,id,retryVersion,t,enable.Checked,page==2&&!busy&&!sweep.Busy);
    if(playing)return;
    meters.Visible=page==2;state.Visible=page!=2;desc.Height=page==2?49:90;
    f.Text=T("First Setup Wizard","Мастер настройки")+"   /   "+Build;
    step.Text="AGA PLUS    /    "+T("FIRST SETUP","НАСТРОЙКА")+"    /    0"+(page+1)+"   /   05";
    language.Text=english?"Русский":"English";
    devices.Text=T("Diagnostics","Диагностика");video.Text=T("Watch setup tutorial","Смотреть инструкцию");
    later.Text=T("Continue later","Продолжить позже");back.Text=T("Back","Назад");
    back.Enabled=page>0&&!busy;if(page!=2)next.Enabled=!busy;
    if(page==3)next.Text=T("Next","Далее");if(page==4)next.Text=T("Finish setup","Завершить настройку");
    if(page<2)action.Enabled=true;
    tip.Height=76;
    if(page==0){
     header.Text=T("Connect your gamepad","Подключите геймпад");
     desc.Text=T("Connect one Xbox controller. Move the left stick and watch the percentage below. For DualShock 4 or DualSense, use a single mapper that exposes an Xbox controller. Windows can see a device even when XInput cannot.","Подключите один геймпад Xbox. Отклоните левый стик и проверьте процент ниже. Для DualShock 4 или DualSense нужен один эмулятор Xbox. Если Windows видит устройство, это ещё не гарантирует доступ через XInput.");
     state.Text=(found?"XInput "+r.slot+"    /    "+r.raw.ToString("0%")+"    "+a.name:T("Waiting for gamepad","Ожидание геймпада"))+"\n"+T("Detected slots","Найдены слоты")+"    /    "+a.Slots;
     tip.Text=a.Hint(r)+(a.tools==""?"":"\n"+T("Running","Запущены")+"    /    "+a.tools);
     action.Text=T("Windows controllers","Геймпады Windows");
    }else if(page==1){
     header.Text=T("Set up vJoy","Настройте vJoy");
     desc.Text=T("Green vJoy X means you can continue. If missing, open the guide below. In Configure vJoy, check Enable vJoy at the bottom left, choose device 1 and check X under Axes. Click Apply if available.","Если vJoy X зелёная, нажмите «Далее». Если драйвера нет, откройте инструкцию ниже. В Configure vJoy проверьте Enable vJoy внизу слева, выберите устройство 1 и отметьте X в Axes. Нажмите Apply, если доступно.");
     state.Text="vJoy X #"+id+"    /    "+(fresh?L(r.status):T("Checking…","Проверка…"))+"\n"+Hardware.versions;
     tip.Text=fresh&&r.status!=null&&r.status.StartsWith("Busy: AGAPlus",StringComparison.OrdinalIgnoreCase)?T("Another AGA Plus has this axis. Exit it from the tray. This copy retries automatically.","Ось занята другой AGA Plus. Закройте её через трей. Подключение повторится автоматически."):connected?T("No changes needed. XInput 0 and vJoy #1 are a valid pair.","Ничего менять не нужно. XInput 0 и vJoy №1 могут работать вместе."):L(Hardware.Advice(fresh?r.status:""));
     action.Text=T("Install and configure vJoy","Установка и настройка vJoy");
    }else if(page==2){
     meters.UpdateValues(r,found,connected,id);
     desc.Text=T("Move the left stick both ways, then release it. Both bars should follow. The lower bar shows what AGA sends to vJoy.","Отклоните левый стик в обе стороны и отпустите. Нижняя полоса показывает команду AGA для vJoy.");
     header.Text=test.Ready?T("Ready to bind","Можно назначать руль"):T("Test steering output","Проверка руля");
     tip.Text=T("Left","Влево")+"   "+(test.left?"OK":"—")+"       "+T("Right","Вправо")+"   "+(test.right?"OK":"—")+"       "+T("Centre","Центр")+"   "+(test.centred?"OK":"—")+"\n"+
      (!found?a.Hint(r):!connected?L(Hardware.Advice(r.status)):!enable.Checked?T("Enable Assist below.","Включите ассистент ниже."):r.online?T("Return to the main menu.","Вернитесь в главное меню."):test.Ready?T("Both devices passed. Next, bind vJoy X in EVO.","Оба устройства проверены. Назначьте vJoy X в EVO."):T("Move past 20% on both sides. Release the stick and triggers.","Отклоните стик более чем на 20% в обе стороны. Отпустите стик и курки."));
     next.Enabled=test.Ready&&!busy&&found&&connected&&!r.online;
     next.Text=test.Ready?T("Continue to Wheel binding","К привязке Wheel"):T("Waiting for steering test","Ожидание проверки");
     action.Text=enable.Checked?T("Check in Windows","Проверить в Windows"):T("Enable Assist","Включить ассистент");action.Enabled=!DriveInProgress(r);
    }else if(page==3){
     header.Text=T("Bind steering in EVO","Назначьте руль в EVO");
     desc.Text=T("From the main menu, open Controls. Under Gamepad, clear only Steering / L Stick with X. Open Wheel. Click Bind steering axis here and confirm. Within 8 seconds switch back to EVO and click Steering. Do not touch the pad. The virtual axis moves for one second.","В управлении из главного меню откройте Gamepad. Уберите крестиком только Steering / L Stick. Откройте Wheel. Здесь нажмите «Привязать ось руля» и подтвердите. За 8 секунд вернитесь в EVO и нажмите Steering. Не трогайте геймпад. Ось отклонится на секунду.");
     state.Text="EVO   /   "+PageName()+"\n"+"vJoy X #"+id+"   /   "+(connected?L("Connected"):L("Waiting"));
     tip.Text=test.Ready?BindAdvice(r,t):T("Devices changed. Go back and repeat the steering test.","Устройства изменились. Вернитесь и повторите проверку руля.");
     action.Text=busy?L("Cancel binding"):L("Bind steering axis");
     action.Enabled=busy||test.Ready&&binding.Enabled&&found&&connected&&PadRecovery.Neutral(r.state);
    }else{
     header.Text=T("First drive","Первый заезд");
     desc.Text=!autoCal.Checked?T("Check the steering direction and centre before driving. To measure a new car automatically, enable Auto Calibration before pressing Drive.","Перед стартом проверьте обе стороны и центр. Для автоматического замера на новой машине включите автокалибровку до нажатия Drive."):T("With a new car, press Drive and keep EVO focused. Stay parked and release all controls for about five seconds. The wheel turns right and returns. Brake to cancel. A saved car may skip this step. Check left, right and centre before driving.","На новой машине нажмите Drive и оставьте EVO активной. Стойте на месте и не трогайте управление около пяти секунд. Руль повернётся вправо и вернётся. Тормоз отменяет замер. Проверьте обе стороны и центр перед стартом.");
     state.Text=L("Auto Calibration")+"   /   "+(autoCal.Checked?T("On","Вкл."):T("Off","Выкл."))+"\n"+(calibration.degrees>0?calibration.degrees.ToString("0.0")+"°   /   "+car:T("Waiting for a calibrated car","Ожидание замера"));
     tip.Text=autoCal.Checked?T("Auto Calibration is on by default. You can turn it off in Settings.","Автокалибровка включена по умолчанию. Отключить её можно в настройках."):T("Automatic calibration is off. Your choice is saved.","Автокалибровка выключена. Ваш выбор сохранён.");
     action.Text=autoCal.Checked?T("Turn off Auto Calibration","Отключить автокалибровку"):T("Enable Auto Calibration","Включить автокалибровку");action.Enabled=!DriveInProgress(r)&&!busy;
    }
    if(page==0||page==1){
     bool ok=page==0?found:connected;
     next.Text=ok?T("Next","Далее"):T("Continue without check","Продолжить без проверки");
    }
   };
   next.Name="NextStep";back.Name="PreviousStep";language.Name="Language";action.Name="StepAction";
   if(preview!=null)f.Tag=refresh;
   tick.Tick+=delegate{refresh();};f.Shown+=delegate{refresh();tick.Start();};f.Disposed+=delegate{tick.Dispose();};
   refresh();return f;
  }
  bool DriveInProgress(Reading r){return scene==Page.Drive||scene==Page.Loading||sweep.Busy||calibration.armed||r!=null&&r.online;}
 }
}
