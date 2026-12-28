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
// Persisted slot 0 is Span. Slots 1..N follow the primary-first snapshot.
enum DisplayRole { Span, Primary, Secondary }
enum AttachmentIssue { None, Explorer, Monitors, Resolution, Scaling, Icons, SpanBudget, Memory }
sealed class DisplayPlan {
 public readonly DisplayRole Role;
 public readonly Rectangle Area;
 public readonly float Scale;
 public readonly int Factor;
 public readonly Size Canvas;
 public Rectangle Stage {get; private set;}
 public const long BufferLimit=96L*1024*1024;
 // Keep the aggregate main bitmap budget within the previous two-display
 // worst case. Auxiliary textures, window surfaces and the preview are extra.
 public const long TotalLimit=2*BufferLimit;
 public long Bytes{get{return 12L*Canvas.Width*Canvas.Height;}}
 DisplayPlan(DisplayRole role,Rectangle area,float scale,int factor){
  Role=role;Area=area;Factor=factor;
  Canvas=new Size((area.Width+factor-1)/factor,(area.Height+factor-1)/factor);
  Stage=new Rectangle(Point.Empty,Canvas);
  Scale=scale/factor;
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
 static DisplayPlan Independent(DisplayInfo d,int i,int factor){
  return new DisplayPlan((DisplayRole)(i+1),d.Bounds,d.Scale,factor);
 }
 public static AttachmentIssue Create(DisplayInfo[] devices,DisplayRole role,out DisplayPlan[] plans){
  plans=null;
  if(devices==null||devices.Length==0)return AttachmentIssue.Monitors;
  for(int i=0;i<devices.Length;i++){
   var d=devices[i];
   if(d==null||d.Primary!=(i==0))return AttachmentIssue.Monitors;
   if(!FitsDisplay(d.Bounds.Size))return AttachmentIssue.Resolution;
   if(d.Dpi<96||d.Dpi>288)return AttachmentIssue.Scaling;
   for(int j=0;j<i;j++)if(d.Bounds.IntersectsWith(devices[j].Bounds))return AttachmentIssue.Monitors;
  }
  var area=Desktop(devices);
  if(area.Width<=0||area.Height<=0)return AttachmentIssue.Resolution;
  if(role==DisplayRole.Span&&devices.Length>1){
   if(!WithinBudget(area.Size))return AttachmentIssue.SpanBudget;
   plans=new[]{new DisplayPlan(DisplayRole.Span,area,devices[0].Scale,1)};
   var primary=devices[0].Bounds;primary.Offset(-area.X,-area.Y);
   plans[0].Stage=primary;
   return AttachmentIssue.None;
  }
  var independent=new DisplayPlan[devices.Length];
  long total=0;
  for(int i=0;i<devices.Length;i++){
   var d=devices[i];
   independent[i]=Independent(d,i,WithinBudget(d.Bounds.Size)?1:2);
   total+=independent[i].Bytes;
  }
  // Reduce the largest canvases first. Break ties in favour of the primary.
  // No Scene, GDI bitmap or Explorer child is allocated during planning.
  while(total>TotalLimit){
   int largest=-1;
   for(int i=independent.Length-1;i>=0;i--){
    var p=independent[i];
    if(p.Canvas.Width<640||p.Canvas.Height<640)continue;
    if(largest<0||p.Bytes>independent[largest].Bytes)largest=i;
   }
   if(largest<0)return AttachmentIssue.Memory;
   var old=independent[largest];
   var next=Independent(devices[largest],largest,old.Factor*2);
   total+=next.Bytes-old.Bytes;
   independent[largest]=next;
  }
  plans=independent;
  return AttachmentIssue.None;
 }
 public static Rectangle Desktop(DisplayInfo[] devices){
  if(devices==null||devices.Length==0)return Rectangle.Empty;
  var area=devices[0].Bounds;
  for(int i=1;i<devices.Length;i++)area=Rectangle.Union(area,devices[i].Bounds);
  return area;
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
 PortraitGrip grab;
 int grabId=-1;
 public void SyncPal(bool enabled,Action save){
  int id=Scene.ThemeId;
  if(!enabled||!Worlds.Cast(id)||id!=grabId){
   if(grab!=null){grab.Dispose();grab=null;}
   grabId=id;
  }
  if(!enabled||!Worlds.Cast(id)||Scene.Portrait.Grip.IsEmpty||Host.def==H.Zero)return;
  if(grab==null)grab=new PortraitGrip(this,save);
  grab.Sync();
 }
 public void ClearRug(){if(Rug!=null){Rug.Dispose();Rug=null;}}
 public List<Lip> Ledges;
 public bool Exposed;
 Point last;
 public DisplaySurface(DisplayPlan plan,int theme,float radius,bool eco){
  if(!DisplayPlan.WithinBudget(plan.Canvas))throw new ArgumentOutOfRangeException("plan");
  Plan=plan;
  last=new Point(plan.Canvas.Width/2,plan.Canvas.Height/2);
  Scene=new Scene(plan.Canvas,plan.Scale,theme,radius);
  Scene.Portrait.Display=plan.Stage;
  Scene.Eco=eco;
 }
 public Point Pointer(Point screen){
  // Leave an independent scene at rest when input moves to the other screen.
  if(Plan.Area.Contains(screen)||Plan.Role==DisplayRole.Span)last=Plan.Local(screen);
  return last;
 }
 public void Show(Point screen,Rectangle desktop){
  Scene.DirectSky=true;
  Scene.Tick(Pointer(screen),.04f);
  Window=new Layer(Host.back,Plan.Area.Size){Frame=Scene.Frame,Factor=Plan.Factor,SkyScene=Scene};
  Window.Attach(Plan.Area.Left-desktop.Left,Plan.Area.Top-desktop.Top);
  Window.Blit(new Rectangle(Point.Empty,Plan.Canvas));
 }
 Bitmap prior;
 float fading;
 public void BeginFade(){
  ClearFade();
  float scale=Math.Min(1,960f/Math.Max(Scene.Frame.Width,Scene.Frame.Height));
  prior=new Bitmap(Scene.SkyFrame??Scene.Frame,Math.Max(1,(int)(Scene.Frame.Width*scale)),Math.Max(1,(int)(Scene.Frame.Height*scale)));
  fading=1;
 }
 void ClearFade(){if(prior!=null)prior.Dispose();prior=null;}
 public void RestoreDesktop(){
  if(Window!=null&&!Window.IsDisposed&&Window.IsHandleCreated)
   Window.Blit(new Rectangle(Point.Empty,Plan.Canvas));
 }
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
  SyncPal(false,null);ClearFade();ClearRug();
  if(Window!=null){Window.Frame=null;Window.Dispose();Window=null;}
  Scene.Dispose();
 }
}
