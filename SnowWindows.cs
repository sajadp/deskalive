using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using H=System.IntPtr;

// Only rectangles and ephemeral handles of visible top-level windows. No
// titles, processes, screen contents, window hooks or input capture.
static class WindowEdges {
 [StructLayout(LayoutKind.Sequential)] struct Bounds {public int L,T,R,B;}
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(H h,int key,out Bounds rect,int size);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(H h,int key,out int state,int size);
 [DllImport("user32.dll")] static extern bool IsIconic(H h);
 [DllImport("user32.dll")] static extern bool IsZoomed(H h);
 [DllImport("user32.dll")] static extern H GetForegroundWindow();
 [DllImport("user32.dll")] static extern H GetAncestor(H h,int flag);
 [DllImport("user32.dll")] static extern bool GetWindowRect(H h,out Bounds rect);
 public static H RootAt(Point p){return GetAncestor(Host.WindowFromPoint(p),2);}
 public static H Foreground(out Rectangle r){
  H current=GetForegroundWindow();r=Rectangle.Empty;
  return current!=H.Zero&&VisibleFrame(current,out r)?current:H.Zero;
 }
 internal static bool VisibleFrame(H h,out Rectangle frame){
  frame=Rectangle.Empty;
  if(!Host.IsWindowVisible(h)||IsIconic(h)||IsZoomed(h)||(Host.Style(h,-20)&0x08000080)!=0)return false;
  int cloaked;Bounds b;
  if(DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0)return false;
  if(DwmGetWindowAttribute(h,9,out b,16)!=0&&!GetWindowRect(h,out b))return false;
  frame=Rectangle.FromLTRB(b.L,b.T,b.R,b.B);
  return frame.Width>=110&&frame.Height>=60;
 }
 public static List<Lip> Scan(Rectangle area){
  var edges=new List<Lip>(5);
  int key=-1;
  foreach(var s in Screen.AllScreens){
   var r=Rectangle.Intersect(s.Bounds,area);
   if(r.Width==0||r.Height==0)continue;
   edges.Add(new Lip(key--,r.Left-area.Left,r.Right-area.Left,Math.Min(r.Bottom,s.WorkingArea.Bottom)-area.Top,true));
  }
  Host.EnumWindows(delegate(H h,H unused){
   if(h==Host.back||h==Host.top||h==Host.def)return true;
   Rectangle r;
   if(!VisibleFrame(h,out r)||r.Top<=area.Top+10||r.Top>=area.Bottom)return true;
   int l=Math.Max(r.Left,area.Left),right=Math.Min(r.Right,area.Right);
   if(right-l<96)return true;
   // Skip fully occluded and hidden desktop windows. The real windows
   // themselves clip partial overlaps as these shelves live on the wallpaper.
   for(int j=1;j<=5;j++){
    int x=l+(right-l)*j/6;
    if(RootAt(new Point(x,r.Top+8))!=h||Host.WindowFromPoint(new Point(x,r.Top-7))!=Host.list)continue;
    edges.Add(new Lip(h.ToInt64(),l-area.Left,right-area.Left,r.Top-area.Top));break;
   }
   return edges.Count<5;
  },H.Zero);
  return edges;
 }
}

