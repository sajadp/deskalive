using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// A small reversible layer on the existing frame. Save every affected patch
// before drawing anything so overlapping particles restore exactly.
sealed class Atmosphere {
 const int Max=54;
 internal const int PixelBudget=131072;
 readonly Rectangle[] patches=new Rectangle[Max];
 readonly Rectangle[] damage=new Rectangle[Max*2];
 readonly Mark[] marks=new Mark[Max];
 int count,changed,used,limit;
 int[] under;
 public int DamageCount{get{return changed;}}
 public int CompactDamage(Rectangle primary){
  // Skip pixels already in the main blit. Join adjacent old/new positions
  // only when the combined blit remains small.
  int n=0;
  for(int i=0;i<changed;i++){
   var r=damage[i];
   if(primary.Contains(r))continue;
   bool merged=false;
   for(int j=0;j<n;j++){
    var a=damage[j];
    if(Math.Abs(a.X-r.X)>a.Width+r.Width+8||Math.Abs(a.Y-r.Y)>a.Height+r.Height+8)continue;
    var both=Rectangle.Union(a,r);
    if(both.Width*both.Height>(a.Width*a.Height+r.Width*r.Height)*2)continue;
    damage[j]=both;merged=true;break;
   }
   if(!merged)damage[n++]=r;
  }
  return changed=n;
 }
 public Rectangle[] Damage{get{return damage;}}
 public int CacheBytes{get{return under==null?0:under.Length*4;}}
 public int VisibleCount{get{return count;}}
 public int EventCount{get;private set;}
 struct Mark { public float X,Y,S,U,V; public int Kind,Color,Alpha; }
 readonly Random rng;
 float age,accum,quiet,until,progress,duration,startX,startY;
 int eventId=-1,direction,lastEvent=-1;
 Point last;
 bool tiny;
 float amp,beat;
 Rectangle screen;
 public Atmosphere(int seed){rng=new Random(seed);until=1.8f+Next()*2;}
 float Next(){return (float)rng.NextDouble();}
 static float Sin(double a){return (float)Math.Sin(a);}
 static float Frac(float x){return x-(float)Math.Floor(x);}
 public void Trigger(int id){
  if(id<0||id>4)return;
  eventId=lastEvent=id;duration=id==1?1.65f:id==4?2.3f:5.5f;progress=0;
  startX=.2f+Next()*.55f;startY=.14f+Next()*.49f;
  direction=Next()<.5?-1:1;EventCount++;
 }
 public void Reset(){until=1.8f+Next()*2;eventId=-1;quiet=0;accum=1;}
 static bool Sprite(int kind){return kind==4||kind==5||kind==6||kind==7||kind==9;}
 // Blend directly into the already locked PArgb frame. Rain, snow and the
 // audio lights need neither their own GDI objects nor a full-screen pass.
 static unsafe void Scatter(BitmapData target,Rectangle r,Mark m){
  float inv=1/m.S;
  int k=m.Kind;
  float radius=k==7?80:k==9?23:15;
  float falloff=1/(radius*radius);
  for(int y=r.Top;y<r.Bottom;y++){
   uint* row=(uint*)((byte*)target.Scan0+y*target.Stride);
   float v=(y+.5f-m.Y)*inv;
   if(k==5&&Math.Abs(v)>10)continue;
   float v2=v*v*(k==7?17.73f:1);
   for(int x=r.Left;x<r.Right;x++){
    float u=(x+.5f-m.X)*inv;
    float d=u*u+v2;
    float a;
    int color=m.Color;
    if(k==5)a=1.1f-Math.Abs(u+v*.2f)*m.S;
    else if(k==6)a=1.5f-d*.28f;
    else{
     float weight=1-d*falloff;
     if(weight<=0)continue;
     a=weight*weight*(k==7?1:.46f);
     if(k==9&&d<64){
      float core=1-d/64;a+=core*core;
      if(d<2.6f)color=0xffffff;
     }
     if(k==4&&((Math.Abs(v)<.7f&&Math.Abs(u)<5)||(Math.Abs(u)<.7f&&Math.Abs(v)<7)))a=1;
    }
    if(a<=0)continue;
    uint t=(uint)(Math.Min(1,a)*m.Alpha),s=256-t,old=row[x],rgb=(uint)color;
    const uint mask=0xff00ff;
    row[x]=0xff000000|((((old&mask)*s+(rgb&mask)*t)>>8)&mask)|((((old&65280)*s+(rgb&65280)*t)>>8)&65280);
   }
  }
 }
 unsafe void Copy(Bitmap frame,bool restore){
  if(count==0)return;
  if(under==null)under=new int[limit];
  var b=frame.LockBits(screen,ImageLockMode.ReadWrite,frame.PixelFormat);
  try{
   int pos=0;
   for(int i=0;i<count;i++){
    var r=patches[i];
    for(int y=r.Top;y<r.Bottom;y++){
     int* row=(int*)((byte*)b.Scan0+b.Stride*y)+r.Left;
     if(restore){for(int j=0;j<r.Width;j++)row[j]=under[pos++];}
     else{for(int j=0;j<r.Width;j++)under[pos++]=row[j];}
    }
   }
   if(!restore)for(int i=0;i<count;i++)if(Sprite(marks[i].Kind))Scatter(b,patches[i],marks[i]);
  }finally{frame.UnlockBits(b);}
 }
 public void Restore(Bitmap frame){
  changed=0;
  if(count==0)return;
  Copy(frame,true);
  Array.Copy(patches,damage,count);changed=count;count=used=0;
 }
 void MarkAt(int kind,float x,float y,float scale,float u,float v,int color,int alpha,float rx,float ry){
  if(count==Max||alpha<2)return;
  float w=scale*rx+2,h=scale*ry+2;
  Rectangle r=Rectangle.Intersect(screen,Rectangle.FromLTRB((int)Math.Floor(x-w),(int)Math.Floor(y-h),(int)Math.Ceiling(x+w),(int)Math.Ceiling(y+h)));
  if(r.Width<=0||r.Height<=0||used+r.Width*r.Height>limit)return;
  used+=r.Width*r.Height;patches[count]=damage[changed++]=r;
  marks[count++]=new Mark{Kind=kind,X=x,Y=y,S=scale,U=u,V=v,Color=color,Alpha=Math.Min(255,alpha)};
 }
 static readonly int[] shades={0xffdb88,0x74f6de,0xe1abff,0xff9476};
 static int Favorite(int theme,bool dark,int season){
  return theme==22?1:theme==21?(dark?1:2):theme==0?0:theme==16?4:theme==11?1:theme==13?3:2;
 }
 void Schedule(int theme,WorldPreset p,SkyState sky,float dt,Point mouse,int strength){
  if(eventId>=0){
   progress+=dt/duration;
   if(progress>=1){eventId=-1;until=(7+Next()*16)*(p.Frequency==1?2:p.Frequency==3?.38f:1);}
  }
  until-=dt;
  if(eventId<0&&p.Frequency>0){
   int pick=-1;
   if(beat>.72f)for(int j=1;j<=5;j++){
    int i=(lastEvent+j)%5;if(p.Behavior[i]==3){pick=i;break;}
   }
   if(pick<0&&until<=0){
    int favorite=Favorite(theme,sky.Day<.35,sky.Season);
    if(p.Behavior[favorite]==1&&lastEvent!=favorite&&Next()<.71f)pick=favorite;
    else{
     int first=rng.Next(5);
     for(int n=0;n<5;n++){
      int i=(first+n)%5;
      if(p.Behavior[i]==1&&(theme!=22||i!=2&&i!=3)){pick=i;if(i!=lastEvent)break;}
     }
    }
    if(pick<0)until=.7f;
   }
   if(pick>=0)Trigger(pick);
  }
  if(eventId>=0)DrawEvent(eventId,progress,p,sky,startX,startY,mouse,strength);
  if(quiet<2.4f){
   for(int i=0;i<5;i++)if(p.Behavior[i]==2&&i!=eventId)
    DrawEvent(i,Math.Min(.7f,(2.4f-quiet)*.35f),p,sky,.5f,.5f,mouse,strength);
  }
 }
 void DrawEvent(int id,float t,WorldPreset p,SkyState sky,float startX,float startY,Point mouse,int strength){
  float w=screen.Width,h=screen.Height;
  float s=Math.Max(.58f,Math.Min(1.8f,h/700f));
  float travel=direction==1?t:1-t;
  float x=(travel*1.14f-.07f)*w,y=startY*h+Sin(t*5)*h*.064f;
  float opacity=Math.Min(1,Math.Min(t*7,(1-t)*6));
  int a=(int)(opacity*(110+strength*1.4));
  if(id==1){x=w*(.06f+startX*.37f+t*.5f);y=h*(.08f+startY*.14f+t*.27f);}
  if(id==2||id==3){x=w*startX+direction*(t-.5f)*w*.39f+Sin(t*12)*s*31;y=h*(.35f+startY*.5f)+Sin(t*7)*s*48;}
  if(id==3)y=h*(t*.82f+.04f);
  if(id==4){x=startX*w;y=startY*h;}
  if(p.Behavior[id]==2){x=mouse.X+Sin(age*2+id*2.4)*s*63;y=mouse.Y+Sin(age*3.1+id*3.5)*s*38;}
  int color=shades[p.Palette];
  if(id==0){
   for(int j=0;j<(tiny?1:3);j++)MarkAt(0,x-j*23*s*direction,y+(j==1?-16:j*9)*s,
    s*(1-.14f*j),Sin(age*8+j*.82f),direction,sky.Day>.55?0x17253a:0xf2e4c0,a,17,12);
  }else if(id==1)MarkAt(1,x,y,s,0,0,p.Palette==0?0xdaf7ff:color,a,63,26);
  else if(id==2)MarkAt(2,x,y,s,.19f+.81f*Math.Abs(Sin(age*11)),Sin(age*3),color,a,20,20);
  else if(id==3){
   for(int j=0;j<(tiny?1:4);j++)MarkAt(3,x+s*(j*26+12*Sin(j+age*2)),y+s*Sin(j+age)*27,s,age+j,0,
    sky.Season==4?0xf5feff:sky.Season==3?0xff903a:sky.Season==2?0xade599:0xffbace,a,11,11);
  }else{
   for(int j=0;j<4;j++)MarkAt(4,x+s*j*22,y+s*Sin(j*4)*19,s*(.65f+.3f*Sin(t*10-j)),0,0,color,a,16,16);
  }
 }
 void Weather(int type,int intensity){
  if(type<3||intensity==0)return;
  int n=type==5?3:(tiny?6:12)+intensity/(tiny?15:4);
  float w=screen.Width,h=screen.Height;
  for(int j=0;j<n;j++){
   float d=Frac(.381966f*j+.28f),f=age*(.55f+d*.45f);
   float x=w*Frac(j*.75488f+.17f-f*(type==3?.068f:.012f));
   float y=h*Frac(.39f+j*.618034f+f*(type==3?.74f:type==4?.093f:0));
   float s=(.48f+d*.62f)*Math.Max(.7f,Math.Min(1.75f,h/800f));
   int a=(int)((45+intensity*.93f)*(1+d*.53f));
   if(type==3)MarkAt(5,x,y,s,0,0,0xc8ebff,a,5,13);
   if(type==4)MarkAt(6,x+Sin(f*1.4+j)*19,y,s,0,0,0xf3fcff,a,5,5);
   if(type==5)MarkAt(7,x,y,s,0,0,0xd6e6fa,a/3,82,20);
  }
 }
 // Drive a pair of arcs and a short fan of luminous points from attack and release.
 void Music(WorldPreset p,int theme){
  if(amp<.018f||theme==25||theme==0)return;
  int color=shades[p.Palette];float w=screen.Width,h=screen.Height;
  float s=Math.Max(.64f,Math.Min(1.6f,h/800f));
  float x=w*.5f,y=h*(theme==16?.5f:theme==21?.34f:.82f);
  int a=(int)(Math.Min(1,.45f*beat+amp*1.6f)*235);
  if(theme==16)MarkAt(8,x,y,s,amp,beat,color,a,87,40);
  int n=tiny?4:9;
  for(int i=0;i<n;i++){
   float u=i/(float)(n-1);
   float offset=(u-.5f)*Math.Min(w*.59f,560*s);
   float size=s*(.48f+amp*.51f+beat*.49f);
   float yy=y+s*(Sin(u*9+age*3)*amp*26-40*beat*Sin(u*3.14));
   if(Studio.Faces(theme)){offset=(i%2==0?1:-1)*(w*.21f+Sin(u*7+age)*s*23);yy=h*(.23f+.51f*u)+s*Sin(age*2+i)*15;}
   if(theme==11||theme==21||Studio.Faces(theme))MarkAt(9,x+offset,yy,size,amp,beat,color,a,24,23);
   else MarkAt(4,x+offset,yy,size,0,0,color,a,16,16);
  }
 }
 public bool Step(float dt,bool force,bool eco,bool suspend,float level){
  accum+=dt;
  return force||suspend&&count>0||(!suspend&&accum>=(eco?.112f:level>.02f?.045f:.078f));
 }
 public void Render(Bitmap frame,Point target,WorldPreset p,SkyState sky,int theme,bool eco,bool suspend,bool step,float level,float hit,bool winter=false){
  if(suspend||p==null||sky==null){under=null;return;}
  screen=new Rectangle(Point.Empty,frame.Size);
  limit=Math.Min(PixelBudget,Math.Max(32768,screen.Width*screen.Height/15));
  float dt=step?Math.Min(.2f,accum):0;if(step)accum=0;
  age+=dt;quiet=target==last?quiet+dt:0;last=target;tiny=eco;
  amp=level*p.Strength*.01f;beat=hit;
  if(eco&&quiet>4&&amp<.018f){eventId=-1;until=1;return;}
  if(p.Strength>0){
   Music(p,theme);
   Schedule(theme,p,sky,dt,target,p.Strength);
   if(!winter||sky.Weather!=4)Weather(sky.Weather,p.Strength);
  }
  if(count==0)return;
  Copy(frame,false);
  int start=0;while(start<count&&Sprite(marks[start].Kind))start++;
  if(start==count)return;
  using(var g=Graphics.FromImage(frame)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   for(int i=start;i<count;i++){
    Mark m=marks[i];
    if(Sprite(m.Kind))continue;
    g.ResetTransform();g.SetClip(patches[i]);g.TranslateTransform(m.X,m.Y);g.ScaleTransform(m.S,m.S);
    Paint(g,m);
   }
  }
 }
 static void Halo(Graphics g,float x,float y,float w,float h,Color c){
  using(var path=new GraphicsPath()){
   path.AddEllipse(x-w,y-h,w*2,h*2);
   using(var b=new PathGradientBrush(path)){b.CenterColor=c;b.SurroundColors=new[]{Color.FromArgb(0,c)};g.FillPath(b,path);}
  }
 }
 static void Paint(Graphics g,Mark m){
  Color c=Habitat.C(m.Color,m.Alpha);
  switch(m.Kind){
   case 0:
    using(var ink=new Pen(c,1.65f)){
     ink.StartCap=ink.EndCap=LineCap.Round;
     for(int side=-1;side<=1;side+=2)g.DrawBezier(ink,0,2,side*3,-3,side*7,-5+5*m.U,side*14,m.U*8);
    }break;
   case 1:
    using(var brush=new LinearGradientBrush(new PointF(-60,-20),new PointF(0,0),Color.FromArgb(0,c),c))
    using(var pen=new Pen(brush,1.6f))g.DrawLine(pen,-59,-20,0,0);
    Halo(g,0,0,10,10,c);
    using(var b=new SolidBrush(Color.FromArgb(m.Alpha,Color.White)))g.FillEllipse(b,-1.5f,-1.5f,3,3);
    break;
   case 2:
    g.RotateTransform(27*m.V);
    using(var wing=new LinearGradientBrush(new Point(0,-11),new Point(0,10),c,Habitat.C(0xc76e7c,m.Alpha)))
    using(var edge=new Pen(Habitat.C(0x372638,m.Alpha),.85f)){
     for(int side=-1;side<=1;side+=2){
      var save=g.Save();g.ScaleTransform(m.U*side,1);
      using(var path=new GraphicsPath()){
       path.AddBezier(0,2,3,-10,18,-15,12,-3);
       path.AddBezier(12,-3,8,0,8,0,7,1);
       path.AddBezier(7,1,15,10,5,12,0,2);
       g.FillPath(wing,path);g.DrawPath(edge,path);
      }
      g.DrawBezier(edge,0,2,3,-1,8,-6,12,-8);g.DrawLine(edge,0,-1,3,-7);
      g.Restore(save);
     }
     g.DrawLine(edge,0,-4,0,6);
    }break;
   case 3:
    g.RotateTransform(110*m.U);using(var b=new SolidBrush(c))g.FillEllipse(b,-3,-7,6,14);
    using(var p=new Pen(Color.FromArgb(m.Alpha/2,Color.White),.8f))g.DrawLine(p,0,-6,0,7);break;
   case 8:
    Halo(g,0,0,80,34,Color.FromArgb(m.Alpha/3,c));
    for(int i=0;i<3;i++){
     float r=24+i*14+m.U*14+m.V*11;
     using(var pen=new Pen(Color.FromArgb(m.Alpha/(i+1),c),1.45f)){
      g.DrawArc(pen,-r,-r*.39f,r*2,r*.78f,15,150);g.DrawArc(pen,-r,-r*.39f,r*2,r*.78f,195,150);
     }
    }break;
  }
 }
}
