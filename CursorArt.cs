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
 public void Dispose(){if(sprite!=null)sprite.Dispose();path.Dispose();pen.Dispose();brush.Dispose();}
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
 void Star(float x,float y,float r){
  Line(0xffbc2b,r*.53f,x-r,y,x+r,y);Line(0xffdc58,r*.64f,x,y-r,x,y+r);
  Dot(cream,x,y,r*.45f,r*.45f);
 }
 public void Draw(Graphics target,CursorMotion m,int species,float x,float y,float u,bool effects,bool bones=false){
  int size=(int)Math.Ceiling(Canvas*u);
  if(sprite==null||sprite.Width!=size){
   if(sprite!=null)sprite.Dispose();
   sprite=new Bitmap(size,size,PixelFormat.Format32bppPArgb);alpha=new byte[size*size];
  }
  using(var surface=Graphics.FromImage(sprite)){
   surface.Clear(Color.Transparent);
  }
  rig.Paint(sprite,m,species,u);
  using(var surface=Graphics.FromImage(sprite)){
   DrawBody(surface,m,species,size*.5f,size*.5f,u,effects);
  }
  Outline(size,Math.Max(1,(int)Math.Round(u*1.65f)));
  target.DrawImageUnscaled(sprite,(int)Math.Round(x-size*.5f),(int)Math.Round(y-size*.5f));
  if(bones)rig.Overlay(target,x,y,u);
 }
 // White matte behind opaque shapes only. Shadow and translucent accents
 // stay transparent. Reuse the alpha mask across frames.
 unsafe void Outline(int n,int radius){
  var bits=sprite.LockBits(new Rectangle(0,0,n,n),ImageLockMode.ReadWrite,sprite.PixelFormat);
  try{
   for(int y=0;y<n;y++){
    byte* row=(byte*)bits.Scan0+bits.Stride*y;
    for(int x=0;x<n;x++)alpha[y*n+x]=row[4*x+3];
   }
   int d=Math.Max(1,(int)Math.Round(radius*.707f));
   for(int y=radius;y<n-radius;y++){
    byte* row=(byte*)bits.Scan0+bits.Stride*y;
    for(int x=radius;x<n-radius;x++){
     int k=y*n+x,a=alpha[k];if(a==255)continue;
     int edge=Math.Max(Math.Max(alpha[k-radius],alpha[k+radius]),Math.Max(alpha[k-radius*n],alpha[k+radius*n]));
     edge=Math.Max(edge,Math.Max(Math.Max(alpha[k-d*n-d],alpha[k-d*n+d]),Math.Max(alpha[k+d*n-d],alpha[k+d*n+d])));
     if(edge<=50)continue;
     int w=(255-a)*(edge-50)/220;
     byte* p=row+x*4;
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
   if(m.Dizzy>0)for(int j=0;j<3;j++){
    float a=t*7+j*2.0944f;Star(Cos(a)*20,-33+S(a)*6,4*Math.Min(1,m.Dizzy*3));
   }else if(m.Joy>0){
    float z=1-m.Joy/1.2f;
    Heart(23+4*S(t*7),-20-z*21,6,(int)(255*S(z*3.14f)));
   }else if(n>.7f){
    float a=(t*.63f)%1;float cy=-12-24*a;
    int alpha=(int)(225*S(a*3.14f));
    Line(0x8e88ff,2,21,cy,28,cy,alpha);Line(0x8e88ff,2,28,cy,21,cy+7,alpha);Line(0x8e88ff,2,21,cy+7,28,cy+7,alpha);
   }else if(Math.Abs(m.Paw)>.2f)Star(Math.Sign(m.Paw)*23,27,4*Math.Abs(m.Paw));
  }
  g.Restore(state);
 }
}