// A tiny click-through surface exists only during a brush gesture, for the
// falling crumbs in front of the window. Never activate or intercept input.
sealed class PowderWindow:Form {
 Snow snow;long key;Point offset;int factor;
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x080800a0;return c;}}
 public PowderWindow(){
  FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;
  BackColor=TransparencyKey=Color.Fuchsia;DoubleBuffered=true;TopMost=true;
 }
 public void Display(Snow s,long owner,Rectangle r,Point location,int scale){
  snow=s;key=owner;offset=r.Location;factor=scale;
  Bounds=new Rectangle(location.X+r.Left*scale,location.Y+r.Top*scale,r.Width*scale,r.Height*scale);
  if(!Visible)Show();Invalidate();
 }
 public void Clear(){if(Visible)Hide();snow=null;}
 protected override void OnPaint(PaintEventArgs e){
  if(snow==null)return;
  e.Graphics.ScaleTransform(factor,factor);e.Graphics.TranslateTransform(-offset.X,-offset.Y);snow.Powder(e.Graphics,key);
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==0x84){m.Result=new H(-1);return;}base.WndProc(ref m);
 }
}
sealed partial class Lagoon {
 long nextEdges,movingUntil;
 H activeEdge;
 Rectangle lastEdge;
 PowderWindow powder;
 bool sampleVisible=true;
 Point sampleShift,startDrag,originalShift;bool draggingSample,movedSample;
 Rectangle SampleBounds{get{return new Rectangle(U(79)+sampleShift.X,U(204)+sampleShift.Y,U(253),U(125));}}
 void DragSample(Point p){
  if(!draggingSample||demo==null)return;
  int dx=p.X-startDrag.X,dy=p.Y-startDrag.Y;
  if(!movedSample&&Math.Abs(dx)+Math.Abs(dy)<U(4))return;
  movedSample=true;
  sampleShift=new Point(Math.Min(U(340),Math.Max(-U(72),originalShift.X+dx)),Math.Min(U(42),Math.Max(-U(127),originalShift.Y+dy)));
  previewLayer=null;PreparePreviewSnow(p);art.Invalidate();
 }
 void HidePowder(){if(powder!=null)powder.Clear();}
 void DisposeSnowUi(){if(powder!=null)powder.Dispose();hints.Dispose();}
 void UpdateLedges(long now,Point mouse){
  if(testMode)return;
  bool needed=false;
  foreach(var surface in surfaces)if(surface.Exposed&&surface.Scene.SnowEnabled){needed=true;break;}
  if(!needed)return;
  Rectangle frame;H fg=WindowEdges.Foreground(out frame);
  bool scanNow=now>=nextEdges||activeEdge!=fg;
  if(activeEdge==fg&&frame!=lastEdge)movingUntil=now+850;
  activeEdge=fg;lastEdge=frame;
  if(scanNow)nextEdges=now+(Throttle?620:430);
  foreach(var surface in surfaces){
   var s=surface.Scene;
   if(!surface.Exposed||!s.SnowEnabled)continue;
   bool fresh=s.Winter==null;
   var snow=s.SnowLayer();var area=surface.Plan.Area;
   if(scanNow||fresh||surface.Ledges==null){
    var edges=WindowEdges.Scan(area);int z=surface.Plan.Factor;
    if(z>1)for(int i=0;i<edges.Count;i++){
     var e=edges[i];edges[i]=new Lip(e.Key,e.Left/z,(e.Right+z-1)/z,e.Y/z,e.Floor);
    }
    surface.Ledges=edges;snow.Sync(edges);
   }else if(now<movingUntil&&fg!=H.Zero){
    // Follow the foreground frame at render cadence without querying all
    // other windows for each step of a drag.
    int z=surface.Plan.Factor;var edges=surface.Ledges;
    for(int i=0;i<edges.Count;i++)if(edges[i].Key==fg.ToInt64()){
     int l=Math.Max(frame.Left,area.Left),r=Math.Min(frame.Right,area.Right);
     if(r-l>=96&&frame.Top>area.Top+10&&frame.Top<area.Bottom){
      edges[i]=new Lip(fg.ToInt64(),(l-area.Left)/z,(r-area.Left+z-1)/z,(frame.Top-area.Top)/z);
      snow.Sync(edges);
     }else nextEdges=0;
     break;
    }
   }
   snow.Interactive=area.Contains(mouse)&&Host.WindowFromPoint(mouse)==Host.list&&GetAsyncKeyState(1)>=0;
  }
 }
 void ShowPowder(){
  if(!testMode)foreach(var s in surfaces)if(s.Exposed&&s.Scene.Winter!=null){
   long owner;var box=s.Scene.Winter.Spill(out owner);
   if(box.IsEmpty)continue;
   H h=new H(owner);Rectangle win;
   if(!WindowEdges.VisibleFrame(h,out win))continue;
   win.Offset(-s.Plan.Area.Left,-s.Plan.Area.Top);
   int factor=s.Plan.Factor;
   win=new Rectangle(win.X/factor,win.Y/factor,win.Width/factor,win.Height/factor);
   if(Math.Abs(win.Top-box.Top)>4)continue;
   box.Intersect(win);
   if(box.Width<1||box.Height<1)continue;
   var at=new Point(s.Plan.Area.Left+(box.Left+box.Width/2)*factor,s.Plan.Area.Top+box.Top*factor+4);
   if(WindowEdges.RootAt(at)!=h)continue;
   if(powder==null)powder=new PowderWindow();
   powder.Display(s.Scene.Winter,owner,box,s.Plan.Area.Location,factor);return;
  }
  HidePowder();
 }
 Snow previewLayer;bool hadSample;
 void PreparePreviewSnow(Point p){
  if(demo==null||!demo.SnowEnabled)return;
  var snow=demo.SnowLayer();
  if(snow!=previewLayer||hadSample!=sampleVisible){
   var r=SampleBounds;
   var edges=new List<Lip>{new Lip(-1,0,art.Width,art.Height-1,true)};
   if(sampleVisible)edges.Add(new Lip(1,r.Left,r.Right,r.Top));
   snow.Sync(edges);previewLayer=snow;hadSample=sampleVisible;
  }
  snow.Interactive=art.ClientRectangle.Contains(p)&&(!sampleVisible||!SampleBounds.Contains(p));
 }
 void SnowClick(MouseEventArgs e){
  if(demo==null||!demo.SnowEnabled||e.Button!=MouseButtons.Left)return;
  if(sampleVisible&&SampleBounds.Contains(e.Location)){
   startDrag=e.Location;originalShift=sampleShift;draggingSample=true;movedSample=false;return;
  }
  PreparePreviewSnow(e.Location);
  demo.Winter.Pressed=true;demo.Tick(e.Location,.016f);art.Invalidate();
 }
 void ReleaseSnow(){
  if(draggingSample){draggingSample=false;if(!movedSample)ToggleSample();return;}
  if(demo==null||demo.Winter==null||!demo.Winter.Pressed)return;
  demo.Winter.Pressed=false;demo.Winter.Released=true;
 }
 void ToggleSample(){
  sampleVisible=!sampleVisible;PreparePreviewSnow(new Point(-1,-1));Labels();art.Invalidate();
 }
 void PaintTestWindow(Graphics g){
  if(!sampleVisible||demo==null||demo.Winter==null)return;
  var state=g.Save();var r=SampleBounds;
  using(var path=Studio.Round(r,U(9))){
   g.SetClip(path);
   using(var fill=new LinearGradientBrush(r,Color.FromArgb(32,44,66),Color.FromArgb(9,15,28),50))g.FillPath(fill,path);
   using(var edge=new Pen(Color.FromArgb(98,133,173),unit))g.DrawPath(edge,path);
   using(var thin=new Pen(Color.FromArgb(144,164,188),1.25f*unit)){
    g.DrawLine(thin,r.Right-U(73),r.Y+U(14),r.Right-U(64),r.Y+U(14));
    g.DrawRectangle(thin,r.Right-U(47),r.Y+U(10),U(8),U(8));
    g.DrawLine(thin,r.Right-U(21),r.Y+U(10),r.Right-U(13),r.Y+U(18));
    g.DrawLine(thin,r.Right-U(13),r.Y+U(10),r.Right-U(21),r.Y+U(18));
   }
   using(var f=new Font("Segoe UI Light",U(36),GraphicsUnit.Pixel))
    TextRenderer.DrawText(g,DateTime.Now.ToString("HH:mm"),f,new Rectangle(r.X,r.Y+U(20),r.Width,U(67)),Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);
   TextRenderer.DrawText(g,T("بکش یا با کلیک جمع کن","Drag or click to minimize"),Font,new Rectangle(r.X,r.Y+U(82),r.Width,U(26)),Color.FromArgb(191,207,227),TextFormatFlags.HorizontalCenter);
   demo.Winter.Powder(g,1);
  }
  g.Restore(state);
 }
}
