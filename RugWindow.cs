using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using H=System.IntPtr;

// The desktop rug is a shaped child beside the icon list. No global input
// hooks or file operations. The list itself owns every uncovered pixel.
sealed class RugWindow:Control {
 [DllImport("user32.dll")] static extern bool SetWindowPos(H h,H after,int x,int y,int w,int ht,int flags);
 [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(H h,uint key,byte alpha,uint flags);
 readonly H owner;
 readonly Rectangle area;
 readonly Action<int,int> moved;
 readonly Timer motion=new Timer{Interval=16};
 readonly System.Diagnostics.Stopwatch watch=new System.Diagnostics.Stopwatch();
 readonly Bitmap textile=new Bitmap(Carpet.BufferSide,Carpet.BufferSide);
 Carpet pattern;
 int style=-1;
 // box is the unfolded rug. frame follows the actual fabric independently.
 Rectangle box,original,frame,pixels,paintRect;
 internal Rectangle Footprint{get{return frame;}}
 Point press;
 bool dragging,folding,travelled;
 float fx=.134f,fy=.2f,tx=.134f,ty=.2f,startX,startY;
 public bool Frozen;
 public Rectangle Placement{get{return box;}}
 public bool Attached{get{return owner!=H.Zero&&IsHandleCreated&&Host.GetParent(Handle)==owner;}}
 public RugWindow(H parent,Rectangle bounds,Action<int,int> onMove){
  owner=parent;area=bounds;moved=onMove;
  SetStyle(ControlStyles.Selectable|ControlStyles.OptimizedDoubleBuffer,false);
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque,true);
  TabStop=false;
  motion.Tick+=delegate{
   float seconds=Math.Min(.065f,watch.ElapsedMilliseconds*.001f);watch.Restart();
   Advance(seconds);
  };
 }
 float vx,vy;
 static void Ease(ref float value,ref float speed,float goal,float dt,float frequency){
  float delta=value-goal,decay=(float)Math.Exp(-frequency*dt);
  float drift=(speed+frequency*delta)*dt;
  speed=(speed-frequency*drift)*decay;value=Limit(goal+(delta+drift)*decay);
 }
 internal void Advance(float seconds){
  if(Frozen)return;
  Ease(ref fx,ref vx,tx,seconds,dragging?44:17*foldSpeed);
  Ease(ref fy,ref vy,ty,seconds,dragging?44:17*foldSpeed);
  if(Math.Abs(tx-fx)+Math.Abs(ty-fy)<.0014f){fx=tx;fy=ty;vx=vy=0;motion.Stop();watch.Stop();}
  Redraw();
 }
 protected override CreateParams CreateParams{
  get{
   var c=base.CreateParams;
   if(owner!=H.Zero){c.Parent=owner;c.Style=0x44000000;c.ExStyle=0x08080080;}
   return c;
  }
 }
 float foldSpeed=1;
 public void Configure(DisplaySettings profiles,int slot,float speed=1){
  foldSpeed=speed;
  bool fresh=style!=profiles.RugStyle[slot];
  if(fresh){style=profiles.RugStyle[slot];pattern=new Carpet(style);}
  var r=Carpet.Fit(area,profiles.RugSize[slot],profiles.RugX[slot],profiles.RugY[slot]);
  bool resized=r.Size!=box.Size;
  if(fresh||resized){box=r;Redraw();}else if(box!=r)MoveBox(r);
 }
 void MoveBox(Rectangle r){
  box=r;
  LayoutFabric();
 }
 void LayoutFabric(){
  var draw=pattern.Destination(box,pixels);
  var r=Rectangle.Intersect(area,draw);
  if(r.IsEmpty)return;
  frame=r;
  paintRect=draw;paintRect.Offset(-r.X,-r.Y);
  using(var clip=pattern.Outline(box.Size))using(var tr=new Matrix()){
   tr.Translate(box.Left-r.Left,box.Top-r.Top);clip.Transform(tr);
   Region=new Region(clip);
  }
  if(owner==H.Zero){Bounds=r;Invalidate();return;}
  Point origin=Point.Empty;
  bool created=IsHandleCreated;
  H hwnd=Handle;
  if(!Attached||!Host.ClientToScreen(owner,ref origin)||
    (!created&&!SetLayeredWindowAttributes(hwnd,0,255,2))||
    !SetWindowPos(hwnd,H.Zero,r.Left-origin.X,r.Top-origin.Y,r.Width,r.Height,0x50)){
   if(!created)throw new NotSupportedException();
  }
  Invalidate();
 }
 void Redraw(){
  pattern.Set(new PointF((1-fx)*Carpet.W,(1-fy)*Carpet.H));
  pixels=pattern.TextureBounds();
  pattern.Paint(textile,pixels);
  LayoutFabric();
 }
 protected override void OnPaint(PaintEventArgs e){
  if(Region!=null)e.Graphics.SetClip(Region,CombineMode.Intersect);
  Carpet.Draw(e.Graphics,textile,pixels,paintRect);
 }
 static float Limit(float f){return Math.Min(1.76f,Math.Max(.002f,f));}
 internal void Aim(float x,float y){
  tx=Limit(x);ty=Limit(y);
  if(!motion.Enabled){watch.Restart();motion.Start();}
 }
 public void Unfold(){Aim(.134f,.2f);}
 bool Edge(Point p){
  float u=(p.X+frame.X-box.X)/(float)box.Width,v=(p.Y+frame.Y-box.Y)/(float)box.Height;
  return fx+fy>2.1f||pattern.BackAt(u*Carpet.W,v*Carpet.H)||(u>.72f&&v>.65f)||pattern.Distance(u*Carpet.W,v*Carpet.H)>-50||
    (Math.Abs(u-1+fx)<.12f&&Math.Abs(v-1+fy)<.14f);
 }
 protected override void WndProc(ref Message m){
  // Region changes can generate a second WM_MOUSEMOVE without a drag.
  if(m.Msg==0x200&&dragging&&((long)m.WParam&1)==0)return;
  if(m.Msg==0x21&&owner!=H.Zero){m.Result=(H)3;return;}
  base.WndProc(ref m);
 }
 protected override void OnMouseDown(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left||Frozen)return;
  press=PointToScreen(e.Location);original=box;
  folding=Edge(e.Location);dragging=true;travelled=false;
  startX=fx;startY=fy;
  Capture=true;
 }
 protected override void OnMouseMove(MouseEventArgs e){
  if(!dragging){Cursor=Frozen?Cursors.Default:Edge(e.Location)?Cursors.SizeNWSE:Cursors.SizeAll;return;}
  Point p=PointToScreen(e.Location);
  int dx=p.X-press.X,dy=p.Y-press.Y;
  if(Math.Abs(dx)+Math.Abs(dy)<4&&!travelled)return;
  travelled=true;
  if(folding){
   // Preserve the pointer-to-grip offset even when the window grows
   // upward or left. A drag never accelerates or snaps past the pointer.
   Aim(startX-dx/(float)box.Width,startY-dy/(float)box.Height);
  }else{
   var r=original;
   r.X=Math.Max(area.Left,Math.Min(area.Right-r.Width,r.X+dx));
   r.Y=Math.Max(area.Top,Math.Min(area.Bottom-r.Height,r.Y+dy));
   if(r!=box)MoveBox(r);
  }
 }
 protected override void OnMouseUp(MouseEventArgs e){
  if(e.Button!=MouseButtons.Left||!dragging)return;
  dragging=false;Capture=false;
  if(!folding){
   if(travelled)moved((int)Math.Round(10000.0*(box.Left-area.Left)/(area.Width-box.Width)),
                       (int)Math.Round(10000.0*(box.Top-area.Top)/(area.Height-box.Height)));
  }else if(!travelled){
   if(fx+fy>.65f)Unfold();else Aim(1.67f,1.67f);
  }else if(tx+ty<.31f)Unfold();
 }
 protected override void OnMouseCaptureChanged(EventArgs e){
  base.OnMouseCaptureChanged(e);
  if(dragging&&!Capture){dragging=false;if(!folding)MoveBox(original);}
 }
 protected override void Dispose(bool disposing){
  if(disposing&&!IsDisposed){motion.Dispose();textile.Dispose();}
  base.Dispose(disposing);
 }
}

