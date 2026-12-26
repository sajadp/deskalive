using System;
using System.Drawing;
using System.Drawing.Imaging;

// Orthographic miniature stage. Y points down, positive Z faces the camera.
// Sweep rounded bones into a small local depth field, light the visible surface,
// and resolve subpixels before sending the sprite to the layered window.
sealed class PetRig {
 struct V {
  public float x,y,z;
  public V(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
  public static V operator +(V a,V b){return new V(a.x+b.x,a.y+b.y,a.z+b.z);}
  public static V operator -(V a,V b){return new V(a.x-b.x,a.y-b.y,a.z-b.z);}
  public static V operator *(V a,float k){return new V(a.x*k,a.y*k,a.z*k);}
 }
 static float S(float a){return (float)Math.Sin(a);}
 static float C(float a){return (float)Math.Cos(a);}
 static float Sat(float a){return Math.Max(0,Math.Min(1,a));}
 static V Mix(V a,V b,float k){return a+(b-a)*k;}
 static float Blend(float a,float b,float k){return a+(b-a)*k;}
 float[] depth;
 int[] color;
 int n,aa,lo,hi,left,right;
 float zoom,center,sin,cos,hs,hc,tilt,cs,ss;
 V head;
 struct Bone{public V a,b;public int paint;}
 readonly Bone[] skeleton=new Bone[160];
 int boneCount;
 void Link(V a,V b,int paint){skeleton[boneCount++]=new Bone{a=a,b=b,paint=paint};}
 PointF Project(V a,float x,float y,float u){
  float v=.942f*a.y+.335f*a.z;
  return new PointF(x+(cs*a.x-ss*v)*u,y+(cs*v+ss*a.x)*u);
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
 const int milk=0xfff3d9,ink=0x271932,snow=0xfffcf4,pink=0xff829a;
 V Body(float x,float y,float z){return new V(x*cos+z*sin,y,z*cos-x*sin);}
 V Face(float x,float y,float z){
  float yy=y*C(tilt)-z*S(tilt),zz=y*S(tilt)+z*C(tilt);
  return head+new V(x*hc+zz*hs,yy,zz*hc-x*hs);
 }
 void Ball(V a,float r,int paint){Orb(a,r,r,r,paint);}
 void Orb(V a,float rx,float ry,float rz,int paint){
  float v=.942f*a.y+.335f*a.z;
  float x=center+zoom*(cs*a.x-ss*v),y=center+zoom*(cs*v+ss*a.x),z=.942f*a.z-.335f*a.y;
  rx*=zoom;ry*=zoom;
  int x0=Math.Max(2,(int)(x-rx)),x1=Math.Min(n-3,(int)(x+rx));
  int y0=Math.Max(2,(int)(y-ry)),y1=Math.Min(n-3,(int)(y+ry));
  left=Math.Min(x0,left);right=Math.Max(x1,right);lo=Math.Min(y0,lo);hi=Math.Max(y1,hi);
  float fx=1/(rx*rx),fy=1/(ry*ry);
  for(int j=y0;j<=y1;j++){
   float dy=j-y,h=1-dy*dy*fy;
   int k=j*n+x0;
   for(int i=x0;i<=x1;i++,k++){
    float dx=i-x,m=h-dx*dx*fx;
    if(m<=0)continue;
    float d=z+rz*(float)Math.Sqrt(m);
    if(depth[k]>=d)continue;
    depth[k]=d;color[k]=paint;
   }
  }
 }
 // Each joint shares an endpoint with the next. Quadratic bend interpolates
 // the centerline, with denser sampling near the wrist and tail.
 void Bend(V a,V mid,V b,float ra,float rb,int paint,int steps){
  for(int j=0;j<=steps;j++){
   float k=(float)j/steps;
   Ball(Mix(Mix(a,mid,k),Mix(mid,b,k),k),Blend(ra,rb,k),paint);
  }
 }
 void Limb(V a,V b,float bend,float w,int paint,int foot){
  // Two links to the wrist, then the paw. Solve the joint in the
  // animal's sagittal plane. Long reaches extend instead of detaching.
  V wrist=b+Body(0,-2,-2.6f);
  V delta=wrist-a;
  float dz=delta.x*sin+delta.z*cos,dy=delta.y;
  float distance=(float)Math.Sqrt(dz*dz+dy*dy+.01f);
  float len=Math.Abs(bend)+4.25f;
  float fold=(float)Math.Sqrt(Math.Max(.1f,len*len-.25f*distance*distance));
  float k=Math.Sign(bend)*Math.Min(6.5f,fold)/distance;
  V joint=Mix(a,wrist,.5f)+Body(0,-dz*k,dy*k);
  int tone=delta.x+2*a.x>0?0x00bdf9:0xee4188;
  Link(a,joint,tone);Link(joint,wrist,tone);Link(wrist,b,tone);
  Bend(a,Mix(a,joint,.5f),joint,w,w*.76f,paint,7);
  Bend(joint,Mix(joint,wrist,.5f),wrist,w*.76f,w*.74f,paint,7);
  Bend(wrist,Mix(wrist,b,.5f),b,w*.74f,w*.8f,paint,3);
  Orb(b,w*1.06f,w*.86f,w*1.1f,foot);
 }
 void Ear(int i,int kind,float motion,float floppy,int fur){
  bool dog=kind==1,rabbit=kind==3,sheep=kind==6;
  float height=dog?16:rabbit?19:sheep?6:11;
  V a=Face(i*(rabbit?7:14),-10,1);
  V b=Face(i*(dog?23+motion*3:rabbit?12+motion*5:sheep?26:16+motion),
   -10+(dog?height-7*motion:sheep?height+motion:-height)+floppy*(rabbit?9:2),
   (dog?3:0)-floppy*9);
  int baseColor=dog?0x703838:sheep?0x524258:fur;
  V mid=Mix(a,b,.5f)+Face(i*2,-3,1)-head;
  V joint=Mix(mid,Mix(a,b,.5f),.5f);
  Link(head,a,0x22c896);Link(a,joint,0x22c896);Link(joint,b,0x22c896);
  Bend(a,mid,b,dog?6:rabbit?5:7,dog?7:rabbit?4:sheep?3:1.7f,baseColor,14);
  if(!dog){
   V d=Face(0,0,rabbit?4.5f:sheep?4.2f:4.4f)-head;
   Bend(Mix(a,b,.1f)+d,Mix(a,b,.5f)+d,Mix(a,b,.8f)+d,rabbit?2.8f:4,1.1f,pink,6);
  }
 }
 void Eyes(CursorMotion m,int kind,float width,float puff){
  bool cat=kind==0,pet=kind<=1;
  float shut=Math.Max(m.Blink,Sat(m.Joy*5)),dy=kind==2?2:0;
  for(int i=-1;i<=1;i+=2){
   float xx=width*i,zz=puff;
   V eye=Face(xx,dy,zz);
   Orb(Face(xx*1.42f,dy+4,zz-2.6f),3,1.6f,1.9f,0xff8f87);
   if(m.Dizzy>.08f){
    for(int j=-1;j<=1;j+=2)Bend(Face(xx-2.5f,dy-j*2.7f,zz+1),eye+Face(0,0,1)-head,Face(xx+2.5f,dy+j*2.7f,zz+1),1,1,ink,6);
   }else if(shut>.84f){
    Bend(Face(xx-3,dy,zz+1.3f),Face(xx,dy+(m.Joy>0?-3:2),zz+2),Face(xx+3,dy,zz+1.3f),.93f,.93f,ink,8);
   }else{
    float open=1-shut;
    Orb(eye,4.9f,5.7f*open,3.4f,cat?0xffcd56:snow);
    float gaze=Sat(m.Keyboard*1.5f);
    float py=dy+(.55f*m.LookY+gaze)*open;
    float px=xx-1.25f*hs+.25f*m.Facing+gaze*S(m.TypingBeat*.5f)*.65f;
    Orb(Face(px,py,zz+2.05f),cat?3.1f:3.75f,4.65f*open,2.35f,ink);
    Ball(Face(px-1.1f,py-1.72f*open,zz+4.14f),1.22f*open,0xffffff);
    Ball(Face(px+1.4f,py+1.6f*open,zz+4.12f),.59f*open,0xc0efff);
   }
   if(pet||kind==3||kind==6){
    Orb(Face(i*3,6,zz+2),4.4f,3.7f,2.8f,milk);
    Bend(Face(0,6.4f,zz+4.8f),Face(i*1.7f,9.5f,zz+5),Face(i*3.6f,7.6f,zz+4.8f),.57f,.49f,ink,6);
   }
  }
 }
 void FaceDetails(CursorMotion m,int kind,int fur,float napping){
  bool cat=kind==0,dog=kind==1,octo=kind==2,bird=kind==4||kind==5,sheep=kind==6;
  float width=octo?20:bird?17:19;
  Orb(head,width,16,17,sheep?0x594054:fur);
  if(!bird&&!octo)for(int i=-1;i<=1;i+=2){
   Ear(i,kind,S(m.Phase+i*.52f)*m.Run+.35f*S(3*m.Time+i),napping+.6f*m.Run,fur);
  }
  if(cat){
   for(int i=-1;i<=1;i++){
    float y=-13+Math.Abs(i);
    Bend(Face(i*5,y,8),Face(i*4.6f,y+3,12),Face(i*4,-7,14),2,.92f,0xc45a28,6);
   }
   for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)
    Bend(Face(i*10,5+j,14),Face(15*i,5+j*2,14),Face(21*i,5+j*3,13),.61f,.39f,milk,14);
  }
  if(dog)Orb(Face(-8,0,12),8,9,4,0x713634);
  if(sheep)for(int i=-2;i<=2;i++)Ball(Face(i*5.7f,-12+Math.Abs(i)*1.2f,9),5.7f,milk);
  if(kind==4)for(int i=-1;i<=1;i++)Orb(Face(i*5,-16,0),4,7-Math.Abs(i)*2,5,0xeb3d56);
  if(kind==5)Bend(Face(-2,-14,0),Face(-3,-21,1),Face(4,-20,0),3,1,snow,7);
  Eyes(m,kind,octo?8.8f:8,14.45f);
  if(octo){
   Bend(Face(-3,8,15),Face(0,13,15),Face(3,8,15),.88f,.88f,ink,9);
   Ball(Face(-8,-8,13),2.9f,0xffcadb);Ball(Face(-12,-5,12),1.3f,0xffdcec);return;
  }
  if(bird){
   if(kind==4)Ball(Face(0,13,13),4.5f,0xd63548);
   Orb(Face(0,9+2*Math.Abs(m.Paw),16),kind==5?8:4,2.8f,6,0xd46319);
   Orb(Face(0,6.8f,17),kind==5?9:5,3.4f,6.3f,0xffb324);return;
  }
  if(dog)Orb(Face(0,10,17),3,3+2*m.Run+S(m.Time*7),2,0xf7607c);
  Orb(Face(0,4.8f+(kind==3?.68f*S(m.Time*15):0),19.1f),dog?3.8f:2.45f,dog?2.9f:1.76f,2,dog?ink:0xd95465);
 }
 void Pose(CursorMotion m,int kind){
  bool cat=kind==0,dog=kind==1,octo=kind==2,rabbit=kind==3,bird=kind==4||kind==5,sheep=kind==6;
  int fur=cat?0xff993e:dog?0xe69646:octo?0xff6f9f:rabbit?0xf0eaff:kind==4?0xffefd6:sheep?milk:snow;
  float board=m.Keyboard,nap=m.Nap,phase=m.Phase,walk=m.Run*(1-board),t=m.Time;
  float tuck=m.Curl,rest=Math.Max(m.Sit,board),sway=S(phase)*walk;
  float bounce=(1-C(2*phase))*.5f*walk;
  float ht=1.05f*S(t*3)*(1-nap)+.7f*S(t*2)*nap+3*m.Landing;
  ht-=octo?2*S(t*3.4f):bounce*(rabbit?12:kind==5?1.5f:3.4f);
  float yaw=m.Yaw,turn=kind==2?.25f:bird?.67f:1;
  // Use a periodic projection for partial turns without a seam at +/- pi.
  if(turn<1)yaw=turn*S(yaw)*1.65f;
  sin=S(yaw);cos=C(yaw);
  float faceAngle=turn==1?m.HeadYaw-.69f*S(m.HeadYaw):turn*S(m.HeadYaw)*1.65f;
  hs=S(faceAngle);hc=C(faceAngle);
  tilt=.28f-.12f*m.LookY-.34f*board+.11f*m.Windup-.12f*Math.Abs(m.Paw);
  float roll=m.Spin*.017453293f+(kind==5?.22f:.04f)*sway+.055f*S(17*t)*m.Dizzy;
  cs=C(roll);ss=S(roll);
  float reach=(bird?5:rabbit?9:12)*(1-.7f*rest)*(1-tuck);
  V pelvis=Body(0,6+ht+6*rest+2*nap,-reach);
  V chest=Body(0,3+ht-4*rest+10*nap,reach*.73f);
  float nod=(bird&&kind==4?5*Math.Abs(m.Paw):0)+board*(1.5f*S(m.TypingBeat*2)+1);
  head=Body(0,(octo?-6:-10)+ht-6*rest+22*nap+nod+3*m.Stretch-3*m.Windup+6*tuck,reach+4+nap*5);
  Link(pelvis,chest,0xffad16);Link(chest,head,0xffad16);
  if(cat||dog){
   // A travelling bend is integrated from the sacrum to the free tip.
   V a=pelvis+Body(0,0,-7);
   Link(pelvis,a,0xad61fb);
   float length=(dog?29:42)*(1-.53f*tuck);
   for(int i=1;i<=24;i++){
    float k=i/24f,side=Blend(1.2f*(1-walk)+.35f*S(3*t-3*k)+.32f*(m.Tail-m.Facing),.86f,rest);
    if(dog)side+=.83f*S((m.Joy>0?22:13)*t-2*k)*(1-nap);
    float lift=Blend(.2f+(1.08f+.42f*walk)*(float)Math.Sqrt(k)+.16f*S(t*3-3*k),.2f*S(t*3-3*k),rest);
    float fan=side+rest*k*2.55f;
    V root=a;
    a+=Body(S(fan)*C(lift),-S(lift),-C(fan)*C(lift))*(length/24);
    Link(root,a,0xad61fb);
    Ball(a,Blend(4.7f,2.85f,k),i>21?milk:cat&&(i/4)%2==0?0xc85a26:fur);
   }
  }
  if(octo){
   for(int i=0;i<8;i++){
    float arc=i*.785398f+.3f,side=C(arc),wave=S(4*t+i*1.84f+.4f*phase),curl=m.Held;
    V anchor=Body(9*side,6+ht,S(arc)*8);
    V tip=Body((29-10*nap-12*curl)*side-9*m.Tail,13+ht+4*wave+6*m.Strike(Math.Sign(side)),S(arc)*24);
    V bend=Body(16*side+5*wave,31+ht-7*curl,16*S(arc));
    if(i==1||i==3)tip=Mix(tip,Hand(m,i==1?1:-1),board);
    Bend(anchor,bend,tip,6.6f,2.8f,0xf0548d,18);
    V last=anchor;
    for(int j=1;j<=6;j++){
     float q=j/6f;V next=Mix(Mix(anchor,bend,q),Mix(bend,tip,q),q);
     Link(last,next,0x16c9df);last=next;
    }
    for(int j=5;j<=8;j++){
     float q=j*.11f;
     Ball(Mix(Mix(anchor,bend,q),Mix(bend,tip,q),q)+new V(0,1,6-3.1f*q),1.35f,0xffcac8);
    }
   }
   Orb(Body(0,3+ht,0),17,15,16,fur);
  }else{
   if(sheep||rabbit)Ball(pelvis+Body(0,-2,-13),6,snow);
   if(bird)Orb(Body(0,6+ht,-2),kind==5?22:17,17,19,fur);
   else{
    Bend(pelvis,Mix(pelvis,chest,.5f)+Body(0,-1,0),chest,13,12,fur,8);
    if(sheep)for(int i=0;i<11;i++)Ball(Body(10*C(i*.571f),4+ht+2*S(phase+i)*walk,reach*1.35f*S(i*.571f)),7,milk);
    if(cat)for(int i=-1;i<=1;i++){
     float zz=i*5-4;
     for(int k=-1;k<=1;k+=2)
      Bend(Body(0,-7+ht+rest*4,zz),Body(k*11,-6+ht+rest*4,zz),Body(k*12,3+ht+rest*4,zz+2),1.8f,1.1f,0xd66628,9);
    }
   }
   for(int i=-1;i<=1;i+=2){
    float cycle=phase+(i<0?3.141593f:0);
    float rear=rabbit?phase:cycle+2.75f;
    float stride=9*walk*(1-tuck);
    float ground=22+Math.Min(0,ht)*.32f-7*tuck+(cat||dog||sheep?4*(1-rest):0);
    V hip=pelvis+Body(i*7,0,bird?5:0);
    float lift=Sat(S(rear));
    V hock=Body(i*(8+rest*4),ground-lift*stride-(rabbit?bounce*6:0),-reach+stride*C(rear)+6*rest+(bird?3:0));
    int foot=bird?0xff8d1e:sheep?0x422e3b:milk;
    Link(pelvis,hip,0xed5a7a);
    Limb(hip,hock,6, bird?3.3f:5.35f,bird?foot:sheep?0x554356:fur,foot);
    if(bird)Orb(hock+Body(0,1,2),5.8f,2.1f,6,foot);
    V shoulder=chest+Body(i*8,0,1);
    float hit=m.Strike(i);
    V paw=Body(i*(8+3*hit),ground-Sat(S(cycle))*stride-5*m.Held-6*m.Windup+hit*2,
      reach+3+stride*C(cycle)+13*hit+7*m.Held+6*m.Stretch);
    if(bird){
     float angle=walk*(kind==5?.6f+.25f*S(phase):1.18f+.7f*S(t*18))+1.25f*hit;
     shoulder=Body(i*12,ht,2);
     paw=Body(i*(18+13*S(angle)),ht+14*C(angle),6+hit*6);
    }
    paw=Mix(paw,Hand(m,i),board);
    Link(chest,shoulder,0x09b4ef);
    Limb(shoulder,paw,-7-9*board,bird?6.9f:4.9f,sheep?0x584151:fur,sheep?ink:bird?fur:milk);
   }
  }
  FaceDetails(m,kind,fur,nap);
 }
 V Hand(CursorMotion m,int i){
  float q=m.Stroke(i);
  return new V(i*(10+4*S(m.TypingBeat*.54f+i)),3+10*q,31+4*C(m.TypingBeat+i));
 }
 void Keyboard(CursorMotion m){
  float k=m.Keyboard;
  if(k<.005f)return;
  int x0=Math.Max(2,(int)(center-35*zoom)),x1=Math.Min(n-3,(int)(center+35*zoom));
  int y0=(int)(center+17*zoom),y1=Math.Min(n-3,(int)(center+39*zoom));
  left=Math.Min(left,x0);right=Math.Max(right,x1);lo=Math.Min(lo,y0);hi=Math.Max(hi,y1);
  for(int j=y0;j<=y1;j++)for(int i=x0;i<=x1;i++){
   float y=((j-center)/zoom-18)/k;
   if(y<0||y>=20)continue;
   float x=(i-center)/zoom/(.9f+y*.006f)+33;
   if(x<0||x>66)continue;
   int c=y>17?0x8f8476:0xd7cebb;
   if(x>2&&x<64&&y>2&&y<16){
    int col=(int)((x-2)/4.15f),row=(int)((y-2)/3.5f);
    bool space=row==3&&col>=4&&col<10;
    float sy=(y-2)%3.5f,sx=(x-2)%4.15f;
    bool pressed=row==1&&Math.Abs(x-33-Hand(m,x>33?1:-1).x)<2.2f&&m.Stroke(x>33?1:-1)>.8f;
    c=sy>2.86f||(!space&&sx>3.44f)?0x776e65:pressed?0xff994a:
     col==0&&row==0?0xe27049:col>=13||col==0||row==3&&!space?0xb3ada4:0xfff7df;
   }
   int f=j*n+i;if(depth[f]>16)continue;
   color[f]=c|0x1000000;depth[f]=16;
  }
 }
 static int Channel(float k,int c){return Math.Min(255,(int)(k*(c&255)));}
 unsafe void Resolve(Bitmap dst){
  var bits=dst.LockBits(new Rectangle(0,0,dst.Width,dst.Height),ImageLockMode.WriteOnly,dst.PixelFormat);
  try{
   for(int y=lo/aa;y<=hi/aa;y++){
    int* row=(int*)((byte*)bits.Scan0+y*bits.Stride);
    for(int x=left/aa;x<=right/aa;x++){
     int red=0,green=0,blue=0,count=0;
     for(int j=0;j<aa;j++)for(int i=0;i<aa;i++){
      int k=(y*aa+j)*n+x*aa+i;
      float z=depth[k];if(z< -90)continue;
      int c=color[k];float lit=1;
      if(c<0x1000000){
       float dx=(depth[k+1]-depth[k-1])*zoom*.5f,dy=(depth[k+n]-depth[k-n])*zoom*.5f;
       float inv=1/(float)Math.Sqrt(1+dx*dx+dy*dy);
       float sun=(.37f*dx+.63f*dy+.68f)*inv;
       lit=.87f+.22f*sun+.05f*(1-inv);
       if(depth[k-n]>z+2||depth[k-1]>z+2)lit*=.94f;
      }
      red+=Channel(lit,c>>16);green+=Channel(lit,c>>8);blue+=Channel(lit,c);count++;
     }
     int d=aa*aa;
     row[x]=(255*count/d<<24)|(red/d<<16)|(green/d<<8)|blue/d;
    }
   }
  }finally{dst.UnlockBits(bits);}
 }
 public void Paint(Bitmap target,CursorMotion pose,int species,float scale){
  aa=scale<=1.8f?2:1;n=target.Width*aa;
  if(depth==null||depth.Length!=n*n){depth=new float[n*n];color=new int[n*n];}
  for(int i=0;i<depth.Length;i++)depth[i]=-100;
  center=n*.5f-.5f;zoom=scale*aa;
  left=lo=n;right=hi=boneCount=0;
  Pose(pose,species);Keyboard(pose);Resolve(target);
 }
}
