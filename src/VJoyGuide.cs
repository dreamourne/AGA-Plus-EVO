using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
partial class AGA {
 partial class PanelForm {
  Form VJoyGuide(){
   var f=Dialog(570,636);
   f.StartPosition=FormStartPosition.CenterParent;
   f.Text=T("Install and configure vJoy","Установка и настройка vJoy");
   Action<int,int,string,bool> row=delegate(int y,int height,string text,bool accent){
    var label=Line(f,y,height,accent);label.Width=522;label.Text=text;
   };
   row(15,27,T("01    Download    /    Windows 10 and 11","01    Скачивание    /    Windows 10 и 11"),true);
   row(46,66,T("Green vJoy X? Skip to step 4. Already installed? Start at step 3. Otherwise open Assets on GitHub and download the EXE below, not SDK.zip.",
    "Зелёная vJoy X? Сразу к шагу 4. Драйвер уже установлен? К шагу 3. Иначе скачайте EXE из раздела Assets на GitHub. SDK.zip не нужен."),false);
   row(113,28,"vJoySetup_v2.2.2.0_Win10_Win11.exe",true);
   ActionButton(f,24,145,522,delegate{OpenPage(DriverPage+"/tag/v2.2.2.0");}).Text=T("Open vJoy 2.2.2.0 on GitHub","Открыть vJoy 2.2.2.0 на GitHub");
   row(195,26,T("02    Install the driver","02    Установка драйвера"),true);
   row(223,68,T("Close EVO and exit AGA Plus from the tray. Run the downloaded installer, allow driver installation and keep the defaults. Restart Windows if asked. Reopen this guide from Diagnostics.",
    "Закройте EVO и выйдите из AGA Plus через трей. Запустите установщик, разрешите установку драйвера и оставьте стандартные параметры. При запросе перезагрузите Windows. Откройте мастер из диагностики."),false);
   row(298,26,T("03    Start menu    /    Configure vJoy","03    Пуск    /    Configure vJoy"),true);
   row(326,115,T("Bottom left, check Enable vJoy only if empty. Select device 1 or a free ID. In Axes (max 8) on the left, check X. Leave other axes and buttons unchanged. Enable Effects is unrelated. Click Apply if available, then close Configure vJoy. Keep vJoy Feeder closed.",
    "Внизу слева поставьте галочку Enable vJoy, если её нет. Выберите устройство 1 или свободный ID. Слева в Axes (max 8) отметьте X. Остальные оси, кнопки и Enable Effects не меняйте. Нажмите Apply, если доступно, и закройте окно. Не запускайте vJoy Feeder."),false);
   var config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"vJoy","x64","vJoyConf.exe");
   ActionButton(f,24,440,522,delegate{
    if(File.Exists(config))OpenPage(config);
    else MessageBox.Show(f,T("Search Windows Start for Configure vJoy. If missing, complete step 2.","Найдите Configure vJoy через «Пуск». Если программы нет, выполните шаг 2."),f.Text);
   }).Text=T("Open Configure vJoy","Открыть Configure vJoy");
   row(488,26,T("04    Verify in AGA Plus","04    Проверка в AGA Plus"),true);
   row(516,72,T("Check for Connected. Otherwise use Diagnostics → Find axes, select the same vJoy ID marked OK and click Apply devices. Test both steering bars before opening Wheel.",
    "Проверьте статус «Подключено». Иначе в диагностике нажмите «Найти оси», выберите тот же ID с OK и нажмите «Применить». Проверьте обе полосы до привязки Wheel."),false);
   ActionButton(f,24,590,522,f.Close).Text=T("Back to setup","Вернуться в мастер");
   return f;
  }
 }
}
