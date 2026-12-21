using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

sealed class Garden:IDisposable {
 readonly Bitmap[] flowers=new Bitmap[Count];
 readonly Bitmap[] sparks=new Bitmap[14];
 public void Dispose(){
  for(int i=0;i<Count;i++)if(flowers[i]!=null){flowers[i].Dispose();flowers[i]=null;}
  for(int j=0;j<sparks.Length;j++)if(sparks[j]!=null){sparks[j].Dispose();sparks[j]=null;}
 }
 void Cache(float sx,float sy){
  if(sparks[0]!=null)return;
  for(int i=0;i<sparks.Length;i++){
   float z=(.43f+i*.043f)*sy;
   Bitmap spark=sparks[i]=new Bitmap((int)Math.Ceiling(z*50), (int)Math.Ceiling(z*50),PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(spark)){
   g.ScaleTransform(z,z);
   g.SmoothingMode=SmoothingMode.AntiAlias;Light(g,25,25,24,0xffbd3c,152);
   Light(g,25,25,9,0xffff65,230);Disc(g,25,25,2.4f,0xffffda,253);
   }
  }
  for(int i=0;i<Count;i++){
   var tile=flowers[i]=new Bitmap((int)(158*sx)+2,(int)((592-Y(i))*sy)+3,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(tile)){
    g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(-(int)((X(i)-79)*sx),-(int)((Y(i)-52)*sy));
    g.ScaleTransform(sx,sy);Flower(g,i,0,0);
   }
  }
 }
 const int Count=13;
 readonly float[] bend=new float[Count],open=new float[Count];
 readonly PointF[] fireflies=new PointF[13];
 Point last;
 float still,time,elapsed;
 Rectangle previous;
 public int Bloom{get;private set;}
 static float X(int i){return 41+i*73+(float)Math.Sin(i*2.7)*11;}
 static float Y(int i){return 389+63*(float)Math.Cos(i*2.34)+27*(float)Math.Sin(i*1.6);}
 static Color C(int rgb,int a=255){return Habitat.C(rgb,a);}
 static void Disc(Graphics g,float x,float y,float r,int rgb,int a){
  using(var b=new SolidBrush(C(rgb,a)))g.FillEllipse(b,x-r,y-r,2*r,2*r);
 }
 static void Light(Graphics g,float x,float y,float r,int rgb,int a){
  using(var path=new GraphicsPath()){
   path.AddEllipse(x-r,y-r,2*r,2*r);
   using(var b=new PathGradientBrush(path)){b.CenterColor=C(rgb,a);b.SurroundColors=new[]{C(rgb,0)};g.FillPath(b,path);}
  }
 }
 static void Blade(Graphics g,float x,float y,float dx,float dy,float width,int bottom,int tip){
  using(var p=new GraphicsPath()){
   p.AddBezier(x,y,x+dx*.38f-width,y+dy*.82f,x+dx*.72f-width,y+dy*.85f,x+dx,y+dy);
   p.AddBezier(x+dx,y+dy,x+dx*.72f+width,y+dy*.82f,x+width,y+dy*.63f,x,y);
   using(var b=new LinearGradientBrush(new PointF(x,y),new PointF(x+dx,y+dy),C(bottom),C(tip)))g.FillPath(b,p);
  }
 }
 public static void Sky(Bitmap surface){
  using(var g=Graphics.FromImage(surface)){
   g.ScaleTransform(surface.Width/960f,surface.Height/540f);g.SmoothingMode=SmoothingMode.AntiAlias;
   var rng=new Random(8291);
   using(var b=new LinearGradientBrush(new RectangleF(0,-1,960,545),Color.Black,Color.White,90f)){
    b.InterpolationColors=new ColorBlend{Colors=new[]{C(0x0c1336),C(0x323574),C(0xa06294),C(0xffaf95),C(0x161b42)},Positions=new[]{0f,.34f,.53f,.67f,1f}};
    g.FillRectangle(b,-1,-1,962,542);
   }
   Light(g,682,127,290,0x7d90fe,105);
   for(int i=0;i<345;i++){
    int x=rng.Next(960),y=rng.Next(287);float r=(float)Math.Pow(rng.NextDouble(),4)*1.25f+.45f;
    Disc(g,x,y,r,0xfef1e3,rng.Next(72,235));if(r>1.55)Light(g,x,y,r*6,0xffe6c6,100);
   }
   Light(g,680,125,124,0xffcdad,109);Light(g,680,125,63,0xffeaaf,135);
   using(var moon=new GraphicsPath()){
    moon.AddBezier(696,98,654,109,663,157,707,144);
    moon.AddBezier(707,144,663,184,633,98,696,98);
    using(var brush=new SolidBrush(C(0xffefd0)))g.FillPath(brush,moon);
   }
   // Distant woodlands, haze and backlit meadow are drawn once per scene.
   for(int layer=0;layer<5;layer++){
    int[] tint={0x75588b,0x49477d,0x2a3865,0x15294d,0x0a1934};
    using(var b=new SolidBrush(C(tint[layer]))){
     for(int x=-5;x<968;x+=3){
      float y=(float)(297+layer*31+29*Math.Sin(.008*x+layer*1.6)+16*Math.Cos(.019*x-layer*.9)+6*Math.Sin(.046*x+layer));
      g.FillRectangle(b,x,y,4,550-y);
      if(layer>0){
       float n=rng.Next(7,23)*layer*.72f;
       for(int a=0;a<3;a++){
        float p=y-n+a*n*.21f,d=n*(.084f+.03f*a);
        g.FillPolygon(b,new[]{new PointF(x,p),new PointF(x-d,p+n*.6f),new PointF(x+d,p+n*.6f)});
       }
      }
     }
    }
   }
   for(int i=0;i<400;i++){
    int x=rng.Next(960),height=rng.Next(25,172);
    Blade(g,x,554,rng.Next(-65,67),-height,rng.Next(2,12),0x07142a,i<238?0x215663:0x102e45);
   }
   for(int i=0;i<145;i++){
    int x=rng.Next(960),y=rng.Next(285,540),r=rng.Next(1,4);
    Light(g,x,y,r*6,0x6ffada,rng.Next(25,118));Disc(g,x,y,r*.54f,0x93f5cb,rng.Next(65,200));
   }
  }
 }
 static void Flower(Graphics g,int i,float sway,float bloom){
  float x=X(i),y=Y(i)-bloom*10,tx=x+sway;int pink=i%3==0?0xff89b0:i%3==1?0x8be8ff:0xffb277;
  using(var pen=new Pen(C(0x439c95),2.6f))g.DrawBezier(pen,x,553,x-8,483,tx+6,y+62,tx,y);
  for(int j=0;j<3;j++){
   int side=(i+j)%2==0?1:-1;float a=.28f+.24f*j;
   Blade(g,x+sway*(1-a),y+(550-y)*a,side*(36+j*7),-36-j*5,12+j*2,0x0d404b,0x4ab4a1);
  }
  var st=g.Save();g.TranslateTransform(tx,y);g.RotateTransform(sway*.65f+i*16);
  float size=(i%2==1?.86f:1)*(.73f+.85f*bloom);
  g.ScaleTransform(size,size);
  Light(g,0,0,52,pink,100+(int)(bloom*105));
  for(int j=0;j<7;j++){
   g.RotateTransform(360/7f);
   float h=14+bloom*9;
   using(var path=new GraphicsPath()){
    path.AddBezier(0,0,-12,-h*.48f,-8,-h,0,-h);path.AddBezier(0,-h,8,-h,12,-h*.48f,0,0);
    using(var b=new LinearGradientBrush(new PointF(0,0),new PointF(0,-h),C(pink,218),C(0xfff5e6)))g.FillPath(b,path);
   }
  }
  Disc(g,0,0,5.6f,0xffaf54,255);Disc(g,-.7f,-1,4,0xfff2a0,255);g.Restore(st);
 }
 // Shift individual rows around the root of each stem. Alpha is already
 // premultiplied. Only touch pixels in the invalidated rectangle.
 static unsafe void Stamp(Bitmap tile,BitmapData to,int x,int y,float lean,float root){
  var src=tile.LockBits(new Rectangle(Point.Empty,tile.Size),ImageLockMode.ReadOnly,tile.PixelFormat);
  try{
   for(int j=Math.Max(0,-y);j<Math.Min(src.Height,to.Height-y);j++){
    int left=x+(int)Math.Round((root-j)*lean);
    uint* a=(uint*)((byte*)src.Scan0+src.Stride*j);
    uint* b=(uint*)((byte*)to.Scan0+to.Stride*(j+y));
    int end=Math.Min(src.Width,to.Width-left);
    for(int k=Math.Max(0,-left);k<end;k++){
     uint v=a[k];if(v==0)continue;
     uint t=256-(v>>24);
     uint old=b[left+k];
     const uint rb=0xff00ff;
     b[left+k]=0xff000000|(v+((((old&rb)*t)>>8)&rb)+((((old&65280)*t)>>8)&65280));
    }
   }
  }finally{tile.UnlockBits(src);}
 }
 public Rectangle Render(Bitmap frame,Bitmap land,Point cursor,float dt,bool force,bool eco){
  if(force){time=still=0;Array.Clear(bend,0,Count);Array.Clear(open,0,Count);previous=Rectangle.Empty;}
  still=last==cursor?still+dt:0;last=cursor;elapsed+=dt;
  if(!force&&(still>(eco?2.45f:4.7f)||elapsed<(eco?.071f:still>1.7?.098f:.040f)))return Rectangle.Empty;
  dt=Math.Min(.15f,elapsed);elapsed=0;time+=dt;
  float sx=frame.Width/960f,sy=frame.Height/540f,px=cursor.X/sx,py=cursor.Y/sy;
  Cache(sx,sy);
  Rectangle here=Rectangle.Empty;
  float best=float.MaxValue;int near=0;
  for(int i=0;i<Count;i++){
   float dx=X(i)-px,dy=Y(i)-py,d=dx*dx+dy*dy;
   if(d<best){best=d;near=i;}
   float push=dx*1.1f*(float)Math.Exp(-(dx*dx+Math.Max(0,dy)*Math.Max(0,dy))/7500);
   if(Math.Abs(push)<.6f)push=0;
   bend[i]+=((still>.32f?0:push)-bend[i])*(1-(float)Math.Exp(-dt*9));
  }
  Bloom=still>.48f?near:-1;
  int n=eco?9:fireflies.Length;
  Rectangle screen=new Rectangle(Point.Empty,frame.Size);
  for(int i=0;i<Count;i++){
   open[i]+=((Bloom==i?1:0)-open[i])*(1-(float)Math.Exp(-dt*4));
   if(Math.Abs(bend[i])<.45f&&open[i]<.006f)continue;
   Rectangle r=new Rectangle((int)((X(i)-127)*sx),(int)((Y(i)-100)*sy),(int)(254*sx),(int)((648-Y(i))*sy));
   here=here.IsEmpty?r:Rectangle.Union(here,r);
  }
  for(int i=0;i<n;i++){
   double a=i*2.4+time*(.9+i*.075),r=21+i*2.85;
   float x=(Bloom>=0?X(near):px)+(float)(r*Math.Cos(a)),y=(Bloom>=0?Y(near)-19:py)+(float)(r*Math.Sin(a)*.74+8*Math.Cos(i+time*3));
   float k=1-(float)Math.Exp(-dt*(11-i*.46));
   var p=force?new PointF(480,339):fireflies[i];p.X+=(x-p.X)*k;p.Y+=(y-p.Y)*k;fireflies[i]=p;
   var fire=new Rectangle((int)((p.X-31)*sx),(int)((p.Y-31)*sy),(int)(64*sx),(int)(64*sy));here=here.IsEmpty?fire:Rectangle.Union(here,fire);
  }
  var dirty=force?screen:Rectangle.Intersect(screen,Rectangle.Union(here,previous));previous=here;
  using(var g=Graphics.FromImage(frame))g.DrawImage(land,dirty,dirty,GraphicsUnit.Pixel);
  var dest=frame.LockBits(dirty,ImageLockMode.ReadWrite,frame.PixelFormat);
  try{
   for(int i=0;i<Count;i++){
    if(open[i]>=.006f)continue;
    int x=(int)((X(i)-79)*sx),y=(int)((Y(i)-52)*sy);
    if(x>dirty.Right+55*sx||x+flowers[i].Width+55*sx<dirty.Left||y>dirty.Bottom)continue;
    Stamp(flowers[i],dest,x-dirty.X,y-dirty.Y,bend[i]*sx/((553-Y(i))*sy),553*sy-y);
   }
  }finally{frame.UnlockBits(dest);}
  for(int i=0;i<Count;i++)if(open[i]>=.006f){
   using(var g=Graphics.FromImage(frame)){
    g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(sx,sy);Flower(g,i,bend[i],open[i]);
   }
  }
  dest=frame.LockBits(dirty,ImageLockMode.ReadWrite,frame.PixelFormat);
  try{
   for(int i=0;i<n;i++){
    var p=fireflies[i];var tile=sparks[(int)(6.5+6.49*Math.Sin(i*1.71+time*4))];
    Stamp(tile,dest,(int)(p.X*sx)-tile.Width/2-dirty.X,(int)(p.Y*sy)-tile.Height/2-dirty.Y,0,0);
   }
  }finally{frame.UnlockBits(dest);}
  return dirty;
 }
}
