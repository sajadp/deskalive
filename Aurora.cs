using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// A small light field, mirrored into the lake with a delayed surface wave.
// Stars and mountain ridges are seeded once. No screen-sized particle buffers.
sealed class Aurora:IDisposable {
 readonly Bitmap light;
 readonly int w,h,horizon;
 readonly float[] height,gleam;
 readonly int[] ridge;
 readonly Point[] stars;
 internal Size Resolution{get{return light.Size;}}
 float energy;
 internal int Palette;
 internal float Intensity=1;
 float time,elapsed,x=.53f,y=.4f,ripple,rippleX,rippleY,quiet;
 Point last;
 static float Sin(double t){return (float)Math.Sin(t);}
 static float Clamp(float a){return Math.Min(1,Math.Max(0,a));}
 public static void Backdrop(Bitmap b){
  using(var g=Graphics.FromImage(b)){
   var r=new Rectangle(Point.Empty,b.Size);
   using(var ink=new LinearGradientBrush(r,Color.FromArgb(38,55,88),Color.FromArgb(6,11,29),50f))g.FillRectangle(ink,r);
   g.SmoothingMode=SmoothingMode.AntiAlias;
   float w=b.Width,h=b.Height;
   for(int i=0;i<34;i++){
    float d=i*.007f;
    using(var pen=new Pen(Color.FromArgb(30,80,184,207),1.1f))
     g.DrawBezier(pen,-.1f*w,h*(.54f+d),.37f*w,h*(1.31f-d),.64f*w,h*(-.27f+d),w*1.1f,h*(.23f+d));
   }
  }
 }
 public Aurora(Size size){
  // Keep vertical detail on panoramic spans. Bound the field separately
  // from the native stars, which are drawn after compositing.
  // Favor horizontal resolution for narrow filaments and scale the
  // smoother vertical gradient independently on wide panels.
  w=Math.Max(16,Math.Min(2640,size.Width<=1280?size.Width:Math.Max(1280,(int)(size.Width*.85))));
  h=Math.Max(16,Math.Min(size.Height,Math.Min(780,Math.Max(418,1050000/w))));
  stars=new Point[Math.Max(140,Math.Min(1100,size.Width/4))];
  horizon=(int)(h*.715);
  light=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
  height=new float[w];gleam=new float[w];ridge=new int[w];
  var seed=new Random(293);
  for(int i=0;i<stars.Length;i++)stars[i]=new Point(seed.Next(w),seed.Next(horizon));
  for(int i=0;i<w;i++){
   float u=i/(float)w;
   float a=.066f+.083f*Sin(8.1*u+1)+.04f*Sin(17*u-1)+.014f*Sin(84*u)+.006f*Sin(304*u);
   ridge[i]=horizon-(int)(h*Math.Max(.012,a+seed.NextDouble()*.009));
   if((u<.15f||u>.78f)&&seed.Next(4)==0){
    int t=(int)(seed.NextDouble()*.078*h);
    for(int j=0;j<9&&j<=i;j++)ridge[i-j]=Math.Min(ridge[i-j],horizon-t+(int)(Math.Abs(j-4)*t*.22));
   }
  }
 }
 static int Pixel(float r,float g,float b){
  return unchecked((int)0xff000000)|(int)Math.Min(255,r)<<16|(int)Math.Min(255,g)<<8|(int)Math.Min(255,b);
 }
 public bool Draw(Bitmap frame,Point target,float dt,bool first,bool eco,float audio=0){
  bool sound=audio>.008f||energy>.008f;
  if(sound)quiet=0;
  elapsed+=dt;
  if(target!=last){
   quiet=0;
   if(!first&&target.Y>frame.Height*.714f&&ripple<.62f){
    ripple=1;rippleX=target.X*w/(float)frame.Width;rippleY=target.Y*h/(float)frame.Height;
   }
   last=target;
  }else quiet+=dt;
  if(!first&&(quiet>3&&eco||elapsed<(quiet>3?.15f:eco?.089f:.045f)))return false;
  float step=Math.Min(.2f,elapsed);elapsed=0;
  energy+=(audio-energy)*(1-(float)Math.Exp(-step*(audio>energy?26:6)));
  if(!sound)energy=0;
  time+=step*(1+.48f*energy);
  float follow=1-(float)Math.Exp(-step*5);
  x+=(Clamp(target.X/(float)frame.Width)-x)*follow;
  y+=(Clamp(target.Y/(float)frame.Height)-y)*follow;
  ripple=Clamp(ripple-step*.72f);
  Render();
  using(var g=Graphics.FromImage(frame)){
   g.CompositingMode=CompositingMode.SourceCopy;
   g.InterpolationMode=InterpolationMode.Bilinear;
   g.PixelOffsetMode=PixelOffsetMode.Half;
   using(var wrap=new ImageAttributes()){
    wrap.SetWrapMode(WrapMode.TileFlipXY);
    g.DrawImage(light,new Rectangle(Point.Empty,frame.Size),0,0,w,h,GraphicsUnit.Pixel,wrap);
   }
   g.CompositingMode=CompositingMode.SourceOver;
   using(var star=new SolidBrush(Color.White)){
    for(int n=0;n<stars.Length;n++){
     var p=stars[n];if(p.Y>=ridge[p.X]-2)continue;
     star.Color=Color.FromArgb((int)(124+74*Sin(n+time*1.5)),224,237,255);
     int r=n%13==0?2:1;
     g.FillRectangle(star,p.X*frame.Width/w,p.Y*frame.Height/h,r,r);
    }
   }
  }
  return true;
 }
 unsafe void Render(){
  var data=light.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,light.PixelFormat);
  try{
   int* pixels=(int*)data.Scan0;
   int stride=data.Stride/4;
   for(int i=0;i<w;i++){
    float u=i/(float)w,dx=(u-x)*5.5f;
    float attract=1/(1+dx*dx);
    float fold=Sin(61*u+2.4*Sin(17*u+time*.8)+time*.55);
    float filament=Sin(1420*u+9*fold-time*1.4);
    height[i]=h*(.362f+.014f*fold-.045f*energy+.095f*Sin(7*u+time*.42)+.058f*Sin(14*u-time*.38)+.021f*Sin(33*u+time*.62)+(y-.34f)*.43f*attract);
    gleam[i]=(.84f+.15f*Sin(101*u+time)+.075f*Sin(403*u-time*2)+.052f*Sin(834*u))*(.63f+.52f*attract)
     *(1+.13f*fold+.08f*filament+energy*(.55f+.31f*Sin(17*u-time*3)));
   }
   for(int j=0;j<horizon;j++){
    float v=j/(float)horizon,sunset=v*v*v*v;
    int* row=pixels+j*stride;
    for(int i=0;i<w;i++){
     if(j>=ridge[i]){
      float a=(j-ridge[i])/(float)horizon;
      row[i]=Pixel(9+12*v,14+13*v,35+22*v);
      if(a>.014f)row[i]=Pixel(5+25*a,11+31*a,26+36*a);
      continue;
     }
     float t=(height[i]-j)/h;
     float violet=t+.13f-.087f*(i/(float)w);
     float a1=t*(t<0?28:6),a2=violet*(violet<0?33:9);
     float f=Intensity*gleam[i]/(1+a1*a1),k=Intensity*gleam[i]/(1+a2*a2);
     float ray=Clamp(1-Math.Abs(t)*95)*f;
     float red=43*f+91*k+33*ray,green=193*f+32*k+28*ray,blue=79*f+140*k+34*ray;
     if(Palette==1){red*=.66f;blue+=.49f*green;}
     if(Palette==2){red+=.55f*green;blue+=.62f*green;green*=.54f;}
     if(Palette==3){float tmp=red;red=green+44*k;green=tmp;blue*=.78f;}
     row[i]=Pixel(5+52*sunset+red,10+89*sunset+green,34+108*v+blue);
    }
   }
   for(int j=horizon;j<h;j++){
    float v=(j-horizon)/(float)(h-horizon);
    int scan=Math.Min(horizon-1,Math.Max(0,horizon-(int)(horizon*v*.93f)+(int)(Sin(j*27+time*2)*(1+v*6))));
    int* src=pixels+stride*scan;
    float shimmer=.54f+.084f*Sin(j*123.4-time*2)+.045f*Sin(j*19+time);
    float offset=(4+v*19)*Sin(j*1.7+time*1.23);
    float d=(j-rippleY)*3;
    for(int i=0;i<w;i++){
     float edge=0;
     if(ripple>0){
      float u=i-rippleX;
      float band=Math.Abs((float)Math.Sqrt(d*d+u*u)-(1-ripple)*w*.24f);
      edge=Clamp(1-band/4)*ripple;
     }
     int p=src[Math.Min(w-1,Math.Max(0,i+(int)(offset+edge*18)))];
     pixels[j*stride+i]=Pixel(2+shimmer*((p>>16)&255)+edge*80,9+shimmer*((p>>8)&255)+edge*130,20+shimmer*(p&255)+edge*138);
    }
   }
  }finally{light.UnlockBits(data);}
 }
 public void Dispose(){light.Dispose();}
}
