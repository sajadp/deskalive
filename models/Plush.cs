// Bake original, layered mohair sculptures. No files are read except the new
// background in 13.bin. Hair strands are groomed on the 3D surfaces here,
// never regenerated per frame on the desktop.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class Plush {
 static Random dice=new Random(859);
 static double Noise(){return dice.NextDouble();}
 static double Unit(double x){return Math.Max(0,Math.Min(1,x));}
 static double Sq(double x){return x*x;}
 static double Oval(double x,double y,double w,double h){return Math.Min(w,h)*(1-Sq(x/w)-Sq(y/h));}
 static double Join(double a,double b,double k){
   return Math.Max(a,b)+Sq(Math.Max(k-Math.Abs(a-b),0))/(4*k);
 }
 // A single, low pear silhouette. The forearms are grown from continuous
 // curved surfaces instead of adding individual finger capsules.
 static double Field(int part,double x,double y){
   if(part==1){
     var h=y+87;
     double t=Unit((h+127)/313);
     double w=117+164*t*t*(3-2*t);
     double cap=Math.Min(0,h+25)/133;
     return w*(1-Sq(x/w)-Sq(cap)-Sq(Math.Max(0,h-185)/310));
   }
   if(part==2||part==4){
     // Two broad paws curl under the cushion. The thumb and the top
     // of the paw grow out of a single padded surface.
     double back=Oval(x-69,y+3,57,78);
     double elbow=Oval(x-41,y-42,74,60);
     double arm=Oval(x+15,y-42-.105*x,103,54);
     double palm=Oval(x+72,y-9+.28*(x+62),69,49);
     double tip=Oval(x+106,y+16,26,36);
     double thumb=Oval(x+56,y+20,27,37);
     return Join(Join(back,elbow,66),Join(arm,Join(palm,Join(tip,thumb,22),30),40),37);
   }
   if(part==3){
      // Two softly inflated lobes meet at a slightly sunken centre seam.
      double u=x/131.0,d=Math.Sqrt(u*u+.003);
      double mid=-26+3*u;
      double top=38+67*(1-Math.Exp(-d*6));
      double low=132-107*d+78*d*d;
      double v=(y-mid)/(y<mid?top:low);
      return 116*(1-d*d-v*v);
   }
   return Oval(x,y,10,8);
 }
 static double Z(int k,double x,double y){
   double d=Field(k,x,y);
   if(k==3){
    double center=Math.Sqrt(x*x+100);
    double lobe=1+.28*Math.Exp(-Sq((center-60)/41)-Sq((y+54)/55));
    double seam=1-.18*Math.Exp(-Sq(x/23)-Sq((y+60)/45));
    return 7.7*Math.Sqrt(Math.Max(0,d))*lobe*seam;
   }
   return Math.Sqrt(Math.Max(0,d)*(k==1?130:k==2||k==4?58:32));
 }
 static int Clip(double x){return (int)Math.Max(0,Math.Min(255,x));}
 static Color ColorAt(int k,double x,double y,double z,double nx,double ny,double nz,double variation,int alpha){
   double key=Math.Max(0,-nx*.54-ny*.73+nz*.54);
   double rim=Math.Pow(Math.Max(0,nx*.83-ny*.36-nz*.36),2);
   double ao=0,rose=0;
   if(k==1){
     ao=61*Math.Exp(-Sq(x/171)-Sq((y-30)/92))+13*Math.Exp(-Sq((Math.Abs(x)-24)/23)-Sq((y+163)/25));
     rose=Unit((y+128)/110)*Unit(1-Math.Abs(x)/156);
   }
   if(k==2||k==4){
     ao=21*Unit((y+6)/70)+9*Unit(x/56)+12*Unit((-x-62)/58);
     rose=Unit((-x+41)/142)*Unit((-y+46)/76)*.61;
   }
   double v=64*key+52*rim+variation-ao+10*nz;
   if(k==3){
     double a=54*key+23*rim+variation-16*Unit((y+28)/114);
     double knit=6*Math.Cos(x*1.82+Math.Sin(y*.93)) + 6*Math.Cos(y*1.85+1.8*Math.Cos(x*.91));
     return Color.FromArgb(alpha,Clip(197+a+knit),Clip(74+a*1.38+knit),Clip(116+a*1.73+knit));
   }
   double a0=k==1?-2:1;
   double wool=3*Math.Sin(.34*x-.08*y+Math.Sin(x*.11+y*.15));
   return Color.FromArgb(alpha,Clip(166+v+a0+15*rose+wool),Clip(146+v+a0-6*rose+wool),
      Clip(203+v*.78+a0-4*rose+wool));
 }
 static Bitmap Make(int part,int w,int h){
   const int ss=2;
   var result=new Bitmap(w*2,h*2,PixelFormat.Format32bppArgb);
   using(var layer=new Bitmap(w*ss,h*ss,PixelFormat.Format32bppArgb)){
    // Start with a continuous shaded surface under the hair.
    for(int j=0;j<h*ss;j++)for(int i=0;i<w*ss;i++){
     double x=(i+.5)/ss-w*.5,y=(j+.5)/ss-h*.5;
     double z=Z(part,x,y);
     if(z<=0){
      if(part==2||part==4||part==3){
       double q=Field(part,x-2,y-8);
       double shadow=Unit((q+57)/58)*Unit((w*.5-Math.Abs(x))/14)*Unit((h*.5-Math.Abs(y))/14);
       if(part!=3)shadow*=Unit((-x+36)/92)*.55;
       int alpha=Clip((part==3?115:94)*shadow*shadow);
       if(alpha>0)layer.SetPixel(i,j,Color.FromArgb(alpha,69,34,93));
      }
      continue;
     }
     double nx=Z(part,x-.5,y)-Z(part,x+.5,y),ny=Z(part,x,y-.5)-Z(part,x,y+.5);
     double n=1/Math.Sqrt(1+nx*nx+ny*ny);
     layer.SetPixel(i,j,ColorAt(part,x,y,z,nx*n,ny*n,n,13*(Noise()-.5),255));
    }
    using(var g=Graphics.FromImage(layer))using(var pen=new Pen(Color.White)){
     g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(ss,ss);g.TranslateTransform(w/2,h/2);
     int count=(int)(w*h*(part==3?2.3:4.8));
     for(int i=0;i<count;i++){
      double x=w*(Noise()-.5),y=h*(Noise()-.5),z=Z(part,x,y);
      if(z<=0)continue;
      double nx=Z(part,x-.5,y)-Z(part,x+.5,y),ny=Z(part,x,y-.5)-Z(part,x,y+.5);
      double n=1/Math.Sqrt(1+nx*nx+ny*ny);nx*=n;ny*=n;
      double fluff=part==3?3.7:part==1?7.2:7.9;
      double length=(.24+.95*Noise())*fluff;
      double side=.14*Math.Sin(x*.32+y*.13)+.18*Math.Cos(y*.184+x*.09)+.72*(Noise()-.5);
      double dx=length*(nx*.83+side-.12),dy=length*(ny*.73+.47+.71*(Noise()-.5));
      double curl=(Noise()-.5)*length*.73;
      pen.Color=ColorAt(part,x,y,z,nx,ny,n,(Noise()-.44)*55,part==3?76:(int)(66+Noise()*116));
      pen.Width=(float)(.15+Noise()*.54);
      g.DrawBezier(pen,(float)x,(float)y,(float)(x+dx*.32+curl),(float)(y+dy*.28),
        (float)(x+dx*.7+curl),(float)(y+dy*.63-curl*.3),(float)(x+dx),(float)(y+dy));
     }
    }
    using(var g=Graphics.FromImage(result)){
     g.InterpolationMode=InterpolationMode.HighQualityBicubic;
     g.DrawImage(layer,0,0,w*2,h*2);
    }
   }
   return result;
 }
 public static void Main(){
  byte[] sky;
  using(var r=new BinaryReader(File.OpenRead("13.bin")))sky=r.ReadBytes(r.ReadInt32());
  int[] w={0,608,324,316,324},h={0,556,306,274,306};
  using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream)){
    writer.Write(sky.Length);writer.Write(sky);
    for(int k=1;k<=4;k++)using(var part=Make(k,w[k],h[k]))using(var data=new MemoryStream()){
     part.Save(data,ImageFormat.Png);
     writer.Write((int)data.Length);writer.Write(data.ToArray());
     Console.WriteLine("Baked plush layer "+k);
     GC.Collect();
    }
    writer.Flush();
    File.WriteAllBytes("13.bin",stream.ToArray());
  }
 }
}
