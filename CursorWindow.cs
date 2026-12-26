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
  if((flags&0x400)!=0)wheel=Math.Sign(*(short*)(buffer+header+6));
  if((flags&1)!=0)hit|=1;
  if((flags&4)!=0)hit|=2;
  if((flags&16)!=0)hit|=4;
 }
 static bool CoversMonitor(Rectangle bounds){
  H h=GetForegroundWindow();NativeBox b;
  if(h==H.Zero||h==Host.back||h==Host.top||h==Host.def||!GetWindowRect(h,out b)||
     !Rectangle.FromLTRB(b.l,b.t,b.r,b.b).Contains(bounds))return false;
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
 public int Track(long now,DisplayInfo[] monitors,StyleBook settings,bool economical,int held){
  var ci=new PointerInfo{Size=Marshal.SizeOf(typeof(PointerInfo))};
  DisplayInfo monitor=null;
  if(GetCursorInfo(ref ci))
   foreach(var d in monitors)if(d.Bounds.Contains(ci.Position)){monitor=d;break;}
  if(monitor!=null&&(now>=nextCheck||lastBounds!=monitor.Bounds)){
   nextCheck=now+250;blocked=CoversMonitor(monitor.Bounds);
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
  float scale=monitor.Scale*settings.CursorSize*.01f;
  if(typing&&!atDesk)work=Screen.FromPoint(ci.Position).WorkingArea;
  atDesk=typing;
  motion.Step(ci.Position,typing||motion.Keyboard>0?work:monitor.Bounds,scale,(now-last)*.001f,held|hit,wheel,typing);
  hit=wheel=0;last=now;
  if(motion.Idle<.5f||now>=nextDraw){
   DrawBuddy(motion,settings.CursorSpecies,scale,settings.CursorEffects);
   nextDraw=now+(motion.Sleeping?economical?480:210:motion.Idle>1?economical?120:65:0);
  }
  return economical?33:motion.Idle>1?24:15;
 }
}

sealed partial class Lagoon {
 readonly Timer buddyTimer=new Timer();
 readonly Chip buddyButton=new Chip();
 readonly ToolStripMenuItem buddyMenu=new ToolStripMenuItem(),buddyOff=new ToolStripMenuItem();
 PetWindow buddy;
 bool pickingBuddy;
 long retryBuddy;
 bool BuddyEnabled{get{return !testMode&&book!=null&&book.CursorBuddy;}}
 bool CanTrack{get{return BuddyEnabled&&!done&&!pickingBuddy&&!sleep&&!locked&&!saver&&!paused&&!loadGuard.Critical;}}
 void InitBuddy(){
  Place(buddyButton,851,10,90,44);buddyButton.Font=Face(13,true);
  buddyButton.Click+=delegate{ChooseBuddy();};
  buddyMenu.Click+=delegate{ChooseBuddy();};
  buddyOff.Click+=delegate{SetBuddy(false);};
  menu.Items.Add(buddyOff);menu.Items.Add(buddyMenu);
  buddyTimer.Tick+=delegate{RunBuddy();};
 }
 void BuddyLabels(){
  NameButton(buddyButton,T("همراه","Pets"),Mark.Pointer);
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
  buddyTimer.Stop();
  if(buddy!=null){buddy.MouseEvents(false);buddy.Dispose();buddy=null;}
 }
 void SyncBuddy(){
  if(!testMode&&!done)tray.Visible=active||BuddyEnabled;
  if(!CanTrack){StopBuddy();return;}
  if(!buddyTimer.Enabled&&clock.ElapsedMilliseconds>=retryBuddy){
   buddyTimer.Interval=16;buddyTimer.Start();
  }
 }
 void RunBuddy(){
  if(!CanTrack){StopBuddy();return;}
  try{
   if(buddy==null){buddy=new PetWindow();buddy.MouseEvents(true);}
   int pressed=(GetAsyncKeyState(1)<0?1:0)|(GetAsyncKeyState(2)<0?2:0)|(GetAsyncKeyState(4)<0?4:0);
   int interval=buddy.Track(clock.ElapsedMilliseconds,displays,book,Throttle,pressed);
   if(buddyTimer.Interval!=interval)buddyTimer.Interval=interval;
  }catch(ExternalException){StopBuddy();retryBuddy=clock.ElapsedMilliseconds+5000;}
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
