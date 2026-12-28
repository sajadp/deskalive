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
 internal Bands Signal;
 internal bool Listening;
 readonly bool direct;
 internal Bitmap Surface{get{return direct?light:null;}}
 internal int Palette;
 internal float Speed=1;
 // Lookup the two curtain envelopes in normalized space. Quarter-pixel or
 // finer at our internal resolutions; no division in the inner sky loop.
 const int Q=4096;
 static readonly float[] field=new float[Q*4],violetField=new float[Q*4],edgeField=new float[Q*4];
 static Aurora(){
  for(int i=0;i<field.Length;i++){
   float t=(i-2*Q)/(float)Q, a=t*(t<0?28:6), b=t*(t<0?33:9);
   field[i]=1/(1+a*a);violetField[i]=1/(1+b*b);edgeField[i]=Clamp(1-Math.Abs(t)*95)*field[i];
  }
 }
 // Three 21-bit lanes leave enough headroom for amplitude and colour
 // variation. Bake the two independent glow profiles when the palette changes.
 sealed class Curves {
  internal readonly ulong[] main=new ulong[4*Q],violet=new ulong[4*Q];
  public Curves(int palette){
   for(int i=0;i<main.Length;i++){
    main[i]=Rgb(palette,field[i],0,edgeField[i]);
    violet[i]=Rgb(palette,0,violetField[i],0);
   }
  }
  static ulong Rgb(int palette,float f,float k,float ray){
   float red=43*f+91*k+33*ray,green=193*f+32*k+28*ray,blue=79*f+140*k+34*ray;
   if(palette==1){red*=.66f;blue+=.49f*green;}
   if(palette==2){red+=.55f*green;blue+=.62f*green;green*=.54f;}
   if(palette==3){float tmp=red;red=green+44*k;green=tmp;blue*=.78f;}
   return ((ulong)(red*4+.5f)<<42)|((ulong)(green*4+.5f)<<21)|(ulong)(blue*4+.5f);
  }
 }
 Curves colors;
 int tint=-1;
 readonly int[] baseY,secondY;
 readonly uint[] strength;
 int[] mapX,weight;
 uint[] previousRow,nextRow;
 unsafe void Expand(uint* pixels,uint[] expanded){
  for(int i=0;i<expanded.Length;i++){
   int k=mapX[i];expanded[i]=Mix(pixels[k],pixels[k+1],(uint)weight[i]);
  }
 }
 static int Pack(float r,float g,float b){
  return unchecked((int)0xff000000)|((r>=255?255:(int)r)<<16)|((g>=255?255:(int)g)<<8)|(b>=255?255:(int)b);
 }
 internal float Intensity=1;
 internal float Brightness {get{return Listening?.28f+1.12f*energy:1+.94f*energy;}}
 readonly float aspect;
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
 public Aurora(Size size,bool presentDirect=false){
  direct=presentDirect;
  // Keep vertical detail on panoramic spans. Bound the field separately
  // from the native stars, which are drawn after compositing.
  // Favor horizontal resolution for narrow filaments and scale the
  // smoother vertical gradient independently on wide panels.
  bool panoramic=size.Width>size.Height*2.7;
  w=Math.Max(16,Math.Min(panoramic?2368:1408,size.Width));
  h=Math.Max(16,Math.Min(size.Height,Math.Min(640,Math.Max(418,680000/w))));
  if(direct){
   w=Math.Min(w,panoramic?1440:896);
   h=Math.Min(h,panoramic?316:360);
  }
  aspect=size.Width*(float)h/(size.Height*(float)w);
  stars=new Point[Math.Max(140,Math.Min(1100,size.Width/4))];
  horizon=(int)(h*.715);
  light=new Bitmap(w,h,PixelFormat.Format32bppPArgb);
  strength=new uint[w];baseY=new int[w];secondY=new int[w];height=new float[w];gleam=new float[w];ridge=new int[w];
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
  // A budgeted display timer already accounts for Eco and CPU pressure.
  // Never gate active audio a second time inside the renderer.
  if(!first&&!sound&&(quiet>3&&eco||elapsed<(quiet>3?.12f:.022f)))return false;
  float step=Math.Min(.2f,elapsed);elapsed=0;
  energy+=(audio-energy)*(1-(float)Math.Exp(-step*(audio>energy?90:11)));
  if(!sound)energy=0;
  time+=Speed*step;
  float follow=1-(float)Math.Exp(-step*5);
  x+=(Clamp(target.X/(float)frame.Width)-x)*follow;
  y+=(Clamp(target.Y/(float)frame.Height)-y)*follow;
  ripple=Clamp(ripple-step*.56f);
  Render();
  if(direct)return true;
  ScaleField(frame);
  using(var g=Graphics.FromImage(frame)){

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
 // Integer bilinear interpolation with clamped edges. No enlarged temporary.
 static uint Mix(uint a,uint b,uint t){
  const uint mask=0xff00ff;
  return 0xff000000u|((((a&mask)*(256-t)+(b&mask)*t)>>8)&mask)|
   ((((a&65280)*(256-t)+(b&65280)*t)>>8)&65280);
 }
 unsafe void ScaleField(Bitmap frame){
  int dw=frame.Width,dh=frame.Height;
  if(mapX==null||mapX.Length!=dw){
   mapX=new int[dw];weight=new int[dw];previousRow=new uint[dw];nextRow=new uint[dw];
   for(int i=0;i<dw;i++){
    int q=Math.Max(0,Math.Min((w-1)*256,(int)((i+.5)*w*256/dw-128)));
    mapX[i]=Math.Min(w-2,q>>8);weight[i]=q-mapX[i]*256;
   }
  }
  var src=light.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,light.PixelFormat);
  try{
   var dst=frame.LockBits(new Rectangle(0,0,dw,dh),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
   try{
    int cached=-2;
    for(int j=0;j<dh;j++){
     int q=Math.Max(0,Math.Min((h-1)*256,(int)((j+.5)*h*256/dh-128))),y0=Math.Min(h-2,q>>8);
     uint v=(uint)(q-y0*256);
     uint* a=(uint*)((byte*)src.Scan0+y0*src.Stride),b=a+src.Stride/4;
     if(cached!=y0){
      if(cached+1==y0){var swap=previousRow;previousRow=nextRow;nextRow=swap;}
      else Expand(a,previousRow);
      Expand(b,nextRow);cached=y0;
     }
     uint* row=(uint*)((byte*)dst.Scan0+j*dst.Stride);
     fixed(uint* lo=previousRow,hi=nextRow){
      // Two BGRA pixels in four independent 16-bit lanes. Clamp the tail
      // separately for odd widths, which are common in scaled viewports.
      const ulong lanes=0x00ff00ff00ff00ffUL;
      ulong from=256-v,to=v;
      for(int i=0;i<dw-1;i+=2){
       ulong top=*(ulong*)(lo+i),bottom=*(ulong*)(hi+i);
       ulong rb=(((top&lanes)*from+(bottom&lanes)*to)>>8)&lanes;
       ulong ga=(((top>>8)&lanes)*from+((bottom>>8)&lanes)*to)&~lanes;
       *(ulong*)(row+i)=ga|rb;
      }
      if((dw&1)!=0)row[dw-1]=Mix(lo[dw-1],hi[dw-1],v);
     }
    }
   }finally{frame.UnlockBits(dst);}
  }finally{light.UnlockBits(src);}
 }
 unsafe void Render(){
  if(tint!=Palette||colors==null){colors=new Curves(Palette);tint=Palette;}
  var main=colors.main;var violet=colors.violet;
  var data=light.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,light.PixelFormat);
  try{
   int* pixels=(int*)data.Scan0;
   int stride=data.Stride/4;
   for(int i=0;i<w;i++){
    float u=i/(float)w,dx=(u-x)*5.5f;
    float attract=1/(1+dx*dx);
    float fold=Sin(61*u+2.4*Sin(17*u+time*.8)+time*.55);
    float filament=Sin(1420*u+9*fold-time*1.4);
    height[i]=h*(.362f+.014f*fold+.095f*Sin(7*u+time*.42)+.058f*Sin(14*u-time*.38)+.021f*Sin(33*u+time*.62)+(y-.34f)*.43f*attract);
    baseY[i]=2*Q+(int)(height[i]*Q/h);secondY[i]=baseY[i]+(int)(Q*(.13f-.087f*u));
    gleam[i]=Intensity*(.84f+.15f*Sin(101*u+time)+.075f*Sin(403*u-time*2)+.052f*Sin(834*u))*(.63f+.52f*attract)
     *(1+.13f*fold+.08f*filament)*Brightness;
    if(Listening){
     float zone=Math.Abs(2*u-1);
     float bass=Clamp(1-zone*2.4f),high=Clamp((zone-.46f)*2.1f);
     float band=Signal.Low*bass+Signal.Mid*(1-bass-high)+Signal.High*high;
     gleam[i]*=1+1.12f*band;
    }
    strength[i]=(uint)Math.Max(0,Math.Min(1023,gleam[i]*128+.5f));
   }
   for(int j=0;j<horizon;j++){
    float v=j/(float)horizon,sunset=v*v*v*v;
    int* row=pixels+j*stride;
    int offset=j*Q/h,r0=(int)(5+52*sunset),g0=(int)(10+89*sunset),b0=(int)(34+108*v);
    for(int i=0;i<w;i++){
     if(j>=ridge[i]){
      float a=(j-ridge[i])/(float)horizon;
      row[i]=Pixel(9+12*v,14+13*v,35+22*v);
      if(a>.014f)row[i]=Pixel(5+25*a,11+31*a,26+36*a);
      continue;
     }
     ulong rgb=(main[baseY[i]-offset]+violet[secondY[i]-offset])*strength[i];
     int red=r0+(int)(rgb>>51),green=g0+(int)((rgb>>30)&4095),blue=b0+(int)((rgb>>9)&4095);
     row[i]=unchecked((int)0xff000000)|((red>255?255:red)<<16)|((green>255?255:green)<<8)|(blue>255?255:blue);
    }
   }
   if(direct)for(int n=0;n<stars.Length;n++){
    int sx=stars[n].X,sy=stars[n].Y;
    if(sy>=ridge[sx]-2)continue;
    int index=sy*stride+sx;
    int old=pixels[index],star=(int)(135+52*Sin(n+time*1.5));
    pixels[index]=Pixel(Math.Max(star,(old>>16)&255),Math.Max(star,(old>>8)&255),Math.Max(star+12,old&255));
   }
   for(int j=horizon;j<h;j++){
    float v=(j-horizon)/(float)(h-horizon);
    int scan=Math.Min(horizon-1,Math.Max(0,horizon-(int)(horizon*v*.93f)+(int)(Sin(j*27+time*2)*(1+v*6))));
    int* src=pixels+stride*scan;
    float shimmer=.54f+.084f*Sin(j*123.4-time*2)+.045f*Sin(j*19+time);
    float offset=(4+v*19)*Sin(j*1.7+time*1.23);
    // A dispersing packet refracts the reflection. Flatten crests towards the horizon.
    float d=(j-rippleY)/((.19f+.34f*v)*aspect);
    float radius=(1-ripple)*Math.Min(w*.25f,h/aspect*.46f);
    float width=Math.Max(3,Math.Min(12,w*.009f))+.038f*radius;
    float fade=ripple*ripple*Clamp(radius/width)*Clamp(v*10);
    if(fade<=0){
     int k=(int)(shimmer*256);
     for(int i=0;i<w;i++){
      int sx=(int)(i+offset);
      int sample=src[sx<0?0:sx>=w?w-1:sx];
      int rb=(((sample&0xff00ff)*k)>>8)&0xff00ff;
      int g=(((sample&65280)*k)>>8)&65280;
      pixels[j*stride+i]=unchecked((int)0xff020914)+rb+g;
     }
     continue;
    }
    for(int i=0;i<w;i++){
     float slope=0;
     if(fade>0){
      float u=i-rippleX+offset*.09f;
      float dist=u*u+d*d;
      if(dist<(radius+width)*(radius+width)){
       float z=((float)Math.Sqrt(dist)-radius)/width;
       if(z>-4){
        float envelope=Clamp(1-z)*Clamp(1+.25f*z);
        slope=fade*envelope*Sin(z*4.9+.12*offset);
       }
      }
     }
     int* reflection=slope==0?src:pixels+stride*Math.Max(0,Math.Min(horizon-1,scan+(int)(slope*h*.055f)));
     int p=reflection[Math.Min(w-1,Math.Max(0,i+(int)(offset+slope*width)))];
     float lightness=shimmer*(1+.37f*slope),glint=Math.Max(0,slope)*38;
     pixels[j*stride+i]=Pack(2+lightness*((p>>16)&255)+glint*.55f,9+lightness*((p>>8)&255)+glint,20+lightness*(p&255)+glint);
    }
   }
  }finally{light.UnlockBits(data);}
 }
 public void Dispose(){light.Dispose();}
}
