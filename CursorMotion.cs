using System;
using System.Drawing;

// Local, bounded motion history. All times are seconds, distances in physical
// pixels. The cursor is an input, never a position we write back to Windows.
sealed class CursorMotion {
 struct Sample { public float T,X,Y; }
 readonly Sample[] path=new Sample[32];
 int first,count,turns,gentle,previousButtons;
 float t,x,y,vx,vy,dir,tail,stride,quiet,tap=9,roll=9,dizzy,joy,nap,drag,run,impact,turnAt=-1,strokeAt=-1;
 float sx,sy,oldSpeed,rollSign,lookY,blinkAt=2.3f,up,sit,wake=8;
 bool both,below;
 float lead,rise,fastUntil;
 Point previous,press;
 int paw;
 bool ready;
 float desk,board,yaw,neck,beat,momentum,goal;
 public float Keyboard{get{return board;}}
 public float TypingBeat{get{return beat;}}
 public float Yaw{get{return yaw;}}
 public float HeadYaw{get{return neck;}}
 public float Stroke(int side){return .5f+.5f*side*Sin(beat);}
 static float Turn(float a,float b,float dt,float k){
  float delta=(float)Math.Atan2(Math.Sin(b-a),Math.Cos(b-a));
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
 public float Spin{get{return roll<.59f?rollSign*360*Smooth(roll/.59f):0;}}
 public float Curl{get{return roll<.59f?Math.Min(1,Sin(roll*5.3247f)*2):0;}}
 public float Blink{get{return Math.Max(nap,Math.Max(0,1-Math.Abs(t-blinkAt)*12));}}
 public bool Sleeping{get{return quiet>7&&nap>.99f;}}
 public static float Sin(float v){return (float)Math.Sin(v);}
 static float Clamp(float v,float a,float b){return Math.Max(a,Math.Min(b,v));}
 static float Ease(float a,float b,float k,float dt){return b+(a-b)*(float)Math.Exp(-dt*k);}
 static float Smooth(float a){return a*a*(3-2*a);}
 static void Spring(ref float p,ref float speed,float target,float dt,float k){
  float offset=p-target,q=speed+k*offset,fall=(float)Math.Exp(-k*dt);
  p=target+(offset+q*dt)*fall;speed=(speed-k*q*dt)*fall;
 }
 void Follow(float tx,float ty,float dt){
  if(count==path.Length){first=(first+1)%path.Length;count--;}
  path[(first+count++)%path.Length]=new Sample{T=t,X=tx,Y=ty};
  float at=t-.055f;
  while(count>1&&path[(first+1)%path.Length].T<=at){first=(first+1)%path.Length;count--;}
  Sample a=path[first],b=path[(first+1)%path.Length];
  float f=count==1?0:Clamp((at-a.T)/Math.Max(.001f,b.T-a.T),0,1);
  Spring(ref x,ref vx,a.X+(b.X-a.X)*f,dt,32);
  Spring(ref y,ref vy,a.Y+(b.Y-a.Y)*f,dt,32);
 }
 public void Step(Point p,Rectangle area,float u,float dt,int buttons,int wheel,bool typing=false){
  dt=Clamp(dt,.001f,.24f);t+=dt;tap+=dt;roll+=dt;
  float dx=(p.X-previous.X)/u,dy=(p.Y-previous.Y)/u;
  float distance=(float)Math.Sqrt(dx*dx+dy*dy);
  bool reset=!ready||distance>1100;
  if(reset){distance=dx=dy=0;ready=true;first=count=0;vx=vy=0;dir=tail=0;turns=gentle=0;sx=sy=lead=rise=fastUntil=0;}
  bool moved=distance>.2f;
  int down=buttons&~previousButtons;
  quiet=moved||typing||desk>.001f||buttons!=0||wheel!=0||reset||previousButtons!=buttons?0:quiet+dt;
  if(down!=0){tap=0;press=p;paw=(down&2)!=0?-1:1;both=(down&4)!=0||(buttons&3)==3;}
  if(wheel!=0&&roll>=.59f){roll=0;rollSign=wheel<0?-1:1;}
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
      if(gentle>=3){joy=1.2f;gentle=0;}
     }
    }
    sx=dx/distance;sy=dy/distance;
   }
  }
  bool pulling=(buttons&1)!=0&&(drag>.15f||Math.Abs(p.X-press.X)+Math.Abs(p.Y-press.Y)>6*u);
  drag=Ease(drag,pulling?1:0,18,dt);
  sit=Ease(sit,quiet>1.3f?1:0,quiet>1.3f?5:21,dt);
  nap=Ease(nap,quiet>5.4f?1:0,quiet>5.4f?3.5f:19,dt);
  // Stay behind the point with enough clearance for the text or button under it.
  float radius=Math.Min(49*u,Math.Min(area.Width,area.Height)*.5f);
  // Keep the offset stable during tiny corrections and while skimming a toolbar.
  // A raw direction reversal would otherwise move the target 78 px for a 1 px twitch.
  if(moved){
   float weight=1-(float)Math.Exp(-distance/12);
   lead+=(dx/distance-lead)*weight;
   rise+=(-dy/distance-rise)*weight;
  }
  below=p.Y-area.Top<(reset?77:below?96:62)*u;
  float tx=Clamp(p.X-lead*39*u,area.Left+radius,area.Right-radius);
  float ty=Clamp(p.Y-(below?-50:49)*u,area.Top+radius,area.Bottom-radius);
  if(reset){x=tx;y=ty;}
  desk=Clamp(desk+(typing?1:-1)*dt*1.78f,0,1);
  float travel=Smooth(desk);
  tx+=(area.Right-radius-tx)*travel;
  ty+=(area.Bottom-radius-ty)*travel;
  board=Smooth(Clamp((desk-.68f)/.32f,0,1));
  beat+=dt*(20+4*Sin(t*5.3f)+2*Sin(t*11.3f));

  Follow(tx,ty,dt);
  float speedNow=(float)Math.Sqrt(vx*vx+vy*vy)/u;
  if(oldSpeed>115&&speedNow<=115&&run>.36f)impact+=.38f*(1-impact);
  oldSpeed=speedNow;impact*= (float)Math.Exp(-dt*9);
  run=Ease(run,Math.Min(1,speedNow/330),13,dt);
  momentum=Ease(momentum,Math.Min(15,speedNow*.105f),18,dt);
  stride+=momentum*dt;
  if(speedNow>42)goal=(float)Math.Atan2(vx,vy);
  else if(quiet>.38f||board>.5f)goal=0;
  neck=Turn(neck,goal,dt,17);
  yaw=Turn(yaw,neck,dt,10);
  up=Ease(up,quiet<.48f?Clamp((rise-.16f)*1.5f,0,1):0,11,dt);
  float target=Clamp((p.X-x)/(36*u),-1,1);
  dir=Ease(dir,quiet>.65f?0:target,15,dt);
  tail=Ease(tail,dir,5,dt);lookY=Ease(lookY,Clamp((p.Y-y)/(54*u),-1,1),14,dt);
  previous=p;previousButtons=buttons;
 }
}
