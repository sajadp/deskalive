using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using H=System.IntPtr;

// Decide once at a safe landing, never in the middle of a stride. A seeded
// director lets the tests replay the same choices at different frame rates.
sealed class PetDirector {
 internal enum Activity { None, Patrol, Groom, Pounce, Doze, Tap, Climb }
 readonly Random random;
 internal Activity Action {get;private set;}
 internal int Count {get;private set;}
 int turns;
 float start,end,stay,travel,rate,clock,duration;
 bool reset=true;
 internal PetDirector(Random rng){random=rng;}
 float Between(float lo,float hi){return lo+(float)random.NextDouble()*(hi-lo);}
 internal void Reset(){reset=true;turns=0;}
 static float Constrain(float x,Rectangle area,float u){
  float margin=Math.Min(355*u,area.Width*.45f);
  return Math.Max(area.Left+margin,Math.Min(area.Right-margin,x));
 }
 void Pick(Rectangle area,Rectangle window,int side,float u,float x){
  var previous=Action;
  bool wall=!window.IsEmpty;
  Activity next;
  if(wall&&turns>=2)next=Activity.Climb;
  else do{next=(Activity)random.Next(1,wall?7:6);}while(next==previous);
  Action=next;Count++;turns=next==Activity.Climb?0:turns+1;
  clock=0;rate=Between(.94f,1.08f);start=end=Constrain(x,area,u);
  duration=Between(3.2f,5.1f);
  int direction=random.Next(2)==0?-1:1;
  if(start<area.Left+840*u)direction=1;
  if(start>area.Right-840*u)direction=-1;
  if(next==Activity.Patrol){
   end=Constrain(start+direction*Between(440,1000)*u,area,u);
   duration=Math.Max(2,Math.Abs(end-start)/(u*190));
  }else if(next==Activity.Pounce){
   end=Constrain(start+direction*Between(180,420)*u,area,u);
   duration=Between(2.4f,3.8f);
  }else if(next==Activity.Doze)duration=Between(4.5f,7.5f);
  else if(next==Activity.Climb){
   float edge=side==1?window.Left:window.Right;
   end=Constrain(edge-side*Between(265,420)*u,area,u);
   stay=Between(-.85f,3.4f);
   travel=Math.Max(2.4f,Math.Min(6.5f,Math.Abs(start-end)/(u*465)));
   duration=PetPose.TopTime(area,window,u)+3.6f+stay+1.6f+travel-3;
  }
 }
 internal PetPose Advance(Rectangle area,Rectangle window,int side,float u,float dt,float x){
  if(reset||clock>=duration||Action==Activity.Climb&&window.IsEmpty){
   Pick(area,window,side,u,x);reset=false;
  }
  clock=Math.Min(duration,clock+dt*rate);
  float q=clock/duration;
  var pose=new PetPose{X=start,Y=area.Bottom,Side=side};
  switch(Action){
   case Activity.Climb:{
    float t=clock<travel?clock*3/travel:clock-travel+3;
    pose=PetPose.At(area,window,side,t,u,start,end,stay);
    float ledge=t-PetPose.TopTime(area,window,u)-1.4f;
    if(ledge>0&&ledge<1)pose.Rig.Tap=(float)Math.Sin(ledge*Math.PI);
    break;
   }
   case Activity.Patrol:
    pose.X=start+(end-start)*PetPose.Ease(q);
    pose.Walk=(end-start)*6*q*(1-q)/(duration*u);
    break;
   case Activity.Groom:
    pose.Rig.Wash=PetPose.Ease(clock/.55f)*PetPose.Ease((duration-clock)/.65f)*(.83f+.17f*(float)Math.Cos(clock*6));
    break;
   case Activity.Doze:
    pose.Nap=PetPose.Ease(clock/1.1f)*PetPose.Ease((duration-clock)/.96f);
    break;
   case Activity.Tap:
    pose.Rig.Tap=PetPose.Ease(clock/.5f)*PetPose.Ease((duration-clock)/.55f)*(.5f-.5f*(float)Math.Cos(clock*5.2));
    break;
   case Activity.Pounce:{
    float f=Math.Max(0,Math.Min(1,(clock-.73f)/.58f));
    pose.X=start+(end-start)*PetPose.Ease(f);
    pose.Rig.Air=4*f*(1-f);pose.Rig.Lean=Math.Sign(end-start);
    pose.Y-=pose.Rig.Air*135*u;
    pose.Rig.Crouch=PetPose.Ease(clock/.62f)*(1-PetPose.Ease(f*4))+
     PetPose.Ease((f-.72f)/.28f)*PetPose.Ease((1.68f-clock)/.37f);
    break;
   }
  }
  return pose;
 }
}

