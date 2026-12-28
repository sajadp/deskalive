using System;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using H=System.IntPtr;
[assembly:System.Reflection.AssemblyVersion(Releases.VersionText+".0")]
[assembly:System.Reflection.AssemblyProduct("DeskAlive")]
[assembly:System.Reflection.AssemblyTitle("DeskAlive")]
[assembly:System.Reflection.AssemblyCompany("Sajad Parvaneh")]
[assembly:System.Reflection.AssemblyCopyright("Copyright © 2026 Sajad Parvaneh. All rights reserved.")]
sealed partial class Lagoon:Form {
 [STAThread] static void Main(string[] args){
  bool ok;
  using(var mutex=new System.Threading.Mutex(true,@"Local\GlowLagoon01",out ok)){
   if(!ok){MessageBox.Show("DeskAlive is already running. Check the tray.\nبرنامه در کنار ساعت ویندوز فعال است.");return;}
   Application.EnableVisualStyles();
   Application.SetCompatibleTextRenderingDefault(false);
   Application.Run(new Lagoon(args.Length==1&&args[0]=="--login"));
  }
 }
 [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out Power p);
 [StructLayout(LayoutKind.Sequential)]struct Power{public byte ac,flags,percent,saver; public int time,full;}
 [DllImport("user32.dll")] static extern uint RegisterWindowMessage(string message);
 [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
 readonly uint taskbar=RegisterWindowMessage("TaskbarCreated");
 NotifyIcon tray=new NotifyIcon();
 ContextMenuStrip menu=new ContextMenuStrip();
 ToolStripMenuItem mode=new ToolStripMenuItem(),pause=new ToolStripMenuItem(),stop=new ToolStripMenuItem(),open=new ToolStripMenuItem(),quit=new ToolStripMenuItem();
 Timer timer=new Timer();
 Stopwatch clock=Stopwatch.StartNew();
 Label title=new Label(),tip=new Label(),status=new Label();
 Chip language=new Chip(),eco=new Chip(),balanced=new Chip(),go=new Chip(),exit=new Chip();
 readonly Label paddingTitle=new Label();
 readonly Dial padding=new Dial{Minimum=54,Maximum=78,Value=64};
 int chosen=0;
 float radius=64;
 PictureBox art=new PictureBox();
 Scene demo;
 Shell shell;
 Rectangle desktop;
 bool fa=true,paused,locked,sleep,saver,manual,low,active,visible,recover,done,error;
 long check,scan,last,powerCheck,retry,fastScanUntil;
 readonly PortraitDrag palDrag=new PortraitDrag();
 bool pointerDown,shorePending;
 void QueueShore(){
  radius=padding.Value;shorePending=true;
  paddingTitle.Text=T("شعاع جزیره  ","Radius  ")+radius+" px";
  QueueSave();saveWorldAt=clock.ElapsedMilliseconds+450;
 }
 int attempt,drag=-1;
 float unit;
 List<Point> samples=new List<Point>();
 string T(string f,string e){return fa?f:e;}
 int U(int n){return (int)Math.Round(n*unit);}
 public Lagoon():this(false){}
 public Lagoon(bool loginArg):this(loginArg,null,DisplayInfo.Capture()){}
 internal Lagoon(bool loginArg,string sandbox,DisplayInfo[] initial){
  current=Array.IndexOf(Worlds.Ids,chosen);LayoutUi();InitLogin(loginArg,sandbox);
  var local=sandbox??Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
  var dir=String.IsNullOrEmpty(local)?null:System.IO.Path.Combine(local,"DeskAlive");
  usage=new Usage(dir,sandbox==null?null:new Func<string,System.Threading.CancellationToken,System.Threading.Tasks.Task<bool>>(
   delegate{return System.Threading.Tasks.Task.FromResult(false);}));
  InitDisplays(dir,initial);
  InitWorld(dir,sandbox!=null);
  InitProfiles(dir);InitPet();InitBuddy();
  nextProbe=clock.ElapsedMilliseconds+5000;
  language.Click+=delegate{fa=!fa;Labels();QueueSave();};
  eco.Click+=delegate{Mode(true);};balanced.Click+=delegate{Mode(false);};
  go.Click+=delegate{if(active){Hide();DropDemo();}else{paused=false;Start(true);}};
  exit.Click+=delegate{Quit();};
  art.MouseDown+=delegate(object o,MouseEventArgs e){
   if(e.Button==MouseButtons.Left&&palDrag.Start(demo,e.Location)){art.Capture=true;return;}
   if(chosen==16&&e.Button==MouseButtons.Right){PositionBeacon(e.Location);return;}
   if(chosen==22){SnowClick(e);return;}
   if(chosen==23&&demo!=null&&e.Button==MouseButtons.Left){demo.HoldYarn(true);demo.Tick(e.Location,.075f);return;}
   if(Studio.Free(chosen))return;
   for(int i=0;i<samples.Count;i++)if(Math.Abs(samples[i].X-e.X)<U(35)&&Math.Abs(samples[i].Y-e.Y)<U(35))drag=i;
  };
  art.MouseCaptureChanged+=delegate{if(!art.Capture)palDrag.Finish(false);};
  art.MouseMove+=delegate(object o,MouseEventArgs e){if(palDrag.Active){palDrag.Move(e.Location);return;}if(chosen==22)DragSample(e.Location);if(drag>=0)samples[drag]=new Point(Math.Max(U(60),Math.Min(art.Width-U(60),e.X)),Math.Max(U(60),Math.Min(art.Height-U(60),e.Y)));};
  art.MouseUp+=delegate(object o,MouseEventArgs e){
   if(palDrag.Active){palDrag.Move(e.Location);bool moved=palDrag.Finish(true);art.Capture=false;if(moved){SaveBook();QueueSave();}return;}
   if(chosen==22){ReleaseSnow();return;}
   if(chosen==23&&demo!=null){demo.HoldYarn(false);demo.Tick(e.Location,.075f);return;}
   drag=-1;if(demo!=null)demo.Set(samples,false);
  };
  art.Paint+=delegate(object o,PaintEventArgs e){
   if(chosen==22)PaintTestWindow(e.Graphics);
   if(chosen==24)for(int x=0;x<4;x++)for(int y=0;y<2;y++)DrawFolder(e.Graphics,new Point(U(219+x*81),U(158+y*76)));
   if(Studio.Free(chosen))return;
   foreach(Point p in samples){
    DrawFolder(e.Graphics,p);
   }
  };
  menu.Items.AddRange(new ToolStripItem[]{open,pause,mode,stop,new ToolStripSeparator(),quit});
  open.Click+=delegate{Settings();};pause.Click+=delegate{paused=!paused;Labels();};
  mode.Click+=delegate{Mode(!low);};stop.Click+=delegate{End();SaveNow();Settings();};quit.Click+=delegate{Quit();};
  tray.Icon=Icon;tray.ContextMenuStrip=menu;tray.DoubleClick+=delegate{Settings();};
  SystemEvents.SessionSwitch+=Session;SystemEvents.PowerModeChanged+=PowerChange;SystemEvents.DisplaySettingsChanged+=Display;
  timer.Tick+=delegate{try{Tick();}catch{Recover();}};timer.Interval=40;
  CheckPower();Labels();
  Shown+=delegate{if(restore){restore=false;Start();}else if(loginArg&&book.CursorBuddy&&!testMode)Hide();else Preview();timer.Start();SyncBuddy();
  };
 }
 void LoadGlass(){
  try{Glass(true);}catch{photo="";Glass(true);SaveRole();MessageBox.Show(T("عکس در دسترس نبود. تصویر جایگزین نمایش داده می‌شود.","Photo unavailable. Using the original background."));}
 }
 void UpdateStyle(bool style){
  shorePending=false;
  paddingTitle.Text=T("شعاع جزیره  ","Island radius  ")+radius+" px";
  if(style&&demo!=null)Samples();
  if(demo!=null){
   if(style){demo.Margin=radius;demo.Change(chosen);ApplyWorld(demo);SetBeacon(demo,selected,true,true);demo.Set(samples,true);}else demo.ResizeShore(radius);
  }
  foreach(var s in surfaces){
   if(!style){if(s.Plan.Role==selected)s.Scene.ResizeShore(radius);}
   else if(s.Plan.Role==selected){
    s.Scene.Margin=radius;s.Scene.Change(chosen);ApplyWorld(s.Scene);SetBeacon(s.Scene,s.Plan.Role,false,true);
    if(Studio.Free(chosen))s.Scene.Set(new List<Point>(),true);
   }
  }
  if(style)try{SyncRugs();}catch(NotSupportedException){End();error=true;issue=AttachmentIssue.Explorer;}
  if(style&&active&&NeedsIcons(false)){
   try{Read(true);}catch{Recover();}
  }
  if(chosen==11||chosen==24)LoadGlass();
  if(demo!=null){PreparePreviewSnow(Point.Empty);demo.Tick(new Point(U(312),U(171)),.04f);art.Invalidate();}
  if(active&&!paused&&!saver&&visible)
   foreach(var s in surfaces){ApplyWorld(s.Scene);s.Draw(Cursor.Position,.04f,Throttle);}
 }
 void Samples(){
  samples.Clear();if(Studio.Free(chosen))return;samples.Add(new Point(U(132),U(121)));samples.Add(new Point(U(471),U(222)));
  if(chosen==9){samples.Add(new Point(U(211),U(121)));samples.Add(new Point(U(132),U(203)));}
  if(chosen==11||chosen==16){
   samples.Add(new Point(U(208),U(121)));samples.Add(new Point(U(132),U(205)));samples.Add(new Point(U(208),U(205)));
   if(chosen==16)samples[1]=new Point(U(515),U(220));
  }
 }
 void Preview(){
  if(demo!=null)return;
  Samples();
  demo=new Scene(art.Size,unit,chosen,radius);ApplyWorld(demo);SetBeacon(demo,selected,true,true);PreparePreviewSnow(Point.Empty);demo.Set(samples,true);if(chosen==11||chosen==24)LoadGlass();demo.Tick(new Point(U(312),U(171)),.1f);art.Image=demo.Frame;SyncRugs();
 }
 void DropDemo(){palDrag.Finish(false);ClearPreviewRug();previewLayer=null;art.Image=null;if(demo!=null)demo.Dispose();demo=null;}
 void Settings(){Preview();Show();WindowState=FormWindowState.Normal;Activate();Labels();}
 void Labels(){
  language.Text=fa?"English":"فارسی";
  paddingTitle.Text=T("شعاع جزیره  ","Radius  ")+radius+" px";
  Decorate();
  exit.Text=quit.Text=T("خروج","Quit");open.Text=T("تنظیمات","Settings");stop.Text=T("غیرفعال‌کردن","Deactivate");
  mode.Text=low?T("انتخاب حالت متعادل","Select Balanced"):T("انتخاب حالت کم‌مصرف","Select Eco");
  pause.Text=paused?T("ادامه","Resume"):T("توقف موقت","Pause");
  modeTitle.Text=EffectiveMode();
  BuddyLabels();
  tray.Text="DeskAlive • "+modeTitle.Text;
  InspectorText();
 }
 void Mode(bool value){manual=true;low=value;Labels();QueueSave();ChangedWorld(false);}
 void CheckPower(){
  Power p;if(!GetSystemPowerStatus(out p))return;
  ApplyPower(p.ac,p.saver);
 }
 void ApplyPower(byte supply,byte batterySaver){
  bool prev=low,old=saver;
  if(!manual)low=supply==0;
  saver=batterySaver==1;
  if(prev!=low||old!=saver)Labels();
 }
 void Session(object o,SessionSwitchEventArgs e){
  if(e.Reason==SessionSwitchReason.SessionLock||e.Reason==SessionSwitchReason.ConsoleDisconnect)locked=true;
  if(e.Reason==SessionSwitchReason.SessionUnlock||e.Reason==SessionSwitchReason.ConsoleConnect)locked=false;
 }
 void PowerChange(object o,PowerModeChangedEventArgs e){
  if(e.Mode==PowerModes.Suspend)sleep=true;
  if(e.Mode==PowerModes.Resume){sleep=false;if(active)recover=true;}
  powerCheck=0;
 }
 void Display(object o,EventArgs e){topologyDirty=true;}
 protected override void WndProc(ref Message m){
  if(m.Msg==taskbar&&active)recover=true;
  if(m.Msg==0x02e0||m.Msg==0x007e||m.Msg==0x001a)topologyDirty=true;
  base.WndProc(ref m);
 }
 bool NeedsIcons(bool exposedOnly){
  foreach(var s in surfaces)if((!exposedOnly||s.Exposed)&&!Studio.Free(ThemeFor(s)))return true;
  return false;
 }
 int iconMisses;
 void Read(bool instant){
  var icons=shell.Read();
  Point origin=Point.Empty,spacing;
  if(!Host.ClientToScreen(Host.list,ref origin)||shell.folder.GetSpacing(out spacing)<0)throw new NotSupportedException();
  foreach(var s in surfaces)if((instant||s.Exposed)&&!Studio.Free(ThemeFor(s)))
  {
   var points=s.Plan.Icons(displays,icons,origin,spacing.X);
   if(s.Snapshot.Accept(points,instant,clock.ElapsedMilliseconds))s.Scene.Set(points,instant);
  }
  iconMisses=0;
 }
 AttachmentIssue issue;
 internal static bool FitsDisplay(Size size){return DisplayPlan.FitsDisplay(size);}
 void Start(bool manualActivation=false){
  try{
   // Preflight the actual bounding rectangle (including gaps) before any
   // wallpaper surfaces, Shell objects or hidden desktop children are made.
   var actual=DisplayInfo.Capture();
   if(!DisplayInfo.Same(displays,actual)){SaveBook();BindScreens(actual);displays=actual;LoadRole();DropDemo();}
   DisplayPlan[] plan;
   issue=DisplayPlan.Create(displays,selected,out plan);
   if(issue!=AttachmentIssue.None)throw new NotSupportedException();
   desktop=DisplayPlan.Desktop(displays);
   issue=AttachmentIssue.Explorer;
   Host.Find(true);
   if(desktop!=SystemInformation.VirtualScreen||!Host.Valid(desktop))throw new NotSupportedException();
   if(!Host.IsWindowVisible(Host.list)){issue=AttachmentIssue.Icons;throw new NotSupportedException();}
   shell=new Shell();DropDemo();
   PrepareSurfaces(plan);
   if(NeedsIcons(false))Read(true);
   var mouse=Cursor.Position;
   foreach(var s in surfaces)s.Show(mouse,desktop);
   SyncRugs();
   active=true;error=false;recover=false;attempt=0;check=scan=0;hostLostAt=-1;renderMs=0;
   if(manualActivation)usage.Activated();
   tray.Visible=true;Hide();Labels();SaveNow();
  }catch(Exception ex){
   System.Diagnostics.Debug.WriteLine(ex);
   if(ex is OutOfMemoryException)issue=AttachmentIssue.Memory;
   End();error=true;Settings();
  }
 }
 void End(){
  StopPet();
  CloseMeters();HidePowder();nextEdges=movingUntil=0;activeEdge=H.Zero;active=false;visible=false;recover=false;paused=false;tray.Visible=BuddyEnabled&&!done;
  foreach(var surface in surfaces)surface.Dispose();
  surfaces.Clear();
  if(shell!=null){shell.Dispose();shell=null;}
 }
 void Recover(){
  if(!active)return;
  bool hold=paused,showTray=tray.Visible;
  End();paused=hold;active=true;recover=true;retry=clock.ElapsedMilliseconds+(attempt==0?160:1600);attempt++;tray.Visible=showTray;
 }
 static bool Exposed(Rectangle z){
  for(int i=0;i<5;i++)for(int j=0;j<4;j++)
   if(Host.WindowFromPoint(new Point(z.Left+16+(z.Width-32)*i/4,z.Top+16+(z.Height-96)*j/3))==Host.list)return true;
  return false;
 }
 long hostLostAt=-1;
 bool desktopFocused;
 bool CheckViews(){
  if(desktop!=SystemInformation.VirtualScreen||!Host.Valid(desktop,false))return false;
  bool shellVisible=Host.IsWindowVisible(Host.back)&&Host.IsWindowVisible(Host.list);
  H foreground=Host.GetForegroundWindow();
  bool focused=foreground==Host.top||foreground==Host.back||foreground==Host.def;
  bool returning=focused&&!desktopFocused;
  desktopFocused=focused;
  visible=false;
  foreach(var s in surfaces){
   if(s.Rug!=null&&!s.Rug.Attached)return false;
   var w=s.Window;
   if(w==null||w.IsDisposed||!w.IsHandleCreated||Host.GetParent(w.Handle)!=Host.back)return false;
   bool show=false;
   if(shellVisible){
    if(s.Plan.Role!=DisplayRole.Span)show=Exposed(s.Plan.Area);
    else foreach(var device in displays)if(Exposed(device.Bounds)){show=true;break;}
   }
   if(show&&(!s.Exposed||returning)){scan=0;s.RestoreDesktop();}
   s.Exposed=show;visible|=show;
  }
  return true;
 }
 void Tick(){
  long now=clock.ElapsedMilliseconds;
  if(shorePending)UpdateStyle(false);
  if(saveRugAt>0&&now>=saveRugAt)StoreRug();
  if(previewRug!=null)previewRug.Frozen=paused||saver;
  foreach(var s in surfaces)if(s.Rug!=null)s.Rug.Frozen=paused||saver;
  if(saveAt>0&&now>=saveAt)SaveNow();
  if(now>=powerCheck){CheckPower();powerCheck=now+2000;}
  if(saveWorldAt>0&&now>=saveWorldAt)SaveWorld();
  if(!petClock.Enabled)AnimatePet(now);
  if(BuddyEnabled){
   if(!paused&&!saver&&!locked&&!sleep){
    if(now>=nextClock){RefreshWorld(DateTime.Now);Labels();}
    SampleResources(now);
   }
   SyncBuddy();
  }
  if(locked||sleep){Rest();timer.Interval=500;return;}
  ProbeDisplays(now);
  if(!recover&&!paused&&!saver&&!editing)RunSchedule(now,DateTime.Now);
  if(recover){
   if(surfaces.Count!=0){Recover();return;}
   if(now>=retry){
    if(Host.Find(false)!=H.Zero||Host.list!=H.Zero)Start();
    else if(++attempt>12){End();error=true;Settings();}else retry=now+1000;
   }
   return;
  }
  if(active&&now>=check){
   if(!CheckViews()){
    // Task View can temporarily hide WorkerW without destroying the child.
    // Keep the last complete surface while Explorer changes composition.
    if(hostLostAt<0)hostLostAt=now;
    if(!Host.IsWindow(Host.back)||!Host.IsWindow(Host.list)||now-hostLostAt>=800){Recover();return;}
    foreach(var surface in surfaces)surface.Exposed=false;
    visible=false;check=now+70;timer.Interval=70;return;
   }
   hostLostAt=-1;
   check=now+(visible?100:170);
  }
  float dt=Math.Min(.09f,(now-last)/1000f);last=now;
  bool preview=!editing&&Visible&&WindowState!=FormWindowState.Minimized&&demo!=null;
  if(paused||saver||!preview&&(!active||!visible)){foreach(var s in surfaces)s.SyncPal(false,null);Rest();return;}
  Point mouse=Cursor.Position;
  ProcessWorld(now,dt);
  if(active&&visible&&usage.Enabled&&now>=usageAfter){usageAfter=now+60000;ReportUsage();}
  if(previousPointer!=mouse){previousPointer=mouse;lastMotion=now;}
  int limit=loadGuard.Critical?90:Throttle?50:34;
  bool snowMotion=now<movingUntil;
  bool snowfall=preview&&demo.SnowEnabled;
  foreach(var view in surfaces)if(view.Exposed&&view.Scene.SnowEnabled){
   snowfall=true;
   if(view.Scene.Winter!=null&&view.Scene.Winter.Plowing&&!loadGuard.Limited)snowMotion=true;
  }
  bool music=listening&&(pulse.Level>.006f||pulse.Beat>.01f);
  if(music&&!Throttle&&!loadGuard.Critical)limit=26;
  if(!music&&now-lastMotion>5000&&!snowMotion&&drag<0&&(demo==null||demo.Winter==null||!demo.Winter.Holding))limit=Math.Max(limit,Throttle?90:snowfall?50:66);
  if(!preview&&active&&renderMs>0)limit=Math.Max(limit,Math.Min(160,(int)(renderMs*(Throttle?3.2:music?1.32:1.75))));
  if(preview){
   Point p=art.PointToClient(mouse);
   if(!art.ClientRectangle.Contains(p))p=chosen==22?new Point(-1,-1):new Point(art.Width/2,art.Height/2);
   ApplyWorld(demo);PreparePreviewSnow(p);
   var r=demo.Tick(p,dt);if(!r.IsEmpty||demo.Winter!=null&&demo.Winter.Changed>0||demo.Guests.Count>0||demo.Air.DamageCount>0||drag>=0)art.Invalidate();
  }
  if(!active||!visible){timer.Interval=Visible&&WindowState!=FormWindowState.Minimized?limit:300;return;}
  timer.Interval=limit;
  bool pressed=GetAsyncKeyState(1)<0;
  if(pointerDown&&!pressed){scan=0;fastScanUntil=now+420;}
  pointerDown=pressed;
  if(NeedsIcons(true)&&now>=scan&&!pressed){
   scan=now+(now<fastScanUntil?65:Throttle?220:140);
   try{Read(false);}catch(COMException){if(++iconMisses>=5)throw;}
   catch(NotSupportedException){if(++iconMisses>=5)throw;}
  }
  // The timer already paces drawing. A second gate dropped entire ticks
  // whenever the interval changed, losing both elapsed motion and beats.
  UpdateLedges(now,mouse);
  foreach(var s in surfaces){
   if(s.Exposed){ApplyWorld(s.Scene);s.Draw(mouse,dt,Throttle);}
   s.SyncPal(s.Exposed&&!testMode,SaveBook);
  }
  ShowPowder();
  renderMs+=(Math.Min(100,clock.ElapsedMilliseconds-now)-renderMs)*.14;
 }
 void Quit(){done=true;Close();}
 protected override void OnFormClosing(FormClosingEventArgs e){
  if(!done&&(active||BuddyEnabled)&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();DropDemo();return;}
  if(saveRugAt>0)StoreRug();
  if(saveAt>0)SaveNow();
  if(saveWorldAt>0)SaveWorld();
  SaveBook();
  timer.Stop();base.OnFormClosing(e);
 }
 protected override void Dispose(bool disposing){
  if(disposing&&!IsDisposed){
   SystemEvents.SessionSwitch-=Session;SystemEvents.DisplaySettingsChanged-=Display;SystemEvents.PowerModeChanged-=PowerChange;
   CloseMeters();
   if(usage!=null)usage.Dispose();
   DisposeSnowUi();
   if(saveRugAt>0)StoreRug();
   done=true;StopBuddy();
   End();petClock.Dispose();DropDemo();tray.Dispose();menu.Dispose();timer.Dispose();if(catalog!=null)catalog.Dispose();
  }
  base.Dispose(disposing);
 }
}
