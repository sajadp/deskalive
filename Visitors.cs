using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

// Local reversible overlays. Save all regions before drawing any, including overlaps.
sealed class Visitors:IDisposable {
 sealed class Sprite:IDisposable {
  public Bitmap Saved;
  public Rectangle Box;
  public void Dispose(){if(Saved!=null)Saved.Dispose();}
 }
 readonly List<Sprite> sprites=new List<Sprite>();
 readonly List<Action<Graphics>> paint=new List<Action<Graphics>>();
 public readonly Rectangle[] Damage=new Rectangle[64];
 public int Count;
 int used;
 float time;

 public void Dispose(){
  foreach(var s in sprites)s.Dispose();sprites.Clear();
  used=Count=0;paint.Clear();ports.Clear();bathers.Clear();waves.Clear();lastWater=null;cooldown=0;
 }
 public void Restore(Bitmap frame){
  Count=0;
  if(used==0)return;
  using(var g=Graphics.FromImage(frame)){
   g.CompositingMode=CompositingMode.SourceCopy;
   for(int i=0;i<used;i++){
    var s=sprites[i];g.DrawImage(s.Saved,s.Box,new Rectangle(Point.Empty,s.Box.Size),GraphicsUnit.Pixel);
    Damage[Count++]=s.Box;
   }
  }
  used=0;
 }
 void Add(Bitmap frame,float x,float y,float r,Action<Graphics> action){
  int d=(int)Math.Ceiling(r)+3;
  Rectangle a=Rectangle.Intersect(new Rectangle((int)x-d,(int)y-d,d*2,d*2),new Rectangle(Point.Empty,frame.Size));
  if(a.Width<=0||a.Height<=0)return;
  if(sprites.Count<=used)sprites.Add(new Sprite());
  var s=sprites[used++];s.Box=a;
  if(s.Saved==null||s.Saved.Width<d*2){s.Dispose();s.Saved=new Bitmap(d*2,d*2);}
  using(var g=Graphics.FromImage(s.Saved))g.DrawImage(frame,new Rectangle(Point.Empty,a.Size),a,GraphicsUnit.Pixel);
  Damage[Count++]=a;
  paint.Add(action);
 }
 static float Sin(double x){return (float)Math.Sin(x);}
 struct Berth {
  public PointF At;
  public float Angle,Radius;
 }
 readonly List<Berth> ports=new List<Berth>(),bathers=new List<Berth>();
 internal PointF? Mooring {get{return ports.Count==0?(PointF?)null:ports[0].At;}}
 internal int Swimmers {get{return bathers.Count;}}
 float scale;
 static double Area(PointF[] p){
  double a=0;
  for(int i=0,j=p.Length-1;i<p.Length;j=i++)a+=p[j].X*(double)p[i].Y-p[i].X*(double)p[j].Y;
  return a*.5;
 }
 bool Room(PointF at,float radius,List<Berth> occupied){
  foreach(var other in occupied){
   float dx=other.At.X-at.X,dy=other.At.Y-at.Y;
   if(dx*dx+dy*dy<(radius+other.Radius)*(radius+other.Radius))return false;
  }
  return true;
 }
 bool Place(Coast coast,Size size,PointF[] edge,float radius,List<Berth> list,int offset){
  float r=radius*scale;
  int n=edge.Length;
  for(int step=0;step<n;step++){
   int k=(step+offset)%n;
   PointF p=Coast.Shift(edge,k,r+(list==bathers?48:24)*scale);
   if(p.X<r||p.Y<r||p.X>=size.Width-r||p.Y>=size.Height-r||coast.Dry(p.X,p.Y))continue;
   if(!Room(p,r,ports)||!Room(p,r,bathers))continue;
   bool water=true;
   for(int i=0;i<20&&water;i++){
    float a=i*.314159f;
    if(coast.Dry(p.X+r*Sin(a),p.Y+r*Sin(a+1.5708f)))water=false;
   }
   if(!water)continue;
   float angle=90+(float)(Math.Atan2(p.Y-edge[k].Y,p.X-edge[k].X)*180/Math.PI);
   list.Add(new Berth{At=p,Angle=angle,Radius=r});return true;
  }
  return false;
 }
 public void Layout(Coast coast,Size size,float u,bool moving){
  ports.Clear();bathers.Clear();
  if(moving)return;
  scale=Math.Min(u*1.1f,Math.Min(size.Width/490f,size.Height/300f));
  var islands=new List<PointF[]>();
  foreach(var edge in coast.Shores)if(Area(edge)>0)islands.Add(edge);
  if(islands.Count==0)return;
  islands.Sort((a,b)=>Area(b).CompareTo(Area(a)));
  var big=islands[0];
  // Try a full-size mooring first, then a compact boat in narrow channels.
  for(int n=0;n<3;n++){
   if(Place(coast,size,big,61,ports,big.Length/3))break;
   scale*=.82f;
  }
  for(int i=1;i<islands.Count&&bathers.Count<12;i++){
   var edge=islands[i];int k=edge.Length*2/3;
   if(Place(coast,size,edge,29,bathers,k)&&i%2==1&&bathers.Count<12)
    Place(coast,size,edge,29,bathers,k+edge.Length/8);
  }
  if(ports.Count!=0)for(int i=0;i<4;i++)Place(coast,size,islands[i%islands.Count],38,ports,i*27);
 }
 sealed class Wave {
  public Point Center;
  public float Age;
 }
 readonly List<Wave> waves=new List<Wave>();
 Point? lastWater;
 float cooldown;
 internal int Waves {get{return waves.Count;}}
 void Lagoon(Bitmap frame,Coast coast,Point target,float dt,bool eco){
  cooldown-=dt;
  foreach(var wave in waves)wave.Age+=dt;
  waves.RemoveAll(w=>w.Age>=1.65f);
  float u=Math.Max(.55f,Math.Min(1.8f,frame.Height/780f));
  if(lastWater.HasValue&&cooldown<=0&&target!=lastWater.Value&&waves.Count<(eco?1:3)&&
     new Rectangle(Point.Empty,frame.Size).Contains(target)&&!coast.Dry(target.X,target.Y)){
   int dx=target.X-lastWater.Value.X,dy=target.Y-lastWater.Value.Y;
   if(dx*(double)dx+dy*(double)dy>100*u*u){
    waves.Add(new Wave{Center=target});cooldown=eco?.8f:.34f;lastWater=target;
   }
  }
  if(!lastWater.HasValue)lastWater=target;
  foreach(var wave in waves){
   float t=wave.Age/1.65f,r=(5+87*t*(1.45f-.45f*t))*u;
   Point c=wave.Center;
   Add(frame,c.X,c.Y,r+6*u,delegate(Graphics g){
    float fade=Math.Min(1,t*10)*(1-t)*(1-t);
    for(int j=0;j<(eco?2:3);j++){
     float radius=r-j*(7+4*t)*u;
     if(radius<4*u)continue;
     using(var crest=new Pen(Color.White,1.35f*u))
     using(var trough=new Pen(Color.Black,2.4f*u)){
      var arc=new PointF[6];
      for(int part=0;part<12;part++){
       float f=fade*(.61f+.39f*Sin(2.4*part+time*3+j))/(1+j*.61f);
       bool water=true;
       for(int k=0;k<6;k++){
        float a=(part*5+k)*.10471976f;
        float rr=radius+u*(Sin(a*3+time*2)+.7f*Sin(a*7-time*4));
        float x=c.X+rr*Sin(a),y=c.Y+rr*.88f*Sin(a+1.5707963);
        arc[k]=new PointF(x,y);
        if(coast.Dry(x,y))water=false;
       }
       if(!water)continue;
       trough.Color=Color.FromArgb((int)(74*f),0,59,73);g.DrawLines(trough,arc);
       for(int k=0;k<6;k++)arc[k].Y-=1.7f*u;
       crest.Color=Color.FromArgb((int)(166*f),213,255,248);g.DrawLines(crest,arc);
      }
     }
    }
   });
  }
 }
 public void Draw(Bitmap frame,Coast coast,int id,WorldPreset p,Point target,float dt,bool eco){
  int w=frame.Width,h=frame.Height;
  float u=Math.Min(1.6f,Math.Min(w/880f,h/580f));
  time+=dt;paint.Clear();
  if(id==0)Lagoon(frame,coast,target,dt,eco);
  if(id==9){
   int boats=p==null?2:p.Boats,birds=p==null?4:p.Birds;
   for(int i=0;i<Math.Min(ports.Count,eco?Math.Min(1,boats):boats);i++){
    var berth=ports[i];bool main=i==0;
    Add(frame,berth.At.X,berth.At.Y,berth.Radius,delegate(Graphics g){
     g.TranslateTransform(berth.At.X,berth.At.Y);g.ScaleTransform(scale,scale);
     g.RotateTransform(berth.Angle);
     if(main)Gulf.Lenj(g,time);else{g.TranslateTransform(7*Sin(time*.6),2*Sin(time));Gulf.Kayak(g,time);}
    });
   }
   for(int i=0;i<(eco?Math.Min(3,bathers.Count):bathers.Count);i++){
    var b=bathers[i];float t=time+i*2.46f;bool tube=i%3==1;
    Add(frame,b.At.X,b.At.Y,b.Radius,delegate(Graphics g){
     g.TranslateTransform(b.At.X,b.At.Y);g.ScaleTransform(scale,scale);
     g.RotateTransform(b.Angle+17*Sin(t));g.TranslateTransform(6*Sin(t*.8),3*Sin(t*1.4));
     Gulf.Swim(g,t,tube);
    });
   }
   for(int i=0;i<(eco?Math.Min(2,birds):birds);i++){
    float a=i*2+time*4;
    float x=((.67f+i*.073f+time*.03f)%1.15f-.08f)*w,y=(.2f+.065f*Sin(i*4+time*.7))*h;
    Add(frame,x,y,34*u,delegate(Graphics g){
     g.TranslateTransform(x,y);g.ScaleTransform(u,u);
     for(int k=0;k<2;k++){
      using(var pen=new Pen(k==0?Color.FromArgb(74,6,54,65):Color.White,k==0?3:2)){
       float t=k==0?20:0;
       for(int side=-1;side<=1;side+=2)g.DrawBezier(pen,0,t,5*side,t-6,8*side,t-6,15*side,t+5*Sin(a));
      }
     }
    });
   }
  }
  if(used==0)return;
  using(var g=Graphics.FromImage(frame)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   for(int i=0;i<used;i++){
    var state=g.Save();g.SetClip(sprites[i].Box);paint[i](g);g.Restore(state);
   }
  }
 }
}
