using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;

sealed class Glass {
 readonly List<RectangleF> panes=new List<RectangleF>();
 float radius,scale,mx,my;
 Rectangle old;
 static Color C(int rgb,int alpha=255){return Habitat.C(rgb,alpha);}
 // A local, non-photographic test surface with contrasting ribbons at different depths.
 public static void Surface(Bitmap canvas){
  using(var g=Graphics.FromImage(canvas)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.ScaleTransform(canvas.Width/960f,canvas.Height/540f);
   using(var b=new LinearGradientBrush(new RectangleF(-2,-2,964,544),C(0x05192f),C(0x696bcb),43f))g.FillRectangle(b,-1,-1,962,542);
   int[] start={0x4de6fe,0x1d7de9,0xdee5ff,0xd975b9,0xf8b58c,0x7740c5,0x63b5ff};
   int[] end={0x253bbb,0x071744,0x904de0,0x281277,0xac1d8b,0x100f55,0x0b2058};
   for(int i=0;i<7;i++){
    int y=18+i*68;
    using(var p=new GraphicsPath()){
     p.AddBezier(-12,y+42,265,y-200+i*50,608,y+284-i*92,974,y-68);
     p.AddLine(974,790,-12,790);p.CloseFigure();
     using(var b=new LinearGradientBrush(new PointF(520,y-120),new PointF(562,y+180),C(start[i]),C(end[i])))g.FillPath(b,p);
     using(var pen=new Pen(C(0xffffff,94),1.2f))g.DrawPath(pen,p);
    }
   }
  }
 }
 static int Limit(float v){return v>255?255:v<=0?0:(int)v;}
 static unsafe int Pixel(BitmapData data,float x,float y){
  int i=Math.Min(data.Width-1,Math.Max(0,(int)x)),j=Math.Min(data.Height-1,Math.Max(0,(int)y));
  return *((int*)((byte*)data.Scan0+data.Stride*j)+i);
 }
 // Screen-space convex lens. Signed distance gives the surface normal at each
 // bevel. Sample the source in three wavelengths, then blend with diffused light.
 unsafe void Pane(Graphics g,BitmapData source,BitmapData soft,RectangleF r,int tint,int bend){
  float s=scale,cx=r.X+r.Width*.5f,cy=r.Y+r.Height*.5f;
  float k=Math.Min(radius,Math.Min(r.Width,r.Height)*.5f);
  var box=Rectangle.Inflate(Rectangle.Ceiling(r),(int)(19*s),(int)(19*s));
  box.Intersect(new Rectangle(0,0,source.Width,source.Height));
  if(box.Width<1||box.Height<1)return;
  using(var tile=new Bitmap(box.Width,box.Height,PixelFormat.Format32bppPArgb)){
   var bits=tile.LockBits(new Rectangle(Point.Empty,tile.Size),ImageLockMode.WriteOnly,tile.PixelFormat);
   try{
    for(int j=0;j<box.Height;j++){
     int* row=(int*)((byte*)bits.Scan0+bits.Stride*j);
     float y=j+box.Y+.5f,dy=y-cy,ay=Math.Abs(dy)-r.Height*.5f+k;
     for(int i=0;i<box.Width;i++){
      float x=i+box.X+.5f,dx=x-cx,ax=Math.Abs(dx)-r.Width*.5f+k;
      float u=Math.Max(0,ax),v=Math.Max(0,ay),len=(float)Math.Sqrt(u*u+v*v);
      float d=(k-len-Math.Min(0,Math.Max(ax,ay)))/s;
      if(d<-.45f){
       float shadow=Math.Max(0,1+d/(13+5*dy/r.Height));
       row[i]=(int)(shadow*shadow*(52+dy*33/r.Height))<<24;continue;
      }
      float nx=(len>.001f?u/len:ax>ay?1:0)*Math.Sign(dx);
      float ny=(len>.001f?v/len:ax>ay?0:1)*Math.Sign(dy);
      float t=Math.Min(1,Math.Max(0,d/12)),edge=(1-t)*(1-t);
      float power=bend*.01f*s,shift=power*edge*(21+11*t),fringe=power*edge*2.15f;
      float px=x-dx*.034f*bend*.01f-shift*nx,py=y-dy*.034f*bend*.01f-shift*ny;
      int baseColor=Pixel(soft,px,py),sharp=Pixel(source,px,py);
      float luma=.22f*((baseColor>>16)&255)+.66f*((baseColor>>8)&255)+.12f*(baseColor&255);
      float upper=.5f-dy/r.Height,key=nx*-.56f-ny*.83f;
      float rim=Math.Max(0,1-Math.Abs(d-.48f)*.8f)*(.23f+.71f*Math.Abs(key));
      float flash=rim+edge*(.1f+.24f*key*key)+.07f*upper*upper;
      float light=Math.Min(.96f,flash+.02f);
      float trans=1-tint/255f;
      int output=unchecked((int)0xff000000);
      for(int c=0;c<3;c++){
       int offset=c*8;
       int detail=fringe<.5f||c==1?sharp:Pixel(source,px+nx*fringe*(c-1),py+ny*fringe*(c-1));
       float a=(baseColor>>offset)&255;
       float val=(a+(a-luma)*.21f+(((detail>>offset)&255)-a)*edge*.95f)*trans+(37-c*9)*tint/255f;
       val=val*(1-light)+(255-c*4)*light;
       if(d<.55f){float blend=.55f-d;val=val*(1-blend)+((Pixel(source,x,y)>>offset)&255)*blend;}
       output|=Limit(val)<<offset;
      }
      row[i]=output;
     }
    }
   }finally{tile.UnlockBits(bits);}
   g.DrawImageUnscaled(tile,box.Location);
  }
 }
 public void Paint(Graphics g,Bitmap background,List<Point> icons,float s,int gap,int blur,int tint,int bend,int curve){
  panes.Clear();scale=s;radius=curve*s;
  foreach(Point p in icons){
   float m=(35+gap)*s;
   var r=new RectangleF(p.X-m,p.Y-m,2*m,2*m);
   for(int j=panes.Count-1;j>=0;j--){
    if(r.IntersectsWith(panes[j])){r=RectangleF.Union(r,panes[j]);panes.RemoveAt(j);j=panes.Count;}
   }
   panes.Add(r);
  }
  if(panes.Count==0)return;
  int w=background.Width,h=background.Height,step=Math.Max(1,(int)(s*blur));
  var full=new Rectangle(Point.Empty,background.Size);
  using(var soft=new Bitmap(w,h,background.PixelFormat))
  using(var mini=new Bitmap(Math.Max(1,w/step),Math.Max(1,h/step),background.PixelFormat))
  using(var wrap=new ImageAttributes()){
   wrap.SetWrapMode(WrapMode.TileFlipXY);
   using(var down=Graphics.FromImage(mini))using(var up=Graphics.FromImage(soft)){
    down.InterpolationMode=up.InterpolationMode=InterpolationMode.HighQualityBilinear;
    down.PixelOffsetMode=up.PixelOffsetMode=PixelOffsetMode.Half;
    down.DrawImage(background,new Rectangle(Point.Empty,mini.Size),0,0,w,h,GraphicsUnit.Pixel,wrap);
    up.DrawImage(mini,full,0,0,mini.Width,mini.Height,GraphicsUnit.Pixel,wrap);
   }
   var src=background.LockBits(full,ImageLockMode.ReadOnly,background.PixelFormat);
   try{
    var haze=soft.LockBits(full,ImageLockMode.ReadOnly,soft.PixelFormat);
    try{foreach(var pane in panes)Pane(g,src,haze,pane,tint,bend);}
    finally{soft.UnlockBits(haze);}
   }finally{background.UnlockBits(src);}
  }
 }
 public Rectangle Glint(Bitmap frame,Bitmap land,Point target,float dt,bool force){
  if(force){mx=target.X;my=target.Y;old=Rectangle.Empty;}
  if(!force&&Math.Abs(mx-target.X)+Math.Abs(my-target.Y)<.65f)return Rectangle.Empty;
  float t=1-(float)Math.Exp(-dt*16);mx+=(target.X-mx)*t;my+=(target.Y-my)*t;
  int pad=(int)(87*scale)+2;
  var here=new Rectangle((int)mx-pad,(int)my-pad,2*pad,2*pad);
  bool found=false;foreach(var pane in panes)if(pane.IntersectsWith(here)){found=true;break;}
  if(!found)here=Rectangle.Empty;
  var dirty=old.IsEmpty?here:here.IsEmpty?old:Rectangle.Union(old,here);old=here;
  var screen=new Rectangle(Point.Empty,land.Size);dirty=force?screen:Rectangle.Intersect(dirty,screen);
  if(dirty.Width<=0||dirty.Height<=0)return Rectangle.Empty;
  using(var g=Graphics.FromImage(frame)){
   g.DrawImage(land,dirty,dirty,GraphicsUnit.Pixel);
   if(!found)return dirty;
   g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var path=new GraphicsPath()){
    path.AddEllipse(here);
    using(var b=new PathGradientBrush(path)){
     b.CenterColor=C(0xf0ffff,210);b.SurroundColors=new[]{C(0xeafaff,0)};
     foreach(var pane in panes)if(pane.IntersectsWith(here)){
      using(var p=Studio.Round(pane,radius))using(var pen=new Pen(b,2*scale))g.DrawPath(pen,p);
     }
    }
   }
  }
  return dirty;
 }
}
