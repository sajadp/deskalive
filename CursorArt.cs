using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Vector puppets in a padded local space. Positive X is right. Body, face,
// feet and appendages follow separate signals so the silhouette can turn.
sealed class CursorArt : IDisposable {
 internal const int Canvas=148;
 readonly SolidBrush brush=new SolidBrush(Color.White);
 readonly Pen pen=new Pen(Color.White,1);
 readonly GraphicsPath path=new GraphicsPath();
 Graphics g;
 const int cream=0xfff1d8;
 static Color C(int rgb,int alpha=255){return Color.FromArgb(alpha,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
 static float S(float a){return (float)Math.Sin(a);}
 static float Cos(float a){return (float)Math.Cos(a);}
 public CursorArt(){pen.StartCap=pen.EndCap=LineCap.Round;pen.LineJoin=LineJoin.Round;}
 readonly PetRig rig=new PetRig();
 Bitmap sprite;
 byte[] alpha;
 public void Dispose(){if(sprite!=null)sprite.Dispose();rig.Dispose();path.Dispose();pen.Dispose();brush.Dispose();}
 void Dot(int c,float x,float y,float a,float b,int alpha=255){
  brush.Color=C(c,alpha);g.FillEllipse(brush,x-a,y-b,a*2,b*2);
 }
 void Line(int c,float width,float x,float y,float ex,float ey,int alpha=255){
  pen.Color=C(c,alpha);pen.Width=width;g.DrawLine(pen,x,y,ex,ey);
 }
 void Heart(float x,float y,float k,int alpha){
  path.Reset();path.AddBezier(x,y+k,x-2*k,y-k*.22f,x-k*.64f,y-1.6f*k,x,y-k*.59f);
  path.AddBezier(x,y-k*.59f,x+k*.64f,y-1.6f*k,x+2*k,y-k*.22f,x,y+k);
  brush.Color=C(0xff517a,alpha);g.FillPath(brush,path);
 }
 void Star(float x,float y,float r,float turn){
  if(r<.1f)return;
  path.Reset();
  float px=x+r*Cos(turn),py=y+r*S(turn);
  for(int j=1;j<=10;j++){
   float a=turn+j*.62831853f,k=(j%2==0?1:.49f)*r;
   float xx=x+k*Cos(a),yy=y+k*S(a);
   path.AddLine(px,py,xx,yy);px=xx;py=yy;
  }
  path.CloseFigure();brush.Color=C(0xffbf22);g.FillPath(brush,path);
  Dot(cream,x-.1f*r,y-.12f*r,r*.29f,r*.29f);
 }
 public void Draw(Graphics target,CursorMotion m,int species,float x,float y,float u,bool effects,bool bones=false){
  int size=(int)Math.Ceiling(Canvas*u);
  if(sprite==null||sprite.Width!=size){
   if(sprite!=null)sprite.Dispose();
   sprite=new Bitmap(size,size,PixelFormat.Format32bppPArgb);alpha=new byte[size*size];
  }
  using(var surface=Graphics.FromImage(sprite)){
   surface.Clear(Color.Transparent);
   rig.Paint(surface,m,species,size*.5f,u);
   DrawBody(surface,m,species,size*.5f,size*.5f,u,effects);
  }
  Outline(size,Math.Max(1f,u*1.75f));
  float shadow=(1-.45f*m.RollJump-.28f*m.Flight-.045f*m.Hop());
  float w=(20+4*m.Walk+14*m.Faint())*u*shadow;
  using(var wash=new SolidBrush(Color.FromArgb((int)(36*shadow),29,20,50)))
   target.FillEllipse(wash,x-w,y+25*u,w*2,6*u);
  target.DrawImageUnscaled(sprite,(int)Math.Round(x-size*.5f),(int)Math.Round(y-size*.5f));
  if(bones)rig.Overlay(target,x,y,u);
 }
 // Expand just the boundary, with subpixel coverage around thin whiskers
 // and feather tips. Cache the circular kernel at the current display scale.
 int[] offsets;
 byte[] fade;
 int diameter,kernelSize,kernelStride;
 float kernelRadius;
 void Kernel(int n,float r){
  if(kernelStride==n&&kernelRadius==r)return;
  kernelStride=n;kernelRadius=r;
  diameter=(int)Math.Ceiling(r+.5f);
  offsets=new int[(diameter*2+1)*(diameter*2+1)];
  fade=new byte[offsets.Length];kernelSize=0;
  for(int j=-diameter;j<=diameter;j++)for(int i=-diameter;i<=diameter;i++){
   double loss=Math.Sqrt(i*i+j*j)-r;
   if(loss>=1)continue;
   offsets[kernelSize]=j*n+i;
   fade[kernelSize++]=(byte)(Math.Max(0,loss)*255);
  }
 }
 unsafe void Outline(int n,float r){
  Kernel(n,r);
  Array.Clear(alpha,0,alpha.Length);
  var bits=sprite.LockBits(new Rectangle(0,0,n,n),ImageLockMode.ReadWrite,sprite.PixelFormat);
  try{
   int stride=bits.Stride;
   for(int y=diameter;y<n-diameter;y++){
    byte* row=(byte*)bits.Scan0+stride*y;
    for(int x=diameter;x<n-diameter;x++){
     byte* p=row+x*4+3;
     int a=*p;
     if(a==0||(a==255&&p[-4]==255&&p[4]==255&&p[-stride]==255&&p[stride]==255))continue;
     int k=y*n+x;
     for(int j=0;j<kernelSize;j++){
      int f=k+offsets[j],v=a-fade[j];
      if(v>alpha[f])alpha[f]=(byte)v;
     }
    }
   }
   for(int y=0;y<n;y++){
    byte* row=(byte*)bits.Scan0+stride*y;
    for(int x=0;x<n;x++){
     int edge=alpha[y*n+x];if(edge==0)continue;
     byte* p=row+x*4;
     int w=(255-p[3])*edge/255;
     for(int i=0;i<4;i++)p[i]=(byte)(p[i]+w);
    }
   }
  }finally{sprite.UnlockBits(bits);}
 }
 void DrawBody(Graphics target,CursorMotion m,int species,float x,float y,float u,bool effects){
  g=target;var state=g.Save();
  g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  g.TranslateTransform(x,y);g.ScaleTransform(u,u);
  float t=m.Time,n=m.Nap;

  if(effects){
   if(m.Dizzy>0){
    float size=m.Stars();
    if(size>0)for(int j=0;j<3;j++){
     float a=(2.1f-m.Dizzy)*6.8f+j*2.0944f;
     float cx=species==2?0:m.FallSide()*22;
     Star(cx+Cos(a)*17,(species==2?-48:-26)+S(a)*4,(5.3f+S(a))*size,a*.6f);
    }
   }else if(m.Joy>0){
    for(int j=0;j<3;j++){
     float z=(1.2f-m.Joy-j*.14f)/.92f;
     if(z<=0||z>=1)continue;
     float pulse=S(z*3.141593f);
     Heart((j-1)*(12+z*20)+3*S(z*6+j),-21-z*38,(j==1?7:5)*(.5f+.5f*pulse),(int)(255*Math.Min(1,2*pulse)));
    }
   }else if(n>.7f){
    float a=(t*.63f)%1;float cy=-12-24*a;
    int alpha=(int)(225*S(a*3.14f));
    Line(0x8e88ff,2,21,cy,28,cy,alpha);Line(0x8e88ff,2,28,cy,21,cy+7,alpha);Line(0x8e88ff,2,21,cy+7,28,cy+7,alpha);
   }else if(m.Contact>0&&m.Keyboard<.05f){
    float pulse=m.Contact;
    float k=Math.Min(1,49/(float)Math.Sqrt(m.AimX*m.AimX+m.AimY*m.AimY+1));
    float px=m.AimX*k,py=m.AimY*k;
    for(int i=0;i<6;i++){
     float a=i*1.0472f+.22f,dx=Cos(a),dy=S(a);
     Line(0xffbd42,1.6f,px+7*dx,py+7*dy,px+(7+4*pulse)*dx,py+(7+4*pulse)*dy,(int)(pulse*230));
    }
   }
  }
  g.Restore(state);
 }
}
