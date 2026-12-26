using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// A cut-paper puppet. Z only controls overlapping shapes and foreshortening.
// All visible contours are drawn in the plane, including a turning face.
sealed class PetRig : IDisposable {
 internal struct V {
  public float x,y,z;
  public V(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
  public static V operator +(V a,V b){return new V(a.x+b.x,a.y+b.y,a.z+b.z);}
  public static V operator -(V a,V b){return new V(a.x-b.x,a.y-b.y,a.z-b.z);}
  public static V operator *(V a,float k){return new V(a.x*k,a.y*k,a.z*k);}
 }
 // Integrate local offsets so a head turn does not tear an ear away
 // from its root. Only advance once for any given displayed pose.
 internal sealed class Joints {
  struct Joint {public V p,v;public float stamp;}
  readonly Joint[] state=new Joint[32];
  public V Move(int id,V goal,float now,float speed,float damping){
   Joint joint=state[id];
   float elapsed=now-joint.stamp;
   if(joint.stamp==0||elapsed>.14f||elapsed<0){
    joint.p=goal;joint.v=new V();
   }else if(elapsed>0){
    int count=(int)Math.Ceiling(elapsed*250);
    float h=elapsed/count;
    for(int i=0;i<count;i++){
     joint.v+=((goal-joint.p)*speed-joint.v*(2*damping))*(speed*h);
     joint.p+=joint.v*h;
    }
   }
   joint.stamp=now;state[id]=joint;return joint.p;
  }
 }
 Joints joints;
 float time;
 static float S(float a){return (float)Math.Sin(a);}
 static float C(float a){return (float)Math.Cos(a);}
 static float Sat(float a){return Math.Max(0,Math.Min(1,a));}
 static V Mix(V a,V b,float k){return a+(b-a)*k;}
 static float Blend(float a,float b,float k){return a+(b-a)*k;}
 float cs,ss,liftOff;
 struct Bone{public V a,b;public int paint;}
 readonly Bone[] skeleton=new Bone[160];
 int boneCount;
 void Link(V a,V b,int paint){skeleton[boneCount++]=new Bone{a=a,b=b,paint=paint};}
 PointF Project(V a,float x,float y,float u){
  float v=a.y;
  return new PointF(x+(cs*a.x-ss*v)*u,y+(cs*v+ss*a.x-liftOff)*u);
 }
 public void Overlay(Graphics g,float x,float y,float u){
  var state=g.Save();g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
  using(var pen=new Pen(Color.White,Math.Max(1,u*.78f)))
  using(var fill=new SolidBrush(Color.White)){
   float r=Math.Max(1.25f,u*.95f);
   for(int j=0;j<boneCount;j++){
    var bone=skeleton[j];
    var a=Project(bone.a,x,y,u);var b=Project(bone.b,x,y,u);
    pen.Color=Color.FromArgb(bone.paint|unchecked((int)0xff000000));g.DrawLine(pen,a,b);
    g.FillEllipse(fill,a.X-r,a.Y-r,2*r,2*r);g.FillEllipse(fill,b.X-r,b.Y-r,2*r,2*r);
   }
  }
  g.Restore(state);
 }

