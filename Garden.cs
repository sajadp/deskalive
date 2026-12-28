using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

sealed class Garden:IDisposable {
 readonly Bitmap[] flowers=new Bitmap[Count];
 const int Levels=10,Swarm=5;
 readonly Bitmap[] sparks=new Bitmap[3*Levels];
 readonly PointF[] velocity=new PointF[Swarm],trail=new PointF[Swarm];
 public void Dispose(){
  for(int i=0;i<Count;i++)if(flowers[i]!=null){flowers[i].Dispose();flowers[i]=null;}
  for(int j=0;j<sparks.Length;j++)if(sparks[j]!=null){sparks[j].Dispose();sparks[j]=null;}
 }
 void Cache(float sx,float sy){
  if(sparks[0]!=null)return;
  for(int i=0;i<sparks.Length;i++){
   int hue=i/Levels;
   float brightness=(i%Levels)/9f;
   float z=(.31f+.69f*brightness)*Math.Min(sx,sy);
   int color=hue==0?0xffaf34:hue==1?0x87ffcc:0xff916f;
   int side=2*(int)Math.Ceiling(z*31);
   Bitmap spark=sparks[i]=new Bitmap(side,side,PixelFormat.Format32bppPArgb);
   using(var g=Graphics.FromImage(spark)){
    g.TranslateTransform(side/2,side/2);g.ScaleTransform(z,z);
    g.SmoothingMode=SmoothingMode.AntiAlias;
    Light(g,0,0,30,color,(int)(32+brightness*57));
    Light(g,0,0,15,color,(int)(55+brightness*121));
    Light(g,0,0,7,hue==1?0xbaffec:0xffdf62,(int)(118+brightness*130));
    Disc(g,0,0,2.25f,0xffffde,(int)(82+brightness*173));
    if(brightness>.76f){
     using(var b=new SolidBrush(C(0xffffeb,143))){
      g.FillEllipse(b,-.55f,-7,1.1f,14);g.FillEllipse(b,-5,-.55f,10,1.1f);
     }
    }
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
 readonly PointF[] fireflies=new PointF[Swarm];
 Point last;
 int activeLights;
 public float Energy;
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
 int season=2;
 internal bool Daytime;
 internal float Breeze,SunPosition=.5f;
 internal int SwarmLimit=5,Shade;
 float drift;

 Rectangle CloudBox(Size size){
  if(!Daytime||Shade==0)return Rectangle.Empty;
  int w=size.Width,h=size.Height;
  return new Rectangle((int)((drift*1.6f-.45f)*w),h/10,w/3,h/7);
 }
 void Clouds(Graphics g,Rectangle c,Size size){
  if(c.IsEmpty)return;
  var s=g.Save();
  g.TranslateTransform(c.X,c.Y);g.ScaleTransform(c.Width/300f,c.Height/90f);
  g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var b=new SolidBrush(Color.FromArgb(Shade,255,250,241)))
   g.FillClosedCurve(b,new[]{new Point(6,73),new Point(57,53),new Point(86,36),new Point(107,37),new Point(152,10),new Point(199,46),new Point(230,49),new Point(243,61),new Point(289,76),new Point(130,80)});
  g.Restore(s);
  var box=Shadow(c,size);
  using(var p=new GraphicsPath()){
   p.AddEllipse(box);
   using(var b=new PathGradientBrush(p)){
    b.CenterColor=Color.FromArgb(Shade,14,39,61);b.SurroundColors=new[]{Color.Transparent};g.FillPath(b,p);
   }
  }
 }
 Rectangle Shadow(Rectangle c,Size size){
  return new Rectangle(c.X+(int)((.5f-SunPosition)*size.Width*.3f),size.Height*7/10,c.Width,size.Height/5);
 }
 internal int Followers{get{return activeLights;}}
 internal PointF Leader{get{return fireflies[0];}}
 void Butterfly(Graphics g,int i,PointF p,float scale){
  var save=g.Save();
  g.TranslateTransform(p.X,p.Y);g.ScaleTransform(scale,scale);
  g.RotateTransform(Math.Max(-38,Math.Min(38,velocity[i].X*.045f)));
  float flap=.25f+.75f*Math.Abs((float)Math.Cos(time*(10+i)+i));
  int hue=i%3==0?0xffb340:i%3==1?0x91effa:0xff9aab;
  for(int side=-1;side<=1;side+=2){
   var wing=g.Save();g.ScaleTransform(side*flap,1);
   using(var path=new GraphicsPath()){
    path.AddBezier(0,1,3,-9,14,-10,9,-2);
    path.AddBezier(9,-2,7,1,4,1,0,1);
    using(var ink=new SolidBrush(C(hue)))g.FillPath(ink,path);
    using(var line=new Pen(C(0x382742),1.1f))g.DrawPath(line,path);
   }
   Disc(g,4,3,3.4f,0x382742,245);Disc(g,4,3,2.4f,hue,255);Disc(g,8,-5,1,0xffffff,244);
   g.Restore(wing);
  }
  using(var line=new Pen(C(0x35213a),1.6f))g.DrawLine(line,0,-3,0,4);
  g.Restore(save);
 }
 public void SetSeason(int value){if(season!=value){season=value;Dispose();}}
 static void SquarePixels(Graphics g,float x,float y){
  using(var t=g.Transform){
   var m=t.Elements;float k=Math.Min(m[0],m[3]);
   g.TranslateTransform(x,y);g.ScaleTransform(k/m[0],k/m[3]);g.TranslateTransform(-x,-y);
  }
 }
 public static void Sky(Bitmap surface,SkyState sky=null){
  // The sky and distant trees are static. Keep their soft gradients at
  // a bounded resolution and retain native pixels for flowers and insects.
  long pixels=(long)surface.Width*surface.Height;
  if(pixels<=1500000){PaintSky(surface,sky);return;}
  double scale=Math.Sqrt(1500000.0/pixels);
  using(var backdrop=new Bitmap(Math.Max(1,(int)(surface.Width*scale)),Math.Max(1,(int)(surface.Height*scale)),PixelFormat.Format32bppPArgb)){
   PaintSky(backdrop,sky);
   using(var g=Graphics.FromImage(surface))
   using(var attr=new ImageAttributes()){
    attr.SetWrapMode(WrapMode.TileFlipXY);
    g.CompositingMode=CompositingMode.SourceCopy;
    g.InterpolationMode=InterpolationMode.Bilinear;
    g.PixelOffsetMode=PixelOffsetMode.Half;
    g.DrawImage(backdrop,new Rectangle(Point.Empty,surface.Size),0,0,backdrop.Width,backdrop.Height,GraphicsUnit.Pixel,attr);
   }
  }
 }
 static void PaintSky(Bitmap surface,SkyState sky){
  using(var g=Graphics.FromImage(surface)){
   g.ScaleTransform(surface.Width/960f,surface.Height/540f);g.SmoothingMode=SmoothingMode.AntiAlias;
   var rng=new Random(8291);
   using(var b=new LinearGradientBrush(new RectangleF(0,-1,960,545),Color.Black,Color.White,90f)){
    float sun=sky==null||sky.Original?0:sky.Day;
    float warm=sky==null||sky.Original?0:sky.Warm;
    int[] night={0x0c1336,0x323574,0xa06294,0xffaf95,0x161b42};
    int[] day={0x296eae,0x79c7e5,0xe0ecda,0xffe2b7,0x234648};
    int[] dusk={0x38386f,0x975a88,0xff986b,0xffce7a,0x391c42};
    var palette=new Color[5];
    for(int i=0;i<5;i++)palette[i]=C(Habitat.Mix(Habitat.Mix(night[i],day[i],sun),dusk[i],warm));
    b.InterpolationColors=new ColorBlend{Colors=palette,Positions=new[]{0f,.34f,.53f,.67f,1f}};
    g.FillRectangle(b,-1,-1,962,542);
   }
   bool daylight=sky!=null&&!sky.Original&&(sky.Day>.45f||sky.Warm>.65f);
   if(!daylight){
   Light(g,682,127,290,0x7d90fe,105);
   Light(g,273,213,218,0x8256d4,93);
   Light(g,365,286,148,0xff9284,86);
   var haze=new Random(524);
   for(int i=0;i<420;i++){
    float x=haze.Next(10,948),y=(float)(215-.255*x+26*Math.Sin(x*.008)+haze.Next(-58,59));
    if(i<58)Light(g,x,y,haze.Next(24,68),0x92b9ff,12);
    else Disc(g,x,y,.57f,0xdbeaff,haze.Next(28,114));
   }
   for(int i=0;i<345;i++){
    int x=rng.Next(960),y=rng.Next(287);float r=(float)Math.Pow(rng.NextDouble(),4)*1.25f+.45f;
    Disc(g,x,y,r,0xfef1e3,rng.Next(72,235));if(r>1.55)Light(g,x,y,r*6,0xffe6c6,100);
   }
   var moonPose=g.Save();SquarePixels(g,680,125);
   Light(g,680,125,124,0xffcdad,109);Light(g,680,125,63,0xffeaaf,135);
   using(var moon=new GraphicsPath()){
    moon.AddBezier(696,98,654,109,663,157,707,144);
    moon.AddBezier(707,144,663,184,633,98,696,98);
    using(var brush=new SolidBrush(C(0xffefd0)))g.FillPath(brush,moon);
   }
   g.Restore(moonPose);
   }else{
    float sunX=130+700*sky.Sun,sunY=249-150*(float)Math.Sin(Math.PI*sky.Sun);
    var sunPose=g.Save();SquarePixels(g,sunX,sunY);
    Light(g,sunX,sunY,205,0xffd591,145);Light(g,sunX,sunY,91,0xffdfad,162);
    Disc(g,sunX,sunY,26,0xfff4cd,254);
    g.Restore(sunPose);
    int accent=sky.Season==1?0xffb8df:sky.Season==2?0xffd658:sky.Season==3?0xff8835:0xf0faff;
    using(var wash=new LinearGradientBrush(new RectangleF(0,0,960,540),C(accent,10),C(accent,82),90))g.FillRectangle(wash,0,0,960,540);
    for(int i=0;i<12;i++){
     var st=g.Save();g.TranslateTransform(rng.Next(980),rng.Next(40,255));g.ScaleTransform(1,.16f);
     Light(g,0,0,rng.Next(66,165),0xfffff0,sky.Weather==1?65:135);g.Restore(st);
    }
   }
   // Distant woodlands, haze and backlit meadow are drawn once per scene.
   for(int layer=0;layer<5;layer++){
    int[] tint={0x75588b,0x49477d,0x2a3865,0x15294d,0x0a1934};
    int wood=tint[layer];
    if(sky!=null){
     wood=Habitat.Mix(wood,sky.Foliage(0x296657,6),.24+(sky.Original?0:sky.Day*.36));
     if(sky.Season==4)wood=Habitat.Mix(wood,0xd3ecff,.43);
     if(layer<2&&daylight)wood=Habitat.Mix(wood,0x9ec0ce,.58);
    }
    using(var b=new SolidBrush(C(wood))){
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
    int tip=i<238?0x215663:0x102e45;
    if(sky!=null)tip=sky.Foliage(tip,6);
    Blade(g,x,554,rng.Next(-65,67),-height,rng.Next(2,12),0x07142a,tip);
   }
   for(int i=0;i<85;i++){
    int x=rng.Next(960),y=rng.Next(285,540),r=rng.Next(1,4);
    int hue=i%3==0?0x8bfac9:0xffcb61;
    Light(g,x,y,r*5,hue,rng.Next(23,105));Disc(g,x,y,r*.48f,hue,rng.Next(52,181));
   }
  }
 }
 void Flower(Graphics g,int i,float sway,float bloom){
  float x=X(i),y=Y(i)-bloom*10,tx=x+sway;int pink=i%3==0?0xff89b0:i%3==1?0x8be8ff:0xffb277;
  pink=Habitat.Mix(pink,season==1?0xfda0cf:season==3?0xff802e:season==4?0xd5f4ff:pink,season==4?.74:.44);
  using(var pen=new Pen(C(0x439c95),2.6f))g.DrawBezier(pen,x,553,x-8,483,tx+6,y+62,tx,y);
  for(int j=0;j<3;j++){
   int side=(i+j)%2==0?1:-1;float a=.28f+.24f*j;
   Blade(g,x+sway*(1-a),y+(550-y)*a,side*(36+j*7),-36-j*5,12+j*2,0x0d404b,0x4ab4a1);
  }
  var st=g.Save();SquarePixels(g,tx,y);g.TranslateTransform(tx,y);g.RotateTransform(sway*.65f+i*16);
  g.ScaleTransform((i%2==1?.86f:1)*(.87f+.49f*bloom),.87f+.49f*bloom);
  Light(g,0,0,48,pink,101+(int)(bloom*95));
  int petals=5+i%3;float h=19+6*bloom;
  for(int layer=0;layer<2;layer++){
   if(layer==1){g.RotateTransform(180f/petals);g.ScaleTransform(.74f,.74f);}
   for(int j=0;j<petals;j++){
    g.RotateTransform(360f/petals);
    using(var path=new GraphicsPath()){
     float w=(float)(8.9+1.55*Math.Sin(i+j*3.1)+bloom);
     path.AddBezier(0,0,-w,-h*.35f,-w*1.14f,-h*.99f,-1,-h);
     path.AddBezier(-1,-h,w*.98f,-h*1.13f,w,-h*.44f,0,0);
     using(var b=new LinearGradientBrush(new PointF(0,1),new PointF(0,-h-2),Color.Black,Color.White)){
      b.InterpolationColors=new ColorBlend{Colors=new[]{C(0xff9d65,224),C(pink,225),C(0xfff7f5,252)},Positions=new[]{0f,.52f,1f}};
      g.FillPath(b,path);
     }
     using(var line=new Pen(C(0xfffbec,118),.7f)){
      g.DrawBezier(line,0,-3,-1,-7,-3,-h*.76f,0,-h*.9f);g.DrawPath(line,path);
     }
    }
   }
  }
  Disc(g,0,0,7,0xf58a47,255);
  for(int j=0;j<10;j++){g.RotateTransform(36);Disc(g,0,-6,1.3f,0xffed87,255);}
  Light(g,0,0,17,0xffcb43,238);Disc(g,-.7f,-1,4,0xfff9c2,255);g.Restore(st);
 }
 // Independent spring pursuit. Keep the steps short even in Eco.
 void Fly(int i,float px,float py,float dt,bool reset){
  // Trail the previous insect with a damped spring. No orbit about the cursor.
  PointF lead=i==0?new PointF(px,py):fireflies[i-1];
  float x=lead.X+(i%2==0?-1:1)*(11+i*2)+3*(float)Math.Sin(time*2.3+i);
  float y=lead.Y+(i==0?13:8)+3*(float)Math.Sin(time*3.6+i*1.7);
  x=Math.Min(948,Math.Max(12,x));y=Math.Min(528,Math.Max(12,y));
  var p=fireflies[i];var v=velocity[i];
  if(reset){p=new PointF(x,y);v=PointF.Empty;trail[i]=p;}
  var tail=trail[i];float lag=1-(float)Math.Exp(-dt*11);
  tail.X+=(p.X-tail.X)*lag;tail.Y+=(p.Y-tail.Y)*lag;trail[i]=tail;
  float stiffness=13-i*.9f;
  int steps=(int)Math.Ceiling(dt*60);float step=dt/Math.Max(1,steps);
  for(int k=0;k<steps;k++){
   v.X+=(stiffness*(x-p.X)-1.75f*v.X)*stiffness*step;
   v.Y+=(stiffness*(y-p.Y)-1.75f*v.Y)*stiffness*step;
   p.X+=v.X*step;p.Y+=v.Y*step;
  }
  fireflies[i]=p;velocity[i]=v;
 }
 static unsafe void Glow(Bitmap tile,BitmapData dest,Rectangle dirty,float sx,float sy,PointF p){
  Stamp(tile,dest,(int)(p.X*sx)-tile.Width/2-dirty.X,(int)(p.Y*sy)-tile.Height/2-dirty.Y,0,0);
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
  bool cold=sparks[0]==null;
  if(cold){time=still=elapsed=0;Array.Clear(bend,0,Count);Array.Clear(open,0,Count);previous=Rectangle.Empty;}
  still=last==cursor?still+dt:0;last=cursor;elapsed+=dt;
  if(!force&&((still>(eco?2.45f:4.7f)&&(eco||Energy<.03f&&Breeze==0))||elapsed<(eco?.071f:still>1.7?.085f:.030f)))return Rectangle.Empty;
  dt=Math.Min(.15f,elapsed);elapsed=0;time+=dt*(1+Energy*.9f);
  float sx=frame.Width/960f,sy=frame.Height/540f,px=cursor.X/sx,py=cursor.Y/sy;
  Cache(sx,sy);
  Rectangle here=Rectangle.Empty;
  float best=float.MaxValue;int near=0;
  for(int i=0;i<Count;i++){
   float dx=X(i)-px,dy=Y(i)-py,d=dx*dx+dy*dy;
   if(d<best){best=d;near=i;}
   float push=dx*1.1f*(float)Math.Exp(-(dx*dx+Math.Max(0,dy)*Math.Max(0,dy))/7500);
   if(Math.Abs(push)<.6f)push=0;
   bend[i]+=((still>.32f?0:push)+Breeze*(float)(6*Math.Sin(time*1.3+i*.67)+2*Math.Sin(time*2.2+i))-bend[i])*(1-(float)Math.Exp(-dt*9));
  }
  Bloom=still>.48f?near:-1;
  int n=Math.Min(SwarmLimit,eco?2:Daytime?3:fireflies.Length);
  drift=(drift+dt*Breeze*.022f)%1;
  var cloud=CloudBox(frame.Size);
  int activeBefore=activeLights;activeLights=n;
  Rectangle screen=new Rectangle(Point.Empty,frame.Size);
  for(int i=0;i<Count;i++){
   open[i]+=((Bloom==i?1:0)-open[i])*(1-(float)Math.Exp(-dt*4));
   if(Math.Abs(bend[i])<.45f&&open[i]<.006f)continue;
   Rectangle r=new Rectangle((int)((X(i)-127)*sx),(int)((Y(i)-100)*sy),(int)(254*sx),(int)((648-Y(i))*sy));
   here=here.IsEmpty?r:Rectangle.Union(here,r);
  }
  for(int i=0;i<n;i++){
   Fly(i,px,py,dt,cold||i>=activeBefore);
   var p=fireflies[i];var q=trail[i];
   var fire=Rectangle.FromLTRB((int)((Math.Min(p.X,q.X)-33)*sx),(int)((Math.Min(p.Y,q.Y)-33)*sy),
    (int)((Math.Max(p.X,q.X)+34)*sx),(int)((Math.Max(p.Y,q.Y)+34)*sy));
   here=here.IsEmpty?fire:Rectangle.Union(here,fire);
  }
  float burst=(still-.54f)/1.35f;
  bool pollen=!Daytime&&!eco&&burst>0&&burst<1;
  if(pollen)here=Rectangle.Union(here,new Rectangle((int)((X(near)-96)*sx),(int)((Y(near)-143)*sy),(int)(192*sx),(int)(169*sy)));
  if(!cloud.IsEmpty){
   here=Rectangle.Union(here,Rectangle.Union(cloud,Shadow(cloud,frame.Size)));
  }
  var dirty=force?screen:Rectangle.Intersect(screen,Rectangle.Union(here,previous));previous=here;
  if(dirty.Width<=0||dirty.Height<=0)return Rectangle.Empty;
  Scene.RestoreBase(frame,land,dirty);
  if(!cloud.IsEmpty)using(var g=Graphics.FromImage(frame)){
   g.SetClip(dirty);Clouds(g,cloud,frame.Size);
  }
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
    g.SetClip(dirty);g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(sx,sy);Flower(g,i,bend[i],open[i]);
   }
  }
  if(Daytime){
   using(var g=Graphics.FromImage(frame)){
    g.SetClip(dirty);g.SmoothingMode=SmoothingMode.AntiAlias;
    for(int i=0;i<n;i++)Butterfly(g,i,new PointF(fireflies[i].X*sx,fireflies[i].Y*sy),Math.Min(sx,sy));
   }
   return dirty;
  }
  dest=frame.LockBits(dirty,ImageLockMode.ReadWrite,frame.PixelFormat);
  try{
   for(int i=0;i<n;i++){
    var p=fireflies[i];var q=trail[i];
    int hue=i%5==1?1:i%4==3?2:0;
    int level=Math.Min(9,(int)(5.8+Energy*5+3.99*Math.Sin(i*1.71+time*(2.25+i%5*.42))));
    if(!eco&&Math.Abs(q.X-p.X)+Math.Abs(q.Y-p.Y)>4){
     Glow(sparks[hue*Levels],dest,dirty,sx,sy,q);
     Glow(sparks[hue*Levels+2],dest,dirty,sx,sy,new PointF(.55f*p.X+.45f*q.X,.55f*p.Y+.45f*q.Y));
    }
    Glow(sparks[hue*Levels+level],dest,dirty,sx,sy,p);
   }
   if(pollen)for(int j=0;j<12;j++){
    double phase=j*2.4;
    PointF p=new PointF(X(near)+(float)(Math.Sin(phase+burst)*burst*55),
     Y(near)-12-(float)(burst*(55+35*Math.Cos(phase))));
    Glow(sparks[(j%3)*Levels+(int)(4*(1-burst))],dest,dirty,sx,sy,p);
   }
  }finally{frame.UnlockBits(dest);}
  return dirty;
 }
}
