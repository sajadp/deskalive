using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using H=System.IntPtr;

// Device, role, scale and geometry belong to one snapshot. Coordinates are physical
// pixels in the PerMonitorV2 desktop, including negative virtual screen origins.
sealed class DisplayInfo {
 public readonly string Device;
 public readonly Rectangle Bounds;
 public readonly bool Primary;
 public readonly int Dpi;
 public float Scale {get{return Dpi/96f;}}
 public DisplayInfo(string name,Rectangle rect,bool primary,int dpi){
  Device=name;Bounds=rect;Primary=primary;Dpi=dpi;
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]
 static extern H CreateWindowEx(int ex,string cls,string title,int style,int x,int y,int width,int height,H parent,H menu,H instance,H param);
 [DllImport("user32.dll")]static extern bool DestroyWindow(H handle);
 [DllImport("user32.dll")]static extern H MonitorFromWindow(H window,int flags);
 [DllImport("user32.dll")]static extern H MonitorFromPoint(Point pt,int flags);
 static int EffectiveDpi(Rectangle area){
  // A never-shown top-level window gets the DPI of its monitor, unlike Explorer's
  // single virtual-desktop HWND. Only probe on topology/settings changes.
  var pt=new Point(area.X+area.Width/2,area.Y+area.Height/2);
  H probe=CreateWindowEx(0x08000080,"STATIC","",unchecked((int)0x80000000),pt.X,pt.Y,1,1,H.Zero,H.Zero,H.Zero,H.Zero);
  if(probe==H.Zero)return 0;
  try{
   var monitor=MonitorFromPoint(pt,0);
   if(monitor==H.Zero||MonitorFromWindow(probe,0)!=monitor)return 0;
   return (int)Host.GetDpiForWindow(probe);
  }catch(EntryPointNotFoundException){return 0;}
  finally{DestroyWindow(probe);}
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct MonitorDevice {
  public int Size;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string Name;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Text;
  public int State;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Identity;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string Key;
 }
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool EnumDisplayDevices(string name,uint index,ref MonitorDevice device,uint flags);
 static string Identity(string source){
  var device=new MonitorDevice{Size=Marshal.SizeOf(typeof(MonitorDevice))};
  for(uint n=0;n<16&&EnumDisplayDevices(source,n,ref device,1);n++)
   if((device.State&1)!=0&&!String.IsNullOrEmpty(device.Identity))return device.Identity;
  return source;
 }
 public static DisplayInfo[] Capture(){
  var result=new List<DisplayInfo>();
  foreach(var s in Screen.AllScreens){
   var d=new DisplayInfo(Identity(s.DeviceName),s.Bounds,s.Primary,EffectiveDpi(s.Bounds));
   if(s.Primary)result.Insert(0,d);else result.Add(d);
  }
  return result.ToArray();
 }
 public static bool Same(DisplayInfo[] a,DisplayInfo[] b){
  if(a.Length!=b.Length)return false;
  for(int i=0;i<a.Length;i++)
   if(a[i].Device!=b[i].Device||a[i].Primary!=b[i].Primary||a[i].Dpi!=b[i].Dpi||a[i].Bounds!=b[i].Bounds)return false;
  return true;
 }
 public Point IconCenter(Point anchor,int spacing){
  // GetSpacing and GetItemPosition are in the same Explorer client pixels.
  // Apply only the visual inset at this icon's DPI, never rescale the origin.
  int half=Math.Max(8,(int)Math.Round((spacing-44*Scale)/2));
  return new Point(Math.Min(Bounds.Right-1,anchor.X+half),
                   Math.Min(Bounds.Bottom-1,anchor.Y+half+(int)(9*Scale)));
 }
}
enum DisplayRole { Span, Primary, Secondary }
enum AttachmentIssue { None, Explorer, Monitors, Resolution, Scaling, Icons, SpanBudget, Memory }
sealed class DisplayPlan {
 public readonly DisplayRole Role;
 public readonly Rectangle Area;
 public readonly float Scale;
 public readonly int Factor;
 public readonly Size Canvas;
 public const long BufferLimit=96L*1024*1024;
 DisplayPlan(DisplayRole role,Rectangle area,float scale){
  Role=role;Area=area;
  // Independent 5K/8K output can render at half resolution. Span must
  // always pass the original full-resolution 96 MiB preflight.
  Factor=role!=DisplayRole.Span&&!WithinBudget(area.Size)?2:1;
  Canvas=new Size((area.Width+Factor-1)/Factor,(area.Height+Factor-1)/Factor);
  Scale=scale/Factor;
 }
 public Point Local(Point screen){return new Point((screen.X-Area.X)/Factor,(screen.Y-Area.Y)/Factor);}
 public static bool FitsDisplay(Size size){
  return size.Width>=320&&size.Height>=320&&size.Width<=8192&&size.Height<=8192&&
   WithinBudget(new Size((size.Width+1)/2,(size.Height+1)/2));
 }
 public static bool WithinBudget(Size size){
  // Divide first, so even malformed positive Int32 dimensions cannot wrap.
  return size.Width>0&&size.Height>0&&(long)size.Width*size.Height<=BufferLimit/(3*4);
 }
 public static AttachmentIssue Create(DisplayInfo[] devices,DisplayRole role,out DisplayPlan[] plans){
  plans=null;
  if(devices.Length<1||devices.Length>2||!devices[0].Primary)return AttachmentIssue.Monitors;
  foreach(var d in devices){
   if(!FitsDisplay(d.Bounds.Size))return AttachmentIssue.Resolution;
   if(d.Dpi<96||d.Dpi>288)return AttachmentIssue.Scaling;
  }
  var a=devices[0];
  var first=new DisplayPlan(DisplayRole.Primary,a.Bounds,a.Scale);
  if(devices.Length==1){plans=new[]{first};return AttachmentIssue.None;}
  var b=devices[1];
  if(b.Primary||a.Bounds.IntersectsWith(b.Bounds))return AttachmentIssue.Monitors;
  if(role==DisplayRole.Span){
   var area=Rectangle.Union(a.Bounds,b.Bounds);
   if(!WithinBudget(area.Size))return AttachmentIssue.SpanBudget;
   plans=new[]{new DisplayPlan(DisplayRole.Span,area,a.Scale)};
  }else plans=new[]{first,new DisplayPlan(DisplayRole.Secondary,b.Bounds,b.Scale)};
  return AttachmentIssue.None;
 }
 public static Rectangle Desktop(DisplayInfo[] devices){
  return devices.Length==2?Rectangle.Union(devices[0].Bounds,devices[1].Bounds):devices[0].Bounds;
 }
 public List<Point> Icons(DisplayInfo[] devices,List<Point> input,Point origin,int spacing){
  var result=new List<Point>();
  foreach(var item in input){
   Point anchor=new Point(item.X+origin.X,item.Y+origin.Y);
   if(!Area.Contains(anchor))continue;
   foreach(var device in devices)if(device.Bounds.Contains(anchor)){
    result.Add(Local(device.IconCenter(anchor,spacing)));break;
   }
  }
  return result;
 }
}
// Explorer can briefly return no icons or a partial list during Refresh.
sealed class IconSnapshot {
 HashSet<Point> committed,candidate;
 long since;
 public bool Accept(List<Point> icons,bool instant,long now){
  var next=new HashSet<Point>(icons);
  if(!instant&&committed!=null){
   if(committed.SetEquals(next)){candidate=null;return false;}
   // A move preserves the count, including on a desktop with just one icon.
   // Only loss of icons needs a grace period for Explorer's transient snapshots.
   if(next.Count<committed.Count){
    if(candidate==null||!candidate.SetEquals(next)){candidate=next;since=now;return false;}
    if(now-since<(next.Count==0?1250:next.Count*2<committed.Count?550:215))return false;
   }
  }
  candidate=null;committed=next;return true;
 }
}
sealed class DisplaySurface:IDisposable {
 public readonly IconSnapshot Snapshot=new IconSnapshot();
 public readonly DisplayPlan Plan;
 public readonly Scene Scene;
 public WorldPreset Look;
 public SkyState Sky;
 public long RefreshAt;
 public Layer Window;
 public RugWindow Rug;
 public void ClearRug(){if(Rug!=null){Rug.Dispose();Rug=null;}}
 public List<Lip> Ledges;
 public bool Exposed;
 Point last;
 public DisplaySurface(DisplayPlan plan,int theme,float radius,bool eco){
  if(!DisplayPlan.WithinBudget(plan.Canvas))throw new ArgumentOutOfRangeException("plan");
  Plan=plan;
  last=new Point(plan.Canvas.Width/2,plan.Canvas.Height/2);
  Scene=new Scene(plan.Canvas,plan.Scale,theme,radius);
  Scene.Eco=eco;
 }
 public Point Pointer(Point screen){
  // Leave an independent scene at rest when input moves to the other screen.
  if(Plan.Area.Contains(screen)||Plan.Role==DisplayRole.Span)last=Plan.Local(screen);
  return last;
 }
 public void Show(Point screen,Rectangle desktop){
  Scene.Tick(Pointer(screen),.04f);
  Window=new Layer(Host.back,Plan.Area.Size){Frame=Scene.Frame,Factor=Plan.Factor};
  Window.Attach(Plan.Area.Left-desktop.Left,Plan.Area.Top-desktop.Top);
  Window.Blit(new Rectangle(Point.Empty,Plan.Canvas));
 }
 Bitmap prior;
 float fading;
 public void BeginFade(){
  ClearFade();
  float scale=Math.Min(1,960f/Math.Max(Scene.Frame.Width,Scene.Frame.Height));
  prior=new Bitmap(Scene.Frame,Math.Max(1,(int)(Scene.Frame.Width*scale)),Math.Max(1,(int)(Scene.Frame.Height*scale)));
  fading=1;
 }
 void ClearFade(){if(prior!=null)prior.Dispose();prior=null;}
 public void Draw(Point screen,float dt,bool eco){
  if(!Exposed)return;
  Scene.Eco=eco;
  var dirty=Scene.Tick(Pointer(screen),dt);
  if(Window==null)return;
  if(prior!=null){
   fading=Math.Max(0,fading-dt*1.8f);
   Window.Blit(new Rectangle(Point.Empty,Plan.Canvas));
   if(fading==0)ClearFade();
   else using(var g=Graphics.FromHwnd(Window.Handle))
    using(var attr=new System.Drawing.Imaging.ImageAttributes()){
     attr.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix{Matrix33=fading*fading*(3-2*fading)});
     g.DrawImage(prior,new Rectangle(Point.Empty,Plan.Area.Size),0,0,prior.Width,prior.Height,GraphicsUnit.Pixel,attr);
    }
   return;
  }
  Window.Blit(dirty);
  if(Scene.Guests.Count>0&&dirty.Size!=Scene.Frame.Size)Window.BlitShore(Scene.Guests.Damage,Scene.Guests.Count);
  if(Scene.Winter!=null&&Scene.Winter.Changed>0&&dirty.Size!=Scene.Frame.Size)
   Window.BlitSnow(Scene.Winter);
  if(Scene.Air.DamageCount>0&&dirty.Size!=Scene.Frame.Size){
   int count=Scene.Air.CompactDamage(dirty);
   if(count>0)Window.BlitShore(Scene.Air.Damage,count);
  }
  if(Scene.SurfChanged&&dirty.Size!=Scene.Frame.Size)Window.BlitShore(Scene.ShoreBoxes);
 }
 public void Dispose(){
  ClearFade();ClearRug();
  if(Window!=null){Window.Frame=null;Window.Dispose();Window=null;}
  Scene.Dispose();
 }
}
