using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using H=System.IntPtr;

[ComImport,Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Provider { void QueryService(ref Guid service,ref Guid iid,[MarshalAs(UnmanagedType.Interface)] out Browser b); }
[ComImport,Guid("000214E2-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Browser {
 void W(); void Help(); void M1(); void M2(); void M3(); void M4(); void M5(); void M6(); void M7(); void M8(); void M9(); void M10();
 void QueryActiveShellView([MarshalAs(UnmanagedType.IUnknown)] out object view);
}
[ComImport,Guid("cde725b0-ccc9-4519-917e-325d72fab4ce"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface Folder {
 void Mode(); void SetMode(); void GetFolder();
 void Item(int index,out H pidl); void ItemCount(uint flags,out int count);
 void Items(); void Mark(); void Focus();
 void GetItemPosition(H pidl,out Point pt);
 [PreserveSig]int GetSpacing(out Point pt);
 void DefaultSpacing();
 [PreserveSig]int GetAutoArrange();
}
class Shell:IDisposable {
 object windows,desktop,view; Browser browser; public Folder folder;
 public Shell(){
  windows=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));
  object loc=0,root=0; int hwnd;
  desktop=((dynamic)windows).FindWindowSW(ref loc,ref root,8,out hwnd,1);
  Guid sid=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"),iid=typeof(Browser).GUID;
  ((Provider)desktop).QueryService(ref sid,ref iid,out browser);
  browser.QueryActiveShellView(out view); folder=(Folder)view;
 }
 public List<Point> Read(){
  int n;folder.ItemCount(2,out n); if(n<0||n>600)throw new NotSupportedException();
  List<Point> list=new List<Point>(n);
  for(int i=0;i<n;i++){
   H id;folder.Item(i,out id);
   try {Point p;folder.GetItemPosition(id,out p);list.Add(p);}
   finally{Marshal.FreeCoTaskMem(id);}
  }
  return list;
 }
 public void Dispose(){foreach(object o in new object[]{view,browser,desktop,windows}) if(o!=null)Marshal.ReleaseComObject(o);}
}
static class Host {
 public delegate bool Each(H h,H l);
 [DllImport("user32.dll")] public static extern bool EnumWindows(Each f,H l);
 [DllImport("user32.dll")] public static extern H FindWindowEx(H h,H after,string cls,string title);
 [DllImport("user32.dll")] public static extern H GetParent(H h);
 [DllImport("user32.dll")] public static extern bool IsWindowVisible(H h);
 [DllImport("user32.dll")] public static extern bool IsWindow(H h);
 [DllImport("user32.dll")] public static extern H WindowFromPoint(Point pt);
 [DllImport("user32.dll")] public static extern bool ClientToScreen(H h,ref Point p);
 [DllImport("user32.dll")] public static extern bool GetClientRect(H h,out Rectangle rect);
 [DllImport("user32.dll")] public static extern H SendMessageTimeout(H h,int msg,H w,H l,int flags,int ms,out H result);
 [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(H ctx);
 [DllImport("user32.dll")] public static extern uint GetDpiForWindow(H h);
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")] public static extern int Style(H h,int index);
 [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(H h,out uint pid);
 public static H top,def,list,back;
 public static bool raised;
 [DllImport("user32.dll")] public static extern H GetForegroundWindow();
 public static bool Valid(Rectangle desktop,bool requireVisible=true){
  Rectangle rc;Point origin=Point.Empty;
  if(back==H.Zero||requireVisible&&!IsWindowVisible(back)||!IsWindow(list)||!GetClientRect(back,out rc)||rc.Size!=desktop.Size||!ClientToScreen(back,ref origin)||origin!=desktop.Location)return false;
  uint pid,other;
  GetWindowThreadProcessId(list,out pid);GetWindowThreadProcessId(back,out other);
  return pid!=0&&pid==other&&GetParent(def)==top&&GetParent(list)==def;
 }
 public static H Find(bool create){
  H prog=FindWindowEx(H.Zero,H.Zero,"Progman",null),r;
  if(create&&prog!=H.Zero)SendMessageTimeout(prog,0x52c,(H)13,(H)1,2,900,out r);
  top=def=list=back=H.Zero;
  EnumWindows(delegate(H h,H l){
   H d=FindWindowEx(h,H.Zero,"SHELLDLL_DefView",null);
   if(d==H.Zero)return true;
   H v=FindWindowEx(d,H.Zero,"SysListView32",null);
   if(v==H.Zero)return true;
   top=h;def=d;list=v;
   back=FindWindowEx(H.Zero,h,"WorkerW",null);
   return false;
  },H.Zero);
  raised=false;
  if(top==prog&&prog!=H.Zero&&(Style(prog,-20)&0x200000)!=0&&FindWindowEx(prog,H.Zero,"WorkerW",null)!=H.Zero){
   back=prog;raised=true;
  }
  return back;
 }
}
class Layer:Form {
 H owner;
 readonly Size output;
 public int Factor=1;
 public Layer(H parent,Size size){owner=parent;output=size;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(Point.Empty,size);BackColor=Color.FromArgb(8,27,51);}
 protected override CreateParams CreateParams {get{var c=base.CreateParams;c.ExStyle=0x080000a0;return c;}}
 [DllImport("user32.dll")] static extern H SetParent(H h,H p);
 [DllImport("user32.dll",EntryPoint="SetWindowLongW")] static extern int SetStyle(H h,int i,int value);
 [DllImport("user32.dll")] static extern bool SetWindowPos(H h,H after,int x,int y,int w,int ht,int flags);
 [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(H h,uint key,byte alpha,uint flags);
 public void Attach(int x,int y){
  H h=Handle;
  SetStyle(h,-16,0x44000000);
  SetParent(h,owner);
  if(owner==H.Zero||Host.GetParent(h)!=owner)throw new NotSupportedException();
  // On raised desktops Progman has no GDI backing surface. Give our child
  // its own opaque layered surface below DefView and above WorkerW.
  if(Host.raised){
   const int WS_EX_LAYERED=0x80000;
   SetStyle(h,-20,Host.Style(h,-20)|WS_EX_LAYERED);
   if(!SetLayeredWindowAttributes(h,0,255,2))throw new NotSupportedException();
  }
  if(!SetWindowPos(h,Host.raised?Host.def:H.Zero,x,y,output.Width,output.Height,0x70)||!Host.IsWindowVisible(h))throw new NotSupportedException();
  Rectangle client;
  if(!Host.GetClientRect(h,out client)||client.Size!=output)throw new NotSupportedException();
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 public Bitmap Frame;
 public Scene SkyScene;
 SkyPresenter presenter;
 void ReleaseSky(){
  if(presenter!=null){presenter.Dispose();presenter=null;}
 }
 protected override void OnHandleDestroyed(EventArgs e){ReleaseSky();base.OnHandleDestroyed(e);}
 [DllImport("gdi32.dll")]static extern int StretchDIBits(H dc,int x,int y,int width,int height,int sx,int sy,int sw,int sh,H pixels,ref DibInfo info,uint usage,uint rop);
 [DllImport("gdi32.dll")]static extern int SetStretchBltMode(H dc,int mode);
 unsafe bool CopySky(H dc,Bitmap sky){
  var box=new Rectangle(Point.Empty,sky.Size);
  var bits=sky.LockBits(box,System.Drawing.Imaging.ImageLockMode.ReadOnly,sky.PixelFormat);
  try{
   if(bits.Stride!=4*box.Width)return false;
   var info=new DibInfo{Size=40,Planes=1,Bits=32,Width=box.Width,Height=-box.Height};
   int previous=SetStretchBltMode(dc,3);
   try{return StretchDIBits(dc,0,0,output.Width,output.Height,0,0,box.Width,box.Height,bits.Scan0,ref info,0,0xCC0020)>0;}
   finally{if(previous!=0)SetStretchBltMode(dc,previous);}
  }finally{sky.UnlockBits(bits);}
 }
 internal void Copy(Graphics g,Rectangle r){
  var sky=SkyScene==null?null:SkyScene.SkyFrame;
  if(sky!=null){
   H dc=g.GetHdc();try{if(CopySky(dc,sky))return;}finally{g.ReleaseHdc(dc);}
   g.DrawImage(sky,new Rectangle(Point.Empty,output));return;
  }
  g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
  if(Factor==1){g.DrawImage(Frame,r,r,GraphicsUnit.Pixel);return;}
  g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
  g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
  g.DrawImage(Frame,new Rectangle(r.X*Factor,r.Y*Factor,r.Width*Factor,r.Height*Factor),r,GraphicsUnit.Pixel);
 }
 // Let WinForms use BeginPaint/EndPaint and the actual invalid region.
 // Capture requests from the shell are rendered to the supplied DC.
 protected override void OnPaintBackground(PaintEventArgs e){if(Frame==null)base.OnPaintBackground(e);}
 protected override void OnPaint(PaintEventArgs e){
  if(Frame!=null)Copy(e.Graphics,new Rectangle(Point.Empty,Frame.Size));
 }
 [DllImport("user32.dll")] static extern H GetDC(H hwnd);
 [DllImport("user32.dll")] static extern int ReleaseDC(H hwnd,H dc);
 [StructLayout(LayoutKind.Sequential)]
 struct DibInfo {
  public uint Size;
  public int Width,Height;
  public ushort Planes,Bits;
  public uint Compression,Bytes;
  public int XResolution,YResolution;
  public uint Used,Important;
 }
 [DllImport("gdi32.dll")]
 static extern unsafe int SetDIBitsToDevice(H dc,int x,int y,int w,int h,int sx,int sy,int start,int rows,int* bits,ref DibInfo info,int colors);
 Rectangle[] snowAreas;
 int[] scratch;
 // The snow frame is opaque. Copy only the merged dirty strips to the
 // desktop, without hundreds of GDI+ image conversions per update.
 public unsafe void BlitSnow(Snow snow){
  if(Frame==null||!IsHandleCreated||snow.Changed==0)return;
  if(snowAreas==null)snowAreas=new Rectangle[snow.Damage.Length];
  int count=snow.Coalesce(snowAreas);
  if(Factor!=1||Host.raised){BlitShore(snowAreas,count);return;}
  if(scratch==null)scratch=new int[65536];
  var hwnd=Handle;var dc=GetDC(hwnd);
  if(dc==H.Zero){BlitShore(snowAreas,count);return;}
  try{
   var info=new DibInfo{Size=40,Planes=1,Bits=32};
   var src=Frame.LockBits(new Rectangle(Point.Empty,Frame.Size),System.Drawing.Imaging.ImageLockMode.ReadOnly,Frame.PixelFormat);
   try{
    fixed(int* buffer=scratch)for(int i=0;i<count;i++){
     var r=snowAreas[i];
     if(r.Width<1||r.Height<1||r.Left<0||r.Top<0||r.Right>src.Width||r.Bottom>src.Height||r.Width>scratch.Length)continue;
     int step=scratch.Length/r.Width;
     for(int y=r.Top;y<r.Bottom;y+=step){
      int rows=Math.Min(step,r.Bottom-y);int* dst=buffer;
      for(int v=0;v<rows;v++){
       int* p=(int*)((byte*)src.Scan0+(y+v)*src.Stride)+r.Left;
       for(int j=0;j<r.Width;j++)*dst++=*p++;
      }
      info.Width=r.Width;info.Height=-rows;
      SetDIBitsToDevice(dc,r.Left,y,r.Width,rows,0,0,0,rows,buffer,ref info,0);
     }
    }
   }finally{Frame.UnlockBits(src);}
  }finally{ReleaseDC(hwnd,dc);}
 }
 public void BlitShore(Rectangle[] areas,int count=-1){
  if(Frame==null||!IsHandleCreated)return;
  using(Graphics g=Graphics.FromHwnd(Handle))for(int i=0;i<(count<0?areas.Length:count);i++){
   var box=areas[i];
   var r=Rectangle.Intersect(box,new Rectangle(Point.Empty,Frame.Size));
   if(r.Width>0&&r.Height>0)Copy(g,r);
  }
 }
 public void Blit(Rectangle r){
  if(Frame==null||r.IsEmpty||!IsHandleCreated)return;
  var sky=SkyScene==null?null:SkyScene.SkyFrame;
  if(sky!=null){
   if(!Host.raised&&Factor==1&&(long)output.Width*output.Height<=8294400&&!SkyScene.SuppressEffects){
    if(presenter==null)presenter=new SkyPresenter();
    if(presenter.Show(Handle,output,sky))return;
   }else ReleaseSky();
   var dc=GetDC(Handle);
   if(dc!=H.Zero)try{if(CopySky(dc,sky))return;}finally{ReleaseDC(Handle,dc);}
  }else ReleaseSky();
  using(Graphics g=Graphics.FromHwnd(Handle))Copy(g,r);
 }
 protected override void WndProc(ref Message m){
  if((m.Msg==0x318||m.Msg==0x317)&&Frame!=null&&m.WParam!=H.Zero){
   using(var g=Graphics.FromHdc(m.WParam))Copy(g,new Rectangle(Point.Empty,Frame.Size));
   m.Result=(H)1;return;
  }
  if((m.Msg==0x31e||m.Msg==0x7e||m.Msg==0x18&&m.WParam!=H.Zero)&&Frame!=null)Invalidate();
  if(m.Msg==20&&Frame!=null){m.Result=(H)1;return;}
  if(m.Msg==0x84){m.Result=(H)(-1);return;}base.WndProc(ref m);}
}




