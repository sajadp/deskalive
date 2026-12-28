using System;
using System.Drawing;
using System.Drawing.Drawing2D;

sealed class LedgeCat : IDisposable {
 const double unit=142.0/800;
 readonly SolidBrush brush=new SolidBrush(Color.Black);
 readonly Pen pen=new Pen(Color.Black){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
 readonly PointF[] trianglePoints=new PointF[3];
 Graphics g;
 static double max(double a,double b){return Math.Max(a,b);}
 static double min(double a,double b){return Math.Min(a,b);}
 static double abs(double a){return Math.Abs(a);}
 static double sin(double a){return Math.Sin(a);}
 static double floor(double a){return Math.Floor(a);}
 static double exp(double a){return Math.Exp(a);}
 static double sqrt(double a){return Math.Sqrt(a);}
 static Color C(int rgb){return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
 void curve(double a,double b,double c,double d,double e,double f,double h,double i,double width,int rgb){
  pen.Color=C(rgb);pen.Width=(float)width;
  if(abs(a-h)+abs(b-i)+abs(c-e)+abs(d-f)<.45){ellipse(a,b,width*.5,width*.5,rgb);return;}
  if(a==c&&b==d&&h==e&&i==f)g.DrawLine(pen,(float)a,(float)b,(float)h,(float)i);
  else g.DrawBezier(pen,(float)a,(float)b,(float)c,(float)d,(float)e,(float)f,(float)h,(float)i);
 }
 void ellipse(double x,double y,double w,double h,int rgb){
  brush.Color=C(rgb);g.FillEllipse(brush,(float)(x-w),(float)(y-h),(float)(w*2),(float)(h*2));
 }
 void triangle(double a,double b,double c,double d,double e,double f,int rgb){
  trianglePoints[0]=new PointF((float)a,(float)b);trianglePoints[1]=new PointF((float)c,(float)d);
  trianglePoints[2]=new PointF((float)e,(float)f);brush.Color=C(rgb);g.FillPolygon(brush,trianglePoints);
 }
 public void Dispose(){brush.Dispose();pen.Dispose();}
 internal double Joy{get{return joy;}}
 internal const float Floor=101;
 double playTime,gameSize,lastAir;
 internal void Render(Bitmap frame,PetPose p,float dt,PointF look,bool effects=true){
  var r=p.Rig;double k=frame.Width/142.0;
  double direction=abs(p.Walk)>5?Math.Sign(p.Walk):sat(abs(look.X)*2.5)*Math.Sign(look.X);
  if(p.Nap>.04||r.Wash>.01||r.Tap>.01)direction=turn<0?-1:1;
  if(r.Air>.001 || r.Crouch>.05)direction=r.Lean;
  if(p.Grip>.05)direction=p.Side;
  if(r.Tap>.01)playTime=.42;
  playTime=max(0,playTime-dt);
  gameSize=follow(gameSize,playTime>0?1:0,13,dt);
  if(playTime>0)direction=turn<0?-1:1;
  update(dt,p.X/k,p.Walk*unit,direction,max(-1,min(1,look.X)),max(-1,min(1,look.Y)),p.Grip,p.Nap,r.Tap);
  double kick=max(-1,min(1,(r.Air-lastAir)/max(.001,dt)*.27));lastAir=r.Air;
  using(g=Graphics.FromImage(frame)){
   g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.PixelOffsetMode=PixelOffsetMode.HighQuality;
   g.TranslateTransform(frame.Width*.5f,(float)(k*Floor));g.ScaleTransform((float)k,(float)k);
   draw(p.Side,p.Grip,p.Nap,r.Air,kick,r.Crouch,r.Wash,r.Tap,gameSize,effects,
    r.Edge*unit,r.Top*unit,r.Hang,r.Haul,r.Phase,r.Pitch*unit,r.Gain*unit);
  }
 }
// Coordinates are measured in sprite units from the floor underneath the hips.
// Rotate neither the sprite nor the feet. Each paw has its own support phase.
 double time,turn=1,gaze,up,phase,weight,breath,tail,affection,rest,joy,blinkAt=2.2;
 double x0;
 bool initialized;
 const int coat=0x232339,shade=0x181729,fur=0x33314b,boot=0x524c68,cream=0xfff5df;
 const double pi=3.14159265358979;
 double sat(double x){return min(1,max(0,x));}
 double mix(double a,double b,double k){return a+(b-a)*k;}
 double ease(double k){k=sat(k);return k*k*(3-2*k);}
 double follow(double old,double goal,double speed,double dt){return mix(old,goal,1-exp(-speed*dt));}
 double fraction(double t){return t-floor(t);}
 void update(double dt,double x,double speed,double face,double toward,double vertical,double wall,double sleep,double work){
  dt=min(.10,max(.001,dt));time+=dt;
  double dist=initialized?abs(x-x0):0;
  if(!initialized){turn=face;tail=turn;initialized=true;}
  x0=x;
  // A foot slides backwards by one stance length as the shoulders move forwards.
  if(wall<.08 && dist<20 && abs(speed)>1)phase=fraction(phase+dist/33);
  turn=follow(turn,face,10+12*wall,dt);
  weight=follow(weight,sat(abs(speed)/23)*(1-wall)*(1-sleep),13,dt);
  gaze=follow(gaze,toward,12,dt);up=follow(up,vertical,11,dt);
  tail=follow(tail,turn,5,dt);
  breath=sin(time*2.7)*.55;
  rest=max(0,rest-dt);joy=max(0,joy-dt);
  bool nearMouse=toward*toward+vertical*vertical<.16;
  affection=nearMouse?affection+dt:0;
  if(rest<=0 && sleep<.12 && wall<.1 && weight<.2 && affection>.42 && work<.5){
   joy=1.28;rest=5.8;affection=0;
  }
  if(time>blinkAt+.16)blinkAt=time+2.6+.7*sin(1.7*time);
 }
 // The elbow folds back under the chest. The hind leg has a forward knee
 // and a second pivot at the hock, so the two legs never swing like sticks.
 void leg(int i,double sx,double sy,double face,double wall,double sleep,double flight,double kick,
          double wash,double play,double cheekX,double cheekY,double toeX,double toeY,double grip){
  bool front=i>=2,nearLeg=i%2==1;
  double side=nearLeg?1:-1;
  double q=fraction(phase+(nearLeg?0:.5)+(front?.31:0));
  double swing=ease((q-.60)/.40);
  double travel=q<.60?10-33.33333*q:-10+20*swing;
  double lift=sin(pi*swing)*7;
  double padX=face*((front?15:-15)+side*(front?2:-2)+weight*travel)+side*(front?6:9)*(1-abs(face));
  double padY=-2.65-weight*lift-(nearLeg?0:1.55);
  if(!front)padY-=4*(1-abs(face))*(1-sleep);
  padX+=face*(front?12:-12)*flight;
  padY-=flight*(front?9-6*kick:10+6*kick);
  padX=mix(padX,face*(front?11:-6)+side*2,sleep);
  padY=mix(padY,-3,sleep);
  if(i==3){
   padX=mix(padX,cheekX+face*9,wash);padY=mix(padY,cheekY+6+2*sin(9*time),wash);
   padX=mix(padX,face*(36+4*play),play);padY=mix(padY,-6,play);
  }
  padX=mix(padX,toeX,grip);
  padY=mix(padY,toeY,grip);
  double dx=padX-sx,dy=padY-sy;
  double reach=sqrt(dx*dx+dy*dy);
  double flex=sqrt(max(0,14*14-.25*reach*reach))*.72;
  double bend=face*(front?-1:1)*flex;
  double ex=sx+dx*.49+bend*(1-wall),ey=sy+dy*.49+wall*(front?5:-5);
  double ankleX=padX-face*(front?1:4.7)*(1-wall),ankleY=padY-4.2*(1-wall);
  int c=nearLeg?coat:shade;
  if(!front){
   ellipse(sx,sy+2,9,10,c);
   curve(sx,sy,sx+3*face,sy+2,ex,ey-3,ex,ey,10,c);
   curve(ex,ey,ex,ey+2,ankleX,ankleY-1,ankleX,ankleY,7.3,c);
  }else{
   curve(sx,sy,sx,sy+3,ex,ey-3,ex,ey,8.2,c);
   curve(ex,ey,ex,ey+1,ankleX,ankleY-2,ankleX,ankleY,7,c);
  }
  curve(ankleX,ankleY,ankleX,ankleY,padX,padY,padX,padY,5.6,c);
  ellipse(padX+face*(1-wall),padY,4.4,2.7,nearLeg?boot:fur);
  if(nearLeg && grip<.1)curve(padX+face*1.6,padY+.2,padX+face*1.7,padY+.45,padX+face*1.8,padY+1,padX+face*1.6,padY+1.6,.65,0x9a8ba9);
 }
 void draw(double side,double wall,double sleep,double air,double kick,double load,double wash,double play,
           double game,bool effects,double edge,double top,double hang,double haul,double step,double pitch,double gain){
  double face=turn;
  double profile=abs(face), gait=sin(phase*4*pi)*weight;
  double sit=max(sleep,wash);
  double followThrough=sin(phase*4*pi-.92)*weight;
  // Independent spine anchors transition from a standing arch to a hanging curve.
  double hX=-14*face,hY=-24+5*load+9*sit-1.6*gait+air*3;
  double sX=12*face,sY=-25+9*load+11*sleep+1.4*followThrough+breath-air*kick*5+play*3;
  double hipRise=ease((haul-.16)/.84);
  hX=mix(hX,-side*(1+4*sin(pi*step-.58)),wall*(1-hipRise));
  hY=mix(hY,-11+1.4*sin(pi*step),wall*(1-hipRise));
  sX=mix(sX,side*(5+4*hang+1.6*sin(pi*step)),wall*(1-haul));
  sY=mix(sY,-35+3*sin(pi*step-.4),wall*(1-haul));
  double tuck=sleep*sleep;
  double headX=sX+face*(8+3*air-6*wash-4*tuck)-8*wall*side;
  double headY=sY-11+8*tuck+3*wash+sin(phase*4*pi-1.7)*.7*weight+2*up-2*wall;
  double lift=sin(time*2.1-.6);
  double tx=hX-24*tail+9*sin(time*1.3)*(1-profile);
  double ty=hY-23+5*lift+13*weight+10*air;
  tx=mix(tx,hX-19*side,wall);ty=mix(ty,hY+21+4*lift,wall);
  tx=mix(tx,face*10,sleep);ty=mix(ty,-6,sleep);
  double cx=hX-30*face,cy=mix(hY-1,hY+9,wall);
  double mx=mix(tx-3*tail,hX-23*face,sleep),my=mix(ty+13,-3,sleep);
  curve(hX,hY-1,cx,cy,mx,my,tx,ty,7.4,coat);
  curve(tx,ty,tx+1.4*tail,ty-3,tx+tail*4,ty-3.5,tx+tail*5,ty-2.8+2*sin(time*3),6.2,fur);
  for(int z=0;z<2;z++){
   if(z==1){
    double arch=10+breath+2*load;
    curve(hX,hY,hX+(sX-hX)*.27-3*wall*side,hY-arch*.53,sX-(sX-hX)*.31-3*wall*side,sY-arch*.46,sX,sY,20+3*tuck,coat);
    ellipse(sX,sY,10.6,10.5,coat);
    ellipse(hX,hY,11.5,10.6,coat);
    if(wall<.4 && sleep<.8)curve(hX,hY-7,hX+3*face,hY-7,hX+5*face,hY-9,hX+8*face,hY-8,1.15,0x48435e);
   }
   for(int i=z;i<4;i+=2){
    bool front=i>=2;
    double stagger=(i==0||i==3)?1:0;
    double q=step+(front?0:.21)+stagger;
    double row=floor(q*.5)*2;
    double liftPaw=ease((q-row-1.03)/.9);
    double anchor=row+2*liftPaw-stagger;
    double ty2=(front?-50.1:-10.1)+gain-anchor*pitch;
    double tx2=edge-2-sin(pi*liftPaw)*(front?9:6.5);
    if(front){
     double latch=hang*(1-ease((haul-.47)/.53));
     ty2=mix(ty2,top-2.7,latch);tx2+=latch*6;
    }
    double planted=front?wall:wall*ease((wall-.28)/.72);
    if(front && haul>.14){
     // Hold the sill until the rib cage clears it, then walk onto the top.
     double over=ease((haul-.14)/.47);
     tx2=mix(tx2,max(edge+6,15+2*stagger),over);
     ty2=mix(ty2,min(1,top-2.7),over);
    }
    leg(i,front?sX:hX,front?sY:hY,face,wall,sleep,air,kick,wash,play,
        headX,headY,side*tx2,ty2,planted);
   }
  }
  if(tuck>.05)curve(hX-5*face,hY,hX-21*face,-2,face*1,-3,face*(15*tuck),-5,6.6*tuck,fur);
  // Collar and brass bell lean with the chest.
  curve(sX-8,sY-6,sX-4,sY-3,sX+5,sY-2,sX+9,sY-7,3.8,0xda476c);
  ellipse(sX+4*face,sY-2,2.4,2.6,0xffcb55);
  double hx=headX,hy=headY;
  for(int j=-1;j<=1;j+=2){
   double a=hx+j*10, b=hy-10;
   double tip=a+j*(3+3*sleep)+sin(time*2.1+j)*1.1-face*3*air;
   double ey=hy-21+5*sleep+1.1*sin(time*3+j);
   triangle(a-j*7,b+2,tip,ey,a+j*4,b+5,coat);
   triangle(a-j*3,b,tip,ey+4,a+j*2.6,b+1,0xda8291);
  }
  ellipse(hx,hy,15.4,13.2,coat);
  double look=face*.76+gaze*.22;
  double blink=max(sleep,max(sat(1-abs(time-blinkAt)/.134),max(sat(joy*3),.86*wash)));
  for(int j=-1;j<=1;j+=2){
   double a=hx+look*6+j*(6.35-abs(look)*1.3),b=hy+up*2;
   double radius=4.65-1.08*j*look;
   if(blink<.83){
    ellipse(a,b,radius,5.1*(1-blink),0xffcf78);
    ellipse(a+gaze*.7,b+up*.7,radius*.73,4.7*(1-blink),0x111225);
    ellipse(a+.85,b-2,1.1,1.1*(1-blink),cream);
   }else curve(a-3.3,b,a-2,b-2.8,a+2,b-2.8,a+3.3,b,1.5,cream);
   ellipse(hx+look*3+j*9,hy+5.1,1.85,.82,0xdb8096);
   for(int w=0;w<2;w++)curve(hx+j*11,hy+4+2*w,hx+j*13,hy+4+2*w,hx+j*17,hy+2+4*w,hx+j*19,hy+2+5*w,.69,0xb7afc9);
  }
  for(int j=-1;j<=1;j+=2)curve(hx+j*5-1,hy-8.6,hx+j*5,hy-9.2,hx+j*6,hy-9,hx+j*6.7,hy-8.8,.85,0xb7afc9);
  double nose=hx+look*7,lip=hy+4+up*2;
  triangle(nose-1.8,lip-1,nose+1.8,lip-1,nose,lip+1,0xf5a2a3);
  for(int j=-1;j<=1;j+=2)curve(nose,lip+1,nose+j*.2,lip+2.6,nose+j*2,lip+3,nose+j*2.8,lip+1.9,.86,cream);
  if(effects && game>.02){
   double r=6*game,ball=face*(51-6*play-2*sin(time*6)),by=-r-5*sin(pi*play);
   ellipse(ball,by,r,r,0xe34970);
   curve(ball-r*.82,by-r*.45,ball,by-r*.4,ball,by+r*.3,ball+r*.8,by+r*.4,.92,0xffc7ca);
   curve(ball-r*.8,by,ball,by,ball,by+r*.75,ball+r*.48,by+r*.75,.76,0xffc7ca);
  }
  if(effects && joy>0)for(int j=-1;j<=1;j++){
   double t=sat(1-joy/1.28+.09*j),r=4.5*sin(t*pi);
   double px=hx+13*j+sin(t*4)*4,py=hy-21-19*t-5*(1-abs(j));
   if(r>.1){
    ellipse(px-r*.44,py,r*.6,r*.57,0xff5779);ellipse(px+r*.44,py,r*.6,r*.57,0xff5779);
    triangle(px-r,py+.12*r,px+r,py+.12*r,px,py+r*1.27,0xff5779);
   }
  }
 }
}
