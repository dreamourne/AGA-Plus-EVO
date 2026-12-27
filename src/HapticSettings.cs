using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
partial class AGA {
 partial class PanelForm {
  readonly int[] gains={100,100,100,40,0,30,80,60};
  SoftButton mixer;
  Button effectButton,testButton,triggerButton;
  Label testLabel;
  void ConfigureEffects(){feedback.Configure(power.Value,new Effects(gains));}
  void BuildEffects(){
   string file=root+"Vibration.ini";
   if(File.Exists(file)){
    var a=File.ReadAllLines(file);
    if(IsConfig("Vibration.ini",a))
     for(int i=0;i<6;i++)gains[i]=int.Parse(a[i]);
   }
   file=root+"Triggers.ini";
   if(File.Exists(file)){var a=File.ReadAllLines(file);if(IsConfig("Triggers.ini",a)){gains[6]=int.Parse(a[0]);gains[7]=int.Parse(a[1]);}}
   effectButton=Btn(preferences,"",22,484,350,ShowEffects);
   effectButton.Height=32;
   power.ValueChanged+=delegate{ConfigureEffects();};
   ConfigureEffects();
  }
  void ShowEffects(){
   using(var f=EffectDialog())f.ShowDialog(preferences);
  }
  Form EffectDialog(){
   Form f=Dialog(510,620);
   f.Text=T("Advanced vibration","Настройка вибрации");
   Line(f,12,32,true).Text=T("Vibration effects","Эффекты вибрации");
   Line(f,43,42,false).Text=T("The main slider scales all effects. Set an effect to 0% to mute it.",
    "Общий ползунок меняет силу всех эффектов. Чтобы отключить отдельный эффект, выберите 0%.");
   string[] names=english?new[]{"Grip feedback","ABS feedback","Kerb feedback","Gear shift","Engine vibration","Road texture","Brake trigger (LT)","Throttle trigger (RT)"}:
    new[]{"Сцепление шин","Работа ABS","Поребрики","Смена передачи","Двигатель","Неровности","Тормоз (LT)","Газ (RT)"};
   string[] tips={
    "Слева — занос и пробуксовка. Справа — снос передних колёс и скольжение при торможении.|Left for rear slides and wheelspin. Right for front washout and braking slip.",
    "Пульсация при срабатывании ABS.|Pulses when ABS intervenes.",
    "Короткие удары при наезде на поребрик.|Short impacts from kerb telemetry.",
    "Короткий толчок при смене передачи на ходу.|A brief kick when changing forward gears.",
    "Фоновая вибрация по оборотам и импульсы около отсечки. По умолчанию выключена.|RPM-based vibration and pulses near redline. Off by default.",
    "Короткие толчки на крупных неровностях. Мелкая дрожь отфильтрована.|Short impacts on larger bumps. Continuous road noise is filtered out.",
    "Левый курок пульсирует при ABS и усиливает отдачу при блокировке. Нужен совместимый геймпад.|Left trigger pulses with ABS and builds up near lock. Requires trigger motors.",
    "Правый курок передаёт пробуксовку под газом и импульсы TC. Нужен совместимый геймпад.|Right trigger signals wheelspin under throttle and TC intervention. Requires trigger motors."};
   Line(f,388,24,true).Text=T("Trigger vibration   /   Experimental","Вибрация курков   /   Экспериментально");
   Line(f,412,40,false).Text=T("LT and RT may work in Diagnostics but stay silent in EVO. Set both to 0% to use only the grip motors.",
    "Курки могут работать в диагностике, но молчать в заезде. Поставьте оба на 0%, чтобы оставить вибрацию рукояток.");
   var edits=(int[])gains.Clone();var levels=new Level[9];
   for(int j=0;j<9;j++){
    int i=j,y=i==8?90:133+i*43+(i>=6?64:0);
    string title=i==8?T("Master strength","Общая сила"):names[i];
    string tip=i==8?"Масштабирует все эффекты. 0% выключает моторы.|Scales all effects. 0% silences both motors.":tips[i];
    int initial=i==8?power.Value:edits[i];
    var name=Line(f,y,30,false);name.SetBounds(24,y,166,30);name.Text=title;name.TextAlign=ContentAlignment.MiddleLeft;
    var value=Line(f,y,30,true);value.SetBounds(425,y,60,30);value.TextAlign=ContentAlignment.MiddleRight;
    var scale=levels[i]=new Level{Bounds=new Rectangle(190,y,229,30),Maximum=100,Value=initial,AccessibleName=title};
    f.Controls.Add(scale);Explain(scale,tip);Explain(name,tip);value.Text=initial+"%";
    scale.ValueChanged+=delegate{if(i<8)edits[i]=scale.Value;value.Text=scale.Value+"%";};
   }
   ActionButton(f,24,561,143,delegate{
    levels[8].Value=100;levels[6].Value=80;levels[7].Value=60;var defaults=Defaults["Vibration.ini"].Split(' ');
    for(int i=0;i<6;i++)levels[i].Value=int.Parse(defaults[i]);
   }).Text=T("Defaults","По умолчанию");
   ActionButton(f,182,561,143,f.Close).Text=T("Cancel","Отмена");
   ActionButton(f,340,561,145,delegate{Attempt(delegate{
    Atomic(root+"Triggers.ini",edits.Skip(6).Select(x=>x.ToString()));
    Atomic(root+"Vibration.ini",edits.Take(6).Select(x=>x.ToString()));
    Array.Copy(edits,gains,8);power.Value=levels[8].Value;ConfigureEffects();f.Close();
   });}).Text=T("Save","Сохранить");
   return f;
  }
  void AddMotorTest(Form f){
   testLabel=new Label{Bounds=new Rectangle(20,605,210,44),ForeColor=hot,TextAlign=ContentAlignment.MiddleLeft};
   f.Controls.Add(testLabel);
   testButton=DiagnosticButton(f,T("Test vibration","Тест вибрации"),233,609,145,delegate{
    if(feedback.Testing){feedback.CancelTest();return;}
    Reading r=pump==null?null:pump.latest;double t=watch.Elapsed.TotalSeconds;
    if(!CanTest(r,t))return;
    feedback.Test(r.slot,t);redraw=0;
   });
   triggerButton=DiagnosticButton(f,T("Test LT / RT","Тест LT / RT"),386,609,142,delegate{
    if(feedback.Testing){feedback.CancelTest();return;}
    Reading r=pump==null?null:pump.latest;double t=watch.Elapsed.TotalSeconds;
    if(!CanTest(r,t)||feedback.TriggerStatus!=1)return;
    feedback.Test(r.slot,t,true);redraw=0;
   });
   Explain(triggerButton,"На месте проверяет только курки при 80% даже при нулевой общей силе. Экспериментально. В заезде курки могут не вибрировать.|Park first. Tests triggers alone at 80% even when muted. Experimental. Triggers may stay silent in EVO.");
   Explain(testButton,"На стоянке проверяет левый мотор, правый и оба при 80% независимо от общей настройки. Нажмите ещё раз для отмены.|While parked, test left, right and both at 80% regardless of master level. Click again to stop.");
   f.FormClosed+=delegate{feedback.CancelTest();};
  }
  bool CanTest(Reading r,double t){
   return r!=null&&r.found&&r.slot>=0&&t-r.time<.12&&!sweep.Busy&&!calibration.armed&&t-bind>=9&&
    (r.online?r.feed.speed<=.15:scene!=Page.Drive);
  }
  void UpdateTest(Reading r,double t){
   if(testButton==null||testButton.IsDisposed)return;
   int p=feedback.Phase;
   bool testing=feedback.Testing,tr=feedback.TriggerTest;
   triggerButton.Enabled=testing?tr:CanTest(r,t)&&feedback.TriggerStatus==1;
   triggerButton.Text=tr?T("Stop test","Остановить"):T("Test LT / RT","Тест LT / RT");
   testButton.Enabled=testing?!tr:CanTest(r,t);
   testButton.Text=testing&&!tr?T("Stop test","Остановить"):T("Test vibration","Тест вибрации");
   testLabel.Text=p==4?"1 / 3   LT   80%":p==5?"2 / 3   RT   80%":p==6?"3 / 3   LT + RT   80%":p==1?T("1 / 3   Left motor","1 / 3   Левый мотор"):
    p==2?T("2 / 3   Right motor","2 / 3   Правый мотор"):
    p==3?T("3 / 3   Both motors","3 / 3   Оба мотора"):
    r==null||!r.found?T("Connect an XInput pad","Подключите геймпад XInput"):
    feedback.TriggerStatus==2?T("LT/RT: use one pad","LT/RT: нужен один геймпад"):
    !testButton.Enabled&&r.online&&r.feed.speed>5?
     "L "+feedback.lowCommand+"%    R "+feedback.highCommand+"%\nLT "+feedback.ltCommand+"%    RT "+feedback.rtCommand+"%":
    !testButton.Enabled?T("Park before testing","Остановитесь для теста"):
    feedback.TriggerStatus!=1?T("LT/RT unavailable","LT/RT недоступны"):T("Test while parked / 80%","Тест на месте / 80%");
  }
 }
}
