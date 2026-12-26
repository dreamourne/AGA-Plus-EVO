using System;
using System.Collections.Generic;
partial class AGA {
 // During the linear part a constant telemetry delay shifts the intercept,
 // not the slope. Exclude the end stops and verify the entire clipped curve.
 class RangeFit {
  struct Point { public double axis,angle; }
  readonly List<Point> samples=new List<Point>();
  public void Add(double axis,double angle){
   if(axis>.04&&axis<.965&&angle>0&&angle<65)
    samples.Add(new Point{axis=axis,angle=angle});
  }
  public double Estimate(double max){
   if(!(max>10&&max<65))return 0;
   double x=0,y=0,xx=0,xy=0,min=1,peak=0,last=0;
   int n=0;
   foreach(Point p in samples){
    double a=p.axis,b=p.angle/max;
    if(a<last||a-last>.23)return 0;
    last=a;
    if(b<.15||b>.89||a<.08)continue;
    min=Math.Min(min,a);peak=Math.Max(peak,a);
    x+=a;y+=b;xx+=a*a;xy+=a*b;n++;
   }
   if(n<8||peak-min<.155||last<.90)return 0;
   double slope=(n*xy-x*y)/(n*xx-x*x);
   double scale=1/slope,delay=(x-y*scale)/n;
   if(!(scale>=.345&&scale<=1.07&&delay>=-.025&&delay<=.075))return 0;
   double error=0;
   foreach(Point p in samples){
    double d=p.angle/max-U((p.axis-delay)/scale);
    if(Math.Abs(d)>.055)return 0;
    error+=d*d;
   }
   if(error/samples.Count>.0004)return 0;
   return scale>=.98?1:Math.Max(.35,Math.Ceiling(scale*1000)/1000+.003);
  }
 }
}
