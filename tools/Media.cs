using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Globalization;
partial class AGA {
 static Color lime=Color.FromArgb(237,255,47), artInk=Color.FromArgb(14,17,21), smoke=Color.FromArgb(158,171,186), mint=Color.FromArgb(90,224,205);
 static void LabelAt(Graphics g,string text,float x,float y,float size,Color c,string face="Bahnschrift",bool bold=false){
  using(var font=new Font(face,size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
  using(var fill=new SolidBrush(c))g.DrawString(text,font,fill,x,y,StringFormat.GenericTypographic);
 }
 static void TickRing(Graphics g,float x,float y,int radius,int step){
  for(int a=-120;a<=120;a+=step){
   double r=a*Math.PI/180;
   float dx=(float)Math.Sin(r),dy=-(float)Math.Cos(r);
   int end=radius-(a%30==0?18:7);
   using(var p=new Pen(a==0?lime:a%30==0?Color.White:smoke,a==0?5:a%30==0?3:1))
    g.DrawLine(p,x+radius*dx,y+radius*dy,x+end*dx,y+end*dy);
  }
 }
 static void Banner(string path){
  using(var im=new Bitmap(1600,480))
  using(var wheel=Image.FromFile("assets/GT.png"))
  using(var g=Graphics.FromImage(im)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
   g.Clear(artInk);
   using(var back=new LinearGradientBrush(new Point(0,0),new Point(1650,480),artInk,Color.FromArgb(48,55,61)))g.FillRectangle(back,0,0,1600,480);
   using(var pen=new Pen(Color.FromArgb(33,158,171,186),2))
    for(int i=990;i<1850;i+=22)g.DrawLine(pen,i,0,i-260,480);
   using(var br=new SolidBrush(lime)){
    for(int i=0;i<3;i++)g.FillPolygon(br,new[]{new Point(97+i*21,75),new Point(110+i*21,75),new Point(96+i*21,103),new Point(83+i*21,103)});
    g.FillPolygon(br,new[]{new Point(1538,0),new Point(1600,0),new Point(1600,480),new Point(1310,480)});
   }
   LabelAt(g,"ASSETTO CORSA EVO",176,70,35,Color.White,"Bahnschrift",true);
   var state=g.Save();g.TranslateTransform(105,126);g.MultiplyTransform(new Matrix(1,0,-.16f,1,0,0));
   LabelAt(g,"AGA",0,0,150,Color.White,"Arial Black");
   LabelAt(g,"PLUS",378,0,150,lime,"Arial Black");g.Restore(state);
   LabelAt(g,"Advanced Gamepad Assist",83,331,47,smoke);
   TickRing(g,1238,342,313,3);
   g.TranslateTransform(1238,342);g.RotateTransform(14);g.DrawImage(wheel,-282,-282,564,564);
   im.Save(path,ImageFormat.Png);
  }
 }
 static void Frame(Graphics g,double t,double axis,double angle,float[] curve,int n,string phase,bool saved,double range){
  g.SmoothingMode=SmoothingMode.AntiAlias;
  g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
  g.Clear(artInk);
  LabelAt(g,"AUTO CALIBRATION",32,22,22,Color.White,"Bahnschrift",true);
  LabelAt(g,"SIMULATED   /   0 km/h",568,25,16,smoke);
  using(var grid=new Pen(Color.FromArgb(51,59,67))){
   g.DrawLine(grid,32,63,728,63);
   for(int i=0;i<=5;i++)g.DrawLine(grid,310+i*80,146,310+i*80,246);
   for(int i=0;i<=4;i++)g.DrawLine(grid,310,146+i*25,710,146+i*25);
  }
  TickRing(g,151,211,119,6);
  var state=g.Save();g.TranslateTransform(151,211);g.RotateTransform((float)(angle*3));
  using(var rimPen=new Pen(Color.FromArgb(95,108,120),17))
  using(var spokes=new Pen(Color.FromArgb(150,163,175),16))
  using(var mark=new Pen(lime,19)){
   g.DrawLine(spokes,-79,-10,0,0);g.DrawLine(spokes,0,0,79,-10);g.DrawLine(spokes,0,0,0,77);
   g.DrawEllipse(rimPen,-79,-79,158,158);g.DrawArc(mark,-79,-79,158,158,-95,10);
   g.FillEllipse(Brushes.Black,-29,-29,58,58);g.DrawEllipse(Pens.Gray,-29,-29,58,58);
   LabelAt(g,"AGA",-18,-10,17,lime,"Bahnschrift",true);
  }
  g.Restore(state);
  LabelAt(g,phase,310,86,30,saved?mint:Color.White,"Bahnschrift",true);
  using(var pen=new Pen(lime,3)){
   for(int i=1;i<=n;i++)g.DrawLine(pen,310+(i-1)*4,246-curve[i-1]*100,310+i*4,246-curve[i]*100);
   using(var dot=new SolidBrush(lime))g.FillEllipse(dot,305+n*4,241-curve[n]*100,10,10);
  }
  LabelAt(g,"vJoy X",310,269,17,smoke);LabelAt(g,(axis*100).ToString("0")+"%",310,292,26,lime);
  LabelAt(g,"Wheel angle",439,269,17,smoke);LabelAt(g,angle.ToString("0.0")+"°",439,292,26,Color.White);
  LabelAt(g,"Range",622,269,17,smoke);LabelAt(g,saved?(range*100).ToString("0.0")+"%":"—",622,292,26,mint);
 }
 // An indexed palette keeps small text sharp and avoids background dithering.
 static int[] lut=new int[32768];
 static Color[] colors=new Color[256];
 static void Prepare(){
  Color[] stops={Color.White,smoke,lime,mint,Color.FromArgb(95,108,120),Color.FromArgb(150,163,175),Color.FromArgb(51,59,67),Color.Black};
  for(int i=0;i<256;i++){
   var end=stops[i/32];int k=i%32;
   colors[i]=Color.FromArgb(artInk.R+(end.R-artInk.R)*k/31,artInk.G+(end.G-artInk.G)*k/31,artInk.B+(end.B-artInk.B)*k/31);
  }
  for(int j=0;j<lut.Length;j++){
   int best=int.MaxValue;
   for(int i=0;i<256;i++){
    int dr=(j>>10)*8+4-colors[i].R,dg=((j>>5)&31)*8+4-colors[i].G,db=(j&31)*8+4-colors[i].B;
    int e=dr*dr+dg*dg+db*db;
    if(e<best){best=e;lut[j]=i;}
   }
  }
 }
 static void Indexed(Bitmap bmp,Stream ms){
  var box=new Rectangle(0,0,bmp.Width,bmp.Height);
  var src=bmp.LockBits(box,ImageLockMode.ReadOnly,PixelFormat.Format32bppArgb);
  int[] px=new int[box.Width*box.Height];System.Runtime.InteropServices.Marshal.Copy(src.Scan0,px,0,px.Length);bmp.UnlockBits(src);
  using(var result=new Bitmap(box.Width,box.Height,PixelFormat.Format8bppIndexed)){
   var pal=result.Palette;for(int i=0;i<256;i++)pal.Entries[i]=colors[i];result.Palette=pal;
   var dst=result.LockBits(box,ImageLockMode.WriteOnly,result.PixelFormat);
   byte[] bytes=new byte[px.Length];
   for(int i=0;i<px.Length;i++){
    int p=px[i];bytes[i]=(byte)lut[((p>>9)&31744)|((p>>6)&992)|((p>>3)&31)];
   }
   System.Runtime.InteropServices.Marshal.Copy(bytes,0,dst.Scan0,bytes.Length);result.UnlockBits(dst);
   result.Save(ms,ImageFormat.Gif);
  }
 }
 static void WriteFrame(BinaryWriter writer,Bitmap bmp,int n){
  using(var ms=new MemoryStream()){
   Indexed(bmp,ms);byte[] d=ms.ToArray();
   int table=3*(2<<(d[10]&7)),pos=13+table;
   while(d[pos]==33){pos+=2;while(d[pos]>0)pos+=d[pos]+1;pos++;}
   if(d[pos]!=44||d[d.Length-1]!=59)throw new Exception("Unknown GIF layout");
   if(n==0){
    writer.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a"));writer.Write(d,6,4);
    writer.Write((byte)112);writer.Write((ushort)0);
    writer.Write(new byte[]{33,255,11});writer.Write(System.Text.Encoding.ASCII.GetBytes("NETSCAPE2.0"));
    writer.Write(new byte[]{3,1,0,0,0});
   }
   writer.Write(new byte[]{33,249,4,4});writer.Write((ushort)(n==100?165:5));writer.Write((ushort)0);
   writer.Write(d,pos,9);writer.Write((byte)(128|(d[10]&7)));writer.Write(d,13,table);
   writer.Write(d,pos+10,d.Length-pos-11);
  }
 }
 public static void Art(){
  System.Threading.Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
  Prepare();Banner("docs/banner.png");
  var car=new CarLock(Path.Combine(Path.GetTempPath(),"AGA-demo-"+Guid.NewGuid().ToString("N")));car.Select("Demo");
  var sweep=new AutoLock();double axis=0;float[] curve=new float[101];
  using(var stream=new BinaryWriter(File.Create("docs/calibration.gif")))
  using(var im=new Bitmap(760,350))
  using(var g=Graphics.FromImage(im)){
   for(int i=0;i<=500;i++){
    double t=i*.01,angle=32*Math.Min(1,axis/.72);
    axis=sweep.Step(car,t,i,true,0,0,0,0,0,0,angle<1,angle,true,axis);
    if(i%5!=0)continue;
    int n=i/5;curve[n]=(float)axis;
    bool done=car.range>0;
    string phase=done?"Calibration saved":!sweep.Busy?"Checking centre":sweep.progress>=90?"Returning to centre":axis>=1?"Measuring full lock":"Turning right";
    Frame(g,t,axis,angle,curve,n,phase,done,car.range);
    WriteFrame(stream,im,n);
   }
   stream.Write((byte)59);
  }
  Console.WriteLine("Lock {0} / range {1}",car.degrees,car.range);
  if(car.degrees!=32||Math.Abs(car.range-.72)>.01||axis!=0)throw new Exception("Unexpected calibration");
 }
}
class BetaArt {public static int Main(){try{AGA.Art();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}}}
