using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Linq;

partial class AGA {
 // The vibration gate is derived from the level, without another user setting.
 sealed class VibrationLabel:DisplayLabel {public bool Checked;}
 partial class PanelForm {
  readonly Form preferences=Dialog(396,539);
  readonly DisplayLabel opacityLabel=new DisplayLabel();
  SoftButton gearButton;
  ComboBox quick,languageChoice;
  Button more,folderButton,resetButton,aboutButton;
  Label[] stats=new Label[5];
  Label calibrationNote;
  bool expanded;
  Action loadPreset;
  void StyleList(ComboBox list){
   list.DrawMode=DrawMode.OwnerDrawFixed;list.ItemHeight=23;list.FlatStyle=FlatStyle.Flat;
   list.DrawItem+=(sender,e)=>{
    bool focus=(e.State&DrawItemState.Selected)!=0&&(e.State&DrawItemState.ComboBoxEdit)==0;
    using(var b=new SolidBrush(focus?hot:ink))e.Graphics.FillRectangle(b,e.Bounds);
    var rect=e.Bounds;rect.X+=5;rect.Width-=10;
    if(e.Index>=0&&e.Index<list.Items.Count)TextRenderer.DrawText(e.Graphics,list.Items[e.Index].ToString(),list.Font,rect,focus?ink:Color.WhiteSmoke,TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
   };
  }
  void QuickPresets(){
   Txt(main,"Preset",108,false).SetBounds(34,108,74,29);
   quick=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(108,109,222,28),MaxDropDownItems=10};
   StyleList(quick);main.Controls.Add(quick);
   FillQuickPresets();
   quick.SelectionChangeCommitted+=delegate{UseQuick();};
   foreach(var item in values.Values)item.modified=delegate{currentPreset="";if(quick.SelectedIndex!=0)quick.SelectedIndex=0;};
  }
  void FillQuickPresets(){
   if(quick==null)return;
   quick.Items.Clear();quick.Items.Add(T("Current settings","Текущие настройки"));
   foreach(var n in names.Items)quick.Items.Add(n);
   quick.SelectedIndex=0;
  }
  void UseQuick(){
   if(quick.SelectedIndex<=0){MatchPreset();return;}
   names.SelectedIndex=quick.SelectedIndex-1;
   quick.SelectedIndex=0;
   loadPreset();
  }
  string currentPreset="";
  void MatchPreset(){quick.SelectedIndex=names.Items.IndexOf(currentPreset)+1;}
  void ShowPreset(string n){
   currentPreset=n;
   if(quick!=null)quick.SelectedIndex=names.Items.IndexOf(n)+1;
  }
  void BuildVehicle(){
   var header=Txt(side,"Vehicle",340,true);header.AutoSize=true;header.Tag="heading";
   var keys=new[]{"Steering lock","Steering range","Wheelbase","Calibration","Auto Calibration"};
   for(int i=0;i<keys.Length;i++){
    int y=370+i*44;
    var label=Txt(side,keys[i],y,false);label.SetBounds(25,y,160,30);label.Tag="muted";
    var value=stats[i]=Txt(side,"—",y,true);value.SetBounds(187,y,150,30);value.Tag="stat";
   }
   UpdateVehicle();
  }
  double nextStats;
  void UpdateVehicle(){
   double now=watch.Elapsed.TotalSeconds;
   if(observer!=null){
    if(scene!=Page.Drive){
     recalibrate.Enabled=false;
     lockPrompt.Text=PageName()+T(" / Waiting for Drive"," / Ждём Drive");
    }else if(now>=permitUntil&&autoCal.Checked&&recalibrate.Enabled&&!calibration.armed&&(calibration.degrees==0||NeedsRange()))
     lockPrompt.Text=T("Stopped? Start manually below","Запустите вручную на месте");
   }
   if(now<nextStats)return;nextStats=now+.12;
   var r=pump==null?null:pump.latest;
   bool live=r!=null&&r.online&&now-r.time<.15&&seen>=3&&calibration.key!="";
   stats[0].Text=live?Lock().ToString("0.00")+"°":"—";
   stats[1].Text=live?RangeText():"—";
   stats[2].Text=live?WB().ToString("0.00")+" m":"—";
   stats[3].Text=observer!=null&&scene!=Page.Drive?PageName():!live?"Waiting":sweep.Busy?sweep.progress+"%":calibration.armed?"Measuring":
    !autoGeo.Checked?"Manual":calibration.unsaved||calibration.rangeIO?T("Session only","До выхода"):
    calibration.degrees<=0||NeedsRange()?"Pending":T("Ready","Готово");
   stats[4].Text=autoCal.Checked?(autoGeo.Checked?T("On","Вкл."):T("Manual","Вручную")):T("Off","Выкл.");
   if(calibrationNote!=null)calibrationNote.Text=lockPrompt.Text;
  }
  void BuildPreferences(){
   var f=preferences;
   BuildEffects();BuildUpdates();
   f.ShowInTaskbar=false;f.StartPosition=FormStartPosition.CenterParent;
   f.FormClosing+=(s,e)=>{if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;f.Hide();}};
   Disposed+=delegate{f.Dispose();};
   var app=Txt(f,"Application",14,true);app.Tag="heading";
   startup.SetBounds(22,45,350,28);top.SetBounds(22,78,350,28);
   f.Controls.Add(opacityLabel);opacityLabel.SetBounds(22,112,178,29);opacityLabel.TextAlign=ContentAlignment.MiddleLeft;
   alpha.SetBounds(205,112,170,29);
   Txt(f,"Language",152,false).SetBounds(22,151,155,27);
   languageChoice=new ComboBox{Bounds=new Rectangle(186,151,188,28),DropDownStyle=ComboBoxStyle.DropDownList};
   StyleList(languageChoice);languageChoice.Items.AddRange(new[]{"English","Русский"});f.Controls.Add(languageChoice);
   languageChoice.SelectionChangeCommitted+=delegate{ChangeLanguage(languageChoice.SelectedIndex==0);};
   var cal=Txt(f,"Calibration",197,true);cal.Tag="heading";
   autoCal.SetBounds(22,228,350,28);
   calibrationNote=Txt(f,lockPrompt.Text,258,false);calibrationNote.SetBounds(22,257,352,25);calibrationNote.Tag="muted";
   recalibrate.SetBounds(22,291,350,32);
   more=Btn(f,"",22,336,350,ToggleAdvanced);more.Height=31;
   autoGeo.SetBounds(22,380,350,28);traction.SetBounds(22,413,350,28);rangeSwitch.SetBounds(22,446,350,28);
   folderButton=Btn(f,"Open settings folder",22,0,350,()=>OpenPage(root));
   resetButton=Btn(f,"Reset preferences…",22,0,350,()=>Attempt(ResetClick));
   aboutButton=Btn(f,"About",201,0,171,AboutBox);
   healthButton=Btn(f,"Diagnostics",22,0,171,delegate{f.Hide();OpenDiagnostics();});
   f.KeyPreview=true;f.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)f.Hide();};
   f.VisibleChanged+=delegate{if(!f.Visible&&expanded){expanded=false;ArrangePreferences();}};
   f.Shown+=delegate{f.Activate();};
   ArrangePreferences();
  }
  Button healthButton;
  void ToggleAdvanced(){expanded=!expanded;ArrangePreferences();}
  void ArrangePreferences(){
   var f=preferences;f.SuspendLayout();f.AutoScrollPosition=Point.Empty;
   autoGeo.Visible=traction.Visible=rangeSwitch.Visible=expanded;
   more.Text=expanded?T("−   Advanced","−   Дополнительно"):T("+   Advanced","+   Дополнительно");
   effectButton.Visible=expanded;effectButton.Text=T("Vibration effects…","Эффекты вибрации…");
   int y=expanded?530:387;
   healthButton.SetBounds(22,y,171,32);aboutButton.SetBounds(201,y,171,32);
   folderButton.SetBounds(22,y+42,350,32);resetButton.SetBounds(22,y+84,350,32);
   var area=Screen.FromControl(this).WorkingArea;
   updateSwitch.SetBounds(22,y+129,350,28);
   updateCheck.SetBounds(22,y+164,350,32);
   UpdateCaption();
   newsButton.Text=T("What's new","Что нового");
   newsButton.SetBounds(22,y+204,350,32);
   int h=y+251;
   f.AutoScrollMinSize=new Size(384,h);
   f.ClientSize=new Size(area.Height<h+50?416:396,Math.Min(h,area.Height-50));
   if(f.Visible&&f.Top>=area.Top&&f.Bottom>area.Bottom)f.Top=Math.Max(area.Top,area.Bottom-f.Height);
   f.ResumeLayout(true);
  }
  void StylePreferences(){
   if(more==null)return;
   preferences.BackColor=surface;preferences.ForeColor=Color.WhiteSmoke;
   foreach(Control c in preferences.Controls){
    Style(c);
    if(c.Tag as string=="heading")c.ForeColor=hot;
   }
   preferences.Invalidate(true);
  }
  void OpenPreferences(){
   if(preferences.Visible){preferences.Activate();return;}
   ArrangePreferences();StylePreferences();preferences.Show(this);preferences.Activate();
  }
  void ChangeLanguage(bool en){
   english=en;Attempt(()=>AtomicText(root+"Hints.ini",en?"EN":"RU"));RefreshLanguage();ExplainAll();
  }
  void RefreshLanguage(){
   languageChoice.SelectedIndex=english?0:1;
   quick.Items[0]=T("Current settings","Текущие настройки");
   preferences.Text=Build+"   /   "+L("Settings");gearButton.AccessibleName=L("Settings");
   tray.ContextMenuStrip.Items[0].Text=T("Open AGA Plus","Открыть AGA Plus");
   tray.ContextMenuStrip.Items[1].Text=T("Exit","Выход");
   if(diagnostics!=null&&!diagnostics.IsDisposed)diagnostics.Close();
   ArrangePreferences();Skin(race,false);nextStats=0;UpdateVehicle();Invalidate(true);
  }
 }
}
