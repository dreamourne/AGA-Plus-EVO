using System;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.IO;


partial class AGA {
 static bool english=true;
 static bool EnglishPreference(){
  string file=root+"Hints.ini";
  return !File.Exists(file)||File.ReadAllText(file).Trim()!="RU";
 }
 static string T(string en,string ru){return english?en:ru;}
 static void OpenPage(string url){
  try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
  catch(Exception ex){MessageBox.Show(ex.Message,Build);}
 }
 static Button ActionButton(Form f,int x,int y,int width,Action click){
  Button b=new Button{Bounds=new Rectangle(x,y,width,35),FlatStyle=FlatStyle.Flat,BackColor=surface,ForeColor=Color.White,Cursor=Cursors.Hand};
  b.FlatAppearance.BorderColor=edge;b.Click+=delegate{click();};f.Controls.Add(b);return b;
 }
 static Form Dialog(int w,int h){
  var f=new Form{Text=Build,Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath),Font=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel),BackColor=ink,ForeColor=Color.White,
   StartPosition=FormStartPosition.CenterScreen,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,AutoScaleMode=AutoScaleMode.None};
  var screen=Screen.PrimaryScreen.WorkingArea;
  f.ClientSize=new Size(Math.Min(w,screen.Width-24),Math.Min(h,screen.Height-48));
  f.AutoScroll=true;f.AutoScrollMinSize=new Size(w,h);return f;
 }
 static Label Line(Form f,int y,int h,bool accent){
  Label l=new Label{Bounds=new Rectangle(24,y,458,h),ForeColor=accent?hot:Color.WhiteSmoke};
  f.Controls.Add(l);return l;
 }
 static bool Welcome(Action<Form> preview=null){
  english=EnglishPreference();
  using(var f=Dialog(506,507)){
   var title=Line(f,17,33,true);title.Width=330;title.Font=new Font("Segoe UI",20,FontStyle.Bold,GraphicsUnit.Pixel);
   var detail=Line(f,65,94,false);var help=Line(f,164,56,true);
   var auto=new Toggle{BackColor=surface,ForeColor=Color.WhiteSmoke,Bounds=new Rectangle(24,268,450,26)};
   f.Controls.AddRange(new Control[]{auto});
   var warning=Line(f,308,94,false);
   var port=new ComboBox{Bounds=new Rectangle(24,224,185,29),DropDownStyle=ComboBoxStyle.DropDownList};
   f.Controls.Add(port);
   Action refresh=null;
   var language=ActionButton(f,360,14,120,delegate{english=!english;refresh();});
   var check=ActionButton(f,221,218,124,delegate{refresh();});
   var install=ActionButton(f,353,218,127,delegate{OpenPage(DriverPage);});
   var start=ActionButton(f,24,448,456,delegate{
    try{
     if(auto.Checked&&MessageBox.Show(f,L("On an uncalibrated car the virtual steering axis will turn fully right and return to centre while stationary. Enable this in both modes?"),Build,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
     var prefs=File.ReadAllLines(root+"Plus.ini");Array.Resize(ref prefs,9);
     prefs[7]=auto.Checked.ToString();prefs[8]="True";
     Atomic(root+"Plus.ini",prefs);AtomicText(root+"Hints.ini",english?"EN":"RU");
     if(port.SelectedItem!=null){
      uint selected=(uint)port.SelectedItem;
      if(selected!=id){
       var lines=new System.Collections.Generic.List<string>(File.ReadAllLines(root+"AGA.ini"));
       lines.RemoveAll(s=>s.StartsWith("VJoy="));lines.Add("VJoy="+selected);Atomic(root+"AGA.ini",lines);id=selected;
      }
     }
     AtomicText(root+"Welcome.rc2","1");f.DialogResult=DialogResult.OK;
    }catch(Exception e){MessageBox.Show(f,e.Message,Build);}
   });
   start.BackColor=hot;start.ForeColor=ink;
   var foot=Line(f,410,32,false);
   port.Format+=delegate(object sender,ListControlConvertEventArgs e){e.Value="vJoy X #"+e.ListItem;};
   port.FormattingEnabled=true;
   refresh=delegate{
    title.Text=T("Welcome to AGA Plus","Первый запуск AGA Plus");
    language.Text=english?"Русский":"English";
    string issue=preview==null?Hardware.Scan():"Missing vJoy x64 DLL";string input="";
    try{if(preview==null)for(int i=0;i<4;i++){State state;if(XInputGetState((uint)i,out state)==0)input+="  "+i;}}catch(DllNotFoundException){}
    var selected=port.SelectedItem??id;
    port.Items.Clear();
    foreach(var s in Hardware.slots.Split(',')){uint n;if(uint.TryParse(s,out n))port.Items.Add(n);}
    if(port.Items.Contains(selected))port.SelectedItem=selected;
    else if(port.Items.Count>0)port.SelectedIndex=0;
    port.Enabled=port.Items.Count>0;
    if(issue==null&&port.Items.Count==0)issue=Devices.CheckDevice(id);
    bool game=false;
    if(preview==null)foreach(var process in Process.GetProcessesByName("AssettoCorsaEVO"))using(process){game=true;}
    detail.Text="XInput   /   "+(input==""?T("No pad. PS4 / PS5 need an XInput mapper.","Нет геймпада. PS4 / PS5 нужен эмулятор XInput."):T("Slots","Слоты")+input)+
       "\n\nvJoy   /   "+(issue==null?T("X axis available","Ось X доступна"):L(issue))+
       "\nEVO   /   "+(game?T("Running","Запущена"):T("Not running. You can start it later.","Можно запустить позже."));
    help.Text=L(Hardware.Advice(issue))+"\n"+T("Check steering in EVO before enabling automatic calibration.","Проверьте руль в EVO перед включением автокалибровки.");
    auto.Text=L("Auto Calibration");
    auto.Enabled=port.Enabled&&input!="";
    if(!auto.Enabled)auto.Checked=false;
    auto.ForeColor=auto.Enabled?Color.WhiteSmoke:muted;
    auto.Invalidate();
    check.Text=T("Refresh","Проверить");install.Text=T("Get vJoy","Скачать vJoy");
    warning.Text=T("Optional. With EVO focused and the car stationary, calibration turns the virtual wheel fully right, then centres it. Release the stick and throttle for 6 seconds. Brake to cancel. Range correction applies after a valid measurement.",
      "По желанию. На стоянке в активном окне EVO руль повернётся вправо до упора и вернётся в центр. Отпустите стик и газ на 6 секунд. Для отмены нажмите тормоз. После замера коррекция диапазона включится автоматически.");
    foot.Text=T("You can change these options later in Settings and Diagnostics.","Изменить выбор можно в настройках и диагностике.");
    start.Text=port.Enabled?T("Start AGA Plus","Запустить AGA Plus"):T("Start AGA Plus  /  Retry vJoy automatically","Запустить AGA Plus  /  Автоповтор vJoy");
   };
   refresh();if(preview!=null){preview(f);return false;}return f.ShowDialog()==DialogResult.OK;
  }
 }
 partial class PanelForm {
  void ResetClick(){
   if(!Stopped()||sweep.Busy||watch.Elapsed.TotalSeconds-bind<9)return;
   if(MessageBox.Show(preferences,T("Back up preferences, restore defaults and close? Presets, car links, calibration and Windows startup stay unchanged. Start AGA Plus again afterwards.",
    "Сохранить копию настроек, вернуть заводские значения и закрыть программу? Пресеты, привязки, калибровки и автозапуск Windows сохранятся. Затем запустите AGA Plus снова."),Build,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
   if(!Stopped()||sweep.Busy)return;
   ResetPreferences();Close();
  }
  void AboutBox(){
   using(var f=Dialog(506,275)){
    Line(f,18,36,true).Text=Build+"    /    Windows x64";
    Line(f,57,141,false).Text=T("Steering assistance for Assetto Corsa EVO\nBased on Advanced Gamepad Assist 1.5.5 by Adam D. (MIT).\n\nUse one XInput slot and a separate vJoy X axis. For PlayStation controllers use one XInput mapping. Check the slot in EVO → Diagnostics. See START-EN.txt.",
     "Помощник руления для Assetto Corsa EVO\nНа основе Advanced Gamepad Assist 1.5.5, Adam D. (MIT).\n\nНужны один слот XInput и отдельная ось X vJoy. Для PlayStation настройте эмуляцию одного геймпада XInput. Проверьте слот в EVO → Диагностика. См. START-RU.txt.");
    ActionButton(f,24,216,215,delegate{OpenPage(DriverPage);}).Text=T("vJoy releases","Скачать vJoy");
    ActionButton(f,252,216,228,f.Close).Text=T("Close","Закрыть");
    f.ShowDialog(preferences);
   }
  }
 }
}
