using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Collections.Generic;
partial class AGA {
 static bool race;
 static Color Hex(int rgb){return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
 static Color ink {get{return Hex(race?0x0e1013:0x1b232c);}}
 static Color surface {get{return Hex(race?0x15171a:0x242e38);}}
 static Color edge {get{return Hex(race?0x383a3b:0x3a4652);}}
 static Color hot {get{return Hex(race?0xffeb00:0x65ced1);}}
 static Color muted {get{return Hex(race?0xbfc2c4:0xbac6d1);}}
 static Color blue {get{return race?hot:Hex(0x5bb6ec);}}
 static Color[] ChartColors(){return new[]{race?Color.WhiteSmoke:Hex(0x5ea8d9),race?hot:Hex(0x61b5a4),Hex(0xd6af7b)};}
 static GraphicsPath Round(RectangleF r,float d){
  GraphicsPath a=new GraphicsPath();d=Math.Min(d,Math.Min(r.Width,r.Height));
  if(d<=1){a.AddRectangle(r);return a;}
  a.AddArc(r.Left,r.Top,d,d,180,90);a.AddArc(r.Right-d,r.Top,d,d,270,90);
  a.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);a.AddArc(r.Left,r.Bottom-d,d,d,90,90);a.CloseFigure();return a;
 }
 static void Box(Graphics g,Rectangle r,Color fill,Color line,int d){
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=Round(r,d))using(var pen=new Pen(line))using(var b=new SolidBrush(fill)){g.FillPath(b,path);g.DrawPath(pen,path);}
 }
 static void Caption(Graphics g,string s,Font font,Rectangle r,Color c,TextFormatFlags align){
  TextRenderer.DrawText(g,L(s),font,r,c,align|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
 }
 class SoftButton:Button{
  public int tab=-1;public bool active,swatch,primary,gear,mixer;
  bool hover;
  public SoftButton(){DoubleBuffered=true;UseVisualStyleBackColor=false;}
  protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
  protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(Parent.BackColor);
   bool yellow=race&&primary;
   Color fg=!Enabled?Color.Gray:yellow?ink:Color.WhiteSmoke;
   if(tab>=0||swatch||gear){
    g.Clear(hover?edge:surface);
    if(active)using(var b=new SolidBrush(hot))g.FillRectangle(b,0,Height-3,Width,3);
    if(race&&active)fg=hot;
   }else Box(g,new Rectangle(0,0,Width-1,Height-1),yellow?hot:hover?Hex(race?0x454643:0x405563):Hex(race?0x232528:0x303b46),yellow?hot:edge,race?2:9);
   if(mixer){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    using(var pen=new Pen(hot,1.6f))using(var fill=new SolidBrush(hot)){
     for(int n=0;n<3;n++){
      int y=9+n*6,x=n==1?20:11;
      g.DrawLine(pen,7,y,23,y);g.FillEllipse(fill,x-2.5f,y-2.5f,5,5);
     }
    }
   }else if(gear){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    g.TranslateTransform(Width/2,Height/2);
    using(var pen=new Pen(hot,1.8f)){
     g.DrawEllipse(pen,-7,-7,14,14);g.DrawEllipse(pen,-2.5f,-2.5f,5,5);
     for(int i=0;i<8;i++){g.DrawLine(pen,0,-7,0,-10);g.RotateTransform(45);}
    }
    g.ResetTransform();
   }else if(swatch){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    int x=Width/2,y=Height/2;
    using(var pen=new Pen(hot,1.7f))using(var path=new GraphicsPath()){
     path.AddBezier(x+1,y+9,x-12,y+11,x-14,y-9,x,y-9);
     path.AddBezier(x,y-9,x+11,y-9,x+14,y+4,x+5,y+3);
     path.AddBezier(x+5,y+3,x-2,y+1,x+7,y+8,x+1,y+9);g.DrawPath(pen,path);
    }
    using(var b=new SolidBrush(hot))foreach(Point p in new[]{new Point(-6,0),new Point(-3,-5),new Point(2,-5),new Point(6,-2)})g.FillEllipse(b,x+p.X-1.4f,y+p.Y-1.4f,3,3);
   }else Caption(g,race&&tab>=0?L(Text).ToUpperInvariant():Text,Font,ClientRectangle,fg,TextFormatFlags.HorizontalCenter);
   FocusMark(this,g);
  }
 }
 class Card:Panel{
  public bool right,assist,drift;
  public Card(){DoubleBuffered=true;}
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(ink);
   if(right){
    g.DrawLine(Pens.DimGray,0,0,0,Height);
    if(race){
     using(var p=new Pen(edge)){
      g.DrawLine(p,460,0,460,Height);g.DrawLine(p,15,37,445,37);
      g.DrawLine(p,15,627,445,627);
     }
     using(var font=new Font("Bahnschrift",17,FontStyle.Bold,GraphicsUnit.Pixel)){
      g.FillPolygon(Brushes.Yellow,new Point[]{new Point(16,29),new Point(24,12),new Point(32,12),new Point(24,29)});
      Caption(g,"LIVE TELEMETRY",font,new Rectangle(37,6,258,28),Color.WhiteSmoke,TextFormatFlags.Left);
     }
     using(var font=new Font("Bahnschrift",12,FontStyle.Regular,GraphicsUnit.Pixel)){
      for(int i=0;i<=4;i++)Caption(g,(1-i*.5).ToString("0.0",CultureInfo.InvariantCulture),font,new Rectangle(4,441+i*34,38,18),muted,TextFormatFlags.Right);
     }
     g.TranslateTransform(460,0);
    }
    Box(g,new Rectangle(12,33,339,298),surface,edge,race?2:18);
    Box(g,new Rectangle(12,353,339,245),surface,edge,race?2:18);
    Box(g,new Rectangle(12,609,339,87),surface,edge,race?2:18);
    g.ResetTransform();
   }else if(drift){
    g.DrawLine(Pens.DimGray,Width-1,0,Width-1,Height);
    using(var f=new Font(race?"Bahnschrift":"Segoe UI",15,FontStyle.Bold,GraphicsUnit.Pixel))
     Caption(g,"DRIFT",f,new Rectangle(24,0,300,32),hot,TextFormatFlags.Left);
    using(var line=new Pen(hot,2))g.DrawLine(line,13,31,350,31);
    Box(g,new Rectangle(13,53,337,145),surface,edge,race?2:18);
    Box(g,new Rectangle(13,219,337,320),surface,edge,race?2:18);
    Box(g,new Rectangle(13,572,337,124),surface,edge,race?2:18);
   }else if(assist){
    Box(g,new Rectangle(13,21,337,145),surface,edge,race?2:18);
    Box(g,new Rectangle(13,187,337,182),surface,edge,race?2:18);
    Box(g,new Rectangle(13,388,337,154),surface,edge,race?2:18);
   }else Box(g,new Rectangle(13,21,337,495),surface,edge,race?2:18);
   base.OnPaint(e);
  }
 }
 static void Rail(Graphics g,int x,int y,int w,double t,Color color){
  g.SmoothingMode=SmoothingMode.AntiAlias;
  int pos=x+(int)Math.Round(w*U(t));
  using(var a=new Pen(Hex(0x596572),3))using(var b=new Pen(color,3)){
   g.DrawLine(a,x,y,x+w,y);g.DrawLine(b,x,y,pos,y);
  }
  using(var c=new SolidBrush(color))using(var ring=new SolidBrush(edge)){
   if(race)g.FillRectangle(c,pos-4,y-6,8,12);
   else{g.FillEllipse(ring,pos-7,y-7,14,14);g.FillEllipse(c,pos-4,y-4,8,8);}
  }
 }
 class Level:Control{
  int n;
  public int Minimum,Maximum;
  public int Value{get{return n;}set{int v=(int)C(value,Minimum,Maximum);if(n==v)return;n=v;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
  public event EventHandler ValueChanged;
  public Level(){DoubleBuffered=true;Cursor=Cursors.SizeWE;TabStop=true;}
  protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(surface);Rail(e.Graphics,8,Height/2,Width-16,(Value-Minimum)/(double)(Maximum-Minimum),blue);FocusMark(this,e.Graphics);}
  protected override void OnMouseDown(MouseEventArgs e){Focus();Capture=true;OnMouseMove(e);}
  protected override void OnMouseMove(MouseEventArgs e){if(Capture&&e.Button==MouseButtons.Left)Value=Minimum+(int)Math.Round((e.X-8.0)*(Maximum-Minimum)/(Width-16));}
  protected override bool ProcessCmdKey(ref Message m,Keys k){if(k==Keys.Left||k==Keys.Right){Value+=k==Keys.Left?-1:1;return true;}return base.ProcessCmdKey(ref m,k);}
 }
 class Meter:Label {
  protected override void OnPaint(PaintEventArgs e){
   int split=Text.IndexOf("     ",StringComparison.Ordinal);
   if(split<0)return;
   Caption(e.Graphics,Text.Substring(0,split),Font,new Rectangle(11,0,165,Height),ForeColor,TextFormatFlags.Left);
   Caption(e.Graphics,Text.Substring(split+5),Font,new Rectangle(177,0,Width-188,Height),ForeColor,TextFormatFlags.Right);
  }
 }
 class Rim:Control {
  double rotation;
  readonly Bitmap wheelImage;
  readonly Font scaleFont=new Font("Bahnschrift",13,FontStyle.Regular,GraphicsUnit.Pixel);
  readonly Font valueFont=new Font("Bahnschrift",24,FontStyle.Bold,GraphicsUnit.Pixel);
  public Rim(){
   DoubleBuffered=true;
   using(Stream s=typeof(AGA).Assembly.GetManifestResourceStream("GT.png"))
   using(Image src=Image.FromStream(s)){
    wheelImage=new Bitmap(640,640,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
    using(Graphics g=Graphics.FromImage(wheelImage)){
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(src,0,0,640,640);
    }
   }
  }
  protected override void Dispose(bool disposing){
   if(disposing){wheelImage.Dispose();scaleFont.Dispose();valueFont.Dispose();}base.Dispose(disposing);
  }
  public void Set(double value){double v=C(value,-1,1)*90;if(Math.Abs(v-rotation)<.02&&v!=0)return;if(rotation==v)return;rotation=v;Invalidate();}
  protected override void OnPaint(PaintEventArgs e){
   Graphics g=e.Graphics;g.Clear(ink);g.SmoothingMode=SmoothingMode.AntiAlias;
   int x=Width/2,y=228;const float R=197;
   using(var line=new Pen(Hex(0xd8dbdc),1.15f))using(var needle=new Pen(hot,5)){
    g.DrawArc(line,x-R,y-R,2*R,2*R,198,144);
    for(int i=-30;i<=30;i++){
     bool major=i%10==0;
     var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(i*2.4f);
     g.DrawLine(line,0,-R,0,-R+(major?13:i%5==0?8:4));g.Restore(state);
     if(major){
      double a=i*2.4*Math.PI/180;
      int tx=x+(int)Math.Round(214*Math.Sin(a)),ty=y-(int)Math.Round(214*Math.Cos(a));
      Caption(g,(i*3).ToString("+0;-0;0")+"°",scaleFont,new Rectangle(tx-21,ty-10,42,20),Color.WhiteSmoke,TextFormatFlags.HorizontalCenter);
     }
    }
    var saved=g.Save();g.TranslateTransform(x,y);g.RotateTransform((float)rotation*.8f);
    g.DrawLine(needle,0,-R-3,0,-R+17);g.Restore(saved);
   }
   Caption(g,rotation.ToString("+0;-0;0")+"°",valueFont,new Rectangle(x-56,52,112,30),Color.White,TextFormatFlags.HorizontalCenter);
   g.TranslateTransform(x,237);g.RotateTransform((float)rotation);
   g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   g.DrawImage(wheelImage,-155,-158,316,316);
  }
 }
}

partial class AGA {
 partial class PanelForm {
  static readonly Font angleFont=new Font("Segoe UI",16,FontStyle.Bold);
  [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int a,ref int v,int size);
  Card side;Rim rim=new Rim();SoftButton palette;
  int currentTab;
  readonly Dictionary<Control,Rectangle> original=new Dictionary<Control,Rectangle>();
  Label[] meters=new Label[3];
  Label speedText;
  void Readouts(double raw,double val,double self,double speed,bool ok){
   if(!race)return;
   double[] v={raw,val,self};
   for(int i=0;i<3;i++)meters[i].Text=new[]{"Stick","Output","Self-steer"}[i]+"     "+v[i].ToString("+0%;-0%;0%");
   speedText.Text=ok?speed.ToString("0")+" km/h":"Offline";
  }
  readonly Dictionary<Control,int> anchors=new Dictionary<Control,int>();
  int panelOffset;
  bool compact;
  void FitWindow(){FitWindow(Screen.FromControl(this).WorkingArea);}
  void FitWindow(Rectangle screen){
   SuspendLayout();
   int offset=Current==Drive.Drift?364:0;
   int w=offset+(compact?364:race?1188:728);

   AutoScrollPosition=Point.Empty;AutoScrollMinSize=Size.Empty;
   AutoScroll=false;
   int dx=panelOffset-offset;
   panelOffset=offset;
   foreach(var item in anchors)item.Key.Left=item.Value+offset;
   driftPanel.Visible=offset!=0;
   ModeCaption();
   int dw=Width-ClientSize.Width,dh=Height-ClientSize.Height;
   ClientSize=new Size(Math.Min(w,screen.Width-dw),Math.Min(706,screen.Height-dh));
   if(ClientSize.Width<w||ClientSize.Height<706){AutoScroll=true;AutoScrollMinSize=new Size(w,706);}
   if(Visible&&Left>=-1000){
    Left=Math.Max(screen.Left,Math.Min(Left+dx,screen.Right-Width));Top=Math.Max(screen.Top,Math.Min(Top,screen.Bottom-Height));
   }
   ResumeLayout(true);Invalidate(true);
  }
  void Audit(){
   int failures=0,total=0;
   foreach(bool r in new[]{true,false})foreach(bool mini in new[]{false,true})foreach(bool drifting in new[]{false,true})foreach(int tab in new[]{0,1,2}){
    Compact(mini);Skin(r,false);driftSwitch.Checked=drifting;Choose(tab);PerformLayout();total++;
    foreach(Control p in new Control[]{this,main,pages[1],pages[2],driftPanel,side}){
     foreach(Control a in p.Controls){
      if(!a.Visible)continue;
      if(!(p==this?DisplayRectangle:p.ClientRectangle).Contains(a.Bounds)){Console.WriteLine("Outside "+a.Text+" "+a.Bounds);failures++;}
      foreach(Control b in p.Controls){
       if(!b.Visible||a==b)continue;
       if(a.Bounds.IntersectsWith(b.Bounds)){Console.WriteLine("Overlap "+a.Text+" "+a.Bounds+" + "+b.Text+" "+b.Bounds);failures++;}
      }
      if(a.Text.Length==0||a is ListBox||a is ComboBox||a is TextBox)continue;
      int width=a.Width-(a is Toggle?40:a is Slider?90:0);
      Size size=TextRenderer.MeasureText(L(a.Text),a.Font);
      if(size.Width>width||size.Height>a.Height){Console.WriteLine("Text "+a.Text+" "+size+" vs "+width+"x"+a.Height);failures++;}
     }
    }
   }
   Console.WriteLine("Layout checks "+total+" errors "+failures);
   if(failures>0)throw new Exception("Layout audit");
  }
  public void Demo(string choice){
    if(choice=="helpcheck"){HelpCheck();return;}if(choice=="audit"){Audit();return;}if(choice=="cycle"){Skin(true,true);if(File.ReadAllText(root+"Theme.ini")!="Motorsport")throw new Exception();Skin(false,true);return;}
    if(choice!="saved")Skin(choice.StartsWith("race"),false);
    if(choice.StartsWith("race-"))choice=choice.Substring(5);

    if(choice=="full")rim.Set(-1);
    if(choice.StartsWith("drift")){
     timer.Stop();Choose(0);driftSwitch.Checked=true;
     if(choice=="drift-compact")Compact(true);
     slide.valid=true;slide.rear=27;slide.target=27;slide.baseSteer=-19.2;slide.outputDeg=-19.2;ShowDrive(true);
     choice=race?"race":"teal";
    }
    if(choice=="presets")Choose(1);
    if(choice=="extra")Choose(2);
    if(choice=="compact")Compact(true);
    if(choice=="race"||choice=="teal"){
     for(int i=0;i<180;i++){
      double x=i/180.0;double a=Math.Sin(11*x)*Math.Sin(Math.PI*x);
      trace.Add(.72*a,.48*a+.12*Math.Sin(19*x),-.37*a);
     }
     Readouts(.32,.2,-.12,86,true);rim.Set(.20);checkText.Text=driftSwitch.Checked?"Opposes rear slip   +27.0°":"Opposes rear slip   +7.2°";info.Text="Preview   /   Sample data";reading.Text="Pad 0    /    86 km/h    /    32% → 20%";
     if(driftSwitch.Checked){Readouts(0,-.60,-.60,86,true);rim.Set(-.60);reading.Text="Pad 0    /    86 km/h    /    0% → -60%";}
     carText.Text="Mazda MX-5 Cup    /    Demo";
     stats[0].Text="32.00°";stats[1].Text="72.0%";stats[2].Text="2.60 m";stats[3].Text=T("Ready","Готово");
     tally.Text="Opposing 1.2 s   /   Same 0.3 s";
    }
  }
  ContextMenuStrip themes=new ContextMenuStrip();
  ToolTip hint=new ToolTip();
  Font regular=new Font("Segoe UI",14,FontStyle.Regular,GraphicsUnit.Pixel),strong=new Font("Segoe UI Semibold",15,FontStyle.Regular,GraphicsUnit.Pixel);
  Font din=new Font("Bahnschrift",15,FontStyle.Regular,GraphicsUnit.Pixel),boldDin=new Font("Bahnschrift",16,FontStyle.Bold,GraphicsUnit.Pixel);
  Button liveCalibration;
  void SyncLiveCalibration(){
   liveCalibration.Enabled=recalibrate.Enabled;
   liveCalibration.Text=recalibrate.Text=="Recheck range"?"Recalibrate range":
    recalibrate.Text=="Retry auto calibration"?"Retry calibration":recalibrate.Text;
  }
  void LayoutTheme(){
   SuspendLayout();
   DoubleBuffered=true;Font=regular;ClientSize=new Size(728,706);
   for(int j=0;j<tabs.Length;j++){
    tabs[j].Bounds=new Rectangle(j*94,0,94,32);((SoftButton)tabs[j]).tab=j;
    pages[j].Bounds=new Rectangle(0,32,364,542);
    ((Card)pages[j]).assist=j==0;
   }
   gearButton=(SoftButton)Btn(this,"",323,0,41,OpenPreferences);
   gearButton.gear=true;gearButton.Height=32;
   palette=(SoftButton)Btn(this,"",282,0,41,()=>themes.Show(palette,0,32));
   palette.swatch=true;palette.Height=32;palette.AccessibleName="Choose theme";
   hint.SetToolTip(palette,"Theme / Тема");
   themes.ShowImageMargin=false;themes.ShowCheckMargin=true;themes.Font=regular;
   themes.Items.Add("EVO   /   Teal",null,delegate{Skin(false,true);});
   themes.Items.Add("GT   /   Motorsport",null,delegate{Skin(true,true);});

   foreach(Control c in main.Controls){
    int y=c.Top;
    if(c is Label){
     c.Bounds=new Rectangle(22,y==4?7:y==142?174:y==309?375:y==418?499:519,310,20);
     if(y==4||y==142||y==309){c.Text=y==4?"General":y==142?"Steering Input":"Self-Steer Force";c.AutoSize=true;c.Tag="heading";}
     else c.Tag="muted";
    }else if(c is Slider)c.Bounds=new Rectangle(26,y<=274?204+(y-166)/27*32:402+(y-334)/27*32,312,32);
    else if(c is Button)c.Bounds=new Rectangle(34,y==54?68:101,296,28);
    else if(c==driftSwitch)c.Bounds=new Rectangle(34,70,280,28);

    else c.Bounds=new Rectangle(34,36,310,28);
   }
   QuickPresets();
   foreach(Panel pg in new[]{pages[1],pages[2]})foreach(Control c in pg.Controls){
    int y=c.Top;
    c.Bounds=new Rectangle(27,21+(int)(1.15*y),310,c is ListBox?204:c is Slider?30:c is Label?22:27);
    if(pg==pages[1]&&y==390)c.Bounds=c.Text=="Unlink"?new Rectangle(239,462,98,32):new Rectangle(27,462,202,32);
    if(pg==pages[2]&&y>=156&&y<=266)c.Top-=41;
    if(pg==pages[2]&&y>=341&&c is Label)c.Top-=47;
    if(c==quickCalibration)c.Bounds=new Rectangle(27,431,310,30);
    else if(pg==pages[2]&&c is Button&&y>=397)c.Bounds=new Rectangle(y==397?27:220,471,y==397?185:117,30);
    if(c is Label&&c.Font.Bold)c.Tag="heading";
   }
   Txt(pages[1],"Link to current car",423,true).SetBounds(27,431,305,26);
   Txt(pages[2],"Calibration",326,true).SetBounds(27,318,304,26);
   foreach(Control c in Controls)if(c is Button&&c.Text=="Save settings")c.Bounds=new Rectangle(34,586,296,31);
   reading.Bounds=new Rectangle(23,622,321,29);info.Bounds=new Rectangle(23,655,311,30);
   expand.Bounds=new Rectangle(254,654,76,29);reading.Tag=info.Tag="muted";
   side.Bounds=new Rectangle(364,0,364,706);side.right=true;
   foreach(Control c in side.Controls){
    int y=c.Top;
    if(c is Label){c.Bounds=new Rectangle(22,0,320,23);c.Tag="muted";}
    switch(y){
     case 5:c.Bounds=new Rectangle(20,4,322,26);c.Tag="heading";break;
     case 31:c.Top=39;break;
     case 54:c.Top=297;break;
     case 188:c.Top=200;break;
     case 336:c.Bounds=new Rectangle(c.Text=="Stick"?22:c.Text=="Output"?108:215,225,c.Text=="Stick"?78:98,23);c.Tag="legend";break;
     case 360:c.Top=249;break;
     case 382:c.Top=273;break;
     case 409:c.Bounds=new Rectangle(23,611,131,31);c.Tag=null;break;
     case 407:c.Bounds=new Rectangle(156,611,144,31);break;
     case 470:c.Bounds=new Rectangle(185,651,154,32);break;
     case 535:c.Bounds=new Rectangle(23,651,154,32);break;
    }
   }
   linkText.Width=158;
   liveCalibration=Btn(side,"",187,296,154,delegate{if(recalibrate.Enabled)ManualMeasure();});
   liveCalibration.Height=29;
   recalibrate.EnabledChanged+=delegate{SyncLiveCalibration();};
   recalibrate.TextChanged+=delegate{SyncLiveCalibration();};
   SyncLiveCalibration();
   BuildVehicle();
   side.Controls.Add(rim);hint.SetToolTip(rim,"Output × 90° / normalized steering");
   foreach(Control a in side.Controls)original[a]=a.Bounds;
   for(int i=0;i<3;i++){
    meters[i]=new Meter();side.Controls.Add(meters[i]);
    meters[i].Bounds=new Rectangle(484,48+i*46,315,34);meters[i].TextAlign=ContentAlignment.MiddleCenter;
    meters[i].Tag="legendMeter";
   }
   speedText=Txt(side,"Offline",646,true);speedText.Bounds=new Rectangle(337,644,105,30);speedText.TextAlign=ContentAlignment.MiddleRight;
   foreach(Label el in new[]{info,linkText,carText,checkText,tally,reading,geoText}){
    Label label=el;label.AutoEllipsis=true;if(el==linkText||el==info||el==carText){hint.SetToolTip(label,L(label.Text));label.TextChanged+=delegate{hint.SetToolTip(label,L(label.Text));};}
   }
   foreach(Control c in Controls)if(c!=driftPanel)anchors[c]=c.Left;
   string path=root+"Theme.ini";Skin(File.Exists(path)&&File.ReadAllText(path).Trim()=="Motorsport",false);
   ResumeLayout(true);
   Shown+=delegate{int one=1;DwmSetWindowAttribute(Handle,20,ref one,4);};
   FormClosed+=delegate{themes.Dispose();hint.Dispose();};
  }
  public void Skin(bool sport,bool persist){
      race=sport;SuspendLayout();side.SuspendLayout();BackColor=ink;
   AutoScrollPosition=Point.Empty;
   side.Width=race?824:364;
   foreach(var kv in original){
    Rectangle b=kv.Value;if(race)b.X+=460;kv.Key.Bounds=b;
   }
   for(int k=0;k<3;k++)meters[k].Visible=race;
   speedText.Visible=race;
   for(int j=0;j<2;j++)((ToolStripMenuItem)themes.Items[j]).Checked=j==(race?1:0);
   foreach(Control c in Controls){Style(c);if(c is Panel)foreach(Control a in c.Controls)Style(a);}
   carText.ForeColor=race?hot:Hex(0x70bda9);
   foreach(Control c in side.Controls){
    if(c.Text=="LIVE   /   EVO"||c.Text=="LIVE TELEMETRY"||c.Text=="SIGNAL MONITOR"){c.Text=race?"SIGNAL MONITOR":"LIVE   /   EVO";c.BackColor=ink;}
    if(c.Tag as string=="legend")c.ForeColor=ChartColors()[c.Text=="Stick"?0:c.Text=="Output"?1:2];
   }
   if(race){
    trace.Bounds=new Rectangle(46,450,397,136);
    carText.Bounds=new Rectangle(14,644,318,30);carText.BackColor=speedText.BackColor=ink;
    carText.Font=speedText.Font=boldDin;
    for(int k=0;k<3;k++){
     meters[k].Font=boldDin;meters[k].ForeColor=ChartColors()[k];meters[k].BackColor=ink;
    }
    foreach(Control c in side.Controls)if(c.Tag as string=="legend"){
     int idx=c.Text=="Stick"?0:c.Text=="Output"?1:2;
     c.Bounds=new Rectangle(52+idx*131,593,120,26);c.BackColor=ink;
    }
   }
   else trace.Bounds=new Rectangle(23,68,316,129);
   rim.Bounds=new Rectangle(0,39,460,404);rim.Visible=race;
   side.ResumeLayout(true);FitWindow();
   Text=Build+(race?"   /   Motorsport":"   /   EVO");
   Choose(currentTab);ResumeLayout(true);Invalidate(true);
   StylePreferences();
   if(persist)Attempt(()=>AtomicText(root+"Theme.ini",race?"Motorsport":"Teal"));
  }
  void Style(Control c){
   bool header=(c.Tag as string)=="heading",bold=header||(c.Tag as string)=="legend";
   if(c is SoftButton&&c.Text=="Save settings")bold=true;
   c.Font=race?(bold?boldDin:din):(bold?strong:regular);
   c.BackColor=c is Panel||c.Parent==this?ink:surface;
   c.ForeColor=(c.Tag as string)=="muted"?muted:Color.WhiteSmoke;
   if(c.Tag as string=="angle"){c.Font=angleFont;c.ForeColor=c==heldAngle?hot:Color.WhiteSmoke;}
   if(c is TextBox||c is ListBox||c is ComboBox)c.BackColor=ink;
   if(c is SoftButton)((SoftButton)c).primary=c.Text=="Save settings";
   if(c.Tag as string=="stat"){((Label)c).TextAlign=ContentAlignment.MiddleRight;c.ForeColor=hot;c.Font=race?boldDin:strong;}
   if(c is Label&&c.AutoSize&&header){c.Padding=new Padding(4,0,5,0);c.MinimumSize=new Size(TextRenderer.MeasureText(L(c.Text),c.Font).Width+10,0);}
   if(c==reading||c==info)c.BackColor=surface;

   if(c is ComboBox)((ComboBox)c).FlatStyle=FlatStyle.Flat;
  }
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);Box(e.Graphics,new Rectangle(13+panelOffset+AutoScrollPosition.X,574+AutoScrollPosition.Y,337,122),surface,edge,race?2:18);
  }
 }
}