sealed partial class Lagoon {
 readonly Chip[] weaves={new Chip(),new Chip(),new Chip()};
 readonly Dial rugSize=new Dial{Minimum=25,Maximum=95};
 readonly Label rugLabel=new Label();
 readonly Chip rugHome=new Chip();
 RugWindow previewRug;
 long saveRugAt;
 void RugControls(){
  for(int i=0;i<3;i++){
   int style=i;var b=weaves[i];
   Place(b,26+i*103,566,98,44);
   b.Click+=delegate{profiles.RugStyle[(int)selected]=style;EditRug();};
  }
  Place(rugHome,342,566,58,44);Place(rugSize,425,566,160,44);Place(rugLabel,587,566,118,44);
  rugSize.Changed=delegate{profiles.RugSize[(int)selected]=rugSize.Value;EditRug();};
  rugHome.Click+=delegate{
   int slot=(int)selected;profiles.RugX[slot]=profiles.RugY[slot]=5000;
   if(previewRug!=null)previewRug.Unfold();
   foreach(var s in surfaces)if((int)s.Plan.Role==slot&&s.Rug!=null)s.Rug.Unfold();
   EditRug();
  };
 }
 void RugLabels(){
  bool show=chosen==24;
  rugHome.Visible=rugLabel.Visible=rugSize.Visible=show;
  for(int i=0;i<3;i++){
   var b=weaves[i];b.Visible=show;
   b.Text=i==0?T("ترنج","Toranj"):i==1?T("نیلوفر","Lotus"):T("چهارباغ","Chaharbagh");
   b.Font=Font;b.Selected=profiles.RugStyle[(int)selected]==i;b.Invalidate();
  }
  if(!show)return;
  NameButton(rugHome,T("باز کردن و وسط گذاشتن فرش","Unfold and center"),Mark.Reset,true);
  rugSize.Value=profiles.RugSize[(int)selected];rugSize.Invalidate();
  rugSize.AccessibleName=rugLabel.Text=T("اندازه  ","Size  ")+rugSize.Value+"%";
 }
 void EditRug(){SyncRugs();RugLabels();saveRugAt=clock.ElapsedMilliseconds+320;}
 void StoreRug(){
  saveRugAt=0;
  try{profiles.Write(settingsFile);profileError=false;}
  catch(Exception e){System.Diagnostics.Debug.WriteLine(e);profileError=true;}
  LoginText();
 }
 RugWindow MakeRug(int slot,H owner,Rectangle area){
  return new RugWindow(owner,area,delegate(int x,int y){
   profiles.RugX[slot]=x;profiles.RugY[slot]=y;EditRug();
  });
 }
 void ClearPreviewRug(){if(previewRug!=null){previewRug.Dispose();previewRug=null;}}
 void SyncRugs(){
  if(chosen==24&&demo!=null){
   if(previewRug==null){
    previewRug=MakeRug((int)selected,H.Zero,art.ClientRectangle);
    art.Controls.Add(previewRug);
   }
   previewRug.Configure(profiles,(int)selected,options.Look.Fold*.01f);
  }else ClearPreviewRug();
  foreach(var s in surfaces){
   int slot=(int)s.Plan.Role;
   if(ThemeFor(s)!=24){s.ClearRug();continue;}
   if(s.Rug==null){
    var work=s.Plan.Role==DisplayRole.Span?s.Plan.Area:Screen.FromRectangle(s.Plan.Area).WorkingArea;
    s.Rug=MakeRug(slot,Host.def,work);
   }
   s.Rug.Configure(profiles,slot,LookFor(slot,24).Fold*.01f);
  }
 }
}
