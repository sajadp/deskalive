using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Threading;
using System.IO;
using H=System.IntPtr;

// Render from numeric settings only. No shell connection, screenshot, photo,
// desktop coordinates, microphone or system playback is supplied to this scene.
sealed class ShareScene:IDisposable {
 readonly WorldPreset style;
 readonly Scene scene;
 readonly List<Point> icons=new List<Point>();
 readonly Carpet rug;
 readonly Bitmap cloth;
 readonly Size size;
 readonly bool mark;
 readonly DateTime date;
 public ShareScene(WorldPreset p,Size canvas,bool watermark){
  if(!p.Valid())throw new InvalidDataException();
  size=canvas;style=p.Copy();mark=watermark;date=DateTime.Now;
  float u=Math.Min(canvas.Width/1100f,canvas.Height/700f);
  scene=new Scene(size,u,p.Theme,p.Radius);
  scene.Configure(style,SkyState.At(date,style));
  int w=canvas.Width,h=canvas.Height;
  if(p.Theme==24){rug=new Carpet(p.RugDesign);cloth=new Bitmap(Carpet.BufferSide,Carpet.BufferSide);}
  if(p.Theme==16)scene.polar.Move(new PointF(w*p.BeaconLeft/10000f,h*p.BeaconTop/10000f),true);
  if(!Studio.Free(p.Theme)||p.Theme==24){
   for(int i=0;i<6;i++){
    int x=(int)(w*(p.Theme==24?.39:.19)+(i%2)*88*u+(i>=4?w*.28:0));
    int y=(int)(h*(p.Theme==24?.46:.36)+(i/2)*89*u);
    icons.Add(new Point(x,y));
   }
  }
  if(p.Theme==9){
   icons.Clear();
   foreach(var pt in new[]{new Point(221,218),new Point(310,218),new Point(399,218),new Point(221,307),new Point(310,307),new Point(763,166),new Point(888,428),new Point(506,532)})
    icons.Add(new Point((int)(w*pt.X/1100f),(int)(h*pt.Y/700f)));
  }
  scene.Set(icons,true);
  if(p.Theme==11)scene.Glass("",p.Blur,p.Tint,p.Gap,true,p.Bend,p.Curve);
  if(p.Theme==22)scene.SnowLayer().Sync(new[]{new Lip(-1,0,w-1,h-16,true)});
 }
 public Bitmap Next(int index){
  float t=index/24f,w=size.Width,h=size.Height,u=Math.Min(w/1100f,h/700f);
  var mouse=new Point((int)(w*(.5+.33*Math.Cos(t*1.35))),(int)(h*(.53+.29*Math.Sin(t*1.9))));
  scene.AudioLevel=style.Theme==25?.4f+.38f*(float)Math.Cos(t*12.57):0;
  if(style.Theme==23&&index%120==19)scene.Toss();
  scene.Tick(mouse,1f/24);
  var frame=(Bitmap)scene.Frame.Clone();
  using(var g=Graphics.FromImage(frame)){
   g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var bar=new SolidBrush(Color.FromArgb(200,255,255,255)))
   foreach(var pt in icons){
    var state=g.Save();g.TranslateTransform(pt.X,pt.Y);g.ScaleTransform(u,u);
    g.FillRectangle(Brushes.Goldenrod,-20,-16,18,7);
    g.FillRectangle(Brushes.Orange,-20,-12,40,24);
    g.FillRectangle(Brushes.Gold,-20,-7,40,20);
    using(var path=Studio.Round(new RectangleF(-24,20,48,7),3))g.FillPath(bar,path);
    g.Restore(state);
   }
   if(rug!=null){
    float k=(float)(.5-.5*Math.Cos(t*style.Fold*.019));
    rug.Set(new PointF(Carpet.W*(1-.75f*k),Carpet.H*(1-.86f*k)));
    var box=Carpet.Fit(new Rectangle(Point.Empty,size),style.RugScale,style.RugLeft,style.RugTop);
    var src=rug.TextureBounds();rug.Paint(cloth,src);
    var state=g.Save();g.TranslateTransform(box.Left,box.Top);
    using(var path=rug.Outline(box.Size))g.SetClip(path);
    Carpet.Draw(g,cloth,src,rug.Destination(new Rectangle(Point.Empty,box.Size),src));g.Restore(state);
   }
   if(mark){
    using(var font=new Font("Segoe UI",19*u,FontStyle.Bold,GraphicsUnit.Pixel))
    using(var b=new SolidBrush(Color.FromArgb(155,24,21,49)))
    using(var path=Studio.Round(new RectangleF(20*u,h-59*u,135*u,39*u),18*u)){
     g.FillPath(b,path);g.DrawString("DeskAlive",font,Brushes.White,42*u,h-53*u);
    }
   }
  }
  return frame;
 }
 public void Dispose(){scene.Dispose();if(cloth!=null)cloth.Dispose();}
 public static void Export(string path,WorldPreset p,Size size,int seconds,bool mark,CancellationToken token,IProgress<int> progress){
  string ext=seconds==0?".png":".mp4";
  if(!path.EndsWith(ext,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
  string tmp=Path.Combine(Path.GetDirectoryName(path),Guid.NewGuid().ToString("N")+ext);
  try{
   token.ThrowIfCancellationRequested();
   using(var source=new ShareScene(p,size,mark))
   using(var movie=seconds==0?null:new Movie(tmp,size)){
    int n=seconds==0?1:seconds*24;
    for(int i=0;i<n;i++){
     token.ThrowIfCancellationRequested();
     using(var frame=source.Next(seconds==0?20:i)){
      if(movie==null)frame.Save(tmp,ImageFormat.Png);else movie.Push(frame,i);
     }
     if(progress!=null&&i%4==0)progress.Report(100*(i+1)/n);
    }
    if(movie!=null)movie.Finish();
   }
   token.ThrowIfCancellationRequested();
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}

// Windows Media Foundation sink writer. Interface indices include IUnknown
// and the 30 IMFAttributes methods inherited by IMFMediaType and IMFSample.
sealed class Movie:IDisposable {
 [DllImport("mfplat.dll")] static extern int MFStartup(int version,int flags);
 [DllImport("mfplat.dll")] static extern int MFShutdown();
 [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out H type);
 [DllImport("mfplat.dll")] static extern int MFCreateMemoryBuffer(int bytes,out H buffer);
 [DllImport("mfplat.dll")] static extern int MFCreateSample(out H sample);
 [DllImport("mfreadwrite.dll",CharSet=CharSet.Unicode,ExactSpelling=true)] static extern int MFCreateSinkWriterFromURL(string file,H stream,H attr,out H writer);
 delegate int SetGuid(H o,ref Guid key,ref Guid val);
 delegate int SetInt(H o,ref Guid key,int val);
 delegate int SetLong(H o,ref Guid key,long val);
 delegate int AddStream(H o,H type,out int index);
 delegate int Input(H o,int stream,H type,H attrs);
 delegate int Command(H o);
 delegate int Lock(H o,out H ptr,out int size,out int length);
 delegate int Length(H o,int bytes);
 delegate int Stamp(H o,long ticks);
 delegate int Attach(H o,H buffer);
 delegate int Write(H o,int stream,H sample);
 static T Method<T>(H o,int index) where T:class{
  return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o),index*H.Size),typeof(T));
 }
 static void Check(int result){if(result<0)Marshal.ThrowExceptionForHR(result);}
 static void Attr(H o,string k,string value){
  Guid key=new Guid(k),val=new Guid(value);
  Check(Method<SetGuid>(o,24)(o,ref key,ref val));
 }
 static void Attr(H o,string k,int value){
  var key=new Guid(k);Check(Method<SetInt>(o,21)(o,ref key,value));
 }
 static void Pair(H o,string k,int a,int b){
  var key=new Guid(k);Check(Method<SetLong>(o,22)(o,ref key,((long)a<<32)|(uint)b));
 }
 H writer;
 int stream;
 bool started;
 readonly Size size;
 void Configure(bool output){
  H o;Check(MFCreateMediaType(out o));
  try{
   Attr(o,"48eba18e-f8c9-4687-bf11-0a74c9f96a8f","73646976-0000-0010-8000-00aa00389b71");
   Attr(o,"f7e34c9a-42e8-4714-b74b-cb29d72c35e5",output?"34363248-0000-0010-8000-00aa00389b71":"00000016-0000-0010-8000-00aa00389b71");
   Attr(o,"e2724bb8-e676-4806-b4b2-a8d6efb44ccd",2);
   Pair(o,"1652c33d-d6b2-4012-b834-72030849a37d",size.Width,size.Height);
   Pair(o,"c459a2e8-3d2c-4e44-b132-fee5156c7bb0",24,1);
   Pair(o,"c6376a1e-8d0a-4027-be45-6d9a0ad39bb6",1,1);
   if(output){
    Attr(o,"20332624-fb0d-4d9e-bd0d-cbf6786c102e",8000000);
    Check(Method<AddStream>(writer,3)(writer,o,out stream));
   }else Check(Method<Input>(writer,4)(writer,stream,o,H.Zero));
  }finally{Marshal.Release(o);}
 }
 public Movie(string path,Size canvas){
  size=canvas;
  Check(MFStartup(0x20070,0));started=true;
  try{
   Check(MFCreateSinkWriterFromURL(path,H.Zero,H.Zero,out writer));
   Configure(true);Configure(false);Check(Method<Command>(writer,5)(writer));
  }catch{Dispose();throw;}
 }
 public unsafe void Push(Bitmap frame,int i){
  H buffer,sample=H.Zero;
  int pitch=size.Width*4,bytes=pitch*size.Height;
  Check(MFCreateMemoryBuffer(bytes,out buffer));
  try{
   H ptr;int capacity,len;
   Check(Method<Lock>(buffer,3)(buffer,out ptr,out capacity,out len));
   try{
    if(capacity<bytes||frame.Size!=size)throw new InvalidDataException();
    var src=frame.LockBits(new Rectangle(Point.Empty,size),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
    try{
     for(int y=0;y<size.Height;y++)Buffer.MemoryCopy((byte*)src.Scan0+y*src.Stride,(byte*)ptr+(size.Height-1-y)*pitch,pitch,pitch);
    }finally{frame.UnlockBits(src);}
   }finally{Check(Method<Command>(buffer,4)(buffer));}
   Check(Method<Length>(buffer,6)(buffer,bytes));
   Check(MFCreateSample(out sample));Check(Method<Attach>(sample,42)(sample,buffer));
   long start=i*10000000L/24;
   Check(Method<Stamp>(sample,36)(sample,start));Check(Method<Stamp>(sample,38)(sample,(i+1)*10000000L/24-start));
   Check(Method<Write>(writer,6)(writer,stream,sample));
  }finally{if(sample!=H.Zero)Marshal.Release(sample);Marshal.Release(buffer);}
 }
 public void Finish(){Check(Method<Command>(writer,11)(writer));}
 public void Dispose(){
  if(writer!=H.Zero){Marshal.Release(writer);writer=H.Zero;}
  if(started){MFShutdown();started=false;}
 }
}