 const int white=0xffffff,cream=0xfff2d6,ink=0x352234,rose=0xff9285;
 readonly GraphicsPath path=new GraphicsPath(FillMode.Winding);
 readonly Pen pen=new Pen(Color.Black){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
 readonly SolidBrush brush=new SolidBrush(Color.White);
 Graphics g;
 CursorMotion m;
 int kind,fur,trim,line;
 float walk,phase,run,rest,board,sn,co,look,front,ht,span;
 V hip,chest,head,point;
 static V P(float x,float y){return new V(x,y,0);}
 V Body(float x,float y,float z){
  float depth=z*co-x*sn;
  return new V(x*co+z*sn,y+.26f*depth,depth);
 }
 public void Dispose(){brush.Dispose();pen.Dispose();path.Dispose();}
 static Color ColorOf(int paint){return Color.FromArgb(unchecked((int)0xff000000)|paint);}
 void Dot(int paint,float x,float y,float w,float h){
  if(w<=.01f||h<=.01f)return;
  brush.Color=ColorOf(paint);g.FillEllipse(brush,x-w,y-h,w*2,h*2);
 }
 void Begin(V p){path.Reset();point=p;}
 void Begin(float x,float y){Begin(P(x,y));}
 void L(V b){path.AddLine(point.x,point.y,b.x,b.y);point=b;}
 void L(float x,float y){L(P(x,y));}
 void B(V a,V b,V c){path.AddBezier(point.x,point.y,a.x,a.y,b.x,b.y,c.x,c.y);point=c;}
 void B(float x1,float y1,float x2,float y2,float x,float y){B(P(x1,y1),P(x2,y2),P(x,y));}
 void Q(V a,V b){B(Mix(point,a,2f/3),Mix(b,a,2f/3),b);}
 void Q(float ax,float ay,float x,float y){Q(P(ax,ay),P(x,y));}
 void Stroke(int c,float w=.82f){
  pen.Color=ColorOf(c);pen.Width=w;g.DrawPath(pen,path);
 }
 void Fill(int c){
  path.CloseFigure();brush.Color=ColorOf(c);g.FillPath(brush,path);
 }
 static V Unit(V p){return p*(1/(float)Math.Sqrt(.00001f+p.x*p.x+p.y*p.y));}
 static V Perp(V a){return P(-a.y,a.x);}
 static V Bezier(V a,V b,V c,V d,float k){
  V v=Mix(b,c,k);
  return Mix(Mix(Mix(a,b,k),v,k),Mix(v,Mix(c,d,k),k),k);
 }
 // The two edges of the same swept curve form one tapered shape. No dots
 // or individual link contours are visible along a leg, tail or arm.
 readonly V[] spine=new V[33],edge=new V[33];
 void Ribbon(int count,float baseWidth,float endWidth,int color,float taper=1){
  for(int j=0;j<=count;j++){
   V tangent=spine[Math.Min(count,j+1)]-spine[Math.Max(0,j-1)];
   float q=(float)j/count;
   edge[j]=Perp(Unit(tangent))*Blend(baseWidth,endWidth,Blend(q*q,q,taper));
  }
  Begin(spine[0]+edge[0]);
  for(int j=1;j<=count;j++)L(spine[j]+edge[j]);
  V axis=Perp(edge[count])*-1;
  B(spine[count]+edge[count]+axis*1.25f,spine[count]-edge[count]+axis*1.25f,spine[count]-edge[count]);
  for(int j=count-1;j>=0;j--)L(spine[j]-edge[j]);
  Fill(color);
 }
 float blink;
 void Eye(float x,float y,float width,float height,float gaze){
  if(width<.28f)return;
  if(blink>.83f||m.Dizzy>.075f){
   if(m.Dizzy>.075f){
    Begin(x-width*.65f,y-2);L(x+width*.65f,y+2);Stroke(ink,1.35f);
    Begin(x+width*.65f,y-2);L(x-width*.65f,y+2);Stroke(ink,1.35f);
   }else{
    Begin(x-width*.9f,y);Q(x,y+(m.Joy>0?-3:3),x+width*.9f,y-.4f);Stroke(ink,1.28f);
   }
   return;
  }
  height*=1-blink;
  Dot(white,x,y,width,height);
  float iris=width*.76f,px=x+width*.18f*gaze,py=y+height*.09f*m.LookY;
  Dot(ink,px,py,iris,height*.85f);
  Dot(white,px-iris*.28f,py-height*.38f,iris*.26f,height*.19f);
 }
 V Reach(int side){
  V aim=P(m.AimX,m.AimY);
  return Unit(aim)*Math.Min(49,(float)Math.Sqrt(aim.x*aim.x+aim.y*aim.y))+P(side*1.2f,0);
 }
 V Key(int side){
  return P(side*(10+4*S(m.TypingBeat*.54f+side)),12+11*m.Stroke(side));
 }
 // During stance translate backwards linearly in body space. The short
 // swing phase recovers along a raised arc, with different timing in a bound.
 static void StepArc(float phase,float run,float amount,out float travel,out float lift){
  float k=phase/6.2831853f;
  k-=(float)Math.Floor(k);
  float stance=Blend(.58f,.33f,run),length=Blend(44,100,run)*stance;
  if(k<stance){
   travel=(.5f-k/stance)*length*amount;lift=0;
  }else{
   float swing=(k-stance)/(1-stance),height=S(swing*3.14159265f);
   travel=(swing*swing*(3-2*swing)-.5f)*length*amount;
   lift=(8.5f+6*run)*height*height*amount;
  }
 }

 // Torso, ears and cheeks use different profiles. Rotate in depth by
 // changing the spread of facial landmarks, never by flipping the drawing.
 void Tail(){
  V root=hip+Body(0,0,-6);
  Link(hip,root,0xab65ee);
  if(kind==3||kind==6){
   V puff=root+Body(0,-2,-10);
   Link(root,puff,0xab65ee);
   float x=puff.x,y=puff.y;
   Begin(x-6,y+3);B(x-10,y-2,x-6,y-7,x-2,y-6);
   Q(x+2,y-10,x+6,y-5);B(x+12,y+5,x-1,y+10,x-6,y+3);Fill(white);
   return;
  }
  bool dog=kind==1;
  V a=spine[0]=root;
  float wag=(m.Joy>0?22:14)*time,lower=rest*.8f+m.Nap*.18f;
  for(int j=1;j<=24;j++){
   float k=j/24f,side=Blend(.65f+.35f*S(3*time-3*k),.16f*S(phase-3*k),walk);
   if(dog)side+=.99f*S(wag-2.8f*k)*(1-m.Nap);
   float lift=Blend(.17f+(dog?1.52f:1.72f)*k+.21f*S(time*3-3*k)-.88f*run,.24f*S(time*3-3*k)-.11f,lower);
   float angle=side+lower*k*2.7f+m.Steer*k*.85f+.46f*(m.Tail-m.Facing);
   angle+=co*co*(.8f-.42f*walk)*(1-lower);
   float rear=Sat(-co)*Sat(-co);
   // Keep the tip outside the spine silhouette when running straight away.
   angle=Blend(angle,.95f+.23f*S(time*4-2*k)+(dog?.63f*S(wag-2*k):0),rear);
   lift=Blend(lift,.25f+1.22f*k,rear);
   a+=Body(S(angle)*C(lift),-S(lift),-C(angle)*C(lift))*((dog?29:45)*(1-.5f*m.Curl)/24);
   spine[j]=a;if(j%3==0)Link(spine[j-3],a,0xab65ee);
  }
  Ribbon(24,dog?6:3.85f,dog?1.35f:2.4f,fur,0);
  for(int j=dog?16:6;j<=20;j+=5){
   Begin(spine[j]+edge[j]);L(spine[j+2]+edge[j+2]);
   L(spine[j+2]-edge[j+2]);L(spine[j]-edge[j]);Fill(dog?cream:trim);
  }
  if(dog){
   Begin(spine[17]+edge[17]);for(int j=18;j<=24;j++)L(spine[j]+edge[j]);
   for(int j=24;j>=17;j--)L(spine[j]-edge[j]);Fill(cream);
  }
 }
 void Leg(int side,bool fore,bool far){
  bool rabbit=kind==3,sheep=kind==6;
  float offset=side<0?3.141593f:0;
  float gait=phase+(fore?offset*Blend(1,.24f,run):offset*Blend(1,.19f,run)+Blend(2.79f,3.55f,run));
  if(rabbit)gait=phase+(fore?1.85f:0);
  float travel,lift;
  StepArc(gait,run,walk,out travel,out lift);
  float ground=25-3*rest-8*m.Curl-6*m.Flight+Math.Min(ht,0)*.62f;
  float slap=fore?m.Strike(side):0;
  V start=fore?chest:hip;
  V anchor=start+Body(side*7,0,fore?2:0);
  V pad=Body(side*(8+(fore?0:4*rest)),ground-lift,(fore?span+4:-span+5*rest)+travel);
  if(fore)pad.y-=3*co*co*(1-walk);
  if(fore){
   pad+=Body(0,-8*m.Held-8*m.Windup,6*m.Held+10*m.Stretch);
   pad=Mix(pad,Reach(side),slap);
   V loose=anchor+joints.Move(side<0?21:22,pad-anchor,time,49,.8f);
   pad=Mix(pad,loose,Math.Max(m.Windup,Math.Max(m.Held,slap*(1-slap))));
   pad=Mix(pad,Key(side),board);
  }
  V wrist=pad+Body(0,-2,-3);
  V mid=Mix(anchor,wrist,.48f)+Body(0,0,(fore?-6:7)*(1-slap)*(1-board));
  mid+=P(side*4*board,0);
  Link(start,anchor,0xe94387);Link(anchor,mid,0x13b7ed);Link(mid,wrist,0xe94387);Link(wrist,pad,0x13b7ed);
  int coat=sheep?0x624452:far?trim:fur,foot=sheep?0x3f293f:rabbit?white:cream;
  V d=Unit(pad-anchor),normal=Perp(d);
  float w=sheep?3:fore?4.7f:rabbit?7:6.4f;
  V base1=anchor+normal*w,base2=anchor-normal*w;
  V end1=pad+normal*3.65f,end2=pad-normal*3.65f;
  Begin(base1);Q(mid+normal*(w+.7f),end1);
  B(end1+d*4.7f,end2+d*4.7f,end2);Q(mid-normal*w,base2);
  B(base2-d*w*1.41f,base1-d*w*1.41f,base1);Fill(coat);
  if(!far){
   float inner=side>0?1:-1;
   V bend=mid+normal*(inner*w);
   Begin(Mix(anchor+normal*(inner*w),bend,.64f));
   Q(bend,pad+normal*(inner*3.65f));Stroke(line,.94f);
  }
  // Mitten-shaped paw fused to the wrist. One crease, no joint caps.
  V toe=pad+P(sn*(rabbit?4:2.7f),1);
  if(slap>0||board>0)toe=Mix(toe,pad+d*1.25f,Math.Max(slap,board));
  Begin(end1-d*.64f);
  Q(pad-d*3.35f,end2-d);
  B(toe-normal*6+d*3.75f,toe+normal*5+d*5,end1-d*.64f);
  Fill(foot);
 }
 void Trunk(){
  float x=hip.x,y=hip.y,u=chest.x,v=chest.y;
  float side=Math.Abs(sn),left=Math.Min(x,u),right=Math.Max(x,u);
  V a=x>u?chest:hip,b=x>u?hip:chest;
  float h=(12.7f+m.Landing*1.2f+m.Curl*2);
  Begin(a.x-13,a.y);
  B(a.x-13,a.y-h*1.21f,a.x-7,a.y-h-2,a.x+2,a.y-h);
  B(Blend(left,right,.65f),a.y-h+2,b.x+9,b.y-h-6,b.x+12,b.y-5);
  B(b.x+18,b.y+11,b.x+8,b.y+h,b.x,b.y+h);
  B(Blend(left,right,.4f),a.y+h-2,a.x-15,a.y+h+6,a.x-13,a.y);Fill(fur);
  if(kind==6){
   float width=(right-left)*.5f+16,ox=(left+right)*.5f,oy=(y+v)*.5f;
   Begin(ox+width,oy);
   for(int j=0;j<12;j++){
    float q=(j+.5f)*.5235988f;
    Q(ox+(width+6)*C(q),oy+20*S(q),ox+width*C(q+.2617994f),oy+14*S(q+.2617994f));
   }
   Fill(fur);
   Begin(ox-9,oy+6);Q(ox-4,oy+11,ox,oy+6);Q(ox+5,oy+10,ox+8,oy+5);Stroke(line);
  }else if(kind==0){
   for(int j=-1;j<=1;j++){
    float xx=(x+u)*.5f+j*(3+3*side),yy=(y+v)*.5f-9.4f;
    Begin(xx-1.6f,yy);Q(xx,yy-2,xx+1.6f,yy);Q(xx+1,yy+6,xx+3*sn,yy+8);Q(xx-2,yy+6,xx-1.6f,yy);Fill(trim);
   }
  }
  if(co>-.05f&&kind!=6){
   float w=10*Sat((co-.1f)*1.3f),xx=u+sn*5;
   Begin(xx-w,v+2);Q(xx,v-4,xx+w,v+2);Q(xx+1,v+22,xx-w,v+2);Fill(kind==3?white:cream);
  }
  if(kind==1){
   Begin(u-11,v);Q(u,v+6,u+11,v-1);Stroke(0x288e8b,3.1f);
   if(co>0)Dot(0xf9bd43,u+sn*9,v+5,2.1f,2.65f);
  }
 }
 void Ear(int i){
  bool dog=kind==1,rabbit=kind==3,sheep=kind==6;
  float flick=S(phase-.73f+i*.41f)*walk+.28f*S(3*time+i)+m.Landing;
  if(i==1)flick+=m.Curious*1.4f;
  float side=i*(.64f+.36f*Math.Abs(front));
  V root=P(side*(rabbit?7:13)-look*4,-9+2.6f*look*i);
  V goal=P(side*(dog?10:rabbit?7:sheep?14:4)-look*(rabbit?18:4),dog?17:sheep?4:rabbit?-25:-13);
  goal+=P(i*flick*(rabbit?5:2)-m.Steer*(rabbit?8:2),flick*(dog?-5:2)+m.Nap*8+(rabbit?8*m.Run*Math.Abs(look):0));
  V tip=root+joints.Move(i<0?1:2,goal,time,rabbit?26:dog?23:37,.62f);
  V middle=Mix(root,tip,.5f)+P(i*2,-2);
  Link(head,head+root,0x21c694);Link(head+root,head+middle,0x21c694);Link(head+middle,head+tip,0x21c694);
  if(dog){
   Begin(root+P(-i*5,1));
   Q(root+P(i*3,-8),middle+P(i*4,-5));
   B(tip+P(i*11,5),tip+P(-i*5,10),tip+P(-i*6,1));
   Q(middle+P(-i*4,2),root+P(-i*5,1));Fill(0x773932);
   Begin(middle+P(i*4,-4));Q(tip+P(i*5,2),tip+P(i,3));Stroke(0x9b5142);
  }else if(!sheep&&!rabbit){
   Begin(root+P(-i*8,-2));Q(tip+P(-i*2,-3),tip);
   Q(tip+P(i*3,1),root+P(i*6,8));Fill(fur);
   if(front>0){
    Begin(root+P(-i*3,-3));L(tip+P(0,3.6f));Q(tip+P(i*1.5f,6),root+P(i*3,1));Fill(rose);
   }
  }else{
   V n=Perp(Unit(tip-root))*(sheep?5.3f:6.3f);
   Begin(root+n*.69f);B(middle+n,tip+n*1.22f,tip);
   B(tip-n*1.28f,middle-n*1.15f,root-n*.65f);Fill(sheep?0x493244:fur);
   if(front>0){
    Begin(root+n*.35f);Q(middle+n*.5f,Mix(root,tip,.85f));Q(middle-n*.8f,root-n*.35f);Fill(0xffabb0);
   }
  }
 }

 void MammalHead(){
  bool cat=kind==0,dog=kind==1,bunny=kind==3,sheep=kind==6;
  var state=g.Save();
  g.TranslateTransform(head.x,head.y);
  g.RotateTransform(12*m.Curious+4*m.Steer+3*m.Joy*S(time*7)-4*look*m.Push);
  float q=.048f*m.Landing+.052f*m.Windup-.032f*m.Flight;
  g.ScaleTransform(1+q,1-q);
  for(int i=-1;i<=1;i+=2)if(!dog||i*look>.42f||front<-.25f)Ear(i);
  if(cat){
   Begin(-19,-1);Q(-19,-17,0,-15);Q(19,-17,19,-1);
   L(21,3);L(18,3);L(20,7);B(12,13,7,14,0,14);
   Q(-11,14,-20,7);L(-18,3);L(-21,3);Fill(fur);
   for(int i=-1;i<=1;i+=2){
    Begin(i*18.6f,-.5f);L(i*12,1);L(i*18,2);Fill(trim);
    Begin(i*19,4);L(i*14,5.3f);L(i*18,6.4f);Fill(trim);
   }
   for(int i=-1;i<=1;i++){
    float u=look*3+i*5;
    Begin(u-1.6f,-14+Math.Abs(i));Q(u,-15.4f,u+1.6f,-14+Math.Abs(i));
    Q(u+1.6f,-8,u+look*2,-6.8f-Math.Abs(i));Q(u-1.4f,-8,u-1.6f,-14+Math.Abs(i));Fill(trim);
   }
  }else if(dog){
   Begin(-18,2);B(-17,-10,-14,-16,-2,-16);
   B(12,-17,17,-11,18,0);Q(22,14,3,15);
   Q(-20,17,-18,2);Fill(fur);
  }else if(bunny){
   Begin(-15,-4);Q(-13,-16,0,-15);Q(12,-16,15,-5);
   B(18,1,25,11,8,14);Q(-22,18,-18,4);Q(-17,-1,-15,-4);Fill(fur);
  }else{
   Begin(-15,-4);Q(-14,-16,0,-14);Q(16,-16,15,0);
   Q(13,16,-1,15);Q(-14,14,-15,-4);Fill(0x513348);
  }
  float vis=Sat(2*(front+.35f));
  float muzzle=look*(sheep?10:cat?14:bunny?12:15);
  float dy=1.3f*m.LookY+board;
  if(vis>0){
   if(dog){
    Begin(look*6-1,-14);Q(muzzle-2,-10,muzzle-5,6);
    L(muzzle+6,7);Q(muzzle+1,-6,look*6+2,-14);Fill(cream);
    if(front>0){
     float ex=look*10-7.5f;
     Begin(ex-5,-4);B(ex+1,-14,ex+8,-7,ex+6,1);
     Q(ex+5,9,ex-5,6);Q(ex-8,3,ex-5,-4);Fill(0x9d5033);
    }
   }
   for(int i=-1;i<=1;i+=2){
    float size=Sat(2.4f*(front-.73f*look*i+.29f));
    float x=look*(cat?11:9.6f)+i*(sheep?6.6f:8.1f)*(.75f+.25f*front);
    float y=(bunny?.95f:-.4f)+dy;
    if(size<.02f)continue;
    Dot(sheep?0xf8a591:rose,x+i*3,y+4.4f,size*2.35f,1.22f);
    if(dog||sheep){Begin(x-1.8f,y-6.2f);Q(x,y-7.6f,x+1.25f,y-6.5f);Stroke(cream,1.32f);}
    Eye(x,y,size*(bunny?3.5f:cat?4.7f:4.08f),cat?5:4.6f,m.Facing);
   }
   float x0=muzzle,y0=(sheep?7:dog?6:5)+dy;
   float w=(dog?9:cat?7:5.7f)*vis;
   Begin(x0-w,y0+.65f);Q(x0-w*.62f,y0-3,x0,y0-1.25f);
   Q(x0+w*1.1f,y0-3,x0+w,y0+2.2f);
   Q(x0+w*.92f,y0+7,x0,y0+7);Q(x0-w*1.32f,y0+7,x0-w,y0+.65f);Fill(sheep?0xfbc9aa:bunny?white:cream);
   if(dog){
    float pant=3+2*m.Run+1.2f*S(10*time);
    Begin(x0-2.7f,y0+3);B(x0-3,y0+pant+6,x0+3,y0+pant+6,x0+2.7f,y0+3);Fill(0xf45473);
   }
   Begin(x0-3*vis,y0+2);Q(x0-1,y0+4.1f,x0,y0+1.8f);Q(x0+1,y0+4,x0+3*vis,y0+2);Stroke(ink,.89f);
   float nose=(dog?3.9f:2.2f)*vis;
   Begin(x0-nose,y0-.75f);Q(x0,y0-2.6f,x0+nose,y0-.75f);
   Q(x0,y0+(dog?6.4f:3.85f),x0-nose,y0-.75f);Fill(dog?ink:0xb94852);
   if(cat)for(int i=-1;i<=1;i+=2)if(i*look<.72f){
    float start=x0+6*i;
    Begin(start,y0+1);Q(start+i*6,y0,start+i*16,y0-1.5f);Stroke(line,.72f);
    Begin(start,y0+3);Q(start+i*8,y0+4,start+i*15,y0+5.6f);Stroke(line,.72f);
   }
  }
  if(sheep){
   Begin(-15,-7);Q(-19,-14,-11,-15);Q(-6,-22,-1,-17);
   Q(6,-22,11,-15);Q(18,-15,15,-7);Q(11,-3,6,-8);
   Q(1,-2,-4,-7);Q(-11,-1,-15,-7);Fill(fur);
  }
  if(dog)for(int i=-1;i<=1;i+=2)if(i*look<=.42f&&front>=-.25f)Ear(i);
  g.Restore(state);
 }
 void Mammal(){
  if(co>=0)Tail();
  int near=sn>0?-1:1;
  for(int j=0;j<2;j++){
   int i=j==0?-near:near;
   Leg(i,false,j==0);
   if(board<.001f&&m.Strike(i)==0&&(j==0&&!FacingViewer()||co<-.24f))Leg(i,true,true);
  }
  if(co<-.24f)MammalHead();
  Trunk();
  if(co<0)Tail();
  if(FacingViewer()&&board<.001f&&m.Strike(-near)==0)Leg(-near,true,false);
  if(co>=-.24f&&board<.001f&&m.Strike(near)==0)Leg(near,true,false);
  if(co>=-.24f)MammalHead();
  Keyboard();
  for(int j=0;j<2;j++){
   int i=j==0?-near:near;
   if(board>=.001f||m.Strike(i)>0)Leg(i,true,false);
  }
 }
 bool FacingViewer(){return co>.82f;}

 // Wings share one uninterrupted contour. The three primaries fan out at
 // different lengths. The shoulder stays on the breast during a peck.
 void Wing(int side,bool duck,bool far){
  float hit=m.Strike(side),flap=duck?.19f+.28f*S(phase+.54f*side):1.21f+.72f*S(time*19);
  float raise=walk*flap+hit*1.1f+.34f*m.Curious+.77f*m.Joy+.15f*S(time*2.7f+side);
  V a=Body(side*(duck?15.6f:12.8f),ht+(duck?5:3),3);
  V b=Body(side*((duck?24:21)+11*S(raise)),ht+(duck?17:15)-14*(1-C(raise)),duck?-14:-13);
  b+=P(-sn*(duck?5:3),0);
  b=Mix(b,Reach(side),hit);
  b=Mix(b,Key(side),board);
  V t=a+joints.Move(side<0?17:18,b-a,time,duck?29:39,.69f);
  t=Mix(t,b,Math.Max(board,hit));
  V axis=t-a,across=Perp(Unit(axis))*side;
  if(axis.x*axis.x+axis.y*axis.y<4)across=P(-side,0);
  V u=Mix(a,t,.51f)-across*4;
  Link(chest,a,0xffad29);Link(a,u,0xeb4c80);Link(u,t,0x33b5ec);
  int feather=duck?(far?0xc1d4e5:white):(far?0x933d36:0xc55330);
  int shaft=duck?0x789bbb:0x90352b;
  float breadth=duck?7.4f:7.8f;
  V n=across*breadth;
  V p0=a-axis*.15f+n*.6f,p1=t-n*.58f+axis*.19f,p2=t+n*.14f,p3=t+n*.78f-axis*.18f;
  V notch1=Mix(a,t,.68f)-n*.03f,notch2=Mix(a,t,.61f)+n*.56f;
  Begin(p0);
  B(a-axis*.75f-n*.61f,a+axis*.06f-n*1.43f,p1);
  Q(t+axis*.06f-n*.06f,notch1);
  Q(t+n*.1f,p2);Q(t+n*.52f-axis*.1f,notch2);
  L(p3);B(t-axis*.48f+n*1.17f,a+n*1.13f,p0);Fill(feather);
  if(duck){
   Begin(a-axis*.04f-n*.72f);Q(a+axis*.06f-n*1.43f,p1);Stroke(0xacc5d7,.81f);
  }
  Begin(p0);B(a+n*1.13f,t-axis*.48f+n*1.17f,p3);L(notch2);Q(t+n*.52f-axis*.1f,p2);
  L(notch1);Q(t+axis*.06f-n*.06f,p1);Stroke(shaft,.94f);
  if(!duck){
   Begin(a-axis*.2f-n*.41f);Q(a+axis*.18f-n*.7f,a+axis*.53f-n*.35f);
   Q(a+axis*.3f-n*.32f,a+axis*.18f);Q(a+axis*.32f,a+axis*.4f+n*.3f);
   Q(a+axis*.16f+n*.61f,a-axis*.16f+n*.38f);
   Q(a-axis*.47f,a-axis*.2f-n*.41f);Fill(0xef893c);
  }
 }
 void BirdHead(bool duck){
  var s=g.Save();
  g.TranslateTransform(head.x,head.y);
  g.RotateTransform((duck?14:-9)*m.Curious+4*m.Steer+3*S(phase)*walk);
  float turn=look,peck=Math.Abs(m.Paw)+m.Keyboard*.38f,dy=1.6f*m.LookY;
  if(duck){
   // A low forehead, swept quiff, generous white cheeks and a wide bill.
   Begin(-18,3);
   Q(-19,-11,-6,-14);Q(-9,-17,-13,-18);Q(-7,-21,-1,-17);
   Q(-1,-20,-4,-22);Q(4,-22,5,-15);
   B(18,-13,19,-3,18,4);B(23,16,6,16,-3,15);
   Q(-23,16,-18,3);Fill(white);
   Begin(-18,3);Q(-19,-11,-6,-14);Q(-9,-17,-13,-18);Q(-7,-21,-1,-17);
   Q(-1,-20,-4,-22);Q(4,-22,5,-15);B(18,-13,19,-3,18,4);Stroke(0x97b2cd,.94f);
   Begin(-12,-10);Q(-8,-14,-4,-13);Stroke(0xd0e1ec,1);
   for(int i=-1;i<=1;i+=2){
    float x=turn*10+i*9.3f*(1-.22f*Math.Abs(turn)),f=Sat(1.7f-i*turn*1.44f);
    Eye(x,1+dy,3.8f*f,4.15f,m.Facing);
    Dot(0xffb5a1,x+1.3f*i,5.55f+dy,3*f,1.43f);
   }
   float x0=turn*15,y=dy+4.4f;
   Begin(x0-8,y+1);Q(x0-7,y+6.6f+peck*2,x0+3,y+6);
   Q(x0+8,y+6,x0+9,y+1);Fill(0xe46523);
   Begin(x0-9,y);Q(x0-5,y+.2f,x0-4,y-2.1f);Q(x0,y-4,x0+4,y-2);
   Q(x0+6,y+.1f,x0+9,y);Q(x0+12,y+4,x0,y+3.7f);Q(x0-12,y+4,x0-9,y);Fill(0xffb523);
   Begin(x0-7,y+3);Q(x0,y+4.5f,x0+7,y+3);Stroke(0xbb5525);
   for(int i=-1;i<=1;i+=2)Dot(0xcf7421,x0+3*i,y-.42f,.74f,.52f);
  }else{
   // Hen: a high swept comb, an ivory hackle with pointed edges, a
   // tiny triangular beak and a red wattle. No duck-bill geometry.
   Begin(-14,0);Q(-14,-14,0,-15);Q(13,-15,14,-1);
   Q(14,8,19,12);L(13,11);L(12,16);L(8,14);L(5,19);
   L(1,16);L(-3,19);L(-7,15);L(-12,16);L(-13,11);L(-19,12);Q(-14,8,-14,0);Fill(0xffedc4);
   float swing=joints.Move(2,P(-m.DriftX*6-1.6f*m.Steer,S(phase)*walk),time,26,.55f).x;
   Begin(-10,-11);Q(-16+swing,-21,-9+swing,-21);
   Q(-5+swing,-21,-5+swing,-17);B(-6+swing,-28,6+swing,-28,4+swing,-18);
   B(10+swing,-27,15,-18,9,-12);Q(3,-9,-10,-11);Fill(0xec384b);
   for(int i=-1;i<=1;i+=2){
    float x=turn*8+i*6.3f*(1-.17f*Math.Abs(turn)),f=Sat(1.64f-i*turn*1.53f);
    Eye(x,-1+dy,3.9f*f,4.75f,m.Facing);
    Begin(x-2.4f*i,-4.7f+dy);Q(x+2*i,-7+dy,x+4.15f*i,-5.7f+dy);Stroke(ink,.98f);
    Dot(0xf99857,x+i*2,4.5f+dy,1.94f*f,1.22f);
   }
   float x0=turn*12,y=dy+4;
   Begin(x0,y);B(x0+10,y+6,x0-5,y+15,x0-3.5f,y+8);Q(x0-4,y+5,x0,y);Fill(0xda2f46);
   Begin(x0-4.9f,y);Q(x0,y-5,x0+4.8f,y);L(x0+turn*6.5f,y+6+peck);Fill(0xff9827);
   Begin(x0-3.5f,y+1.4f);Q(x0,y+1,x0+4,y+.7f);Stroke(0xb64327);
  }
  g.Restore(s);
 }
 void Bird(){
  bool duck=kind==5;
  float y=ht+(duck?9:7);
  int near=sn>0?-1:1;
  bool rear=Math.Abs(sn)>.31f&&board<.01f&&m.Strike(-near)==0;
  for(int i=-1;i<=1;i+=2){
   float travel,lift;StepArc(phase+(i<0?3.141593f:0),run,walk,out travel,out lift);
   V root=Body(7*i,ht+13,0),toe=Body(i*(duck?9:6),26-lift*.56f-5*m.Flight-6*m.Curl,travel*.7f+2);
   Link(hip,root,0xf1556a);Link(root,toe,0x24b7df);
   Begin(root);L(toe);Stroke(0xe38227,duck?3.4f:2);
   float x=toe.x,z=toe.y;
   if(duck){
    Begin(x-2*i,z-1);Q(x+4*i,z-2,x+8*i,z+2);
    L(x+6*i,z+2);Q(x+5*i,z+5,x-3*i,z+3);Q(x-5*i,z,x-2*i,z-1);Fill(0xff9928);
   }else{
    Begin(x-3*i,z+1);L(x,z);L(x+6*i,z+1.3f);Stroke(0xf08d22,1.8f);
    Begin(x,z);L(x+1.6f*i,z+2.7f);Stroke(0xf08d22,1.68f);
   }
  }
  float side=-sn;
  if(!duck){
   var s=g.Save();g.TranslateTransform(14*side,y-1);
   g.RotateTransform(side*(72+6*S(time*3)));
   Begin(-8,0);Q(-11,-22,-3,-21);Q(0,-21,-1,-11);
   Q(7,-24,11,-18);Q(12,-14,6,-9);Q(14,-12,16,-6);Q(15,1,-2,7);Fill(0x28515b);
   Begin(-1,-9);Q(4,-13,7,-15);Stroke(0x4f8283,1.4f);g.Restore(s);
  }else{
   Begin(10*side,y-4);Q(25*side,y+1,33*side,y-11);
   Q(34*side,y+4,18*side,y+10);Fill(0xd8e8f4);
  }
  if(rear)Wing(-near,duck,true);
  Begin(0,y-14);
  if(duck){
   B(14,y-15,26,y-11,24,y+1);B(22,y+15,13,y+16,0,y+16);
   B(-17,y+17,-26,y+10,-25,y-1);Q(-23,y-13,0,y-14);Fill(white);Stroke(0x9ebcd3,1.05f);
   Begin(-21,y+9);Q(-3,y+21,19,y+10);Q(10,y+19,-11,y+15);Fill(0xdce9f4);
  }else{
   B(21,y-17,25,y+15,5,y+15);B(-24,y+18,-22,y-16,0,y-14);Fill(fur);
   for(int j=-1;j<=1;j++){
    float xx=j*5+sn*5;
    Begin(xx-1.6f,y+8);Q(xx,y+11,xx+1.6f,y+8);Stroke(0xffc073,1.15f);
   }
  }
  BirdHead(duck);
  Keyboard();
  if(!rear)Wing(-near,duck,false);
  Wing(near,duck,false);
 }

 // Four pairs, from the longest outer feelers to the two near the chin.
 // A travelling bend runs outwards. A second spring lets the end curl
 // after the base has already changed course.
 void Arm(int side,int slot){
  int id=slot+(side>0?4:0);
  bool work=slot==0;
  float wave=time*(3.25f+1.6f*walk)+slot*1.48f+side*.79f;
  float swing=S(wave),curl=C(wave+.68f);
  float catchUp=m.Strike(side);
  float stretch=work?Math.Max(catchUp,Math.Max(m.Held*.87f,walk*Sat(.13f+side*m.Facing)*.86f)):0;
  stretch*=1-board;
  float dx=(43-slot*11.15f+3.2f*swing)*(1-.29f*m.Nap-.25f*m.Curl);
  V a=head+P(side*(15-4*slot),13+slot*.78f);
  V tip=P(side*dx,ht+(slot==0?1:slot==1?13:slot==2?23:29)+4.8f*curl);
  tip.x-=m.DriftX*(13+2*slot);
  tip.y-=m.DriftY*(15+slot);
  if(work)tip=Mix(tip,Reach(side),stretch);
  tip=Mix(tip,work?Key(side):P(side*(19+slot*5),8-slot*2+3.4f*swing),board);
  V soft=a+joints.Move(4+id,tip-a,time,work?32:21+slot,.62f);
  tip=Mix(soft,tip,Math.Max(board,stretch));
  if(tip.x*tip.x+tip.y*tip.y>3721)tip=Unit(tip)*61;
  V b=a+P(side*(4+4*C(wave-.75f)),14+4*S(wave-1.6f));
  V c=tip+P(side*(slot==3?-10:slot==2?-11:-8+4*swing),slot==3?2:11+4*C(wave));
  if(work){
   b=Mix(b,Mix(a,tip,.34f)+P(side*6,10),stretch);
   c=Mix(c,Mix(a,tip,.85f)+P(-side*6,-8*S(wave)),stretch);
  }
  b=Mix(b,work?P(side*16,6):P(side*21,14),board);
  c=Mix(c,work?P(side*10,8):P(side*33,14),board);
  c=tip+joints.Move(12+id,c-tip,time,23+slot,.74f);
  Link(head,a,0x68bfca);
  for(int j=0;j<=24;j++){
   float q=j/24f;
   spine[j]=Bezier(a,b,c,tip,q)+P(2.4f*S(wave+q*6),3.2f*C(wave-5*q))*(S(q*3.141593f)*(1-board)*(1-stretch));
   if(j>0&&j%3==0)Link(spine[j-3],spine[j],work?0x0dccee:0xbc5ae9);
  }
  int tone=slot==1?0xcf326f:slot==2?0xf34a81:fur;
  Ribbon(24,6.45f,2.1f,tone,.85f);
  float sign=side*(work&&board>.52f?-1:1);
  Begin(spine[11]+edge[11]*sign);
  for(int j=12;j<=23;j++)L(spine[j]+edge[j]*sign);
  for(int j=23;j>=11;j--)L(spine[j]+edge[j]*(sign*(1-.5f*S((j-11)*.252f))));
  Fill(0xffafbf);
  if(slot!=1){
   Begin(spine[7]-edge[7]*sign);for(int j=8;j<=22;j++)L(spine[j]-edge[j]*sign);Stroke(0xd73571,.96f);
   for(int j=14;j<=22;j+=4){
    V spot=spine[j]+edge[j]*(sign*.49f);
    Dot(0xffdfd3,spot.x,spot.y,(25-j)*.076f+.61f,1.09f);
   }
  }
 }
 void Octopus(){
  for(int j=1;j<=3;j++)for(int side=-1;side<=1;side+=2)Arm(side,j);
  Keyboard();
  Arm(-1,0);Arm(1,0);
  // A soft scalloped mantle merges into the roots of all eight arms.
  var state=g.Save();
  g.TranslateTransform(head.x,head.y);
  g.RotateTransform(10*m.Curious-6*m.DriftX);
  float squash=.047f*S(time*4)+.11f*m.Landing+.087f*m.Windup;
  g.ScaleTransform(1+squash,1-squash);
  Begin(-20,3);
  B(-25,-13,-13,-23,1,-22);
  B(17,-23,25,-8,20,6);
  Q(18,12,25,15);Q(19,19,13,15);
  Q(6,19,1,16);Q(-6,19,-12,15);
  Q(-16,19,-24,15);Q(-18,10,-20,3);Fill(fur);
  Begin(-14,-10);Q(-12,-16,-6,-16);Stroke(0xffc7cf,2.1f);
  Dot(0xffced7,-2,-17,.95f,1.04f);
  float ox=look*10,oy=1.5f*m.LookY+board;
  for(int i=-1;i<=1;i+=2){
   float x=ox+i*9.3f;
   Eye(x,oy,5.25f,6.12f,m.Facing);
   Dot(0xe63c74,x+i*4.4f,oy+6,3,1.55f);
   Begin(x-2,oy-8.4f);Q(x,oy-10,x+1.6f,oy-9);Stroke(0xc73771,.87f);
  }
  float smile=1.8f+1.5f*walk+2*m.Joy+1.5f*Math.Abs(m.Paw);
  Begin(ox-3.1f,oy+5);Q(ox,oy+6,ox+3.1f,oy+5);Q(ox,oy+7+2*smile,ox-3.1f,oy+5);Fill(ink);
  if(smile>2.6f)Dot(0xff9d9a,ox,oy+6+smile*.65f,1.4f,.8f);
  g.Restore(state);
 }
 void Keyboard(){
  if(board<.01f)return;
  var state=g.Save();
  g.TranslateTransform(0,18);g.ScaleTransform(1,board);
  Begin(-30,0);L(30,0);L(35,17);L(34,20);L(-34,20);L(-35,17);Fill(0x877b74);
  Begin(-30,0);L(30,0);L(35,17);L(-35,17);Fill(0xdbd1bc);
  for(int row=0;row<4;row++)for(int j=0;j<15;j++){
   bool space=row==3&&j==4;
   if(row==3&&j>4&&j<10)continue;
   float gap=3.79f+row*.12f,y=1.45f+row*3.7f;
   float x=(j-7.5f)*gap,w=gap*(space?6:1)-.69f;
   int side=x>0?1:-1;
   bool pressed=row==1&&Math.Abs(x+1.5f-Key(side).x)<1.9f&&m.Stroke(side)>.8f;
   int fill=pressed?0xffab37:j==0&&row==0?0xcf6043:j>12||j==0||row==3&&!space?0xa9a89f:0xfff9e8;
   brush.Color=ColorOf(0x867c73);g.FillRectangle(brush,x,y,w+.28f,3.54f);
   brush.Color=ColorOf(fill);g.FillRectangle(brush,x,y,w,pressed?1.8f:2.73f);
  }
  g.Restore(state);
 }
 public void Paint(Graphics target,CursorMotion motion,int species,float origin,float scale){
  g=target;m=motion;kind=species;time=m.Time;
  joints=m.Joints[kind]??(m.Joints[kind]=new Joints());
  bool bird=kind==4||kind==5,octo=kind==2,rabbit=kind==3;
  boneCount=0;board=m.Keyboard;phase=m.Phase;rest=Math.Max(m.Sit,board);
  walk=m.Walk*(1-board)*(1-m.Curl);run=m.Gallop*walk;
  fur=kind==0?0xff9634:kind==1?0xe9a046:octo?0xff6598:rabbit?0xd6d4f1:kind==4?0xdc6c31:kind==5?white:0xffedcb;
  trim=kind==0?0xd55c22:kind==1?0xbd6b33:rabbit?0xb5b7d8:0xe9ca9e;
  line=kind==0?0xac4c25:kind==1?0x944727:rabbit?0x9395b5:0xb69276;
  blink=Math.Max(m.Blink,Sat(m.Joy*5));
  float yaw=m.Yaw+m.Twirl,neck=m.HeadYaw+m.Twirl;
  float orient=octo?.35f:bird?.93f:1;
  if(octo||bird){yaw=orient*S(yaw);neck=orient*S(neck);}
  else neck-=.37f*S(neck);
  sn=S(yaw);co=C(yaw);look=S(neck);front=C(neck);
  float sway=S(phase)*walk,bounce=.5f*(1-C(2*phase-.65f))*walk,bound=.5f*(1-C(phase-1.6f))*walk;
  ht=.8f*S(3*time)+4*m.Landing+2*m.Windup-2*Math.Abs(m.Paw)-2*m.Flight;
  ht-=octo?2*S(3.4f*time):rabbit?bound*13:bird?bounce*2:Blend(2*bounce,bound*7,run);
  ht-=m.Pounce*5;
  float roll=m.Spin*.017453293f+(kind==5?.16f:.038f)*sway+.11f*S(17*time)*m.Dizzy+
     .048f*m.Paw+(octo?.17f:.025f)*m.DriftX-.078f*m.Steer;
  cs=C(roll);ss=S(roll);liftOff=m.RollJump*9;
  span=(bird||octo?3:rabbit?10:13+run*3*C(phase)+1.4f*m.Push)*(1-.68f*rest)*(1-.8f*m.Curl);
  hip=Body(-sway*1.4f,6+ht+5*rest+2*run*S(phase-.8f),-span);
  chest=Body(sway*1.4f,2+ht-3*rest+8*m.Nap-2*run*S(phase-.8f),span*.78f);
  float nod=(kind==4?6*Math.Abs(m.Paw):0)+board*(1.3f*S(m.TypingBeat*2)+1);
  float baseY=octo?-7:bird?kind==5?-9:-12:-12-5*rest;
  head=Body(0,baseY+ht+(bird||octo?6:19)*m.Nap+nod+3*m.Stretch+5*m.Curl+walk*S(phase-.65f),
    span+4-4*m.Windup+3*Math.Abs(m.Paw));
  head+=P(octo?m.DriftX*5:0,m.Push*1.7f+(octo?m.DriftY*3:0));
  head=chest+joints.Move(0,head-chest,time,41,.79f);
  Link(hip,chest,0xffad16);Link(chest,head,0xffad16);
  var state=g.Save();
  g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
  g.TranslateTransform(origin,origin);g.ScaleTransform(scale,scale);
  g.TranslateTransform(0,-liftOff);g.RotateTransform(roll*57.29578f);
  if(octo)Octopus();else if(bird)Bird();else Mammal();
  g.Restore(state);
 }
}
