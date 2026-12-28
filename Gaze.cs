using System;
using System.IO;
using System.Drawing.Imaging;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
partial class Gaze{
 static int[][] offsets=new int[21][];
 static float Scale(Size size){return Math.Min(size.Height/540f,size.Width/412f);}
 static float Center(Size size){return size.Height-270*Scale(size);}
 public static Rectangle Active(Size size,int id){
  float k=Scale(size);
  int half=(int)Math.Ceiling(k*(167));
  int top=(int)(Center(size)-(248)*k);
  int end=(int)Math.Ceiling(Center(size)+(145)*k);
  return Rectangle.Intersect(new Rectangle(size.Width/2-half,top,2*half,end-top),new Rectangle(Point.Empty,size));
 }
 // Linear RGB-channel interpolation over a bounded 32-bit bitmap section.
 // All pixel coordinates are clamped before reading the four neighbours.
 static unsafe void Stretch(Bitmap image,Bitmap canvas,Rectangle area){
  int w=image.Width,h=image.Height;float step=1/Scale(canvas.Size),cy=Center(canvas.Size);
  var src=image.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
  try{
   var dst=canvas.LockBits(area,ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
   try{
    int[] map=new int[area.Width];
    // Fit the character by height. On ultrawide screens, stretch only the
    // outer background beyond the pose and facial features.
    float halfWidth=canvas.Width*.5f*step;
    for(int x=0;x<area.Width;x++){
     float dx=(x+area.X+.5f-canvas.Width*.5f)*step;
     if(halfWidth>480&&Math.Abs(dx)>300)
      dx=Math.Sign(dx)*(300+(Math.Abs(dx)-300)*180/(halfWidth-300));
     map[x]=Math.Max(0,Math.Min(256*(w-1)-1,(int)(256*(w*.5f+dx-.5f))));
    }
    for(int y=0;y<area.Height;y++){
     int fy=Math.Max(0,Math.Min(256*(h-1)-1,(int)(256*((h==416?254f:270f)+(y+area.Y+.5f-cy)*step-.5f))));
     uint* row0=(uint*)((byte*)src.Scan0+(fy>>8)*src.Stride);
     uint* row1=(uint*)((byte*)row0+src.Stride);
     uint* output=(uint*)((byte*)dst.Scan0+y*dst.Stride);
     uint a=(uint)(fy&255),b=256-a;
     // Exact double-size fast path, with a quarter-pixel blend in both axes.
     if(step==.5f&&canvas.Width==1920&&canvas.Height==1080&&area.Width%2==0&&area.Left>960-w&&area.Right<960+w&&area.Left%2==0){
      uint v=(a>>6),iv=4-v;
      const uint mask2=0xff00ff;
      int col=area.Left/2-(960-w)/2;
      uint p0=row0[col-1],p1=row1[col-1];
      uint rbA=(p0&mask2)*iv+(p1&mask2)*v, greenA=(p0&65280)*iv+(p1&65280)*v;
      p0=row0[col];p1=row1[col];
      uint rbB=(p0&mask2)*iv+(p1&mask2)*v, greenB=(p0&65280)*iv+(p1&65280)*v;
      for(int off=0;off<area.Width;off+=2){
       col++;p0=row0[col];p1=row1[col];
       uint rbC=(p0&mask2)*iv+(p1&mask2)*v,greenC=(p0&65280)*iv+(p1&65280)*v;
       output[off]=0xff000000|(((rbA+3*rbB)>>4)&mask2)|(((greenA+3*greenB)>>4)&65280);
       output[off+1]=0xff000000|(((rbC+3*rbB)>>4)&mask2)|(((greenC+3*greenB)>>4)&65280);
       rbA=rbB;greenA=greenB;rbB=rbC;greenB=greenC;
      }
      continue;
     }
     for(int x=0;x<area.Width;x++){
      int i=map[x]>>8;uint t=(uint)(map[x]&255),u=256-t;
      uint p=row0[i],q=row0[i+1],r=row1[i],s=row1[i+1];
      const uint mask=0x00ff00ff;
      uint rb0=((p&mask)*u+(q&mask)*t)>>8,rb1=((r&mask)*u+(s&mask)*t)>>8;
      uint rb=(((rb0&mask)*b+(rb1&mask)*a)>>8)&mask;
      uint g0=((p&65280)*u+(q&65280)*t)>>8,g1=((r&65280)*u+(s&65280)*t)>>8;
      output[x]=0xff000000|rb|(((g0*b+g1*a)>>8)&65280);
     }
    }
   }finally{canvas.UnlockBits(dst);}
  }finally{image.UnlockBits(src);}
 }
 public static void Draw(Bitmap canvas,int id,int pos=0,bool full=true){
  using(Stream raw=Assembly.GetExecutingAssembly().GetManifestResourceStream("m"+id))
  using(BinaryReader reader=new BinaryReader(raw)){
   if(offsets[id]==null){
    int[] idx=new int[Worlds.Cast(id)?2:591];
    for(int i=0;i<idx.Length-1;i++){int len=reader.ReadInt32();raw.Position+=len;idx[i+1]=(int)raw.Position;}
    offsets[id]=idx;
   }
   int[] table=offsets[id];raw.Position=table[pos]+4;
   using(var stream=new MemoryStream(reader.ReadBytes(table[pos+1]-table[pos]-4)))
   using(var image=new Bitmap(stream))Stretch(image,canvas,full?new Rectangle(Point.Empty,canvas.Size):Active(canvas.Size,id));
  }
 }
 CornerRig animal;
 public Rectangle Display;
 public WorldPreset Look;
 public RectangleF Grip;
 public bool Contains(Point p){if(Grip.IsEmpty)return false;float x=2*(p.X-Grip.X)/Grip.Width-1,y=2*(p.Y-Grip.Y)/Grip.Height-1;return x*x+y*y<=1;}
 public Point CaptureAnchor(Point start,Point end,PointF origin,Size size){
  var area=Display.IsEmpty?new Rectangle(Point.Empty,size):Display;
  int x=(int)Math.Round(10000*(origin.X+end.X-start.X-area.X)/area.Width);
  int y=(int)Math.Round(10000*(origin.Y+end.Y-start.Y-area.Y)/area.Height);
  return new Point(Math.Max(0,Math.Min(10000,x)),Math.Max(0,Math.Min(10000,y)));
 }
 Rectangle old;
 float nextAct,hit=-80,level,walkFrom;
 public void Land(){walkFrom=clock;nextAct=0;if(animal!=null)animal.burst.Active=false;}
 public bool Held;
 public void Tap(){
  if(animal!=null&&animal.Id==17){
   if(clock-hit<.7f)return;
   animal.SpillDrink();
  }
  hit=clock;nextAct=0;
 }
 public void Release(){if(animal!=null){animal.Dispose();animal=null;}Grip=RectangleF.Empty;Held=false;old=Rectangle.Empty;}
 float hx,hy,vx,vy,ex,ey,rest,clock,nextBlink=2.35f,grin;
 Point last;
 int pose=-1;
 float previousLid,previousSmile;
 readonly Random random=new Random(196);
 public float Lid{get{return previousLid;}}
 public float Grin{get{return grin;}}
 static float Clamp(float x){return Math.Max(-1,Math.Min(1,x));}
 static void Spring(ref float p,ref float v,float target,float dt){
  const float omega=12;
  float diff=p-target,tmp=v+omega*diff,fall=(float)Math.Exp(-omega*dt);
  p=target+(diff+tmp*dt)*fall;v=(v-omega*dt*tmp)*fall;
 }
 static Color C(int rgb,int alpha=255){return Habitat.C(rgb,alpha);}
 static void Dot(Graphics g,int rgb,float x,float y,float a,float b,int alpha=255){
  using(var brush=new SolidBrush(C(rgb,alpha)))g.FillEllipse(brush,x-a,y-b,a*2,b*2);
 }
 static void Stroke(Graphics g,int rgb,float width,PointF a,PointF b,PointF c,PointF d){
  using(var pen=new Pen(C(rgb),width)){pen.StartCap=pen.EndCap=LineCap.Round;g.DrawBezier(pen,a,b,c,d);}
 }
 // Same orthographic camera and YXZ rotations as the Three.js pose generator.
 static PointF Project(int id,float x,float y,float z,float u,float v){
  double a=(id==10?-.051:.054)-.07*u,b=v*(.211),c=u*(.435);
  double xx=x*Math.Cos(a)-y*Math.Sin(a), yy=x*Math.Sin(a)+y*Math.Cos(a);
  return new PointF((float)(96*(xx*Math.Cos(c)+(z*Math.Cos(b)+yy*Math.Sin(b))*Math.Sin(c))),
   (float)(-96*(yy*Math.Cos(b)-z*Math.Sin(b)+(id==10?.37:.315))));
 }
 void Portrait(Graphics g,int id,float u,float v,float lid){
  float tilt=(id==10?-.051f:.054f)-.07f*u;
  for(int side=-1;side<=1;side+=2){
   PointF location=Project(id,side*(.446f),-.094f,.967f,u,v);
   var st=g.Save();g.TranslateTransform(location.X,location.Y);g.RotateTransform(-tilt*57.2958f);
   float r=23.4f,rx=r*(1-.08f*Math.Abs(u)-.06f*side*u),ry=r*(1.118f-.156f*grin);
   float open=1-lid;
   if(open>.075f){
    float cut=ry*open,cy=ry*.31f*lid;
    using(var clip=new GraphicsPath()){
     clip.AddEllipse(-rx,cy-cut,rx*2,cut*2);
     Dot(g,0x522139,0,cy+3,rx+1,cut+1,53);
     using(var b=new PathGradientBrush(clip)){
      b.CenterColor=C(0xfffefa);b.SurroundColors=new[]{C(0xe2caba)};b.CenterPoint=new PointF(-rx*.28f,cy-cut*.38f);
      b.FocusScales=new PointF(.54f,.5f);g.FillPath(b,clip);
     }
     var save=g.Save();g.SetClip(clip,CombineMode.Intersect);
     float ix=(ex*(.235f)+u*.084f)*r-side*(1.1f),iy=(ey*(.213f)+v*.076f)*r;
     Dot(g,id==10?0x532c24:0x352038,ix,iy,r*.804f,r*.848f);
     Dot(g,id==10?0xc4773c:id==20?0xad6582:0x917ee1,ix,iy+r*.146f,r*.72f,r*.681f);
     Dot(g,0x151220,ix,iy,r*(.635f+.038f*grin),r*(.684f+.04f*grin));
     Dot(g,0xffffff,ix-r*.251f,iy-r*.355f,r*.166f,r*.166f);
     Dot(g,0xffefcf,ix+r*.282f,iy+r*.256f,r*.079f,r*.079f,220);
     g.Restore(save);
    }
   }else Stroke(g,0x5c302a,3.8f,new PointF(-r*.8f,6),new PointF(-r*.35f,15),new PointF(r*.35f,15),new PointF(r*.8f,6));
   if(id==20&&open>.18f){
    float y=ry*(.31f*lid-.61f*open);
    Stroke(g,0x54283a,2.4f,new PointF(side*rx*.735f,y),new PointF(side*rx*.95f,y+2),new PointF(side*rx*1.08f,y+1),new PointF(side*rx*1.18f,y-3));
   }
   g.Restore(st);
  }
  var anchor=Project(id,0,-.616f,.901f,u,v);
  g.TranslateTransform(anchor.X,anchor.Y);g.RotateTransform(-tilt*57.2958f-2);
  g.ScaleTransform((1-.09f*Math.Abs(u))*(.94f),1);
  float span=21+grin*8,corner=-grin*4;
  if(grin>.03f){
   using(var path=new GraphicsPath()){
    path.AddBezier(-span,corner,-13,11,13,11,span,corner);
    path.AddBezier(span,corner,16,11+grin*15,-16,11+grin*15,-span,corner);
    using(var brush=new SolidBrush(C(0x722d32)))g.FillPath(brush,path);
    g.SetClip(path,CombineMode.Intersect);Dot(g,0xff8d94,1,20,16,10);g.ResetClip();
   }
  }
  Stroke(g,0x7f3432,3.8f,new PointF(-span,corner),new PointF(-11,11),new PointF(10,11),new PointF(span,corner-2));
 }
 public Rectangle Update(Bitmap frame,Bitmap land,int id,Point target,float dt,bool force,bool eco=false){
  float tx=Clamp(2.2f*target.X/frame.Width-1.1f),ty=Clamp(2.2f*target.Y/frame.Height-1.1f);
  bool cast=Worlds.Cast(id);
  var area=Display.IsEmpty?new Rectangle(Point.Empty,frame.Size):Display;
  int ax=Look==null?5000:Look.AnchorX,ay=Look==null?5000:Look.AnchorY;
  var layout=CornerRig.Layout.At(area,id,ax,ay);
  if(cast){
   float unit=layout.Unit;
   tx=(float)Math.Tanh((target.X-layout.Origin.X)/(unit*173));
   ty=(float)Math.Tanh((target.Y-layout.Origin.Y+(id==13?248:85)*unit)/(unit*132));
  }
  if(force&&(!cast||animal==null||animal.Id!=id)){pose=-1;nextAct=walkFrom=0;hit=-80;level=0;hx=hy=vx=vy=ex=ey=grin=rest=0;clock=0;nextBlink=2.2f;}
  clock+=dt;rest=target==last?rest+dt:0;last=target;
  float blink=clock-nextBlink,lid=0;
  if(blink>=0){
   if(blink<.078f)lid=blink/.078f;
   else if(blink<.144f)lid=1;
   else if(blink<.269f)lid=1-(blink-.144f)/.125f;
   else nextBlink=clock+2.6f+(float)random.NextDouble()*3.4f;
  }
  float k=1-(float)Math.Exp(-dt*(id==13?29:23)),oldX=ex,oldY=ey,oldU=hx,oldV=hy;
  ex+=(tx-ex)*k;ey+=(ty-ey)*k;
  Spring(ref hx,ref vx,tx,dt);Spring(ref hy,ref vy,ty,dt);
  grin+=((rest>.55f?1:0)-grin)*(1-(float)Math.Exp(-dt*(rest>.55f?6:11)));
  int col=(int)Math.Round(Clamp(hx)*15),row=(int)Math.Round(Clamp(hy)*9),index=cast?0:295+col+31*row;
  bool head=index!=pose;
  if(id==13&&(clock-hit<1.32f||clock%6<2))level=(level+dt*(clock-hit<1.32f?.29f:.095f))%1;
  bool hug=cast&&(clock>=nextAct||old!=layout.Dirty||Held);
  if(!force&&!head&&!hug&&Math.Abs(lid-previousLid)<.002f&&Math.Abs(grin-previousSmile)<.006f&&Math.Abs(ex-oldX)+Math.Abs(ey-oldY)<.001f&&Math.Abs(hx-oldU)+Math.Abs(hy-oldV)<.001f)return Rectangle.Empty;
  if(head&&!cast)Draw(land,id,index,false);
  previousLid=lid;previousSmile=grin;pose=index;
  float z=Scale(frame.Size),cy=Center(frame.Size);
  Rectangle dirty=force?new Rectangle(Point.Empty,frame.Size):cast?(old.IsEmpty?layout.Dirty:Rectangle.Union(old,layout.Dirty)):head?Active(frame.Size,id):
   Rectangle.Intersect(new Rectangle(Point.Empty,frame.Size),new Rectangle(frame.Width/2-(int)(144*z),(int)cy-(int)(177*z),(int)(288*z),(int)(298*z)));
  Scene.RestoreBase(frame,land,dirty);
  if(cast){
   if(animal==null||animal.Id!=id){Release();animal=new CornerRig(id);}
   nextAct=clock+(eco?.17f:rest>2&&clock-hit>1.5f?.062f:.030f);
   animal.Compose(frame,layout,clock,hx,hy,ex,ey,lid,clock-hit,level,Held,walkFrom);
   old=layout.Dirty;
   var c=animal.Handle;var r=animal.Grip;
   Grip=new RectangleF(c.X-r.Width,c.Y-r.Height,2*r.Width,2*r.Height);
  }else using(var g=Graphics.FromImage(frame)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TranslateTransform(frame.Width*.5f,cy);g.ScaleTransform(z,z);
   Portrait(g,id,hx,hy,lid);
  }
  return dirty;
 }
}
// Each avatar is built from a small set of premultiplied layers. Only the
// selected animal is decoded. The walk stays within 38 design pixels of home.
sealed class CornerRig : IDisposable {
 public readonly int Id;
 readonly Bitmap[] parts=new Bitmap[7];
 public CornerRig(int id){
  Id=id;
  using(var r=new BinaryReader(typeof(CornerRig).Assembly.GetManifestResourceStream("m"+id))){
   int skip=r.ReadInt32();r.BaseStream.Position+=skip;
   for(int i=1;i<(id==13?7:5);i++){
    using(var bytes=new MemoryStream(r.ReadBytes(r.ReadInt32())))
    using(var src=Image.FromStream(bytes)){
     var b=parts[i]=new Bitmap(src.Width,src.Height,PixelFormat.Format32bppPArgb);
     using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(src,0,0);
    }
   }
  }
 }
 // A view into the dirty part of the existing frame bounds the size of
 // transformed clip masks. No per-frame allocation of a second screen.
 public void Compose(Bitmap target,Layout layout,float time,float u,float v,float ex,float ey,float blink,float hit,float level,bool held,float walkFrom){
  Rectangle box=layout.Dirty;
  if(box.Width<1||box.Height<1)return;
  var bits=target.LockBits(box,ImageLockMode.ReadWrite,target.PixelFormat);
  try{
   using(var tile=new Bitmap(box.Width,box.Height,bits.Stride,target.PixelFormat,bits.Scan0))
   using(var g=Graphics.FromImage(tile)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    g.TranslateTransform(-box.X,-box.Y);
    output=bits;
    Draw(g,layout,time,u,v,ex,ey,blink,hit,level,held,walkFrom);
   }
  }finally{output=null;target.UnlockBits(bits);}
 }
 BitmapData output;
 // Interpolate premultiplied colour and alpha as two pairs of lanes.
 // No GDI+ per-pixel transform of the entire 4K actor rectangle.
 static uint Lerp(uint a,uint b,uint t){
  const uint mask=0xff00ff;
  return ((((a&mask)*(256-t)+(b&mask)*t)>>8)&mask)|
   (((((a>>8)&mask)*(256-t)+((b>>8)&mask)*t))&0xff00ff00);
 }
 unsafe void Layer(Graphics g,Bitmap image,int x,int y,int width,int height){
  if(output==null){g.DrawImage(image,x,y,width,height);return;}
  g.Flush(FlushIntention.Sync);
  using(var transform=g.Transform){
   transform.Translate(x,y);
   transform.Scale((float)width/image.Width,(float)height/image.Height);
   float[] m=transform.Elements;
   int left=Math.Max(0,(int)Math.Floor(m[4]+Math.Min(0,m[0]*image.Width)+Math.Min(0,m[2]*image.Height)));
   int right=Math.Min(output.Width,(int)Math.Ceiling(m[4]+Math.Max(0,m[0]*image.Width)+Math.Max(0,m[2]*image.Height)));
   int top=Math.Max(0,(int)Math.Floor(m[5]+Math.Min(0,m[1]*image.Width)+Math.Min(0,m[3]*image.Height)));
   int bottom=Math.Min(output.Height,(int)Math.Ceiling(m[5]+Math.Max(0,m[1]*image.Width)+Math.Max(0,m[3]*image.Height)));
   transform.Invert();m=transform.Elements;
   int du=(int)Math.Round(m[0]*65536),dv=(int)Math.Round(m[1]*65536);
   var src=image.LockBits(new Rectangle(Point.Empty,image.Size),ImageLockMode.ReadOnly,image.PixelFormat);
   try{
    int stride=src.Stride/4;
    for(int j=top;j<bottom;j++){
     int u=(int)(((left+.5)*m[0]+(j+.5)*m[2]+m[4]-.5)*65536);
     int v=(int)(((left+.5)*m[1]+(j+.5)*m[3]+m[5]-.5)*65536);
     uint* dst=(uint*)((byte*)output.Scan0+j*output.Stride);
     for(int i=left;i<right;i++,u+=du,v+=dv){
      int a=u>>16,b=v>>16;
      if((uint)a>=(uint)(src.Width-1)||(uint)b>=(uint)(src.Height-1))continue;
      uint* p=(uint*)src.Scan0+stride*b+a;
      if((p[0]|p[1]|p[stride]|p[stride+1])==0)continue;
      uint tx=(uint)(u>>8)&255,ty=(uint)(v>>8)&255;
      uint c=Lerp(Lerp(p[0],p[1],tx),Lerp(p[stride],p[stride+1],tx),ty);
      uint alpha=c>>24;
      if(alpha==0)continue;
      if(alpha==255){dst[i]=c;continue;}
      uint old=dst[i],t=256-alpha;
      dst[i]=0xff000000|((c&0xffffff)+((((old&0xff00ff)*t)>>8)&0xff00ff)+((((old&0xff00)*t)>>8)&0xff00));
     }
    }
   }finally{image.UnlockBits(src);}
  }
 }
 public void Dispose(){foreach(var b in parts)if(b!=null)b.Dispose();}
 static float S(double a){return (float)Math.Sin(a);}
 static float C(double a){return (float)Math.Cos(a);}
 static float Limit(float x){return Math.Min(1,Math.Max(0,x));}
 static float Smooth(float x){x=Limit(x);return x*x*(3-2*x);}
 static void Circle(Graphics g,int col,float x,float y,float w,float h,int a=255){
  using(var brush=new SolidBrush(Habitat.C(col,a)))g.FillEllipse(brush,x-w,y-h,w*2,h*2);
 }
 static void Curve(Graphics g,int col,int alpha,float size,float x,float y,float a,float b,float c,float d,float u,float v){
  using(var p=new Pen(Habitat.C(col,alpha),size)){p.StartCap=p.EndCap=LineCap.Round;g.DrawBezier(p,x,y,a,b,c,d,u,v);}
 }
 public struct Motion {
  public float X,F0,F1,H0,H1,Bob,Roll,Hit,Drink;
  public static Motion At(float t,float hit,float scale,float walkFrom=0){
   var p=new Motion();
   // Step in pairs, holding the supporting foot still during each swing.
   float phase=Math.Max(0,t-walkFrom)%12,from=phase<3?0:phase<6?-1:phase<9?0:1,to=phase<3?-1:phase<6?0:phase<9?1:0;
   float progress=Math.Max(0,Math.Min(2,(phase%3-.93f)/.92f));
   int pair=progress<1?0:1;
   float walk=(progress-pair)*2;
   float step=(to-from)*.5f;
   from+=step*pair;to=from+step;
   float a=Limit(walk),b=Limit(walk-1);
   float first=from+(to-from)*Smooth(a),last=from+(to-from)*Smooth(b);
   bool left=to<from;
   p.F0=38*(left?first:last)*scale;p.F1=38*(left?last:first)*scale;
   p.X=(p.F0+p.F1)*.5f;
   p.H0=5*S((left?a:b)*Math.PI)*scale;p.H1=5*S((left?b:a)*Math.PI)*scale;
   p.Roll=(p.H0-p.H1)*.215f;
   p.Bob=(p.H0+p.H1)*.36f;
   p.Hit=hit>=0&&hit<.76f?S(Math.PI*hit/.76f):0;
   p.Drink=Smooth(Math.Min(t%6,2-t%6)*2.5f);
   return p;
  }
 }
 public struct Layout{
  public PointF Origin;
  public float Unit,Travel;
  public Rectangle Area,Dirty;
  public static Layout At(Rectangle area,int id,int x,int y){
   var p=new Layout();p.Area=area;
   p.Unit=Math.Min(area.Width/464f,area.Height/540f);
   var k=p.Unit;
   p.Origin=new PointF(area.Left+area.Width*.5f,area.Top+area.Height*.5f);
   if(id==13){
    p.Origin=new PointF(area.Right-156*k,area.Bottom);
    p.Dirty=Rectangle.Intersect(area,Rectangle.Ceiling(new RectangleF(area.Right-314*k,area.Bottom-390*k,315*k,391*k)));
   }else{
    float half=id==17?159:id==14?131:147,high=id==17?197:id==14?194:200;
    float xmin=area.Left+half*k,xmax=area.Right-half*k;
    float ymin=area.Top+high*k,ymax=area.Bottom-high*k;
    float cx=Math.Max(xmin,Math.Min(xmax,area.X+area.Width*x*.0001f));
    float cy=Math.Max(ymin,Math.Min(ymax,area.Y+area.Height*y*.0001f));
    p.Origin=new PointF(cx,cy);
    p.Travel=Limit(Math.Min(cx-xmin,xmax-cx)/(40*k));
    p.Dirty=Rectangle.Intersect(area,Rectangle.FromLTRB((int)(cx-213*k),(int)(cy-217*k),(int)Math.Ceiling(cx+213*k),(int)Math.Ceiling(cy+217*k)));
   }
   return p;
  }
 }
 // Design-space centres sit inside the whites, above the sloping beak.
 // Use a single radial bound so diagonal gaze cannot exceed the eye socket.
 internal static PointF ChickPupil(bool left,float x,float y){
  float norm=Math.Max(1,(float)Math.Sqrt(x*x+y*y));
  x/=norm;y/=norm;
  return left?new PointF(203+24*x-9*Math.Max(0,y),467+16*y):
              new PointF(392+48*x,459+17*y);
 }
 public PointF Handle;
 public SizeF Grip;
 public void Draw(Graphics g,Layout layout,float time,float u,float v,float ex,float ey,float blink,float hit,float level,bool held,float walkFrom=0){
   if(output==null)g.SetClip(layout.Area,CombineMode.Intersect);
   g.TranslateTransform(layout.Origin.X,layout.Origin.Y);g.ScaleTransform(layout.Unit,layout.Unit);
   g.InterpolationMode=InterpolationMode.Bilinear;
   var p=Motion.At(time,hit,held?0:layout.Travel,walkFrom);
   Handle=new PointF(layout.Origin.X+layout.Unit*(Id==13?-10:p.X),layout.Origin.Y+layout.Unit*(Id==13?-175:0));
   Grip=Id==13?new SizeF(66*layout.Unit,110*layout.Unit):new SizeF((Id==17?66:Id==14?69:80)*layout.Unit,(Id==17?119:118)*layout.Unit);
   if(Id==13){
    float on=Math.Max(p.Drink,hit>=0&&hit<1.32f?S(Math.PI*hit/1.32)*1.33f:0);
    float gulp=on*(.82f+.18f*S(time*11));
    DrawBear(g,new Pose{Lean=3.45f*u-.74f*gulp,Breath=16*v+4*S(time*1.7)-9*gulp,
     CupX=-9*u+5*gulp,CupY=3*S(time*1.83)-49*gulp-6*v,Twist=-1.3f*u-4*gulp},ex,ey,blink,level,time,gulp);
    return;
   }
   if(Id==17){
    if(held)burst.Active=false;
    var state=g.Save();
    Cat(g,p,ex,ey,time,blink,hit);
    g.Restore(state);
    Drops(g,hit);
    return;
   }
   bool capy=Id==14;
   float z=capy?.337f:.286f;
   float footY=capy?1045:1228,px=capy?375:368,py=capy?985:1125;
   float sigh=S(time*1.66)*3+p.Hit*13;
   float shake=p.Hit*S(hit*26)*8;
   float pivotY=(footY-py)*z;
   float ground=capy?167:161;
   float bottom=ground-pivotY-p.Bob;
   float tilt=p.Roll+1.85f*u+shake*.34f;
   Circle(g,0x243d32,p.X,ground+6,113,10,26);
   for(int i=0;i<2;i++){
    bool left=i==0;
    float xf=capy?(left?293:458):(left?248:435);
    float yf=capy?1045:(left?1225:1230);
    float xh=capy?(left?300:450):(left?260:437);
    float yh=capy?986:1122;
    float foot=left?p.F0:p.F1,lift=left?p.H0:p.H1;
    float topX=capy?(left?211:375):(left?160:340),topY=capy?931:1083;
    float length=yf-yh,dx=(foot-p.X)/length,sy=z+(p.Bob-lift)/length;
    var state=g.Save();
    Circle(g,0x203d2c,(xf-px)*z+foot,ground+5,25,4,(int)(45-lift*3));
    g.TranslateTransform((xh-px)*z+p.X,bottom+(yh-py)*z);
    using(var mat=new Matrix(z,0,dx,sy,0,0))g.MultiplyTransform(mat);
    var leg=parts[i+2];g.DrawImage(leg,topX-xh,topY-yh,leg.Width,leg.Height);
    g.Restore(state);
   }
   g.TranslateTransform(p.X,bottom);g.RotateTransform(tilt);
   g.ScaleTransform(z,z*(1+(sigh-11*v)*.0014f));g.TranslateTransform(-px,-py);
   Layer(g,parts[1],0,0,736,capy?1104:1308);
   for(int n=0;n<2;n++){
    bool left=n==0;
    float x=capy?(left?336:394):(left?225:408),y=capy?(left?278:273):(left?474:466);
    var eye=capy?new PointF(x+ex*10,y+ey*7):ChickPupil(left,ex,ey);
    float dx=eye.X-x,dy=eye.Y-y;
    float r=capy?13:16;
    var socket=g.Save();
    if(!capy)using(var mask=new GraphicsPath()){
     if(left){
      mask.AddBezier(150,442,175,431,234,430,266,438);
      mask.AddBezier(266,438,261,477,230,475,211,514);
      mask.AddBezier(211,514,171,548,146,514,150,442);
     }else mask.AddEllipse(306,385,176,128);
     mask.CloseFigure();g.SetClip(mask,CombineMode.Intersect);
    }
    Circle(g,capy?0x653215:0x131310,x+dx,y+dy,r,r);
    if(capy)Circle(g,0x171008,x+dx,y+dy,9,9);
    Circle(g,0xffffff,x+dx+4,y+dy-4,2.8f,2.8f);
    g.Restore(socket);
    var state=g.Save();
    int ox=capy?278:128,oy=capy?244:397;
    int edge=capy?368:290;
    float lid=(capy?(left?270:262):(left?452:438))+blink*(capy?57:90)+p.Hit*11;
    g.SetClip(RectangleF.FromLTRB(left?ox:edge,oy,left?edge:ox+parts[4].Width,lid),CombineMode.Intersect);
    g.DrawImage(parts[4],ox,oy,parts[4].Width,parts[4].Height);
    g.Restore(state);
   }
   if(capy){
    for(int i=0;i<3;i++){
     double a=time*15+i*2*Math.PI/3;
     Curve(g,0xdbfbff,104,23,184+37*C(a),612+37*S(a),184+59*C(a),612+59*S(a),184+59*C(a+.4),612+59*S(a+.4),184+62*C(a+.5),612+62*S(a+.5));
    }
    for(int i=0;i<4;i++){
     float a=(time*1.35f+i*.25f)%1,x=250+78*a,y=550+24*i;
     Curve(g,0xffffff,(int)(181*S(Math.PI*a)),5,x,y,x+16,y-12,x+33,y-16,x+50,y-10-i*5);
    }
   }
 }
 // Freeze the take-off point in wallpaper space. The mug can jump or move
 // without carrying droplets that have already left the rim.
 internal struct Spill {
  internal const int Count=9;
  static readonly float[] vx={-88,-74,-61,-36,-13,19,44,68,90};
  static readonly float[] vy={220,312,268,345,213,289,330,231,275};
  internal float X,Y,Sip;
  internal bool Active;
  internal bool Drop(int i,float age,out float x,out float y,out float radius,out float speed){
   x=X+(i-4)*4.7f+vx[i]*age;
   y=Y-vy[i]*age+371.25f*age*age;
   speed=742.5f*age-vy[i];
   radius=3.1f+(i*5%7)*.47f;
   return Active&&age>=0&&age<1.46f&&y<146;
  }
 }
 internal Spill burst;
 float lastSip;
 PointF rim;
 public void SpillDrink(){
  burst=new Spill{Active=true,X=rim.X,Y=rim.Y,Sip=lastSip};
 }
 void Drops(Graphics g,float age){
  if(!burst.Active)return;
  bool any=false;
  for(int i=0;i<Spill.Count;i++){
   float x,y,r,dy;
   if(!burst.Drop(i,age,out x,out y,out r,out dy))continue;
   any=true;
   float fade=Limit((146-y)/18),h=r*(1+Math.Min(.65f,Math.Abs(dy)/620));
   Circle(g,0x56301c,x,y,r,h,(int)(255*fade));
   Circle(g,0xe29b54,x-r*.32f,y-h*.39f,r*.38f,r*.41f,(int)(224*fade));
  }
  if(!any)burst.Active=false;
 }
 void Cat(Graphics g,Motion p,float x,float y,float t,float blink,float age){
  bool tapped=age>=0&&age<=t+.001f;
  float shock=tapped?1-Smooth((age-1.10f)/.20f):0;
  float jump=tapped&&age<.6f?S(Math.PI*age/.6)*47:0;
  float footY=146;
  Circle(g,0x1f3833,p.X,footY+4,103-jump*.55f,9,48);
  g.TranslateTransform(p.X,footY);g.ScaleTransform(.825f,.825f);g.TranslateTransform(-364,-826);
  for(int n=0;n<2;n++){
   float dx=(n==0?p.F0:p.F1)-p.X,dy=n==0?p.H0:p.H1;
   g.DrawImage(parts[n+2],(n==0?290:376)+dx/.825f,797-(dy+jump)/.825f,55,50);
  }
  g.TranslateTransform(364,812-(p.Bob+jump)/.825f);g.RotateTransform(p.Roll+x*2);g.ScaleTransform(1,1+.009f*S(t*2.2));g.TranslateTransform(-364,-812);
  float end=516+(1-shock)*18*S(t*2.6)+10*shock*S(t*14);
  Curve(g,0x0b0b0d,255,29,440,798,480,806,501,768,end,726-shock*25);
  Curve(g,0xffffff,246,2.6f,440,798,480,806,501,768,end,726-shock*25);
  Layer(g,parts[1],250,465,220,366);
  float sip=(age-4)%6;
  float up=!tapped?p.Drink:age<4?burst.Sip*(1-Smooth(age/.16f)):Smooth(Math.Min(sip,2-sip)*2.5f);
  lastSip=up;
  for(int i=0;i<2;i++){
   float cx=i==0?308:395,r=32+5*shock;
   var state=g.Save();g.TranslateTransform(cx,578);
   g.ScaleTransform(1,Math.Max(.04f,1-Math.Max(blink,.63f*up)));
   Circle(g,0xffffff,0,0,r,r);
   Circle(g,0x08080b,x*17,(y*(1-up)+.72f*up)*17,5-shock*2,5-shock*2);
   g.Restore(state);
  }
  float shake=3*shock*S(t*50),tilt=-16*up-.22f*jump,rad=tilt*.017453293f;
  float a0=(p.Roll+x*2)*.017453293f,px=-43+22*up+40*S(rad);
  float py=(-122-48*up+shake-40*C(rad))*(1+.009f*S(t*2.2));
  rim=new PointF(p.X+.825f*(px*C(a0)-py*S(a0)),146-p.Bob-jump+.825f*(-14+px*S(a0)+py*C(a0)));
  g.TranslateTransform(321+22*up,690-48*up+shake);g.RotateTransform(tilt);g.TranslateTransform(-321,-690);
  Layer(g,parts[4],248,632,178,119);
  for(int i=0;i<3;i++){
   float a=(t*.45f+i/3f)%1,sx=300-a*55+i*8,sy=636-a*95,z=S(t*3+i*2)*9;
   Curve(g,0xffffff,(int)(220*S(Math.PI*a)*(1-up)*(1-shock)),2.6f,sx,sy,sx+z,sy-11,sx-z,sy-18,sx,sy-30);
  }
 }
 public struct Pose{public float Lean,Breath,CupX,CupY,Twist;}
 static readonly float[] offsets={0,0,-1,-3,-4},widths={20,17,13,7,2};
 static readonly int[] straw={0x642c12,0xb45820,0xd87933,0xea924e,0xffbb77};
 void DrawBear(Graphics g,Pose p,float x,float y,float lid,float level,float time,float sip){
  // Head, paw and gaze travel at different speeds, all measured in portrait pixels.
  g.InterpolationMode=InterpolationMode.Bilinear;
  g.ScaleTransform(.308f,.308f);
  using(var lean=new Matrix(1,0,-p.Lean*.017453293f,1-p.Breath/1314,0,0))g.MultiplyTransform(lean);
  g.TranslateTransform(-395,-1314);
  Layer(g,parts[1],0,0,960,1378);
  for(int n=0;n<2;n++){
   float w=n==0?318:403,h=n==0?447:431;
   var e=g.Save();g.TranslateTransform(w,h);g.ScaleTransform(1,Math.Max(.052f,1-lid));
   g.DrawImage(parts[3+n*2],-47,-48,94,96);
   if(lid<.94f){
    var clip=g.Save();
    using(var shape=new GraphicsPath()){
     shape.AddEllipse(-37,-41,74,82);
     g.SetClip(shape,CombineMode.Intersect);
     float dx=x*13+(n==0?6:-3),dy=y*14;
     g.TranslateTransform(dx,dy);g.ScaleTransform(1,1/Math.Max(.13f,1-lid));
     g.DrawImage(parts[4+n*2],-21,-21,42,42);
    }
    g.Restore(clip);
   }
   g.Restore(e);
  }
  for(int i=0;i<5;i++){
   float d=offsets[i],s=widths[i];
   int rgb=straw[i];
   using(var pen=new Pen(Habitat.C(rgb),s)){
    pen.StartCap=pen.EndCap=LineCap.Round;
    g.DrawBezier(pen,323+d,772,311+d,805,301+d+p.CupX,850+p.CupY,298+d+p.CupX,895+p.CupY);
   }
  }
  for(int j=0;j<3;j++){
   float z=(time*1.83f+j*.3333f)%1;
   Circle(g,0xffedac,298+(1-z)*p.CupX+24*z*z,882-102*z+(1-z)*p.CupY,3,7,(int)(sip*152));
  }
  g.TranslateTransform(298+p.CupX,895+p.CupY);g.RotateTransform(p.Twist);
  Layer(g,parts[2],-288,-25,400,400);
  float q=42+level*177,rim=82-level*20;
  using(var b=new SolidBrush(Color.FromArgb(153,244,190,135))){
   if(q>44)g.FillPolygon(b,new[]{new PointF(-6,42),new PointF(80,42),new PointF(rim,q),new PointF(-6,q)},FillMode.Winding);
  }
  Curve(g,0xffcd79,180,4,-4,q,21,q+6*S(time*5),rim*.75f,q-5*S(time*5),rim,q);
 }
}
static class Backdrop {
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool SystemParametersInfo(uint action,int size,StringBuilder path,uint flags);
 public static string WindowsImage(){
  var path=new StringBuilder(32768);
  return SystemParametersInfo(0x73,path.Capacity,path,0)?path.ToString():"";
 }
 public static void Cover(Bitmap canvas,string path){
  using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
  using(var image=Image.FromStream(stream))
  using(var g=Graphics.FromImage(canvas)){
   float scale=Math.Max(canvas.Width/(float)image.Width,canvas.Height/(float)image.Height);
   int w=(int)Math.Ceiling(image.Width*scale),h=(int)Math.Ceiling(image.Height*scale);
   g.Clear(Color.FromArgb(25,33,50));g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   g.DrawImage(image,(canvas.Width-w)/2,(canvas.Height-h)/2,w,h);
  }
 }
}
