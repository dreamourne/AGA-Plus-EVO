using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class BuildIcon {
 static void Main(){
  int[] sizes={16,20,24,32,40,48,64,96,128,256};
  using(var stream=File.Create("Assist.ico"))
  using(var w=new BinaryWriter(stream)){
   w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)sizes.Length);
   stream.Position=6+16*sizes.Length;
   for(int i=0;i<sizes.Length;i++){
    int n=sizes[i];bool small=n<=24;
    using(var bmp=new Bitmap(n,n))
    using(var g=Graphics.FromImage(bmp)){
     g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
     g.ScaleTransform(n/128f,n/128f);
     var ink=new SolidBrush(Color.FromArgb(16,29,44));var mint=new SolidBrush(Color.FromArgb(78,244,200));
     var tile=new GraphicsPath();
     for(int j=0;j<4;j++)tile.AddArc(j==0||j==3?1:73,j<2?1:73,54,54,180+j*90,90);
     tile.CloseFigure();g.FillPath(ink,tile);
     var pad=new GraphicsPath();
     pad.AddBezier(9,87,14,44,20,31,40,35);pad.AddLine(40,35,88,35);
     pad.AddBezier(88,35,108,31,114,44,119,87);
     pad.AddBezier(119,87,122,109,107,111,99,101);
     pad.AddLine(99,101,85,86);pad.AddLine(85,86,43,86);pad.AddLine(43,86,29,101);
     pad.AddBezier(29,101,21,111,6,109,9,87);g.FillPath(Brushes.White,pad);
     g.FillEllipse(ink,30,22,68,68);
     float width=small?8:6;
     g.FillRectangle(ink,16,59-width/2,16,width);g.FillRectangle(ink,24-width/2,51,width,16);
     g.FillEllipse(ink,99,48,9,9);g.FillEllipse(ink,101,62,9,9);
     var rim=new Pen(mint,small?8:7);g.DrawEllipse(rim,38,30,52,52);
     rim.StartCap=rim.EndCap=LineCap.Round;
     g.DrawLine(rim,39,51,64,58);g.DrawLine(rim,89,51,64,58);g.DrawLine(rim,64,58,64,81);
     g.FillEllipse(mint,55,49,18,18);
     if(!small){g.FillEllipse(ink,60,54,8,8);g.FillRectangle(Brushes.White,61,26,6,9);}
     using(var m=new MemoryStream()){
      bmp.Save(m,ImageFormat.Png);int pos=(int)stream.Position;stream.Position=6+16*i;
      w.Write((byte)n);w.Write((byte)n);w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)32);w.Write((int)m.Length);w.Write(pos);
      stream.Position=pos;w.Write(m.ToArray());
      if(n==128||n==16)bmp.Save("../mark"+n+".png",ImageFormat.Png);
     }
    }
   }
  }
 }
}
