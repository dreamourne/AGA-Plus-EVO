using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class AGA {
 static class ReleaseNotice {
  public static bool Pending(string folder,string version){
   try{
    string tag="v"+version;
    string seen=Path.Combine(folder,"Changelog-seen.txt");
    if(File.Exists(seen)&&File.ReadAllText(seen).Trim()==tag)return false;
    string marker=Path.Combine(folder,"Update-installed.txt");
    if(File.Exists(marker)&&File.ReadAllText(marker).Trim()==tag)return true;
    // Older portable releases advise replacing just the executable.
    string meta=Path.Combine(folder,"VERSION.txt");
    if(!File.Exists(Path.Combine(folder,"Welcome.rc2"))||!File.Exists(meta))return false;
    using(var reader=File.OpenText(meta)){
     string first=reader.ReadLine()??"";
     if(!first.StartsWith("AGA Plus ",StringComparison.Ordinal))return false;
     Version before,now;
     return Version.TryParse(first.Substring(9).Split(' ')[0],out before)&&Version.TryParse(version,out now)&&before<now;
    }
   }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
  }
  public static void Mark(string folder,string version){
   AtomicText(Path.Combine(folder,"Changelog-seen.txt"),"v"+version);
  }
 }
 partial class PanelForm {
  Button newsButton;
  readonly Timer newsTimer=new Timer{Interval=950};
  Form NewsDialog(){
   var f=Dialog(524,428);
   f.Text=T("What's new","Что нового")+"   /   AGA Plus";
   f.StartPosition=FormStartPosition.CenterParent;
   var title=Line(f,18,36,true);title.Width=476;
   title.Font=new Font("Segoe UI",21,FontStyle.Bold,GraphicsUnit.Pixel);
   title.Text=T("What's new in AGA Plus ","Что нового в AGA Plus ")+Updates.Installed;
   Action<int,string,string> section=delegate(int y,string heading,string text){
    var h=Line(f,y,24,true);h.Width=476;h.Text=heading;
    var body=Line(f,y+26,70,false);body.Width=476;body.Text=text;
   };
   section(68,T("First Setup Wizard","Мастер настройки"),
    T("Check XInput and vJoy separately before binding. Test both steering directions and centre. You can replay each tutorial step in Diagnostics → Setup wizard.",
      "Проверьте XInput и vJoy до привязки руля. Мастер покажет поворот в обе стороны и возврат в центр. Любой шаг можно повторить в разделе «Диагностика → Мастер настройки»."));
   section(169,T("Controller reconnection","Переподключение геймпада"),
    T("Outside a drive, Auto can recover a controller that reconnects to a new slot. If several pads are detected, choose a slot in Diagnostics. A manually selected slot stays fixed.",
      "Вне заезда режим «Авто» может найти геймпад, если его слот изменился. При нескольких геймпадах выберите слот в диагностике. Ручной выбор сохраняется."));
   section(270,T("Auto Calibration","Автокалибровка"),
    T("Enabled by default for new profiles. Your saved choice stays in place. While parked, use Recalibrate range below the live graph to repeat the measurement. Brake to cancel.",
      "Включена для новых профилей. Ваш выбор сохранён. Для повторной проверки диапазона остановитесь и нажмите «Повторить замер» под графиком. Тормоз отменяет замер."));
   var ok=ActionButton(f,24,373,476,delegate{f.DialogResult=DialogResult.OK;});
   ok.Text=T("Got it","Понятно");ok.BackColor=hot;ok.ForeColor=ink;
   f.AcceptButton=ok;f.CancelButton=ok;
   return f;
  }
  void ShowNews(Form owner){
   newsTimer.Stop();
   using(var dialog=NewsDialog()){
    dialog.ShowDialog(owner);
    if(!IsDisposed&&!Disposing)Attempt(()=>ReleaseNotice.Mark(root,Updates.Installed));
   }
  }
  bool CanShowNews(){
   return Visible&&WindowState!=FormWindowState.Minimized&&ContainsFocus&&
    (setup==null||!setup.Visible)&&scene!=Page.Pause&&watch.Elapsed.TotalSeconds-bind>=9&&
    updateState!=3&&updateState!=6&&SafeToRestart();
  }
  void StartNews(){
   newsTimer.Tick+=delegate{if(CanShowNews())ShowNews(this);};
   Disposed+=delegate{newsTimer.Dispose();};
   Shown+=delegate{if(ReleaseNotice.Pending(root,Updates.Installed))newsTimer.Start();};
  }
 }
}
