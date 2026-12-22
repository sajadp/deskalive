using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

sealed class Polar {
 float time,elapsed,quiet,beam=-.42f;
 Point previous;
 PointF from,goal;
 internal PointF Center{get;private set;}
 float travel=1;
 bool placed;
 public void Move(PointF p,bool immediate){
  if(placed&&p==goal&&!immediate)return;
  if(!placed||immediate){Center=from=goal=p;placed=true;travel=1;return;}
  from=Center;goal=p;travel=0;quiet=elapsed=0;
 }
 float Glide(float dt,float scale){
  if(travel>=1)return 0;
  travel=Math.Min(1,travel+dt/.82f);
  float t=travel*travel*travel*(10+travel*(-15+6*travel));
  float lift=(float)Math.Sin(Math.PI*t);
  Center=new PointF(from.X+(goal.X-from.X)*t,from.Y+(goal.Y-from.Y)*t-22*scale*lift);
  if(travel==1)Center=goal;
  return lift;
 }
 Rectangle lastSwim,oldBeam;
 readonly List<PointF> nests=new List<PointF>();
 public Rectangle[] Areas=new Rectangle[0];
 public PointF DolphinPosition{get;private set;}
 public int Penguins{get{return nests.Count;}}
 float orbitX=.55f,orbitY=.58f;
 static bool Ocean(Coast coast,float x,float y,float radius){
  if(coast.Dry(x,y))return false;
  for(int i=0;i<8;i++)if(coast.Dry(x+radius*(float)Math.Cos(i*Math.PI/4),y+radius*(float)Math.Sin(i*Math.PI/4)))return false;
  return true;
 }
 public float BeamAngle{get{return beam;}}
 static Color C(int rgb,int a=255){return Habitat.C(rgb,a);}
 static void Dot(Graphics g,int c,float x,float y,float a,float b,int opacity=255){
  using(var brush=new SolidBrush(C(c,opacity)))g.FillEllipse(brush,x-a,y-b,2*a,2*b);
 }
 static void Shape(Graphics g,int c,params PointF[] p){using(var b=new SolidBrush(C(c)))g.FillPolygon(b,p);}
 static void Curve(Graphics g,int c,params PointF[] p){using(var b=new SolidBrush(C(c)))g.FillClosedCurve(b,p);}
 public void Layout(Coast coast,List<Point> icons,float s,Size size){
  // Choose an unobstructed route once per coastline, independently of the cursor.
  float cx=size.Width*.5f,cy=size.Height*.5f,z=Math.Min(s,size.Height/550f);
  float best=-900;
  for(int a=0;a<7;a++)for(int b=0;b<4;b++){
   float rx=.59f-a*.055f,ry=.67f-b*.083f,score=rx+ry*.6f;
   for(int j=0;j<52;j++){
    double f=j*2*Math.PI/52;
    if(!Ocean(coast,cx+cx*rx*(float)Math.Cos(f),cy+cy*ry*(float)Math.Sin(f),33*z))score-=2;
   }
   if(score>best){best=score;orbitX=rx;orbitY=ry;}
  }
  nests.Clear();
  foreach(var pts in coast.Surf){
   if(nests.Count>=8)break;
   var p=pts[6];float x=p.X+(p.X-pts[19].X)*1.8f,y=p.Y+(p.Y-pts[19].Y)*1.8f;
   if(x<12*s||y<12*s||x>size.Width-12*s||y>size.Height-12*s||!coast.Dry(x,y))continue;
   bool ok=true;foreach(Point icon in icons)if(Math.Abs(icon.X-x)<30*s&&Math.Abs(icon.Y-y)<31*s)ok=false;
   foreach(var n in nests)if(Math.Abs(n.X-x)+Math.Abs(n.Y-y)<70*s)ok=false;
   if(ok)nests.Add(new PointF(x,y));
  }
 }
 static void Penguin(Graphics g,float t){
  float step=(float)Math.Sin(t*7);
  Dot(g,0x345579,2,7,6,2,87);
  for(int z=-1;z<=1;z+=2)Dot(g,0xf99434,z*2.7f,6+step*z,2,1.3f);
  g.RotateTransform(step*8);
  for(int z=-1;z<=1;z+=2)Dot(g,0x09233d,z*4.8f,1+step*z,1.3f,3.8f);
  Dot(g,0x0d233e,0,0,5,7.3f);Dot(g,0xf9fcff,0,1.9f,3.75f,4.7f);
  Dot(g,0x0e223c,0,-5,4.7f,4.5f);
  for(int z=-1;z<=1;z+=2)Dot(g,0xffffff,z*2,-5,.9f,.95f);
  Shape(g,0xffbc41,new PointF(-2,-3.7f),new PointF(2,-3.7f),new PointF(0,-1.7f));
 }
 static void Dolphin(Graphics g,float t){
  float flex=(float)Math.Sin(t*4.3)*5;
  Dot(g,0x042043,3,6,31,9,83);
  for(int i=-1;i<=1;i+=2){
   Curve(g,0x4e8daf,new PointF(6,i*5),new PointF(-6,i*17),new PointF(-4,i*9),new PointF(-7,i*4));
   Curve(g,0x71aeca,new PointF(-21,flex),new PointF(-28,flex+11*i),new PointF(-28,flex+6*i),new PointF(-33,flex+i*3));
  }
  Curve(g,0xa3cfdf,new PointF(-27,flex),new PointF(-12,6),new PointF(6,9),new PointF(18,6),new PointF(22,2),new PointF(30,0),new PointF(21,-2),new PointF(16,-7),new PointF(4,-9),new PointF(-16,-4));
  Curve(g,0x4b86ab,new PointF(-26,flex),new PointF(-8,4),new PointF(8,6),new PointF(18,3),new PointF(20,0),new PointF(12,-7),new PointF(-4,-6));
  Curve(g,0x285777,new PointF(0,0),new PointF(-11,-6),new PointF(-7,-1),new PointF(-8,2));
  Dot(g,0xc0e7f2,8,-3,6,1.7f,148);
  for(int z=-1;z<=1;z+=2)Dot(g,0x041934,14,z*5,1.1f,1.1f);
  for(int i=1;i<=5;i++)Dot(g,0xc5ffff,-31-i*4,(float)Math.Sin(t*5-i)*4,1.9f-i*.24f,1.9f-i*.24f,160-i*25);
 }
 public float Energy;
 void Beacon(Graphics g,float direction,float length){
  var st=g.Save();g.TranslateTransform(0,-13);g.RotateTransform(direction*57.29578f);
  for(int i=0;i<6;i++){
   float w=length*(.215f-.029f*i);
   using(var b=new LinearGradientBrush(new PointF(0,0),new PointF(length,0),C(0xffedac,58+(int)(84*Energy)),C(0xffedac,0)))g.FillPolygon(b,new[]{new PointF(0,-4),new PointF(length,-w),new PointF(length,w),new PointF(0,4)});
  }
  g.Restore(st);
  Dot(g,0x082a45,4,34,32,14,144);Dot(g,0x64b5c8,0,30,31,13);Dot(g,0xf2ffff,0,26,31,13);
  Dot(g,0x49778b,1,25,17,7);
  for(int i=0;i<4;i++){
   float a=9+i*1.3f,b=a+1.3f,y=-8+i*8.6f;
   using(var brush=new LinearGradientBrush(new PointF(-15,0),new PointF(16,0),C(i%2==0?0xff6a4f:0xffffff),C(i%2==0?0xad2729:0x84a4c2)))
    g.FillPolygon(brush,new[]{new PointF(-a,y),new PointF(a,y),new PointF(b,y+9),new PointF(-b,y+9)});
  }
  using(var b=new SolidBrush(C(0x16394f)))g.FillRectangle(b,-3,16,6,10);
  Dot(g,0x16394f,0,-7,15,4);
  using(var b=new SolidBrush(C(0xffdc64)))g.FillRectangle(b,-8,-18,16,10);
  for(int j=-1;j<=1;j+=2)using(var pen=new Pen(C(0x173b4c),2))g.DrawLine(pen,j*8,-18,j*8,-8);
  Shape(g,0xea473d,new PointF(-13,-18),new PointF(0,-29),new PointF(13,-18));Dot(g,0x283449,0,-29,2.1f,2.1f);
  for(int j=6;j>=1;j--)Dot(g,0xffdf71,0,-13,j*3,j*3,25);
  Dot(g,0xfffee1,0,-13,4,4);
 }
 public Rectangle Render(Bitmap frame,Bitmap land,Coast coast,Point cursor,float dt,float s,bool full,bool eco){
  elapsed+=dt;quiet=previous==cursor?quiet+dt:0;previous=cursor;
  if(!full&&travel>=1&&((eco&&quiet>6)||elapsed<(quiet<.6f?.047f:eco?.22f:.108f)))return Rectangle.Empty;
  dt=Math.Min(.23f,elapsed);elapsed=0;time+=dt;
  float mx=frame.Width*.5f,my=frame.Height*.5f;
  if(!placed)Move(new PointF(mx,my),true);
  float lift=Glide(dt,s),cx=Center.X,cy=Center.Y;
  float length=Math.Min(frame.Height*.315f,275*s);
  float heading=(float)Math.Atan2(cursor.Y-cy+13*s,cursor.X-cx);
  if(Math.Abs(cursor.X-cx)+Math.Abs(cursor.Y-cy)>5)beam+=(float)(Math.Atan2(Math.Sin(heading-beam),Math.Cos(heading-beam))*(1-Math.Exp(-dt*9)));
  float theta=time*.32f+.87f;
  float x=mx+mx*orbitX*(float)Math.Cos(theta),y=my+my*orbitY*(float)Math.Sin(theta);
  DolphinPosition=new PointF(x,y);
  float z=Math.Min(s,frame.Height/550f);
  float reach=length/s;
  Rectangle screen=new Rectangle(Point.Empty,frame.Size);
  var dirty=new List<Rectangle>();
  foreach(var rect in coast.Boxes)dirty.Add(rect);
  foreach(var p in nests)dirty.Add(Cover(p.X,p.Y,29*s));
  Rectangle swim=Cover(x,y,60*z);
  dirty.Add(lastSwim.IsEmpty?swim:Rectangle.Union(lastSwim,swim));lastSwim=swim;
  Rectangle beamBox=Rectangle.Union(Cover(cx,cy,67*s),Cover(cx+(float)Math.Cos(beam)*length,cy-13*s+(float)Math.Sin(beam)*length,length*.23f+5*s));
  Rectangle light=oldBeam.IsEmpty?beamBox:Rectangle.Union(oldBeam,beamBox);oldBeam=beamBox;
  Areas=dirty.ToArray();
  using(var g=Graphics.FromImage(frame)){
   if(full)g.DrawImageUnscaled(land,0,0);
   else{
    dirty.Add(light);
    foreach(var box in dirty){
     var r=Rectangle.Intersect(box,screen);
     if(r.Width>0&&r.Height>0)g.DrawImage(land,r,r,GraphicsUnit.Pixel);
    }
   }
   g.SmoothingMode=SmoothingMode.AntiAlias;coast.Waves(g,time,.79f);
   for(int i=0;i<nests.Count;i++){
    var p=nests[i];float t=time+i*2.64f,px=p.X+(float)Math.Sin(t*.68f)*13*s,py=p.Y+(float)Math.Cos(t*.67f)*6*s;
    if(!coast.Dry(px,py)){px=p.X;py=p.Y;}
    var state=g.Save();g.TranslateTransform(px,py);g.ScaleTransform(s,s);Penguin(g,t);g.Restore(state);
   }
   if(Ocean(coast,x,y,33*z)){
    var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform((float)Math.Atan2(my*orbitY*Math.Cos(theta),-mx*orbitX*Math.Sin(theta))*57.29578f);
    g.ScaleTransform(z,z);Dolphin(g,time);g.Restore(state);
   }
   g.TranslateTransform(cx,cy);g.ScaleTransform(s,s);
   if(lift>0){
    using(var ring=new Pen(C(0xcafcff,(int)(lift*180)),1.6f))
     g.DrawEllipse(ring,-42,24+lift*6,84,20);
    g.RotateTransform(7*lift*(float)Math.Sin(2*Math.PI*travel));
   }
   Beacon(g,beam,reach);
  }
  return full?screen:Rectangle.Intersect(light,screen);
 }
 static Rectangle Cover(float x,float y,float r){int d=(int)Math.Ceiling(r)+2;return new Rectangle((int)x-d,(int)y-d,2*d,2*d);}
}
