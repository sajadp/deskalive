using System;
using System.IO;
using System.Drawing.Imaging;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
class Gaze{
 static int[][] offsets=new int[21][];
 static float Scale(Size size){return Math.Min(size.Height/540f,size.Width/412f);}
 static float Center(Size size){return size.Height-270*Scale(size);}
 public static Rectangle Active(Size size,int id){
  float k=Scale(size);
  if(id==14) return Rectangle.Intersect(new Rectangle(size.Width/2-(int)Math.Ceiling(k*232),size.Height-(int)Math.Ceiling(k*520),(int)Math.Ceiling(k*464),(int)Math.Ceiling(k*520)),new Rectangle(Point.Empty,size));
  int half=(int)Math.Ceiling(k*(id==13?310:167));
  int top=(int)(Center(size)-(id==13?260:248)*k);
  int end=(int)Math.Ceiling(Center(size)+(id==13?270:145)*k);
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
    int[] idx=new int[id==13||id==14?2:591];
    for(int i=0;i<idx.Length-1;i++){int len=reader.ReadInt32();raw.Position+=len;idx[i+1]=(int)raw.Position;}
    offsets[id]=idx;
   }
   int[] table=offsets[id];raw.Position=table[pos]+4;
   using(var stream=new MemoryStream(reader.ReadBytes(table[pos+1]-table[pos]-4)))
   using(var image=new Bitmap(stream))Stretch(image,canvas,full?new Rectangle(Point.Empty,canvas.Size):Active(canvas.Size,id));
  }
 }
 PuffRig plush;
 SipRig bear;
 float nextHug;
 public void Release(){if(plush!=null){plush.Dispose();plush=null;}if(bear!=null){bear.Dispose();bear=null;}}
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
 void PuffFace(Graphics g,float u,float v,float lid){
  g.TranslateTransform(u*18,-82+v*13);
  for(int side=-1;side<=1;side+=2){
   var state=g.Save();
   g.TranslateTransform(24.5f*side,-side*3.1f);
   for(int ring=4;ring>0;ring--)Dot(g,0xff85a0,side*27,18,8+ring*3,3+ring*1.9f,16+(int)(grin*15));
   Stroke(g,0xd69852,5.3f,new PointF(side*5,-28),new PointF(side*8,-33-grin*3),new PointF(side*15,-35-grin*3),new PointF(side*21,-30));
   float r=side<0?22:23.6f, h=(r+1.4f-grin*2.7f)*(1-lid);
   if(h<2)Stroke(g,0x443650,3.8f,new PointF(-14,1),new PointF(-7,-8),new PointF(7,-8),new PointF(14,1));
   else using(var shape=new GraphicsPath()){
    shape.AddEllipse(-r,-h,2*r,2*h);
    Dot(g,0x553657,0,2,r+1,h+1,36);
    using(var brush=new PathGradientBrush(shape)){
     brush.CenterColor=Color.White;brush.SurroundColors=new[]{C(0xe4dfee)};
     brush.CenterPoint=new PointF(-2,-h*.23f);brush.FocusScales=new PointF(.54f,.51f);g.FillPath(brush,shape);
    }
    var clip=g.Save();g.SetClip(shape,CombineMode.Intersect);
    float dx=ex*6.8f-side*3.6f,dy=ey*6+.5f;
    Dot(g,0x241933,dx,dy,13.9f,14.4f);
    Dot(g,0x120f20,dx,dy-1,13.1f,13.4f);
    Dot(g,0xfff8fa,dx-4,dy-6,2.3f,2.4f,244);
    g.Restore(clip);
   }
   g.Restore(state);
  }
  float y=35-grin*2;
  using(var mouth=new GraphicsPath()){
   mouth.AddBezier(-10,y,-4,y+2,7,y+1,15+grin*4,y-4);
   mouth.AddBezier(15+grin*4,y-4,10,y+13+grin*4,-5,y+16+grin*4,-10,y);
   using(var ink=new SolidBrush(C(0x633246)))g.FillPath(ink,mouth);
   var save=g.Save();g.SetClip(mouth,CombineMode.Intersect);
   Dot(g,0xff94a4,3,y+12+grin*3,9,6);
   Dot(g,0xfff8ea,-2,y,3.8f,5.4f);
   g.Restore(save);
  }
 }
 void Portrait(Graphics g,int id,float u,float v,float lid){
  if(id==13){PuffFace(g,u,v,lid);return;}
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
  if(id==13||id==14){
   // Aim from eye height. Saturate smoothly at the edges of an ultrawide.
   float unit=Scale(frame.Size);
   tx=(float)Math.Tanh((target.X-frame.Width*.5f)/(unit*215));
   ty=(float)Math.Tanh((target.Y-Center(frame.Size)+(id==14?105:81)*unit)/(unit*178));
  }
  if(force){pose=-1;nextHug=0;hx=hy=vx=vy=ex=ey=grin=rest=0;clock=0;nextBlink=2.2f;}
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
  int col=(int)Math.Round(Clamp(hx)*15),row=(int)Math.Round(Clamp(hy)*9),index=id==13||id==14?0:295+col+31*row;
  bool head=index!=pose;
  bool hug=(id==13||id==14)&&clock>=nextHug;
  if(!force&&!head&&!hug&&Math.Abs(lid-previousLid)<.002f&&Math.Abs(grin-previousSmile)<.006f&&Math.Abs(ex-oldX)+Math.Abs(ey-oldY)<.001f&&Math.Abs(hx-oldU)+Math.Abs(hy-oldV)<.001f)return Rectangle.Empty;
  if(head&&id!=13&&id!=14)Draw(land,id,index,false);
  previousLid=lid;previousSmile=grin;pose=index;
  float z=Scale(frame.Size),cy=Center(frame.Size);
  Rectangle dirty=force?new Rectangle(Point.Empty,frame.Size):head||id==13||id==14?Active(frame.Size,id):
   Rectangle.Intersect(new Rectangle(Point.Empty,frame.Size),new Rectangle(frame.Width/2-(int)(144*z),(int)cy-(int)(177*z),(int)(288*z),(int)(298*z)));
  using(var g=Graphics.FromImage(frame)){
   g.DrawImage(land,dirty,dirty,GraphicsUnit.Pixel);g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TranslateTransform(frame.Width*.5f,cy);g.ScaleTransform(z,z);
   if(id==13){
    if(plush==null)plush=new PuffRig();
    nextHug=clock+(eco?.20f:rest>2?.084f:.039f);
    plush.Draw(g,PuffRig.At(clock,hx,hy,grin));
   }
   if(id==14){
    if(bear==null)bear=new SipRig();
    nextHug=clock+(eco?.20f:rest>2?.084f:.039f);
    bear.Draw(g,SipRig.At(clock,hx,hy,grin),ex,ey,lid);
   }else Portrait(g,id,hx,hy,lid);
  }
  return dirty;
 }
}
// Original articulated plush. The local-space pivots are in 960 x 540 design
// units. A paw gets its contact target from the inflated heart, and an arm
// spans the distance from that contact to its shoulder. Fur is baked offline.
sealed class PuffRig : IDisposable {
 readonly Bitmap[] parts=new Bitmap[5];
 public struct Pose {
  public float X,Y,HeadX,HeadY,Tilt,HeartX,HeartY,Scale,Roll;
  public PointF Wrist(int side){
   float r=Roll*.017453293f,x=side*(side>0?104:148)*Scale,y=(side>0?91:28)*Scale;
   return new PointF(HeartX+x*(float)Math.Cos(r)-y*(float)Math.Sin(r),HeartY+x*(float)Math.Sin(r)+y*(float)Math.Cos(r));
  }
 }
 public static Pose At(float time,float u,float v,float smile){
  float breath=(float)Math.Sin(time*1.93f),t=time%1.38f;
  double a=(t-.32)*10.8,b=(t-.56)*12.2;
  float beat=(float)(Math.Exp(-a*a)+.46*Math.Exp(-b*b));
  var p=new Pose();
  p.X=3*u;p.Y=2.5f*breath;
  p.HeadX=5*u;p.HeadY=p.Y+v*4+smile*2;
  p.Tilt=2.6f*u-1.5f*smile;
  p.HeartX=-14+6*u;p.HeartY=106+p.Y*1.2f-4*smile-2.7f*beat;
  p.Scale=1.018f+.042f*beat+.006f*breath;
  p.Roll=-9+u*2.7f+.83f*breath;
  return p;
 }
 public PuffRig(){
  using(var r=new BinaryReader(typeof(PuffRig).Assembly.GetManifestResourceStream("m13"))){
   int length=r.ReadInt32();r.BaseStream.Position+=length;
   for(int i=1;i<parts.Length;i++){
    using(var bytes=new MemoryStream(r.ReadBytes(r.ReadInt32())))
    using(var src=Image.FromStream(bytes)){
     var b=parts[i]=new Bitmap(src.Width,src.Height,PixelFormat.Format32bppPArgb);
     using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(src,0,0);
    }
   }
  }
 }
 public void Dispose(){foreach(var b in parts)if(b!=null)b.Dispose();}
 void Layer(Graphics g,int index,float x,float y,float angle,float sx,float sy){
  var state=g.Save();
  var b=parts[index];g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(sx,sy);
  g.DrawImage(b,-b.Width*.25f,-b.Height*.25f,b.Width*.5f,b.Height*.5f);
  g.Restore(state);
 }
 public void Draw(Graphics g,Pose p){
  g.InterpolationMode=InterpolationMode.Bilinear;
  // A low pivot lets the whole upper body lean, without a neck seam.
  Layer(g,1,p.X,87+p.Y,p.Tilt,1,1);
  Layer(g,3,p.HeartX,p.HeartY,p.Roll,p.Scale,p.Scale);
  for(int side=-1;side<=1;side+=2){
   var wrist=p.Wrist(side);
   float shoulder=p.X+side*221;
   float reach=Math.Abs(shoulder-wrist.X);
   float scale=Math.Max(.87f,Math.Min(1.05f,.95f+(reach-76)*.002f));
   Layer(g,side<0?4:2,wrist.X,wrist.Y,p.Roll*.34f+(side<0?12:-9),side*scale,.92f);
  }
  g.TranslateTransform(p.HeadX,p.HeadY-78);g.RotateTransform(p.Tilt);g.TranslateTransform(0,78);
 }
}
// The mouth lives on the torso. The grip has an independent elbow pivot.
// A flexible quadratic straw joins the two anchors in torso coordinates.
sealed class SipRig : IDisposable {
 readonly Bitmap[] parts=new Bitmap[7];
 public struct Pose{
  public float Lean,Breath,CupX,CupY,Twist;
 }
 public static Pose At(float time,float u,float v,float pause){
  float t=time%5.8f;
  double a=(t-1.6f)*2.1,b=(t-2.22f)*3.1;
  float sip=(float)((Math.Exp(-a*a)+.57*Math.Exp(-b*b))*(.5+.5*pause));
  float breath=(float)Math.Sin(time*1.83f);
  return new Pose{Lean=3.45f*u-.74f*sip+.18f*breath,Breath=12*v+3*breath-4*sip,
   CupX=-8*u+4*sip,CupY=3*breath-22*sip-6*v,Twist=-1.3f*u-3*sip};
 }
 public SipRig(){
  using(var r=new BinaryReader(typeof(SipRig).Assembly.GetManifestResourceStream("m14"))){
   int skip=r.ReadInt32();r.BaseStream.Position+=skip;
   for(int i=1;i<parts.Length;i++){
    using(var bytes=new MemoryStream(r.ReadBytes(r.ReadInt32())))
    using(var src=Image.FromStream(bytes)){
     var b=parts[i]=new Bitmap(src.Width,src.Height,PixelFormat.Format32bppPArgb);
     using(var g=Graphics.FromImage(b))g.DrawImageUnscaled(src,0,0);
    }
   }
  }
 }
 public void Dispose(){foreach(var b in parts)if(b!=null)b.Dispose();}
 static readonly float[] offsets={0,0,-1,-3,-4},widths={20,17,13,7,2};
 static readonly int[] straw={0x642c12,0xb45820,0xd87933,0xea924e,0xffbb77};
 public void Draw(Graphics g,Pose p,float x,float y,float lid){
  // Head, paw and gaze travel at different speeds, all measured in portrait pixels.
  g.InterpolationMode=InterpolationMode.Bilinear;
  g.TranslateTransform(0,270);
  g.ScaleTransform(.427f,.427f);
  using(var lean=new Matrix(1,0,-p.Lean*.017453293f,1-p.Breath/1314,0,0))g.MultiplyTransform(lean);
  g.TranslateTransform(-395,-1314);
  g.DrawImage(parts[1],0,0,960,1378);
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
  g.TranslateTransform(298+p.CupX,895+p.CupY);g.RotateTransform(p.Twist);
  g.DrawImage(parts[2],-288,-25,400,400);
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
