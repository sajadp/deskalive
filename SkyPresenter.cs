using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using H=System.IntPtr;

// One persistent Direct2D swap target per active aurora. Upload the small
// BGRA light field and let the display interpolate to native pixels. The
// non-accelerated presentation path remains available after device loss.
sealed class SkyPresenter:IDisposable {
 [StructLayout(LayoutKind.Sequential)]struct Pixels{public uint W,H;}
 [StructLayout(LayoutKind.Sequential)]struct RegionF{public float L,T,R,B;}
 [StructLayout(LayoutKind.Sequential)]struct Surface{public uint Format,Alpha;public float X,Y;}
 [StructLayout(LayoutKind.Sequential)]struct TargetProperties{public uint Type;public Surface Surface;public uint Usage,Level;}
 [StructLayout(LayoutKind.Sequential)]struct WindowProperties{public H Handle;public Pixels Size;public uint Present;}
 // Interfaces are kept private. The unused methods reserve the SDK vtable
 // slots up to the last operation required by this presenter.
 [ComImport,Guid("06152247-6f50-465a-9245-118bfd3b6007"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IFactory {
  void Metrics();void Dpi();void Rectangle();void Round();void Ellipse();void Group();
  void Transform();void Path();void Stroke();void State();void Wic();
  [PreserveSig]int CreateHwndRenderTarget(ref TargetProperties properties,ref WindowProperties window,out ITarget target);
 }
 [ComImport,Guid("a2296057-ea42-4099-983b-539fb6505426"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface IImage {
  void Factory();void Size();void Pixels();void Format();void Dpi();void Bitmap();void Target();
  [PreserveSig]int CopyFromMemory(H dest,H source,uint stride);
 }
 [ComImport,Guid("2cd90694-12e2-11dc-9fed-001143a055f9"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ITarget {
  void Factory();
  [PreserveSig]int CreateBitmap(Pixels size,H data,uint stride,ref Surface properties,out IImage image);
  void Wic();void Shared();void Brush();void Solid();void Stops();void Linear();void Radial();
  void Compatible();void Layer();void Mesh();void Line();void Rectangle();void Fill();
  void Round();void FillRound();void Ellipse();void FillEllipse();void Shape();void FillShape();
  void FillMesh();void Mask();
  [PreserveSig]void DrawBitmap(IImage image,ref RegionF dest,float opacity,uint interpolation,H source);
  void Text();void Layout();void Glyphs();void Transform();void GetTransform();
  void Antialias();void GetAntialias();void TextMode();void GetTextMode();void TextParams();void GetTextParams();
  void Tags();void GetTags();void Push();void Pop();void Flush();void Save();void Restore();
  void Clip();void Unclip();void Clear();
  [PreserveSig]void BeginDraw();
  [PreserveSig]int EndDraw(H tag1,H tag2);
 }
 [DllImport("d2d1.dll")]static extern int D2D1CreateFactory(uint type,ref Guid iid,H options,out IFactory factory);
 IFactory factory;
 ITarget target;
 IImage image;
 Size source;
 int retry;
 bool Ready(H hwnd,Size output,Bitmap sky){
  if(target!=null&&source==sky.Size)return true;
  Dispose();
  Guid id=typeof(IFactory).GUID;
  if(D2D1CreateFactory(0,ref id,H.Zero,out factory)<0)return false;
  var surface=new Surface{Format=87,Alpha=3,X=96,Y=96};
  var properties=new TargetProperties{Type=2,Surface=surface};
  var window=new WindowProperties{Handle=hwnd,Size=new Pixels{W=(uint)output.Width,H=(uint)output.Height},Present=2};
  if(factory.CreateHwndRenderTarget(ref properties,ref window,out target)<0)return false;
  source=sky.Size;
  return target.CreateBitmap(new Pixels{W=(uint)source.Width,H=(uint)source.Height},H.Zero,0,ref surface,out image)>=0;
 }
 public bool Show(H hwnd,Size output,Bitmap sky){
  if(retry>0){retry--;return false;}
  try{
   if(Ready(hwnd,output,sky)){
    var bits=sky.LockBits(new Rectangle(Point.Empty,source),ImageLockMode.ReadOnly,sky.PixelFormat);
    int status;
    try{status=image.CopyFromMemory(H.Zero,bits.Scan0,(uint)bits.Stride);}
    finally{sky.UnlockBits(bits);}
    if(status>=0){
     var dest=new RegionF{R=output.Width,B=output.Height};
     target.BeginDraw();target.DrawBitmap(image,ref dest,1,1,H.Zero);
     if(target.EndDraw(H.Zero,H.Zero)>=0)return true;
    }
   }
  }catch(COMException){}catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
  Dispose();retry=300;return false;
 }
 public void Dispose(){
  if(image!=null){Marshal.ReleaseComObject(image);image=null;}
  if(target!=null){Marshal.ReleaseComObject(target);target=null;}
  if(factory!=null){Marshal.ReleaseComObject(factory);factory=null;}
 }
}
