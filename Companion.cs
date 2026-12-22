using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using H=System.IntPtr;

sealed class PetWindow:Form {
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
  if(h!=owner||side!=direction||last==0){
   if(last!=0&&lastPose.Y<area.Bottom-d*.1f&&area.Contains((int)lastPose.X,(int)lastPose.Y)){
    landFrom=lastPose;fall=1;
   }
   age=0;owner=h;direction=side;
  }
  if(!previous.IsEmpty&&!r.IsEmpty&&previous!=r&&age<3)age=0;
  previous=r;
  float dt=Math.Min(.15f,(now-last)/1000f);
  age=(age+dt)%46;last=now;
  float u=d/800f;
  var p=PetPose.At(area,r,side,age,u);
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
 void Free(){if(frame!=null){kitten.Dispose();frame.Dispose();frame=null;}}
 protected override void Dispose(bool disposing){if(disposing)Free();base.Dispose(disposing);}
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
