using System;
using System.Drawing;

// Timed locomotion in desktop pixels. The pointer is never moved by the pet.
sealed class CursorMotion {
 int turns,gentle,previousButtons;
 float t,x,y,vx,vy,dir,tail,stride,quiet,tap=9,roll=9,dizzy,joy,nap,drag,run,impact,turnAt=-1,strokeAt=-1;
 float sx,sy,oldSpeed,rollSign,lookY,blinkAt=2.3f,up,sit,wake=8;
 bool both;
 float fastUntil,travelSpeed,walk,gallop,flight,aimX,aimY,driftX,driftY,settle;
 float targetX,targetY,rollQueued;
 bool following;
 // Rendering state belongs to this actor, not the shared picker canvas.
 internal readonly PetRig.Joints[] Joints=new PetRig.Joints[7];
 float push,steer;
 float curious,pounceAge=2,twirlAge=2,twirlSign=1;
 public float Curious{get{return curious;}}
 public float Pounce{get{return pounceAge<.42f?Sin(pounceAge*7.48f):0;}}
 public float Twirl{get{return twirlAge<1?twirlSign*Smooth(twirlAge)*6.283185f:0;}}
 public float Push{get{return push;}}
 public float Steer{get{return steer;}}
 Rectangle monitor,oldMenu;
 int rail;
 public float Walk{get{return walk;}}
 public float Gallop{get{return gallop;}}
 public float Flight{get{return flight;}}
 public float AimX{get{return aimX;}}
 public float AimY{get{return aimY;}}
 public float DriftX{get{return driftX;}}
 public float DriftY{get{return driftY;}}
 public bool Animating{get{return quiet<.85f||walk>.03f||tap<.54f||roll<.78f||dizzy>0||joy>0||desk>0||wake<.65f||twirlAge<1;}}
 public float RollJump{get{return roll<.64f?Sin(roll*4.90874f):0;}}
 public float Contact{get{return tap>.17f&&tap<.385f?Sin((tap-.17f)*14.61f):0;}}
 Point previous,press;
 int paw;
 bool ready;
 float desk,board,yaw,neck,beat,goal;
 public float Keyboard{get{return board;}}
 public float TypingBeat{get{return beat;}}
 public float Yaw{get{return yaw;}}
 public float HeadYaw{get{return neck;}}
 public float Stroke(int side){return .5f+.5f*side*Sin(beat);}
 static float Turn(float a,float b,float dt,float k){
  float delta=(float)Math.Atan2(Math.Sin(b-a),Math.Cos(b-a));
  // When reversing across a horizontal path, prefer the arc facing the viewer.
  float start=(float)Math.Atan2(Math.Sin(a),Math.Cos(a));
  float finish=(float)Math.Atan2(Math.Sin(b),Math.Cos(b));
  if(Math.Abs(delta)>2.38f&&Math.Abs(start)<2.06f&&Math.Abs(finish)<2.06f)delta=finish-start;
  return a+Clamp(delta*(1-(float)Math.Exp(-dt*k)),-12*dt,12*dt);
 }
 public float X{get{return x;}} public float Y{get{return y;}}
 public float Time{get{return t;}} public float Run{get{return run;}}
 public float Facing{get{return dir;}} public float Tail{get{return tail;}}
 public float Phase{get{return stride;}} public float Idle{get{return quiet;}}
 public float Nap{get{return nap;}} public float Held{get{return drag;}}
 public float Dizzy{get{return dizzy;}} public float Joy{get{return joy;}}
 public float LookY{get{return lookY;}} public float Landing{get{return impact;}}
 public float Sit{get{return sit;}}
 public float Back{get{return up;}}
 public float Stretch{get{return wake<.65f?Sin(wake*4.83f)*(1-run):0;}}
 public float Windup{get{return tap<.15f?Sin(tap*20.94f):0;}}
 public float Paw{get{
  float k=tap/(both?.5f:.4f);
  return paw*(k<.19f?0:k<.46f?Smooth((k-.19f)/.27f):k<1?1-Smooth((k-.46f)/.54f):0);
 }}
 public float Strike(int side){return both?Math.Abs(Paw):Math.Max(0,side*Paw);}
 public float Spin{get{return roll<.64f?rollSign*360*Smooth(roll/.64f):0;}}
 public float Curl{get{return Smooth(Clamp(RollJump*1.45f,0,1));}}
 public float Blink{get{return Math.Max(nap,Math.Max(0,1-Math.Abs(t-blinkAt)*12));}}
 public bool Sleeping{get{return quiet>7&&nap>.99f;}}
 public static float Sin(float v){return (float)Math.Sin(v);}
 static float Clamp(float v,float a,float b){return Math.Max(a,Math.Min(b,v));}
 static float Ease(float a,float b,float k,float dt){return b+(a-b)*(float)Math.Exp(-dt*k);}
 static float Smooth(float a){return a*a*(3-2*a);}
 static float Norm(float a,float b){return (float)Math.Sqrt(a*a+b*b);}
 static float Mix(float a,float b,float f){return a+(b-a)*f;}

