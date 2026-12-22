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
  int half=(int)Math.Ceiling(k*(id==13?153:167));
  int top=(int)(Center(size)-(id==13?190:248)*k);
  int end=(int)Math.Ceiling(Center(size)+(id==13?45:145)*k);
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
    int[] idx=new int[id==13?2:591];
    for(int i=0;i<idx.Length-1;i++){int len=reader.ReadInt32();raw.Position+=len;idx[i+1]=(int)raw.Position;}
    offsets[id]=idx;
   }
   int[] table=offsets[id];raw.Position=table[pos]+4;
   using(var stream=new MemoryStream(reader.ReadBytes(table[pos+1]-table[pos]-4)))
   using(var image=new Bitmap(stream))Stretch(image,canvas,full?new Rectangle(Point.Empty,canvas.Size):Active(canvas.Size,id));
  }
 }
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
  bool puff=id==13;
  double a=(puff?.075:id==10?-.067:.073)-.081*u,b=v*(puff?.073:.235),c=u*(puff?.19:.48);
  double xx=x*Math.Cos(a)-y*Math.Sin(a), yy=x*Math.Sin(a)+y*Math.Cos(a);
  return new PointF((float)(96*(xx*Math.Cos(c)+(z*Math.Cos(b)+yy*Math.Sin(b))*Math.Sin(c))),
   (float)(-96*(yy*Math.Cos(b)-z*Math.Sin(b)+(puff?.84:id==10?.32:.07))));
 }
 void Portrait(Graphics g,int id,float u,float v,float lid){
  bool puff=id==13;
  float tilt=(puff?.075f:id==10?-.067f:.073f)-.081f*u;
  for(int side=-1;side<=1;side+=2){
   PointF location=Project(id,side*(puff?.32f:.365f),puff?.002f:.042f,puff?1.02f:.898f,u,v);
   var st=g.Save();g.TranslateTransform(location.X,location.Y);g.RotateTransform(-tilt*57.2958f);
   float r=puff?29:24,rx=r*(1-.09f*Math.Abs(u)),ry=r*(1.12f-.1f*grin);
   float open=1-lid;
   if(puff){
    float blush=.3f+grin*.7f;
    for(int ring=4;ring>0;ring--)Dot(g,0xff7794,side*22,31,6+ring*4,4+ring*1.7f,(int)(blush*35));
    for(int n=0;n<3;n++)Dot(g,0xfff2e5,side*(16+n*6),30+(n%2)*3,1.45f,1.45f,180);
   }
   if(puff)Stroke(g,0xe29d43,7,new PointF(side*9,-37),new PointF(side*22,-46-grin*4),new PointF(side*30,-42),new PointF(side*34,-35));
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
     float ix=(ex*(puff?.41f:.32f)+u*.14f)*r-side*(puff?2.1f:1.1f),iy=(ey*(puff?.38f:.30f)+v*.105f)*r;
     Dot(g,id==10?0x60362d:0x362238,ix,iy,r*.689f,r*.745f);
     if(puff)Dot(g,0x655295,ix,iy+r*.12f,r*.64f,r*.59f);
     Dot(g,0x151220,ix,iy,r*(.573f+(puff?.04f*grin:0)),r*.648f);
     if(puff)Dot(g,0xbdefff,ix-r*.4f,iy+r*.14f,2.5f,2.5f);
     Dot(g,0xffffff,ix-r*.22f,iy-r*.31f,r*.135f,r*.135f);
     Dot(g,0xffefcf,ix+r*.21f,iy+r*.21f,r*.056f,r*.056f,220);
     g.Restore(save);
    }
   }else Stroke(g,puff?0x433153:0x5c302a,3.8f,new PointF(-r*.8f,6),new PointF(-r*.35f,15),new PointF(r*.35f,15),new PointF(r*.8f,6));
   if(!puff)Dot(g,0xff6875,side*17,35,17,7,(int)(grin*83));g.Restore(st);
  }
  var anchor=Project(id,0,puff?-.475f:-.52f,puff?1.05f:.9f,u,v);
  g.TranslateTransform(anchor.X,anchor.Y);g.RotateTransform(-tilt*57.2958f-(puff?0:5));
  g.ScaleTransform((1-.09f*Math.Abs(u))*(puff?.78f:1),1);
  float span=23+grin*10,corner=-grin*6;
  if(grin>.03f){
   using(var path=new GraphicsPath()){
    path.AddBezier(-span,corner,-13,11,13,11,span,corner);
    path.AddBezier(span,corner,15,12+grin*19,-15,12+grin*19,-span,corner);
    using(var brush=new SolidBrush(C(puff?0x8c4a49:0x722d32)))g.FillPath(brush,path);
    g.SetClip(path,CombineMode.Intersect);Dot(g,0xff8d94,1,24,16,10);g.ResetClip();
   }
  }
  Stroke(g,puff?0x653853:0x7f3432,puff?4.3f:3.8f,new PointF(-span,corner),new PointF(-11,11),new PointF(10,11),new PointF(span,corner-2));
 }
 public Rectangle Update(Bitmap frame,Bitmap land,int id,Point target,float dt,bool force){
  float tx=Clamp(2.2f*target.X/frame.Width-1.1f),ty=Clamp(2.2f*target.Y/frame.Height-1.1f);
  if(id==13){
   // Aim from eye height. Saturate smoothly at the edges of an ultrawide.
   float unit=Scale(frame.Size);
   tx=(float)Math.Tanh((target.X-frame.Width*.5f)/(unit*215));
   ty=(float)Math.Tanh((target.Y-Center(frame.Size)+81*unit)/(unit*178));
  }
  if(force){pose=-1;hx=hy=vx=vy=ex=ey=grin=rest=0;clock=0;nextBlink=2.2f;}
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
  int col=(int)Math.Round(Clamp(hx)*15),row=(int)Math.Round(Clamp(hy)*9),index=id==13?0:295+col+31*row;
  bool head=index!=pose;
  if(!force&&!head&&Math.Abs(lid-previousLid)<.002f&&Math.Abs(grin-previousSmile)<.006f&&Math.Abs(ex-oldX)+Math.Abs(ey-oldY)<.001f&&Math.Abs(hx-oldU)+Math.Abs(hy-oldV)<.001f)return Rectangle.Empty;
  if(head&&id!=13)Draw(land,id,index,false);
  previousLid=lid;previousSmile=grin;pose=index;
  float z=Scale(frame.Size),cy=Center(frame.Size);
  Rectangle dirty=force?new Rectangle(Point.Empty,frame.Size):head?Active(frame.Size,id):
   Rectangle.Intersect(new Rectangle(Point.Empty,frame.Size),new Rectangle(frame.Width/2-(int)(144*z),(int)cy-(int)(177*z),(int)(288*z),(int)(298*z)));
  using(var g=Graphics.FromImage(frame)){
   g.DrawImage(land,dirty,dirty,GraphicsUnit.Pixel);g.SmoothingMode=SmoothingMode.AntiAlias;
   g.TranslateTransform(frame.Width*.5f,cy);g.ScaleTransform(z,z);
   Portrait(g,id,hx,hy,lid);
  }
  return dirty;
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
