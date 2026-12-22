using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

sealed class Habitat {
 // Deep and shallow water, sand, shaded grass, turf, tree shadow, leaf, highlight, foam.
 static int[,] tones={
 {0x005466,0x33d7bf,0xffdb94,0x225837,0x77ae46,0x0d402f,0x388039,0xb6df59,0xe8fff2},
 {0x02091e,0x163c7b,0x4caafa,0x081632,0x17496c,0x0a2445,0x236b91,0x66f5ff,0x59d9ff},
 {0x062f3a,0x398975,0xdac682,0x14392b,0x698941,0x193e28,0x4c8839,0xc0df71,0xffefd4},
 {0x442445,0xe48e57,0xffcf82,0x613326,0xa47734,0x5c261d,0xcd6329,0xffd26b,0xffefb5},
 {0x062b55,0x2483a5,0xf5ffff,0x98c9e6,0xe3fbff,0x1f4454,0x5e919c,0xf4ffff,0xf8ffff},
 {0x391f52,0xb48bae,0xffdfbf,0x492c47,0x8e5963,0x6a364d,0xe5879d,0xffdfdc,0xffedef},
 {0x063650,0x168ca4,0xf6b080,0x214a42,0x679365,0x0c3931,0x378572,0x88daa6,0xffedcd},
 {0x190f27,0x772d3e,0xfc8840,0x241e29,0x61434c,0x301b1b,0xa34826,0xffab43,0xffbd68},
 {0x051429,0x236469,0x84b9b2,0x102e34,0x355d53,0x082329,0x1f5a48,0x8dc695,0xd1fff5},
 {0x033e73,0x3de2d9,0xffedc4,0xbe965e,0xf5dda2,0x26432a,0x5b892e,0xcce36a,0xffffff}};
 public int Id;
 public SkyState Sky;
 public int this[int n]{get{
  int c=tones[Id==16?4:Id,n];
  return Id==0&&Sky!=null&&n>=3&&n<=7?Sky.Foliage(c,n):c;
 }}
 public Habitat(int id){Id=id;}
 public static Color C(int rgb,int alpha=255){return Color.FromArgb(alpha,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
 public static int Mix(int a,int b,double t){
  t=Math.Min(1,Math.Max(0,t));int m=(int)(t*256),k=256-m;
  return (int)(((long)(a&0xff00ff)*k+(long)(b&0xff00ff)*m)>>8)&0xff00ff | (((a&0xff00)*k+(b&0xff00)*m)>>8)&0xff00;
 }
 static float Hash(int x,int y){
  int i=unchecked(x*1619+y*31337);i=(i<<13)^i;
  return (unchecked(i*(i*i*15731+789221)+1376312589)&0xffff)/65535f;
 }
 static float N(float x,float y){
  int i=(int)x,j=(int)y; x-=i;y-=j;x*=x*(3-2*x);y*=y*(3-2*y);
  return (Hash(i,j)*(1-x)+Hash(i+1,j)*x)*(1-y)+(Hash(i,j+1)*(1-x)+Hash(i+1,j+1)*x)*y;
 }
 public void Ocean(Bitmap water){
  if(Id>=10&&Id!=16){Studio.Background(water,Id);return;}
  int w=water.Width,h=water.Height;
  // Static multi-scale seabed, generated once at half resolution.
  using(var b=new Bitmap((w+1)/2,(h+1)/2,PixelFormat.Format32bppPArgb)){
   var bits=b.LockBits(new Rectangle(0,0,b.Width,b.Height),ImageLockMode.WriteOnly,b.PixelFormat);
   int[] row=new int[b.Width];
   for(int y=0;y<b.Height;y++){
    for(int x=0;x<b.Width;x++){
     float u=x*5f/b.Width+Id*8+1,v=y*3f/b.Height+4;
     float f=N(u,v)*.51f+N(u*3,v*3)*.26f+N(u*8,v*8)*.13f+N(u*23,v*23)*.07f+N(u*59,v*59)*.03f;
     double t=.14+f*.79+.12*Math.Cos(u+v);
     if(Id==1||Id==8)t*=.65;
     if(Id==3)t+=.25*Math.Cos(u*2+v*.45);
     if(Id==7)t*=.66;
     if(Id==9)t=.14+f*.77+.27*Math.Cos(u*.87+v*.63+1.7*f);
     int c=Mix(this[0],this[1],t);
     if(f>.565)c=Mix(c,this[0],(f-.565)*(2+Hash(x,y)*4));
     if(Id==9){
      float light=N(u*17+f*3,v*23-f*4);
      c=Mix(c,0xd0ffff,Math.Max(0,.085-Math.Abs(light-.54))*(.14+1.35*t));
     }
     if(Id==4||Id==0)c=Mix(c,0xeeffff,Math.Max(0,.026-Math.Abs(N(u*13,v*13)-.5))*1.65);
     row[x]=c|unchecked((int)0xff000000);
    }
    Marshal.Copy(row,0,bits.Scan0+y*bits.Stride,b.Width);
   }
   b.UnlockBits(bits);
   using(Graphics g=Graphics.FromImage(water)){
    g.InterpolationMode=InterpolationMode.HighQualityBilinear;g.DrawImage(b,new Rectangle(-1,-1,w+2,h+2));
    g.SmoothingMode=SmoothingMode.AntiAlias;
    Random r=new Random(938+Id*641);
    float s=Math.Max(.68f,h/1080f);
    for(int i=0;i<w*h/1650;i++){
     float x=r.Next(w),y=r.Next(h),radius=(float)r.NextDouble()*1.25f*s;
     using(var p=new SolidBrush(C(this[8],r.Next(25,118))))g.FillEllipse(p,x,y,radius*2,radius*2);
    }
    if(Id==16){
     for(int i=0;i<80;i++){
      int x=r.Next(w),y=r.Next(h);
      using(var p=new Pen(C(0x71ddef,r.Next(25,75)),1.2f*s))g.DrawArc(p,x,y,r.Next(14,48)*s,9*s,20,105);
     }
     return;
    }
    int groups=Math.Max(4,w*h/145000);
    for(int i=0;i<groups;i++){
     int x=r.Next(w),y=r.Next(h);
     for(int k=0;k<r.Next(3,10);k++){
      var st=g.Save();g.TranslateTransform(x+r.Next(-65,66)*s,y+r.Next(-65,66)*s);
      g.RotateTransform(r.Next(360));float z=s*(float)(r.NextDouble()*.75+.5);g.ScaleTransform(z,z);
      Detail(g,r,k);g.Restore(st);
     }
    }
   }
  }
 }
 void Detail(Graphics g,Random r,int k){
  if(Id==2){
   using(var b=new SolidBrush(C(0x0e2e24,130)))g.FillEllipse(b,-16,-13,36,36);
   using(var b=new LinearGradientBrush(new Rectangle(-17,-17,34,34),C(0x97be58),C(0x306340),60f))g.FillPie(b,-17,-17,34,34,12,329);
   using(var p=new Pen(C(0xd9f088,74),.7f))for(int n=0;n<10;n++){g.RotateTransform(36);g.DrawLine(p,0,0,15,0);}
   if(k%3==0){for(int n=0;n<11;n++){g.RotateTransform(137);using(var p=new SolidBrush(C(n<6?0xff94ad:0xffe6e9)))g.FillEllipse(p,-3,-12+n*.5f,6,12-n*.5f);}g.FillEllipse(Brushes.Gold,-2,-2,4,4);}
  }else if(Id==4){
   var pts=new[]{new Point(-18,1),new Point(-7,-16),new Point(12,-10),new Point(18,9),new Point(4,17),new Point(-12,10)};
   using(var b=new SolidBrush(C(0x1e6087,170)))g.FillPolygon(b,pts);g.TranslateTransform(-1,-4);
   using(var b=new LinearGradientBrush(new Rectangle(-18,-16,36,33),C(0xf8ffff),C(0x96dce5),45f))g.FillPolygon(b,pts);
  }else if(Id==6){
   for(int i=0;i<9;i++){g.RotateTransform(40);using(var p=new Pen(C(k%2==0?0xf47364:0xfee8aa,120),2)){p.EndCap=LineCap.Round;int a=r.Next(6,21);g.DrawLine(p,0,0,a,0);g.DrawLine(p,a*.6f,0,a*.7f,-4);}}
  }else if(Id==3||Id==5){
   using(var b=new SolidBrush(C(Id==5?0xffc7cf:0xffc153,184)))g.FillEllipse(b,-3,-6,6,12);
   using(var p=new Pen(C(0xffffff,95)))g.DrawLine(p,0,0,0,5);
  }else if(Id==1||Id==7||Id==8){
   for(int j=6;j>=1;j--)using(var b=new SolidBrush(C(this[8],j==1?204:12)))g.FillEllipse(b,-j*1.6f,-j*1.6f,3.2f*j,3.2f*j);
   if(Id==1&&k==0)using(var pen=new Pen(C(0x579eff,83),1.2f)){
    for(int n=-2;n<=2;n++)g.DrawBezier(pen,n*2,0,n*2,9,n*5,10,n*3,19);
    g.DrawArc(pen,-9,-8,18,16,165,208);
   }
  }else if(Id==9){
   using(var pen=new Pen(C(0xfffefa,90),1.5f))g.DrawArc(pen,-26,-13,52,26,4,110);
  }else{
   using(var b=new SolidBrush(C(0x013c4d,82)))for(int i=0;i<14;i++){g.RotateTransform(137);g.FillEllipse(b,-1.4f,r.Next(8,27),2.8f,8);}
  }
 }
}
