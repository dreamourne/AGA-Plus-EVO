using System;
using System.Drawing;
using System.Windows.Forms;
partial class AGA {
 partial class PanelForm {
  sealed class TutorialCanvas:Control {
   public TutorialCanvas(){
    SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|
     ControlStyles.OptimizedDoubleBuffer|ControlStyles.Opaque,true);
    TabStop=false;
   }
   protected override void OnPaint(PaintEventArgs e){
    // Clear only the off-screen buffer, then present the completed frame.
    e.Graphics.Clear(BackColor);
    base.OnPaint(e);
   }
  }
  Form SetupMovie(){
   var f=Dialog(510,344);
   f.Text=T("Setup tutorial   /   Simulation","Инструкция   /   Демонстрация");
   string[] captions={
    T("Connect a single XInput pad. Move the left stick.","Подключите один геймпад XInput. Отклоните левый стик."),
    T("In Configure vJoy, check Enable vJoy at the bottom left and X under Axes. Click Apply if available.","В Configure vJoy проверьте Enable vJoy внизу слева и X в Axes. Нажмите Apply, если доступно."),
    T("In EVO, clear the steering binding only. Keep your pedals.","В EVO удалите только привязку руля. Оставьте газ и тормоз."),
    T("Open Wheel in EVO. In AGA Plus confirm Bind steering axis.","Откройте Wheel. В AGA Plus подтвердите привязку оси руля."),
    T("Click Steering in EVO within 8 seconds. Release the stick and triggers. Wait for the virtual pulse.","За 8 секунд нажмите Steering в EVO. Отпустите стик и курки. Дождитесь импульса оси."),
    T("Check the binding. Press Drive with Auto Calibration on. Stay still until centred. Brake cancels.","Проверьте ось. При включённой автокалибровке нажмите Drive. Стойте до возврата в центр. Тормоз отменяет замер.")
   };
   string[] titles={"XInput    /    Xbox","Configure vJoy    /    Device 1","Gamepad    /    Steering","AGA Plus    /    EVO","Wheel    /    Steering","Drive    /    Auto Calibration"};
   int[] duration={4,5,5,4,9,6};
   int page=0;
   var clock=System.Diagnostics.Stopwatch.StartNew();
   var title=Line(f,16,32,true);var note=Line(f,194,80,false);
   var canvas=new TutorialCanvas{Bounds=new Rectangle(24,53,460,125),BackColor=surface};
   f.Controls.Add(canvas);
   var timer=new Timer{Interval=30};
   int displayed=-1;
   Button back=null,forward=null;
   Action draw=delegate{
    if(page!=displayed){
     displayed=page;
     title.Text="0"+(page+1)+" / 06      "+titles[page];
     back.Enabled=page>0;forward.Enabled=page<titles.Length-1;
     note.Text=captions[page];
    }
    canvas.Invalidate();
   };
   canvas.Paint+=delegate(object sender,PaintEventArgs ev){
    double t=Math.Min(clock.Elapsed.TotalSeconds,duration[page]);
    var g=ev.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    using(var brush=new SolidBrush(hot))using(var pen=new Pen(hot,4))using(var font=new Font("Segoe UI",17,FontStyle.Bold,GraphicsUnit.Pixel)){
     if(page==0||page==5){
      double input=page==0?Math.Sin(t*Math.PI/2):Math.Pow(Math.Sin(Math.Min(1,t/5)*Math.PI),2);
      g.DrawLine(Pens.Gray,50,65,410,65);g.FillEllipse(brush,220+(int)(input*170),55,20,20);
      g.DrawString((page==0?"Stick    ":"vJoy X    ")+input.ToString("0%"),font,brush,165,15);
     }else{
      string label=page==1?(t<2?"[ X ]    Enable vJoy":t<3.5?"Axes     /     [ X ]    X":"Apply"):page==2?(t<2?"L Stick                  [ X ]":"—"):page==3?L("Bind steering axis"):t<8?"Steering       /       "+Math.Ceiling(8-t)+" s":"vJoy X";
      g.DrawRectangle(pen,64,35,332,55);
      var size=g.MeasureString(label,font);g.DrawString(label,font,brush,(460-size.Width)/2,50);
      if(t<2)g.FillEllipse(Brushes.White,300,103-(int)(t*18),11,11);
     }
     g.FillRectangle(brush,0,121,(int)(460*Math.Min(1,t/duration[page])),4);
    }
   };
   Action replay=delegate{clock.Restart();timer.Start();draw();};
   back=WizardButton(f,24,285,110,delegate{if(page>0){page--;replay();}});
   back.Text=T("Back","Назад");
   forward=WizardButton(f,145,285,110,delegate{if(page<titles.Length-1){page++;replay();}});
   forward.Text=T("Next","Далее");
   WizardButton(f,266,285,110,replay).Text=T("Replay","Повторить");
   WizardButton(f,387,285,99,f.Close).Text=T("Close","Закрыть");
   timer.Tick+=delegate{
    if(clock.Elapsed.TotalSeconds>=duration[page])timer.Stop();
    canvas.Invalidate();
   };
   f.Shown+=delegate{clock.Restart();timer.Start();};
   f.VisibleChanged+=delegate{if(!f.Visible)timer.Stop();};
   f.Disposed+=delegate{timer.Dispose();};draw();return f;
  }
 }
}
