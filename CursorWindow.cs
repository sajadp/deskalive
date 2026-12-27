using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using H=System.IntPtr;

// Only the last system input timestamp is compared with mouse activity.
// No key events, scan codes, focused element or window content are requested.
sealed class TypingRhythm {
 uint seen;
 long prior=-1000,until,pointer=-1000;
 bool first=true;
 public bool Update(long now,uint stamp,bool mouse){
  if(mouse){pointer=now;prior=-1000;until=0;}
  if(!first&&stamp!=seen&&now-pointer>55){
   if(now-prior<780)until=now+1650;
   prior=now;
  }
  first=false;seen=stamp;
  return now<until;
 }
}

// Separate instance of the same click-through, no-activate layered window
// as Window Kitten. No changes to the system cursor or desktop attachment.
sealed partial class PetWindow {
 CursorArt painter;
 CursorMotion motion;
 Rectangle lastBounds;
 long nextDraw,nextCheck;
 int wheel,hit;
 bool blocked,subscribed;
 bool pointerPacket,atDesk;
 Point lastPoint;
 Rectangle work;
 H popup,lastForeground,lastOccluder;
 long probeUntil,probeAgain,nextOrder,raisedAt;
 Point invoked;
 readonly StringBuilder className=new StringBuilder(96);
 [DllImport("user32.dll")]static extern H GetAncestor(H h,uint flags);
 [DllImport("user32.dll")]static extern H GetWindow(H h,uint cmd);
 [DllImport("user32.dll")]static extern bool IsZoomed(H h);
 [DllImport("user32.dll")]static extern bool IsIconic(H h);
 [DllImport("user32.dll")]static extern bool GetClientRect(H h,out NativeBox rect);
 [DllImport("user32.dll")]static extern bool ClientToScreen(H h,ref Point point);
 static Rectangle Box(H h){
  NativeBox r;
  return h!=H.Zero&&Host.IsWindowVisible(h)&&GetWindowRect(h,out r)?
   Rectangle.FromLTRB(r.l,r.t,r.r,r.b):Rectangle.Empty;
 }
 bool IsMenu(H h,Point p,Rectangle bounds){
  if(h==H.Zero||h==Handle)return false;
  Rectangle box=Box(h);
  if(box.Width<18||box.Height<12||box.Width>=bounds.Width*.92f||box.Height>bounds.Height+20)return false;
  box.Inflate(22,22);
  if(!box.Contains(p)&&!box.Contains(invoked))return false;
  className.Length=0;GetClassName(h,className,className.Capacity);
  string name=className.ToString();
  if(name=="#32768"||name=="Xaml_WindowedPopupClass"||name=="Microsoft.UI.Content.PopupWindowSiteBridge")return true;
  return (Host.Style(h,-16)&unchecked((int)0x80000000))!=0&&
   (name.StartsWith("WindowsForms10.",StringComparison.Ordinal)||name.StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal)
   ||name=="Windows.UI.Core.CoreWindow"||name=="MozillaWindowClass");
 }
 // Menu discovery is independent of stacking. Context menus can move while
 // the pointer follows a row, or open a second level beside the first one.
 internal Rectangle MenuBounds(long now,Point p,Rectangle bounds,bool right){
  if(right){invoked=p;probeUntil=now+1050;probeAgain=0;}
  if(popup!=H.Zero&&!Host.IsWindowVisible(popup))popup=H.Zero;
  if((now<probeUntil||popup!=H.Zero)&&now>=probeAgain){
   probeAgain=now+(popup==H.Zero?40:105);
   H candidate=GetAncestor(Host.WindowFromPoint(p),2);
   if(!IsMenu(candidate,p,bounds)){
    candidate=H.Zero;
    for(int i=0;i<12;i++){
     candidate=Host.FindWindowEx(H.Zero,candidate,"#32768",null);
     if(candidate==H.Zero||IsMenu(candidate,p,bounds))break;
    }
    if(candidate!=H.Zero&&!IsMenu(candidate,p,bounds))candidate=H.Zero;
   }
   if(candidate!=H.Zero&&candidate!=popup){popup=candidate;nextOrder=0;}
  }
  return Box(popup);
 }
 // UpdateLayeredWindow changes the bitmap, not its order. A newly activated
 // topmost form, a drag surface or a popup can overtake the visible pet.
 // Inspect only windows ahead of our own, with bounded work and no hooks.
 internal void KeepAbove(long now,H foreground){
  bool changed=foreground!=lastForeground;
  if(!changed&&now<nextOrder)return;
  nextOrder=now+100;lastForeground=foreground;
  if(!IsHandleCreated||!Host.IsWindowVisible(Handle))return;
  H self=Handle,occluder=H.Zero;
  bool top=(Host.Style(self,-20)&8)!=0;
  if(top){
   H h=GetWindow(self,3); // GW_HWNDPREV
   if(h!=H.Zero){
    Rectangle bounds=Box(self);
    for(int i=0;i<24&&h!=H.Zero&&h!=self;i++,h=GetWindow(h,3)){
     if(!Host.IsWindowVisible(h)||IsIconic(h))continue;
     var other=Box(h);
     if(other.Width>1&&other.Height>1&&bounds.IntersectsWith(other)){occluder=h;break;}
    }
   }
   if(occluder==H.Zero){lastOccluder=H.Zero;return;}
   // Don't fight another overlay which repeatedly promotes itself.
   if(!changed&&lastOccluder==occluder&&now-raisedAt<500)return;
  }
  // TOPMOST, NOSIZE | NOMOVE | NOACTIVATE | NOOWNERZORDER.
  if(SetWindowPos(self,(H)(-1),0,0,0,0,0x213)){
   lastOccluder=occluder;raisedAt=now;
  }
 }
 TypingRhythm rhythm=new TypingRhythm();
 [StructLayout(LayoutKind.Sequential)]struct InputStamp {public uint Size,Time;}
 [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref InputStamp info);
 [StructLayout(LayoutKind.Sequential)]struct MouseDevice {public ushort Page,Usage;public uint Flags;public H Target;}
 [StructLayout(LayoutKind.Sequential)]struct PointerInfo {public int Size,Flags;public H Shape;public Point Position;}
 [DllImport("user32.dll")]static extern bool GetCursorInfo(ref PointerInfo info);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(H h,StringBuilder name,int size);
 [DllImport("user32.dll")]static extern bool RegisterRawInputDevices(ref MouseDevice device,uint count,uint size);
 [DllImport("user32.dll")]static extern unsafe uint GetRawInputData(H packet,uint command,byte* target,ref uint size,uint header);
 // Only mouse buttons and wheel impulses. Never subscribe to keyboard data,
 // consume a click, or persist the short-lived motion buffer.
 internal void MouseEvents(bool on){
  if(subscribed==on)return;
  var d=new MouseDevice{Page=1,Usage=2,Flags=on?0x100u:1u,Target=on?Handle:H.Zero};
  if(RegisterRawInputDevices(ref d,1,(uint)Marshal.SizeOf(typeof(MouseDevice))))subscribed=on;
 }
 unsafe void MousePacket(H packet){
  pointerPacket=true;
  const uint header=24; // x64 RAWINPUTHEADER
  uint size=48;
  byte* buffer=stackalloc byte[48];
  if(GetRawInputData(packet,0x10000003,buffer,ref size,header)!=48||*(uint*)buffer!=0)return;
  ushort flags=*(ushort*)(buffer+header+4);
  if((flags&0x400)!=0)wheel=CursorMotion.WheelInput(wheel,*(short*)(buffer+header+6));
  if((flags&1)!=0)hit|=1;
  if((flags&4)!=0)hit|=2;
  if((flags&16)!=0)hit|=4;
 }
 internal static bool Immersive(Rectangle bounds,Rectangle client,bool maximised,int style){
  // Maximized captioned windows may include invisible resize borders beyond
  // the monitor or fill the work area when the taskbar hides automatically.
  return !(maximised&&(style&0xc00000)==0xc00000)&&client.Contains(bounds);
 }
 static bool CoversMonitor(H h,Rectangle bounds){
  NativeBox b;
  if(h==H.Zero||h==Host.back||h==Host.top||h==Host.def||!GetWindowRect(h,out b)||
     !Rectangle.FromLTRB(b.l,b.t,b.r,b.b).Contains(bounds))return false;
  var origin=Point.Empty;
  if(!GetClientRect(h,out b)||!ClientToScreen(h,ref origin)||
     !Immersive(bounds,new Rectangle(origin.X,origin.Y,b.r-b.l,b.b-b.t),IsZoomed(h),Host.Style(h,-16)))return false;
  var name=new StringBuilder(80);GetClassName(h,name,80);
  string type=name.ToString();
  return type!="Progman"&&type!="WorkerW"&&type!="Shell_TrayWnd";
 }
 internal void DrawBuddy(CursorMotion pose,int species,float unit,bool effects){
  int size=(int)Math.Ceiling(CursorArt.Canvas*unit);
  if(frame==null||frame.Width!=size){
   Free();frame=new Bitmap(size,size,PixelFormat.Format32bppPArgb);
  }
  if(painter==null)painter=new CursorArt();
  using(var g=Graphics.FromImage(frame)){
   g.Clear(Color.Transparent);painter.Draw(g,pose,species,size*.5f,size*.5f,unit,effects);
  }
  Present(new Point((int)Math.Round(pose.X-size*.5f),(int)Math.Round(pose.Y-size*.5f)));
 }
 public int Track(long now,DisplayInfo[] monitors,int species,int size,bool effects,bool economical,int held){
  var ci=new PointerInfo{Size=Marshal.SizeOf(typeof(PointerInfo))};
  DisplayInfo monitor=null;
  if(GetCursorInfo(ref ci))
   foreach(var d in monitors)if(d.Bounds.Contains(ci.Position)){monitor=d;break;}
  H foreground=GetForegroundWindow();
  if(monitor!=null&&(now>=nextCheck||lastBounds!=monitor.Bounds||foreground!=lastForeground)){
   nextCheck=now+250;blocked=CoversMonitor(foreground,monitor.Bounds);
  }
  var stamp=new InputStamp{Size=8};
  bool mouse=pointerPacket||lastPoint!=ci.Position||held!=0||wheel!=0||hit!=0;
  lastPoint=ci.Position;pointerPacket=false;
  bool typing=GetLastInputInfo(ref stamp)&&rhythm.Update(now,stamp.Time,mouse);
  if(monitor==null||blocked||(!typing&&!atDesk&&(ci.Flags&1)==0)){
   if(motion!=null)Conceal();
   motion=null;hit=wheel=0;atDesk=false;return blocked?180:60;
  }
  if(motion==null||lastBounds!=monitor.Bounds){
   motion=new CursorMotion();lastBounds=monitor.Bounds;last=now-16;nextDraw=0;hit=wheel=0;atDesk=false;
  }
  float scale=monitor.Scale*size*.01f;
  if(typing&&!atDesk)work=Screen.FromPoint(ci.Position).WorkingArea;
  atDesk=typing;
  Rectangle menu=MenuBounds(now,ci.Position,monitor.Bounds,(hit&2)!=0||((held&2)!=0&&now>probeUntil));
  motion.Bird=species==4||species==5;
  motion.Step(ci.Position,typing||motion.Keyboard>0?work:monitor.Bounds,scale,(now-last)*.001f,held|hit,wheel,typing,menu);
  hit=wheel=0;last=now;
  if(motion.Animating||now>=nextDraw){
   DrawBuddy(motion,species,scale,effects);
   nextDraw=now+(motion.Sleeping?economical?480:210:motion.Idle>1?economical?120:65:0);
  }
  KeepAbove(now,foreground);
  return economical?31:motion.Animating?15:30;
 }
}

