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
 public static bool Valid(Rectangle desktop){
  Rectangle rc;Point origin=Point.Empty;
  if(back==H.Zero||!IsWindowVisible(back)||!IsWindow(list)||!GetClientRect(back,out rc)||rc.Size!=desktop.Size||!ClientToScreen(back,ref origin)||origin!=desktop.Location)return false;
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
 public Layer(H parent,Size size){owner=parent;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Bounds=new Rectangle(Point.Empty,size);BackColor=Color.FromArgb(8,27,51);}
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
  if(!SetWindowPos(h,Host.raised?Host.def:H.Zero,x,y,Frame.Width,Frame.Height,0x70)||!Host.IsWindowVisible(h))throw new NotSupportedException();
  Rectangle client;
  if(!Host.GetClientRect(h,out client)||client.Size!=Frame.Size)throw new NotSupportedException();
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 public Bitmap Frame;
 [DllImport("user32.dll")] static extern bool ValidateRect(H h,H rect);
 public void BlitShore(Rectangle[] areas){
  if(Frame==null||!IsHandleCreated)return;
  using(Graphics g=Graphics.FromHwnd(Handle))foreach(var box in areas){
   var r=Rectangle.Intersect(box,new Rectangle(Point.Empty,Frame.Size));
   if(r.Width>0&&r.Height>0)g.DrawImage(Frame,r,r,GraphicsUnit.Pixel);
  }
 }
 public void Blit(Rectangle r){
  if(Frame==null||r.IsEmpty||!IsHandleCreated)return;
  using(Graphics g=Graphics.FromHwnd(Handle))g.DrawImage(Frame,r,r,GraphicsUnit.Pixel);
 }
 protected override void WndProc(ref Message m){
  if(m.Msg==15&&Frame!=null){Blit(new Rectangle(Point.Empty,Frame.Size));ValidateRect(Handle,H.Zero);m.Result=H.Zero;return;}
  if(m.Msg==20&&Frame!=null){m.Result=(H)1;return;}
  if(m.Msg==0x84){m.Result=(H)(-1);return;}base.WndProc(ref m);}
}




