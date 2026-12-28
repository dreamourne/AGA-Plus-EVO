using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
partial class AGA {
 sealed class DeviceOption {
  public readonly int key;
  public readonly string caption;
  public readonly bool busy;
  public DeviceOption(int key,string caption,bool busy=false){this.key=key;this.caption=caption;this.busy=busy;}
  public override string ToString(){return caption;}
 }
 sealed class AxisList {
  public int available,occupied;
  public string error;
  public static AxisList Read(Func<uint,string> check,Func<uint,bool> hasX){
   var result=new AxisList();
   for(uint i=1;i<=16;i++){
    string status=check(i);
    if(status==null)result.available|=1<<(int)i;
    else if(status.StartsWith("Busy")&&hasX(i))result.occupied|=1<<(int)i;
   }
   return result;
  }
  public static AxisList Scan(){
   try{
    var error=Hardware.Driver();
    if(error!=null)return new AxisList{error=error};
    return Read(Devices.CheckDevice,i=>GetVJDAxisExist(i,0x30));
   }catch(Exception){return new AxisList{error="Incompatible vJoy API"};}
  }
  public List<DeviceOption> Outputs(bool advanced){
   var list=new List<DeviceOption>();
   for(int i=1;i<=16;i++){
    bool used=(occupied&(1<<i))!=0,ready=(available&(1<<i))!=0;
    if(advanced||used||ready)list.Add(new DeviceOption(i,"vJoy X #"+i+(used?T("  (busy)","  (занято)"):ready?"":T("  (not found)","  (не найдено)")),used));
   }
   return list;
  }
  public static List<DeviceOption> Inputs(int mask,bool advanced){
   var list=new List<DeviceOption>();
   list.Add(new DeviceOption(-1,T("Auto (recommended)","Авто (рекомендуется)")));
   for(int i=0;i<4;i++){
    bool present=(mask&(1<<i))!=0;
    if(present||advanced)list.Add(new DeviceOption(i,"XInput "+i+(present?"":T("  (offline)","  (нет связи)"))));
   }
   return list;
  }
 }
 partial class PanelForm {
  static string DeviceStatus(string status){
   if((status??"").StartsWith("Busy"))return T("Busy","Занято");
   switch(status){
    case "Missing vJoy x64 DLL":return T("Install vJoy","Установите vJoy");
    case "Driver disabled":return T("Disabled","Отключён");
    case "Driver mismatch":return T("Repair driver","Сбой драйвера");
    case "X axis missing":return T("X axis disabled","Нет оси X");
    case "Device not configured":return T("Not configured","Не настроен");
    default:return T("Unavailable","Недоступно");
   }
  }
  static void Lights(DeviceLight input,DeviceLight output,Reading r,bool fresh){
   bool found=fresh&&r.found,connected=fresh&&r.connected;
   string ok=T("Connected","Подключено"),wait=T("Waiting","Ожидание");
   input.ShowState(found,T("Gamepad","Геймпад"),!fresh?wait:found?ok:T("Not detected","Не найден"),!fresh);
   output.ShowState(connected,"vJoy X #"+id,!fresh?wait:connected?ok:DeviceStatus(r.status),
    !fresh||(r.status??"").StartsWith("Busy")||r.status=="X axis missing"||r.status=="Driver disabled");
  }
  static string PadTitle(PadInventory a,Reading r){
   if(r==null||!r.found)return T("No active XInput controller","Нет активного геймпада XInput");
   return (PadInventory.Only(a.mask)==r.slot&&a.name!=""?a.name:T("Controller","Геймпад"))+"  /  XInput "+r.slot;
  }
  AxisList axes;
  bool advancedDevices,scanningAxes;
  DeviceLight padLamp,axisLamp;
  Label padName,axisName,gameLine,manualNote;
  AxisMeter liveBars;
  Button applySelection,refreshDevices,axisAction,switchView;
  string choiceKey;
  Label quickTitle,deviceTitle;
  static string JoyAdvice(string status){
   if((status??"").StartsWith("Busy: AGAPlus",StringComparison.OrdinalIgnoreCase))
    return T("Another AGA Plus is using vJoy. Exit the other copy from the tray.","Ось занята другой копией AGA Plus. Закройте её через трей.");
   if(status=="X axis missing")return T("Open Configure vJoy, select device #","В Configure vJoy выберите устройство №")+id+
     T(" and enable X under Axes."," и включите X в разделе Axes.");
   if(status=="Missing vJoy x64 DLL")return T("Click Install vJoy to install or repair the x64 driver.","Нажмите «Установить vJoy» для установки или восстановления драйвера x64.");
   return L(Hardware.Advice(status??"Starting"));
  }
  Control[] basicControls,detailControls;
  static DeviceOption Pick(ComboBox box){var item=box.SelectedItem as DeviceOption;return item!=null&&item.key!=-2?item:null;}
  static void FillChoices(ComboBox box,List<DeviceOption> choices,int preferred){
   box.BeginUpdate();
   try{
    box.Items.Clear();int selected=-1;
    foreach(var c in choices){int index=box.Items.Add(c);if(c.key==preferred)selected=index;}
    if(selected<0&&choices.Count>0){
     box.Items.Insert(0,new DeviceOption(-2,T("Choose device…","Выберите устройство…")));
     selected=0;
    }
    box.SelectedIndex=selected;
   }finally{box.EndUpdate();}
  }
  void ShowChoices(int mask,bool reset){
   if(padSelect.DroppedDown||joySelect.DroppedDown)return;
   string key=mask+"/"+axes.available+"/"+axes.occupied+"/"+advancedDevices+"/"+pad+"/"+id;
   if(!reset&&key==choiceKey)return;
   var beforePad=Pick(padSelect);var beforeJoy=Pick(joySelect);
   bool all=advancedDevices;
   var pads=AxisList.Inputs(mask,all);var joys=axes.Outputs(all);
   bool showPad=all||pads.Count>2||(pad>=0&&(mask&(1<<pad))==0&&mask!=0);
   bool showJoy=all||joys.Count>1||(joys.Count==1&&joys[0].key!=id);
   FillChoices(padSelect,pads,reset||beforePad==null?pad:beforePad.key);
   FillChoices(joySelect,joys,reset||beforeJoy==null?(int)id:beforeJoy.key);
   padSelect.Visible=showPad;joySelect.Visible=showJoy;
   padSelect.Top=joySelect.Top=all?469:142;
   applySelection.Visible=showPad||showJoy;
   applySelection.Top=all?512:178;
   bool choose=showPad||showJoy;
   quickTitle.Visible=!all&&!choose;
   axisHelp.Top=choose?221:185;axisHelp.Height=choose?58:76;
   choiceKey=key;SelectionState();
  }
  void SelectionState(){
   var p=Pick(padSelect);var j=Pick(joySelect);
   bool changePad=p!=null&&p.key!=pad,changeJoy=j!=null&&j.key!=id;
   applySelection.Enabled=(changePad||changeJoy)&&(!changeJoy||!j.busy);redraw=0;
  }
  void RefreshDevices(){
   if(scanningAxes||!Stopped()||sweep.Busy||calibration.armed||watch.Elapsed.TotalSeconds-bind<9)return;
   scanAt=0;
   var owner=diagnostics;
   scanningAxes=true;refreshDevices.Enabled=false;
   System.Threading.ThreadPool.QueueUserWorkItem(delegate{
    var result=AxisList.Scan();
    try{owner.BeginInvoke(new Action(delegate{
     if(owner!=diagnostics||owner.IsDisposed)return;
     axes=result;scanningAxes=false;refreshDevices.Enabled=true;redraw=0;
    }));}catch(InvalidOperationException){}
   });
  }
  void SwitchDetail(bool all){
   advancedDevices=all;
   deviceTitle.Text=all?T("Advanced diagnostics","Расширенная диагностика"):T("Device check","Проверка устройств");
   foreach(var c in basicControls)c.Visible=!all;
   foreach(var c in detailControls)c.Visible=all;
   switchView.Text=all?T("Back to devices","Назад к устройствам"):T("Advanced diagnostics","Расширенная диагностика");
   ShowChoices(inventory.mask,true);redraw=0;
  }
  void OpenDiagnostics(){
   if(diagnostics!=null&&!diagnostics.IsDisposed){diagnostics.Activate();return;}
   var f=diagnostics=Dialog(570,650);
   f.Text=Build+"   /   "+L("Diagnostics");f.StartPosition=FormStartPosition.CenterParent;
   axes=new AxisList();scanningAxes=false;choiceKey=null;
   var title=deviceTitle=Line(f,15,31,true);title.Width=290;title.Font=new Font("Segoe UI",18,FontStyle.Bold,GraphicsUnit.Pixel);

   DiagnosticButton(f,T("Setup wizard","Мастер настройки"),340,10,206,delegate{f.Close();OpenSetup();});
   padLamp=new DeviceLight{Bounds=new Rectangle(24,60,253,38)};
   axisLamp=new DeviceLight{Bounds=new Rectangle(288,60,258,38)};
   padName=Line(f,105,30,false);padName.Width=253;padName.AutoEllipsis=true;
   axisName=Line(f,105,30,false);axisName.Left=288;axisName.Width=258;axisName.AutoEllipsis=true;
   padSelect=new ComboBox{BackColor=surface,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Left=24,Width=253,DropDownStyle=ComboBoxStyle.DropDownList};
   joySelect=new ComboBox{BackColor=surface,ForeColor=Color.White,FlatStyle=FlatStyle.Flat,Left=288,Width=258,DropDownStyle=ComboBoxStyle.DropDownList};
   applySelection=DiagnosticButton(f,"Apply devices",288,178,258,ApplyDevices);
   padSelect.SelectionChangeCommitted+=delegate{SelectionState();};
   joySelect.SelectionChangeCommitted+=delegate{SelectionState();};
   axisHelp=Line(f,151,94,false);axisHelp.Width=522;axisHelp.ForeColor=muted;
   quickTitle=Line(f,149,26,true);quickTitle.Width=522;
   liveBars=new AxisMeter{Bounds=new Rectangle(24,280,522,108)};
   f.Controls.AddRange(new Control[]{padLamp,axisLamp,padSelect,joySelect,liveBars});
   gameLine=Line(f,401,29,false);gameLine.Width=522;gameLine.AutoEllipsis=true;
   var padHelp=DiagnosticButton(f,T("Gamepad help","О геймпаде"),24,441,160,PadHelp);
   axisAction=DiagnosticButton(f,T("vJoy setup","Настройка vJoy"),192,441,170,delegate{
    using(var help=VJoyGuide())help.ShowDialog(f);
   });
   var retry=DiagnosticButton(f,"Reconnect vJoy",370,441,176,delegate{
    if(!Stopped()||sweep.Busy||calibration.armed||watch.Elapsed.TotalSeconds-bind<9)return;
    CancelAction("Manual reconnect");retryVersion++;RefreshDevices();
   });
   AddMotorTest(f);
   testLabel.SetBounds(24,486,202,53);testButton.SetBounds(231,493,156,34);triggerButton.SetBounds(395,493,151,34);
   basicControls=new Control[]{quickTitle,padLamp,axisLamp,padName,axisName,axisHelp,liveBars,gameLine,padHelp,axisAction,retry,testLabel,testButton,triggerButton};
   var details=new List<Control>();
   var names=Names();readouts=new Label[names.Length];
   for(int i=0;i<names.Length;i++){
    int y=55+27*i;
    var name=Line(f,y,25,false);name.Width=160;name.Text=L(names[i]);name.ForeColor=muted;
    name.TextAlign=ContentAlignment.MiddleLeft;
    var val=readouts[i]=Line(f,y,25,false);val.SetBounds(185,y,361,25);val.BackColor=surface;val.AutoEllipsis=true;val.TextAlign=ContentAlignment.MiddleLeft;
    details.Add(name);details.Add(val);
   }
   manualNote=Line(f,388,46,false);manualNote.Width=522;manualNote.ForeColor=muted;
   manualNote.Text=T("Manual override shows all possible slots and IDs, including missing devices. Timing covers AGA Plus only.",
    "Ручной выбор показывает все возможные слоты и ID, включая отсутствующие устройства. Время измерено только для AGA Plus.");
   details.Add(manualNote);
   var inLabel=Line(f,440,25,true);inLabel.Width=253;inLabel.Text=T("Gamepad input","Вход геймпада");
   var outLabel=Line(f,440,25,true);outLabel.Left=288;outLabel.Width=258;outLabel.Text=T("Virtual steering output","Выход руля vJoy");
   details.Add(inLabel);details.Add(outLabel);detailControls=details.ToArray();
   refreshDevices=DiagnosticButton(f,T("Refresh devices","Обновить устройства"),24,558,253,RefreshDevices);
   DiagnosticButton(f,"Preview report…",288,558,258,PreviewReport);
   switchView=DiagnosticButton(f,"",24,601,522,delegate{SwitchDetail(!advancedDevices);});
   SwitchDetail(false);
   var reading=pump==null?null:pump.latest;
   double now=watch.Elapsed.TotalSeconds;
   DiagnosticsTick(reading,now);f.Show(this);
   // Use the existing UI clock while the dialog is open. Never poll the pad from the meters.
   EventHandler sample=delegate{
    if(advancedDevices||f.IsDisposed||pump==null)return;
    var latest=pump.latest;
    bool live=latest!=null&&watch.Elapsed.TotalSeconds-latest.time<.12;
    liveBars.UpdateValues(latest,live&&latest.found,live&&latest.connected,id);
   };
   if(timer!=null){timer.Tick+=sample;f.FormClosed+=delegate{timer.Tick-=sample;};}
   if(reading!=null&&!DriveInProgress(reading)&&now-bind>=9)RefreshDevices();
  }
  void DiagnosticsTick(Reading r,double t){
   if(diagnostics==null||diagnostics.IsDisposed)return;
   bool fresh=r!=null&&t-r.time<.12;
   bool found=fresh&&r.found,connected=fresh&&r.connected;
   if(!advancedDevices&&t>=redraw)liveBars.UpdateValues(r,found,connected,id);
   if(t<redraw)return;
   redraw=t+.15;
   var a=inventory;
   if(connected){axes.available|=1<<(int)id;axes.occupied&=~(1<<(int)id);}
   else if(fresh){
    int bit=1<<(int)id;
    if((r.status??"").StartsWith("Busy")){
     if((axes.available&bit)!=0)axes.occupied|=bit;
     axes.available&=~bit;
    }else if(r.status=="Device not configured"||r.status=="X axis missing"){
     axes.available&=~bit;axes.occupied&=~bit;
    }
   }
   ShowChoices(a.mask,false);
   Lights(padLamp,axisLamp,r,fresh);
   padName.Text=!fresh?T("Checking input…","Проверяем вход…"):PadTitle(a,r);
   axisName.Text=T("Virtual steering output","Виртуальная ось руля");
   gameLine.ForeColor=fresh&&r.online?hot:muted;
   gameLine.Text=fresh&&r.online?"EVO   /   "+(calibration.model.Length==0?L("Live"):calibration.model):
    T("EVO offline   /   You can test steering before launching EVO.","EVO не в сети   /   Проверить руль можно до запуска игры.");
   quickTitle.Text=!fresh?T("Checking connections","Проверяем подключение"):
    !found?T("Connect a gamepad","Подключите геймпад"):!connected?T("Check vJoy setup","Проверьте настройку vJoy"):
    T("Test your steering","Проверьте управление");
   string hint=!fresh?T("Waiting for fresh device data.","Ожидание данных устройств."):
    !found?a.Hint(r):!connected?JoyAdvice(r.status):
    T("Move the left stick. The first bar shows your input. The second shows the steering command sent to vJoy.",
      "Отклоните левый стик. Первая полоса показывает ваш ввод, вторая — команду руля, отправленную в vJoy.");
   if(fresh&&!found&&!connected)hint+="\n"+JoyAdvice(r.status);
   if(fresh&&found&&connected&&!applySelection.Visible)
    hint+="\n"+T("No device selection needed. Use Setup wizard to bind in EVO.","Выбор устройств не нужен. Для привязки в EVO откройте мастер.");
   if(!advancedDevices&&applySelection.Visible){
    if(Pick(joySelect)!=null&&Pick(joySelect).busy)hint=T("This vJoy axis is in use. Close the other app or select another axis.","Ось vJoy занята. Закройте другую программу или выберите другую ось.");
    else if(applySelection.Enabled)hint=T("Park and click Apply devices to use your selection.","Остановитесь и нажмите «Применить» для смены устройств.");
    else if((joySelect.Visible&&Pick(joySelect)==null)||(padSelect.Visible&&Pick(padSelect)==null))
     hint=T("Select a detected device, then click Apply devices while parked.","Выберите устройство и на стоянке нажмите «Применить».");
   }
   if(axes.error!=null&&!connected&&!fresh)hint=L(Hardware.Advice(axes.error));
   if(!advancedDevices&&applySelection.Visible&&fresh&&found&&connected&&!applySelection.Enabled&&
      (!joySelect.Visible||Pick(joySelect)!=null&&!Pick(joySelect).busy)&&(!padSelect.Visible||Pick(padSelect)!=null))
    hint=T("Choose the controller or steering axis you want to use. The bars show the active devices until you apply changes.",
     "Выберите геймпад или ось руля. До нажатия «Применить» полосы показывают сигнал текущих устройств.");
   if(fresh&&!found&&a.mask==0&&!a.hiddenDriver&&a.tools==""&&!applySelection.Visible)
    hint=T("Try USB. Open Gamepad help for Xbox or PS4/PS5 setup.","Попробуйте USB. Для Xbox и PS4/PS5 нажмите «О геймпаде».")+(connected?"":"\n"+JoyAdvice(r.status));
   axisAction.Text=fresh&&r.status=="Missing vJoy x64 DLL"?T("Install vJoy","Установить vJoy"):T("vJoy setup","Настройка vJoy");
   axisHelp.Text=hint;
   UpdateTest(r,t);
   string[] text=Metrics(r,t);
   if(found)text[0]=PadTitle(a,r);
   if(!english){
    text[2]=text[2].Replace("Offline / filter only","Нет связи / фильтр").Replace("Offline / direct","Нет связи / прямой ввод");
    text[10]=text[10].Replace("Range requested","Запрошен замер диапазона");
   }
   for(int i=0;i<text.Length;i++)readouts[i].Text="  "+(i==3&&text[i]!="Waiting for car"||i==0&&found?text[i]:L(text[i]));
  }
 }
}
