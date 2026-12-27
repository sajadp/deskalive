// Offline texture atlas for the supplied, licensed 736 x 1314 portrait.
// Usage: BearRig.exe <portrait.png> <14.bin>. No network or runtime analysis.
// Coordinates stay in the artist's original pixel space, including the credit.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
class BearRig {
 static Bitmap src;
 static double Sq(double x){return x*x;}
 static double Unit(double x){return Math.Max(0,Math.Min(1,x));}
 static int Byte(double x){return (int)Math.Max(0,Math.Min(255,x+.5));}
 static Color Blend(Color a,Color b,double t){
  t=Unit(t);return Color.FromArgb(Byte(a.R+(b.R-a.R)*t),Byte(a.G+(b.G-a.G)*t),Byte(a.B+(b.B-a.B)*t));
 }
 static Color Shade(Color a,double t){return Color.FromArgb(Byte(a.R*t),Byte(a.G*t),Byte(a.B*t));}
 static Color Alpha(Color c,double a){return Color.FromArgb(Byte(255*a),c);}
 static void Add(BinaryWriter w,int width,int height,Func<int,int,Color> sample){
  using(var b=new Bitmap(width,height))using(var data=new MemoryStream()){
   for(int y=0;y<height;y++)for(int x=0;x<width;x++)b.SetPixel(x,y,sample(x,y));
   b.Save(data,ImageFormat.Png);w.Write((int)data.Length);w.Write(data.ToArray());
  }
 }
 static Color At(int x,int y){
  int yy=y<1314?y:1313-(y-1313)%65;
  if(x<=735)return src.GetPixel(Math.Max(0,x),yy);
  // Continue the right shoulder and comb the outer edge down on wide screens.
  double u=x-735;
  int sx=(int)(732-u*.18+Math.Sin(u*.17)*1.3);
  int sy=Math.Min(1301,yy-(int)(u*1.86));
  if(y<670||sy<0)return Color.FromArgb(170,144,131);
  var groom=src.GetPixel(sx,sy);
  return Shade(groom,1-.23*Unit(u/170));
 }
 static double Hand(int x,int y){
  if(y<877)return 0;
  // A soft cut around the entire clutch keeps the paw and all three claws rigidly attached.
  double lid=Unit((y-886.2)/2.3)*Unit((920-y)/4.0)*Unit((x-201)/4.0)*Unit((394-x)/4.0);
  double wall=Unit((y-911)/5.0)*Unit((1153-y)/7.0)*Unit((x-210-(y-920)*.099)/4)*Unit((384-x-(y-920)*.112)/4.0);
  double reach=Unit((1-Sq((x-158)/118.0)-Sq((y-1118)/143.0)+.20*((158-x)/118.0)*((y-1118)/143.0))*7);
  double paw=Unit((1-Sq((x-196)/97.0)-Sq((y-1060)/119.0))*8);
  double claws=Unit((x-201)/5.0)*Unit((340-x)/6.0)*Unit((y-981)/8.0)*Unit((1125-y)/6.0);
  return Math.Max(lid,Math.Max(wall,Math.Max(reach,Math.Max(paw,claws))));
 }
 static Color Body(int x,int y){
  if(y<145||x>714&&y<647||x>848)return Color.Transparent;
  var c=At(x,y);
  double edge=717+132*(1-Math.Exp(-Math.Max(0,y-646)*.0042))+2*Math.Sin(y*.23)+1.2*Math.Sin(y*1.13);
  double alpha=x>705&&y>=647?Unit((edge-x+5)/10):1;
  if(x<205||x>609||y<353){
   // Background difference preserves flyaway hairs around the ear and brow.
   double key=Math.Max(Math.Abs(c.G-144)-4,Math.Abs(c.B-131)-5);
   if(x<588||x<736||y<750)alpha*=Unit(key/22);
  }
  if(y>844&&x<407){
   var chest=Shade(At(409+(x%144),y),.68+.21*x/407);
   var a=Hand(x,y);
   if(a>0)c=Blend(c,chest,a);
   if(x<156&&y>924)alpha*=Unit((x-104+Math.Min(30,(y-975)*.065)-Math.Max(0,(y-1170)*.24))/9);
  }
  // The straw is a flexible link, reconstructed between mouth and cup each frame.
  if(y>=767&&y<=912&&x>260&&x<350){
   double q=(888-y)/121.0;
   double d=x-(298+12*q+13*q*q);
   if(Math.Abs(d)<17)c=Blend(c,At(x-31,Math.Min(870,y)),Unit((17-Math.Abs(d))/4)*Unit((y-767)/6.0));
  }
  for(int n=0;n<2;n++){
   int u=x-(n==0?318:403),v=y-(n==0?447:431);
   double r=Sq(u/(n==0?39.0:41.0))+Sq(v/44.0);
   if(r<1.12)c=Blend(c,Shade(At(214+u/2,459+v/2),.82+.18*n),Unit((1.12-r)*6));
  }
  return Alpha(c,alpha);
 }
 static void Main(string[] args){
  using(src=new Bitmap(args[0]))using(var data=new MemoryStream())using(var w=new BinaryWriter(data)){
   if(src.Width!=736||src.Height!=1314)throw new InvalidDataException("Portrait size");
   Add(w,960,540,(x,y)=>Blend(Color.FromArgb(178,157,144),Color.FromArgb(149,123,110),.26+Sq((x-480)/610.0)+Sq((y-230)/796.0)));
   Add(w,960,1378,Body);
   Add(w,400,400,(i,j)=>Alpha(At(i+10,j+870),Hand(i+10,j+870)));
   for(int n=0;n<2;n++){
    int cx=n==0?318:403,cy=n==0?447:431,px=n==0?327:404,py=n==0?445:434;
    Add(w,94,96,(i,j)=>{
     var x=i-47;var y=j-48;
     double r=Math.Sqrt(Sq((x-.08*y)/(n==0?37.7:39.6))+Sq(y/41.6));
     var c=At(x+cx,y+cy);
     double d=Math.Sqrt(Sq(x+cx-px)+Sq(y+cy-py));
     var sclera=Shade(Color.FromArgb(238,237,241),1.01-.18*r*r+.085*x/40-.058*y/39);
     return Alpha(Blend(c,sclera,(23-d)/5),Unit((1.14-r)*11));
    });
    Add(w,42,42,(i,j)=>Alpha(At(px+i-21,py+j-21),Unit((1.04-Math.Sqrt(Sq((i-21)/17.2)+Sq((j-21)/17.7)))*18)));
   }
   File.WriteAllBytes(args[1],data.ToArray());
  }
 }
}