sealed partial class Lagoon {
 // A separate STA owns the overlay, mouse packets and animation clock.
 // Heavy desktop scenes and modal settings cannot block its message pump.
 internal sealed class BuddyLoop {
  readonly System.Threading.Thread thread;
  readonly int species,size;
  readonly bool effects;
  readonly Func<long,int> testFrame;
  volatile bool stopping;
  volatile DisplayInfo[] monitors;
  volatile bool economical;
  public bool Alive{get{return thread.IsAlive;}}
  public bool Failed{get;private set;}
  public BuddyLoop(DisplayInfo[] screens,StyleBook settings,bool eco,Func<long,int> test=null){
   species=settings.CursorSpecies;size=settings.CursorSize;effects=settings.CursorEffects;
   testFrame=test;
   Update(screens,eco);
   thread=new System.Threading.Thread(Pump){IsBackground=true,Name="DeskAlive cursor"};
   thread.SetApartmentState(System.Threading.ApartmentState.STA);thread.Start();
  }
  public void Update(DisplayInfo[] screens,bool eco){monitors=screens;economical=eco;}
  public void Stop(){stopping=true;}
  void Pump(){
   try{
    using(var loop=new ApplicationContext())
    using(var tick=new Timer())
    using(var pet=testFrame==null?new PetWindow():null){
     var watch=System.Diagnostics.Stopwatch.StartNew();
     if(pet!=null)pet.MouseEvents(true);
     try{
      tick.Interval=15;
      tick.Tick+=delegate{
       if(stopping){tick.Stop();loop.ExitThread();return;}
       try{
        long now=watch.ElapsedMilliseconds;
        int interval;
        if(testFrame!=null)interval=testFrame(now);
        else{
         int pressed=(GetAsyncKeyState(1)<0?1:0)|(GetAsyncKeyState(2)<0?2:0)|(GetAsyncKeyState(4)<0?4:0);
         interval=pet.Track(now,monitors,species,size,effects,economical,pressed);
        }
        if(interval!=tick.Interval)tick.Interval=interval;
       }catch(ExternalException){Failed=true;tick.Stop();loop.ExitThread();}
        catch(ArgumentException){Failed=true;tick.Stop();loop.ExitThread();}
       };
      tick.Start();Application.Run(loop);
     }finally{if(pet!=null)pet.MouseEvents(false);}
    }
   }catch(ExternalException){Failed=true;}
  }
 }
 readonly CompanionCard buddyButton=new CompanionCard();
 readonly ToolStripMenuItem buddyMenu=new ToolStripMenuItem(),buddyOff=new ToolStripMenuItem();
 BuddyLoop buddy,retiringBuddy;
 bool pickingBuddy;
 long retryBuddy;
 bool BuddyEnabled{get{return !testMode&&book!=null&&book.CursorBuddy;}}
 bool CanTrack{get{return BuddyEnabled&&!done&&!pickingBuddy&&!sleep&&!locked&&!saver&&!paused&&!loadGuard.Critical;}}
 void InitBuddy(){
  Place(buddyButton,752,78,356,91);buddyButton.Font=Face(18,true);
  buddyButton.Click+=delegate{ChooseBuddy();};
  buddyMenu.Click+=delegate{ChooseBuddy();};
  buddyOff.Click+=delegate{SetBuddy(false);};
  menu.Items.Add(buddyOff);menu.Items.Add(buddyMenu);
 }
 void BuddyLabels(){
  buddyButton.Visible=page==0;
  buddyButton.Text=buddyButton.AccessibleName=T("همراه ماوس","Cursor pets");
  buddyButton.BackColor=Palette.Panel;
  buddyButton.Pet=book==null?0:book.CursorSpecies;
  buddyButton.Detail=book!=null&&book.CursorBuddy?T("روشن  ·  تغییر همراه","On   /   Change pet"):T("انتخاب از بین ۷ حیوان","Choose from 7 pets");
  hints.SetToolTip(buddyButton,T("همراه ماوس، مستقل از والپیپر","Cursor pets · works without wallpaper"));
  buddyButton.Selected=book!=null&&book.CursorBuddy;buddyButton.Invalidate();
  buddyMenu.Text=T("همراه ماوس…","Cursor pets…");
  buddyOff.Text=T("خاموش کردن همراه ماوس","Turn off cursor pet");
  buddyOff.Visible=buddyButton.Selected;
  stop.Enabled=active;
 }
 void SetBuddy(bool value){
  book.CursorBuddy=value;
  if(!active&&!value&&!Visible&&!testMode)Settings();
  SaveBook();Labels();SyncBuddy();
 }
 void StopBuddy(){
  if(buddy!=null){buddy.Stop();retiringBuddy=buddy;buddy=null;}
 }
 void SyncBuddy(){
  bool show=active||BuddyEnabled;
  if(!testMode&&!done&&tray.Visible!=show)tray.Visible=show;
  if(!CanTrack){StopBuddy();return;}
  if(buddy!=null&&!buddy.Alive){
   if(buddy.Failed)retryBuddy=clock.ElapsedMilliseconds+5000;
   buddy=null;
  }
  if(buddy!=null){buddy.Update(displays,Throttle);return;}
  // Registration is process-wide. The previous loop must relinquish the
  // mouse device before a new companion registers it.
  if(retiringBuddy!=null&&retiringBuddy.Alive||clock.ElapsedMilliseconds<retryBuddy)return;
  retiringBuddy=null;
  buddy=new BuddyLoop(displays,book,Throttle);
 }
 void ChooseBuddy(){
  if(pickingBuddy||book==null)return;
  pickingBuddy=true;StopBuddy();
  try{
   using(var picker=new CursorPicker(this)){
    var result=Visible?picker.ShowDialog(this):picker.ShowDialog();
    if(result==DialogResult.OK){
     book.CursorSize=picker.SizePercent;book.CursorEffects=picker.Effects;
     book.CursorSpecies=picker.Species;SetBuddy(picker.On);
    }
   }
  }finally{pickingBuddy=false;SyncBuddy();}
 }
}
