using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using H=System.IntPtr;

// One drag transaction in local canvas pixels, shared by preview and desktop.
// Store the resting centre as a fraction of this display, never virtual pixels.
sealed class PortraitDrag {
 Gaze actor;
 WorldPreset look;
 Point press,initial;
 PointF origin;
 Size size;
 public bool Active {get{return actor!=null;}}
 public bool Start(Scene scene,Point local){
  if(scene==null||!Worlds.Cast(scene.ThemeId)||!scene.Portrait.Contains(local))return false;
  Finish(false);
  actor=scene.Portrait;look=actor.Look;
  if(look==null){actor=null;return false;}
  // Pick up where the body is now. Its feet may be a stride away from home.
  var grip=actor.Grip;
  origin=new PointF(grip.X+grip.Width/2,grip.Y+grip.Height/2);
  press=local;initial=new Point(look.AnchorX,look.AnchorY);size=scene.Frame.Size;
  return true;
 }
 public void Move(Point local){
  if(!Active||look.Theme==13||actor.Look!=look)return;
  if(!actor.Held&&Math.Abs(local.X-press.X)+Math.Abs(local.Y-press.Y)<4)return;
  actor.Held=true;
  var p=actor.CaptureAnchor(press,local,origin,size);
  look.AnchorX=p.X;look.AnchorY=p.Y;
 }
 public bool Finish(bool commit){
  if(!Active)return false;
  bool moved=actor.Held;
  if(!commit){look.AnchorX=initial.X;look.AnchorY=initial.Y;}
  else if(moved)actor.Land();
  else actor.Tap();
  actor.Held=false;actor=null;look=null;
  return moved&&commit;
 }
}

// The small input region is an Explorer child just like the rug. It never
// covers application windows or the transparent margins of the wallpaper.
sealed class PortraitGrip:Control {
 [DllImport("user32.dll")] static extern bool SetWindowPos(H h,H after,int x,int y,int w,int ht,int flags);
 [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(H h,uint key,byte alpha,uint flags);
 readonly H parent;
 readonly DisplaySurface surface;
 readonly Action save;
 readonly PortraitDrag gesture=new PortraitDrag();
 Rectangle placed;
 protected override CreateParams CreateParams{
  get{var p=base.CreateParams;p.Parent=parent;p.Style=0x44000000;p.ExStyle=0x08080080;return p;}
 }
 public PortraitGrip(DisplaySurface target,Action commit){
  parent=Host.def;surface=target;save=commit;
  SetStyle(ControlStyles.Selectable,false);TabStop=false;
  Cursor=target.Scene.ThemeId==13?Cursors.Hand:Cursors.SizeAll;
 }
 public void Sync(){
  if(gesture.Active)return;
  var plan=surface.Plan;var r=surface.Scene.Portrait.Grip;
  var box=Rectangle.Round(new RectangleF(plan.Area.X+r.X*plan.Factor,plan.Area.Y+r.Y*plan.Factor,r.Width*plan.Factor,r.Height*plan.Factor));
  if(box.Width<1||box.Height<1||box==placed)return;
  if(box.Size!=placed.Size)using(var path=new GraphicsPath()){
   path.AddEllipse(0,0,box.Width,box.Height);
   Region=new Region(path);
  }
  var origin=Point.Empty;
  bool fresh=!IsHandleCreated;
  var h=Handle;
  if(Host.GetParent(h)!=parent||!Host.ClientToScreen(parent,ref origin)||
     fresh&&!SetLayeredWindowAttributes(h,0,1,2)||!SetWindowPos(h,H.Zero,box.X-origin.X,box.Y-origin.Y,box.Width,box.Height,0x50)){
   Hide();return;
  }
  placed=box;
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x21){m.Result=(H)3;return;}
  base.WndProc(ref m);
 }
 Point Local(MouseEventArgs e){return surface.Plan.Local(PointToScreen(e.Location));}
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button==MouseButtons.Left&&gesture.Start(surface.Scene,Local(e)))Capture=true;
 }
 protected override void OnMouseMove(MouseEventArgs e){if(gesture.Active)gesture.Move(Local(e));}
 protected override void OnMouseUp(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left)return;
  gesture.Move(Local(e));bool changed=gesture.Finish(true);Capture=false;if(changed)save();
 }
 protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)gesture.Finish(false);base.OnMouseCaptureChanged(e);}
 protected override void Dispose(bool disposing){if(disposing)gesture.Finish(false);base.Dispose(disposing);}
}
