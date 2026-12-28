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