 // Use a free side of the menu. Follow its row, not its text column.
 void AlongMenu(Rectangle menu,Point p,Rectangle area,float margin,float u){
  if(menu!=oldMenu){
   float left=menu.Left-area.Left,right=area.Right-menu.Right;
   bool byLeft=p.X<=menu.Left+menu.Width*.5f;
   if(left>=margin*2||right>=margin*2)
    rail=left>=margin*2&&(byLeft||right<margin*2)?-1:1;
   else rail=menu.Top-area.Top>area.Bottom-menu.Bottom?-2:2;
  }
  if(Math.Abs(rail)==1){
   targetX=(rail<0?menu.Left:menu.Right)+rail*margin;
   targetY=Clamp(p.Y,menu.Top,menu.Bottom)-9*u;
  }else{
   targetX=Clamp(p.X,menu.Left,menu.Right);
   targetY=(rail<0?menu.Top:menu.Bottom)+rail*margin*.5f;
  }
 }

 // Acceleration and braking are distance based. Near the cursor a dead zone lets
 // the pet watch fine pointer corrections without shuffling over the work.
 void Chase(float tx,float ty,float u,float dt,bool urgent){
  float beforeX=x,beforeY=y;
  int frames=Math.Max(1,(int)Math.Ceiling(dt*120));
  float step=dt/frames;
  for(int i=0;i<frames;i++){
   float dx=(tx-x)/u,dy=(ty-y)/u,dist=Norm(dx,dy);
   float v=Math.Min(dist*(urgent?23:12),Math.Min(urgent?900+dist*5:290+Math.Max(0,dist-118)*4.6f,
     (float)Math.Sqrt(2*(urgent?11500:2650)*dist)+dist*3));
   float scale=v/Math.Max(.01f,dist);
   float k=urgent?32:dist<42?27:17;
   vx=Ease(vx,dx*scale,k,step);vy=Ease(vy,dy*scale,k,step);
   x+=vx*step*u;y+=vy*step*u;
  }
  float dx1=(x-beforeX)/u,dy1=(y-beforeY)/u;
  travelSpeed=Norm(dx1,dy1)/dt;
  float moving=Smooth(Clamp(travelSpeed/34,0,1));
  walk=Ease(walk,moving,20,dt);
  gallop=Ease(gallop,Smooth(Clamp((travelSpeed-96)/143,0,1)),13,dt);
  flight=Ease(flight,Smooth(Clamp((travelSpeed-335)/400,0,1)),12,dt);
  // A planted foot moves backwards exactly as far as the body moves forward.
  // Above sprint speed lengthen the airborne phase instead of spinning the feet.
  float cycle=Mix(44,100,gallop);
  stride=(stride+Math.Min(21,travelSpeed*6.283185f/cycle)*dt)%6.283185f;
  driftX=Ease(driftX,Clamp(vx/274,-1,1),9,dt);
  driftY=Ease(driftY,Clamp(vy/274,-1,1),9,dt);
 }
 public void Step(Point p,Rectangle area,float u,float dt,int buttons,int wheel,bool typing=false,Rectangle menu=default(Rectangle)){
  dt=Clamp(dt,.001f,.24f);t+=dt;tap+=dt;roll+=dt;
  float dx=(p.X-previous.X)/u,dy=(p.Y-previous.Y)/u;
  float distance=(float)Math.Sqrt(dx*dx+dy*dy);
  bool reset=!ready||!area.IntersectsWith(monitor);monitor=area;
  if(reset){distance=dx=dy=0;ready=true;vx=vy=0;dir=tail=0;turns=gentle=0;sx=sy=fastUntil=0;}
  bool moved=distance>.2f;
  int down=buttons&~previousButtons;
  pounceAge+=dt;twirlAge+=dt;
  if(moved&&quiet>.78f&&quiet<5.4f&&!typing&&buttons==0&&distance>1)pounceAge=0;
  if(typing||down!=0||wheel!=0)pounceAge=1;
  quiet=moved||typing||desk>.001f||buttons!=0||wheel!=0||reset||previousButtons!=buttons?0:quiet+dt;
  float peek=quiet>.62f&&quiet<2.1f?Sin((quiet-.62f)*2.12f):0;
  curious=Ease(curious,peek,11,dt);
  if(down!=0){tap=0;press=p;paw=(down&2)!=0?-1:1;both=(down&4)!=0||(buttons&3)==3;}
  if(buttons!=0&&down==0)tap=Math.Min(tap,both?.23f:.184f);
  if(wheel!=0&&roll<.69f)rollQueued=Math.Sign(wheel);
  if(roll>=.69f&&(wheel!=0||rollQueued!=0)){
   roll=0;rollSign=wheel!=0?Math.Sign(wheel):rollQueued;rollQueued=0;
  }
  wake+=dt;if(quiet==0&&nap>.75f)wake=0;
  if(t>blinkAt+.11f)blinkAt=t+2.6f+1.15f*Sin(t*1.72f);
  dizzy=Math.Max(0,dizzy-dt);joy=Math.Max(0,joy-dt);
  if(moved){
   float speed=distance/dt;
   if(distance>=1){
    // At a smooth turning point the instantaneous velocity is almost zero.
    // Use the short approach, not just the first sample in the new direction.
    if(speed>530)fastUntil=t+.085f;
    bool reverse=(dx*sx+dy*sy)<-.55f*distance;
    if(reverse&&dizzy<=0){
     if(t<=fastUntil){
      turns=t-turnAt<.32f?turns+1:1;turnAt=t;
      if(turns>=4){dizzy=1.35f;turns=gentle=0;joy=0;}
     }else if(speed>35&&buttons==0){
      gentle=t-strokeAt<.5f?gentle+1:1;strokeAt=t;
      if(gentle>=3){
       if(joy==0&&twirlAge>1){joy=1.2f;twirlAge=0;twirlSign=dx<0?-1:1;}
       gentle=0;
      }
     }
    }
    sx=dx/distance;sy=dy/distance;
   }
  }
  bool pulling=(buttons&1)!=0&&(drag>.15f||Math.Abs(p.X-press.X)+Math.Abs(p.Y-press.Y)>6*u);
  drag=Ease(drag,pulling?1:0,18,dt);
  sit=Ease(sit,quiet>1.3f?1:0,quiet>1.3f?5:21,dt);
  nap=Ease(nap,quiet>5.4f?1:0,quiet>5.4f?3.5f:19,dt);
  float radius=Math.Min(49*u,Math.Min(area.Width,area.Height)*.5f);
  if(reset){
   x=targetX=Clamp(p.X,area.Left+radius,area.Right-radius);
   y=targetY=Clamp(p.Y+(p.Y-area.Top<77*u?58:-60)*u,area.Top+radius,area.Bottom-radius);
  }
  float rx=(p.X-x)/u,ry=(p.Y-y)/u,range=Norm(rx,ry);
  bool swat=tap<.36f||buttons!=0;
  if(!moved&&quiet>.14f)following=false;
  if(!menu.IsEmpty)AlongMenu(menu,p,area,radius+4*u,u);
  else if(desk>0||typing){
   targetX=area.Right-radius;targetY=area.Bottom-radius;
  }else if(down!=0||!oldMenu.IsEmpty||settle>0||moved||range>76){
   float gap=swat?46:64;
   if(settle>0||!oldMenu.IsEmpty){gap=60;rx=0;ry=60;range=60;}
   if(range>73)following=true;
   if(swat||range>73||range<41||settle>0||!oldMenu.IsEmpty||following&&range>gap){
    if(range<1){rx=0;ry=1;range=1;}
    float px=p.X-rx*gap/range*u,py=p.Y-ry*gap/range*u;
    if(Norm(p.X-Clamp(px,area.Left+radius,area.Right-radius),p.Y-Clamp(py,area.Top+radius,area.Bottom-radius))<38*u){
     px=p.X+(p.X<area.Left+area.Width*.5f?gap:-gap)*u;py=p.Y;
    }
    targetX=px;targetY=py;
   }
  }
  oldMenu=menu;
  targetX=Clamp(targetX,area.Left+radius,area.Right-radius);
  targetY=Clamp(targetY,area.Top+radius,area.Bottom-radius);
  if(!typing&&desk>0){desk=0;settle=.32f;}
  settle=Math.Max(0,settle-dt);
  if(typing)desk=1;
  Chase(targetX,targetY,u,dt,swat||typing||settle>0);
  x=Clamp(x,area.Left+radius,area.Right-radius);y=Clamp(y,area.Top+radius,area.Bottom-radius);
  bool seated=typing&&Norm(x-targetX,y-targetY)<8*u;
  board=Ease(board,seated?1:0,seated?13:25,dt);
  if(board<.001f)board=0;
  beat+=dt*(20+4*Sin(t*5.3f)+2*Sin(t*11.3f));
  push=Ease(push,Clamp((travelSpeed-oldSpeed)/dt/2150,-1,1),12,dt);
  if(oldSpeed>115&&travelSpeed<=115&&run>.36f)impact+=.68f*(1-impact);
  oldSpeed=travelSpeed;impact*=(float)Math.Exp(-dt*8);
  run=Ease(run,Math.Min(1,travelSpeed/260),15,dt);
  float ax=(p.X-x)/u,ay=(p.Y-y)/u;
  float mag=Math.Max(1,Norm(ax,ay)/58);
  aimX=Ease(aimX,ax/mag,swat?40:21,dt);
  aimY=Ease(aimY,ay/mag,swat?40:21,dt);
  if(typing&&seated)goal=0;
  else if(quiet>.72f)goal=quiet>1.5f?0:Clamp(ax/80,-.68f,.68f);
  else if(swat||travelSpeed<16&&quiet<.65f)goal=(float)Math.Atan2(ax,Math.Max(-12,ay));
  else if(travelSpeed>=16)goal=(float)Math.Atan2(vx,vy);
  neck=Turn(neck,goal,dt,swat?24:16);
  float before=yaw;
  yaw=Turn(yaw,neck,dt,swat?19:11);
  steer=Ease(steer,Clamp((yaw-before)/dt/10,-1,1),13,dt);
  up=Ease(up,Clamp(-ay/55,0,1),11,dt);
  float target=Clamp(ax/36,-1,1);
  dir=Ease(dir,quiet>.85f?0:target,15,dt);
  tail=Ease(tail,dir,5,dt);lookY=Ease(lookY,Clamp(ay/54,-1,1),14,dt);
  previous=p;previousButtons=buttons;
 }
}