sealed partial class PetWindow:Form {
 [StructLayout(LayoutKind.Sequential,Pack=1)]struct Blend{public byte op,flags,alpha,format;}
 [DllImport("user32.dll")]static extern bool UpdateLayeredWindow(H hwnd,H dest,ref Point at,ref Size size,H src,ref Point origin,int key,ref Blend blend,int flags);
 [DllImport("gdi32.dll")]static extern H CreateCompatibleDC(H dc);
 [DllImport("gdi32.dll")]static extern H SelectObject(H dc,H obj);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(H obj);
 [DllImport("gdi32.dll")]static extern bool DeleteDC(H dc);
 [DllImport("user32.dll")]static extern H GetForegroundWindow();
 [DllImport("user32.dll")]static extern bool SetWindowPos(H hwnd,H after,int x,int y,int w,int h,uint flags);
 [DllImport("user32.dll")]static extern bool ShowWindow(H hwnd,int command);
 void Conceal(){if(IsHandleCreated)ShowWindow(Handle,0);}
 [DllImport("user32.dll")]static extern bool GetWindowRect(H h,out NativeBox r);
 [StructLayout(LayoutKind.Sequential)]struct NativeBox{public int l,t,r,b;}
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x080800a0;return c;}}
 protected override void WndProc(ref Message m){
  if(m.Msg==0xff&&subscribed)MousePacket(m.LParam);
  if(m.Msg==0x84){m.Result=(H)(-1);return;}
  base.WndProc(ref m);
 }
 public PetWindow(){
  FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
  ShowInTaskbar=false;AutoScaleMode=AutoScaleMode.None;
 }
 Bitmap frame;
 Kitten kitten;
 float age,fall;
 readonly PetDirector director=new PetDirector(new Random());
 PetPose lastPose,landFrom;
 long last;
 H owner;
 Rectangle previous;
 int direction;
 public void Advance(long now){
  var hwnd=GetForegroundWindow();
  var screen=Screen.FromHandle(hwnd);
  var area=screen.WorkingArea;
  NativeBox bounds;
  if(hwnd!=Host.top&&hwnd!=Host.def&&hwnd!=Host.back&&GetWindowRect(hwnd,out bounds)&&
     Rectangle.FromLTRB(bounds.l,bounds.t,bounds.r,bounds.b).Contains(screen.Bounds)){Conceal();last=0;return;}
  int d=Math.Min(340,Math.Max(152,(int)(area.Height*.19)));
  if(frame==null||frame.Width!=d){
   Free();frame=new Bitmap(d,d,PixelFormat.Format32bppPArgb);kitten=new Kitten(frame.Size);
  }
  Rectangle r;H h=WindowEdges.Foreground(out r);
  int side=r.Left-area.Left>area.Right-r.Right?1:-1;
  if(h==Host.top||h==Host.back||h==Host.def||h==H.Zero||r.Top<area.Top+d*.68||r.Height<d*.65||
     r.Width<d*.72||r.Bottom>area.Bottom+6||Math.Max(r.Left-area.Left,area.Right-r.Right)<d*.60||
     r.Left<area.Left||r.Right>area.Right){h=H.Zero;r=Rectangle.Empty;side=1;}
  if(h==owner&&h!=H.Zero&&direction!=0&&(direction==1?r.Left-area.Left:area.Right-r.Right)>d*.6f)side=direction;
  if(h!=owner||side!=direction||last==0){
   if(last!=0&&lastPose.Y<area.Bottom-d*.1f&&area.Contains((int)lastPose.X,(int)lastPose.Y)){
    landFrom=lastPose;fall=1;
   }
   director.Reset();owner=h;direction=side;
  }
  if(!previous.IsEmpty&&!r.IsEmpty&&Math.Abs(previous.Height-r.Height)>d*.25f)director.Reset();
  previous=r;
  float dt=Math.Min(.15f,(now-last)/1000f);
  float startX=last==0?area.Left+area.Width*.68f:lastPose.X;
  age+=dt;last=now;
  float u=d/800f;
  var p=director.Advance(area,r,side,u,fall>0?0:dt,startX);
  if(fall>0){
   fall=Math.Max(0,fall-dt*1.65f);
   float f=1-fall;
   p.X=landFrom.X+(p.X-landFrom.X)*PetPose.Ease(f);
   p.Y=landFrom.Y+(area.Bottom-landFrom.Y)*f*f;
   p.Grip=landFrom.Grip*fall;p.Walk=0;
  }
  lastPose=p;
  var mouse=Cursor.Position;
  kitten.Rig=p.Rig;
  kitten.Companion(frame,age,p.Nap,p.Grip,side,p.Walk,new PointF((mouse.X-p.X)/d,(mouse.Y-p.Y+d*.4f)/d));
  var at=new Point((int)(p.X-d*.5f),(int)(p.Y-d*.82f-u*p.GroundOffset));
  Present(at);
 }
 void Present(Point at){
  var size=frame.Size;var origin=Point.Empty;
  var blend=new Blend{alpha=255,format=1};
  var bitmap=frame.GetHbitmap(Color.FromArgb(0));
  var dc=CreateCompatibleDC(H.Zero);var old=SelectObject(dc,bitmap);
  try{
   var window=Handle;
   if(!UpdateLayeredWindow(window,H.Zero,ref at,ref size,dc,ref origin,0,ref blend,2))Conceal();
   else if(!Host.IsWindowVisible(window))SetWindowPos(window,(H)(-1),0,0,0,0,0x53);
  }finally{SelectObject(dc,old);DeleteObject(bitmap);DeleteDC(dc);}
 }
 void Free(){if(frame!=null){if(kitten!=null)kitten.Dispose();frame.Dispose();frame=null;}}
 protected override void Dispose(bool disposing){if(disposing){Free();if(painter!=null)painter.Dispose();}base.Dispose(disposing);}
}
sealed partial class Lagoon {
 PetWindow pet;
 long nextPet;
 readonly Timer petClock=new Timer{Interval=32};
 void InitPet(){
  petClock.Tick+=delegate{AnimatePet(clock.ElapsedMilliseconds);};
 }
 void StopPet(){petClock.Stop();if(pet!=null){pet.Dispose();pet=null;}}
 void AnimatePet(long now){
  if(!active||paused||locked||sleep||saver||recover||book==null||!book.Companion||loadGuard.Critical){StopPet();return;}
  if(!petClock.Enabled)petClock.Start();
  petClock.Interval=Throttle?55:32;
  if(now<nextPet)return;
  nextPet=now+18;
  if(pet==null)pet=new PetWindow();
  try{pet.Advance(now);}
  catch(System.ComponentModel.Win32Exception){StopPet();nextPet=now+5000;}
  catch(System.Runtime.InteropServices.ExternalException){StopPet();nextPet=now+5000;}
 }
}
