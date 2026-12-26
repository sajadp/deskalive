using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;

class CursorTests {
 internal static void Check(bool ok,string detail){if(!ok)throw new Exception(detail);}
 static void Actions(){
  var rect=new Rectangle(0,0,1800,1024);
  foreach(int rate in new[]{30,60,120}){
   var m=new CursorMotion();
   float next=1f/rate;
   Point p=new Point(300,370);
   for(int i=0;i<rate*2;i++){
    p.X=300+78*i/rate;m.Step(p,rect,1,next,0,0);
   }
   Check(m.Walk>.85f&&m.Gallop<.15f,"stroll "+rate);
   for(int i=0;i<rate;i++){
    p.X=456+294*i/rate;m.Step(p,rect,1,next,0,0);
   }
   Check(m.Gallop>.77f&&m.X<p.X-45&&m.X>p.X-150,"sprint "+rate);
   for(int i=0;i<rate;i++)m.Step(p,rect,1,next,2,0);
   Check(m.Strike(-1)>.98f&&m.Strike(1)==0,"held right click "+rate);
   for(int i=0;i<rate;i++)m.Step(p,rect,1,next,0,0);
   Check(m.Paw==0&&m.Walk<.03f,"release "+rate);
   for(int i=0;i<rate;i++)m.Step(p,rect,1,next,0,i==0?1:i==rate/2?-1:0);
   Check(m.Spin<0,"queued wheel reversal "+rate);
   var menu=new Rectangle(640,290,240,480);
   for(int i=0;i<rate;i++)m.Step(p,rect,1,next,0,0,false,menu);
   Check(m.X<menu.Left-40,"left menu lane "+rate);
   menu.X=5;p.X=12;
   for(int i=0;i<rate;i++)m.Step(p,rect,1,next,0,0,false,menu);
   Check(m.X>menu.Right+40,"right menu lane "+rate);
   var turn=new CursorMotion();
   float last=0;bool sawFace=false;
   for(int j=0;j<rate*4;j++){
    int xpos=j<2*rate?400+220*j/rate:840-220*(j-2*rate)/rate;
    turn.Step(new Point(xpos,340),rect,1,next,0,0);
    Check(Math.Abs(turn.Yaw-last)<=12.01f*next,"abrupt turn "+rate);
    if(j>2*rate&&Math.Abs(turn.Yaw)<.35f)sawFace=true;
    last=turn.Yaw;
   }
   Check(sawFace&&Math.Sin(turn.Yaw)<-.75,"turn via front "+rate);
   for(int j=0;j<rate;j++)turn.Step(new Point(400,340),rect,1,next,0,0);
   Check(turn.Curious>.35f,"idle head tilt "+rate);
   turn.Step(new Point(375,340),rect,1,next,0,0);
   for(int j=0;j<rate/6;j++)turn.Step(new Point(337,340),rect,1,next,0,0);
   Check(turn.Pounce>.65f,"playful launch "+rate);
  }
  Console.WriteLine("CURSOR gait changes, smooth reversal, idle gestures, button hold, wheel and menu lanes at 30/60/120 Hz OK");
 }
 static void Pump(){
  // The actual STA/timer with a timing probe. No system input, real
  // profile or desktop window is used, even while the parent UI is blocked.
  int frames=0;
  using(var started=new ManualResetEvent(false)){
   var worker=new Lagoon.BuddyLoop(new DisplayInfo[0],new StyleBook(),false,delegate(long now){
    Interlocked.Increment(ref frames);started.Set();return 15;
   });
   try{
    Check(started.WaitOne(3000),"animation pump did not start");
    Thread.Sleep(410);
    Check(Volatile.Read(ref frames)>4,"animation depended on main thread");
   }finally{worker.Stop();}
   Check(SpinWait.SpinUntil(()=>!worker.Alive,3000)&&!worker.Failed,"animation shutdown");
   Console.WriteLine("CURSOR independent message pump: "+frames+" ticks with main thread blocked 410ms, stopped OK");
  }
 }
 static void Motion(){
  var rhythm=new TypingRhythm();
  Check(!rhythm.Update(200,10,true)&&!rhythm.Update(340,40,false),"isolated input");
  Check(rhythm.Update(450,90,false)&&rhythm.Update(1400,90,false),"typing burst");
  Check(!rhythm.Update(2200,90,false),"typing timeout");
  Check(!rhythm.Update(2300,91,true)&&!rhythm.Update(2310,92,false),"ignore mouse packets");
  Check(!rhythm.Update(2450,99,false)&&rhythm.Update(2620,122,false)&&!rhythm.Update(2650,125,true),"cancel on pointer");
  Rectangle area=new Rectangle(-1920,-200,1920,1080);
  var m=new CursorMotion();
  var p=new Point(-1150,400);
  Action<int,int,int> step=(x,buttons,scroll)=>m.Step(new Point(x,p.Y),area,1,.016f,buttons,scroll);
  for(int i=0;i<500;i++)step(p.X,0,0);
  Check(m.Sleeping&&Math.Abs(m.X-p.X)<.1f,"sleep");
  step(-1060,0,0);Check(!m.Sleeping&&m.X<-1130,"wake without teleport");
  for(int i=0;i<14;i++)step(-1060+i*8,0,0);
  Check(m.Run>.6f&&m.Facing>.3f&&m.X<-960,"follow");
  step(-950,1,0);step(-924,1,0);Check(m.Held>.1f&&m.Windup>0,"drag anticipation");
  for(int i=0;i<10;i++)step(-924,1,0);
  Check(m.Strike(1)>.9f&&m.Strike(-1)==0,"left paw");
  step(-914,0,0);step(-914,2,0);for(int i=0;i<11;i++)step(-914,0,0);Check(m.Paw<0,"right paw");
  step(-914,4,0);for(int i=0;i<13;i++)step(-914,0,0);
  Check(m.Strike(-1)>.9f&&m.Strike(1)>.9f,"middle both paws");
  step(-914,0,-1);step(-914,0,0);Check(m.Spin<0,"scroll");
  for(int i=0;i<40;i++)step(-914,0,0);
  for(int i=0;i<5;i++)step(-914+2*(i%2),0,0);
  for(int i=0;i<6;i++)step(-914,0,0);
  Check(m.Joy>.5f&&Math.Abs(m.Twirl)>.0001f,"gentle petting");
  for(int i=0;i<8;i++)step(-914+80*(i%2),0,0);
  Check(m.Dizzy>.5f&&m.Joy==0,"shake");
  var wave=new CursorMotion();
  for(int i=0;i<60;i++)
   wave.Step(new Point(-800+(int)(74*Math.Sin(i*Math.PI/6)),240),area,1.8f,1f/60,0,0);
  Check(wave.Dizzy>.5f&&wave.Joy==0,"smooth fast shake misread as petting");
  for(int i=0;i<200;i++)step(-1,0,0);
  Check(m.X<-35&&m.Dizzy==0,"negative monitor edge");
  m.Step(new Point(1480,-1120),new Rectangle(0,-1200,1920,1200),1.5f,.033f,0,0);
  Check(m.X>1400&&m.Y<0,"DPI handoff");
  var typist=new CursorMotion();
  for(int i=0;i<120;i++)typist.Step(p,area,1.5f,1f/60,0,0,i>=10);
  Check(typist.Keyboard>.99f&&Math.Abs(typist.X-area.Right+73.5f)<1&&Math.Abs(typist.Y-area.Bottom+73.5f)<1,"keyboard at work area");
  for(int i=0;i<75;i++)typist.Step(p,area,1.5f,1f/60,0,0,false);
  Check(typist.Keyboard==0&&Math.Abs(typist.X-p.X)<1,"return to pointer");
  Console.WriteLine("CURSOR input timestamps, keyboard, corner and return OK");
  var stable=new CursorMotion();
  for(int i=0;i<80;i++){
   stable.Step(new Point(-800+i%2,area.Top+76+i%2),area,1,.016f,0,0);
   Check(Math.Abs(stable.X+800)<5&&stable.Y>area.Top+115,"jitter at toolbar");
  }
  Console.WriteLine("CURSOR motion, rest, clicks, wheel, drag, gestures and negative coordinates OK");
 }
 static void Render(){
  int size=2*CursorArt.Canvas;
  using(var a=new CursorArt())using(var bmp=new Bitmap(size,size))
  using(var g=Graphics.FromImage(bmp)){
   var m=new CursorMotion();int seen=0;
   for(int i=0;i<300;i++){
    m.Step(new Point(600+(int)(Math.Sin(i*.13)*228),280),new Rectangle(0,0,1200,600),1,.016f,i==15?1:0,i==73?1:0,i>=165&&i<250);
    for(int k=0;k<7;k++){
     g.Clear(Color.Transparent);a.Draw(g,m,k,size/2,size/2,2,true);
     Check(bmp.GetPixel(size/2,size/2).A>0,"invisible "+k+" at "+i);
     if(i==237)Check(bmp.GetPixel(size/2,size/2+64).A>0,"keyboard missing "+k);
     if(k==2&&m.Keyboard>.995f){
      for(int yy=58;yy<84;yy+=2)for(int xx=-69;xx<=69;xx+=2){
       var dot=bmp.GetPixel(size/2+xx,size/2+yy);
       Check(dot.A<60||dot.B<=dot.G+20,"arm across keyboard apron at "+i);
      }
     }
     for(int j=0;j<size;j+=4)
      Check(bmp.GetPixel(j,0).A==0&&bmp.GetPixel(j,size-1).A==0&&bmp.GetPixel(0,j).A==0&&bmp.GetPixel(size-1,j).A==0,"clipped "+k+" at "+i);
     seen++;
    }
   }
   Console.WriteLine("CURSOR "+seen+" sprite frames OK");
  }
  // Alternate a light and dark backdrop at both picker size limits. Use
  // the same renderer so the alpha matte must follow each bitmap resize.
  using(var a=new CursorArt())using(var bmp=new Bitmap(384,384))
  using(var g=Graphics.FromImage(bmp)){
   foreach(float u in new[]{.65f,1.45f,2.175f,.65f}){
    var m=new CursorMotion();
    for(int i=0;i<60;i++){
     var p=new Point(600+(int)(190*Math.Sin(i*.21)),400+(int)(140*Math.Cos(i*.21)));
     m.Step(p,new Rectangle(0,0,1200,900),u,.016f,i==14?2:0,i==26?1:0);
     for(int k=0;k<7;k++){
      Color bg=i%2==0?Color.White:Color.FromArgb(22,20,40);
      g.Clear(bg);a.Draw(g,m,k,192,192,u,true);
      bool visible=false;
      for(int y=107;y<277&&!visible;y+=3)for(int x=107;x<277;x+=3){
       if(bmp.GetPixel(x,y).ToArgb()!=bg.ToArgb()){visible=true;break;}
      }
      Check(visible,"lost silhouette after scale change "+u+" / "+k);
     }
    }
   }
  }
  Console.WriteLine("CURSOR light/dark visibility, size limits and 150% DPI rescale OK");
 }
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,uint command);
 [DllImport("user32.dll")]static extern bool EndMenu();
 static bool Above(IntPtr h,IntPtr target){
  for(int j=0;j<120&&h!=IntPtr.Zero;j++){
   h=GetWindow(h,2);if(h==target)return true;
  }
  return false;
 }
 // Run manually on the interactive desktop. The native popup is owned by
 // this test thread. No synthesized OS mouse or keyboard events are needed.
 static void Popup(){
  using(var f=new TestSurface{StartPosition=FormStartPosition.CenterScreen,Text="DeskAlive   /   Menu test",ClientSize=new Size(620,310),ShowInTaskbar=false,TopMost=true,BackColor=Color.Lavender})
  using(var pet=new PetWindow())using(var menu=new ContextMenu())
  using(var tick=new System.Windows.Forms.Timer{Interval=15}){
   foreach(string line in new[]{"View desktop","Sort by","Group by","Refresh","New folder","Show more options","Personalize","Settings"})menu.MenuItems.Add(line);
   f.Show();Application.DoEvents();
   var box=f.RectangleToScreen(f.ClientRectangle);var m=new CursorMotion();
   var origin=new Point(box.Left+255,box.Top+53);
   var pt=new Point(origin.X+50,origin.Y+147);
   m.Step(pt,box,1,.016f,0,0);pet.DrawBuddy(m,0,1,true);
   var time=Stopwatch.StartNew();
   int top=0,seen=0,through=0,beside=0;
   bool behind=false,pressed=false,focus=false;
   long last=0;string error=null;
   tick.Tick+=delegate{
    long now=time.ElapsedMilliseconds;
    if(now>2900){EndMenu();return;}
    try{
     var window=Host.WindowFromPoint(new Point(origin.X+32,origin.Y+43));
     if(now<280){
      if(Above(window,pet.Handle))behind=true;
      return;
     }
     int dy=(int)(62+37*Math.Sin(now*.005));
     pt=new Point(origin.X+24,origin.Y+dy);
     bool right=last==0;
     var area=pet.MenuBounds(now,pt,box,right);
     m.Step(pt,box,1,right?.016f:(now-last)*.001f,right?2:0,0,false,area);
     last=now;
     pet.DrawBuddy(m,0,1,true);
     if(m.Paw<-.5f)pressed=true;
     if(GetForegroundWindow()==pet.Handle)focus=true;
     if(now>970&&!area.IsEmpty){
      seen++;
      if(Above(pet.Handle,window))top++;
      if(!area.Contains((int)m.X,(int)m.Y))beside++;
      if(Host.WindowFromPoint(new Point((int)m.X,(int)m.Y))==f.Handle&&Host.WindowFromPoint(pt)==window)through++;
     }
    }catch(Exception ex){error=ex.Message;EndMenu();}
   };
   tick.Start();menu.Show(f,f.PointToClient(origin));tick.Stop();
   Console.WriteLine("CURSOR Win32 context menu: initially behind="+behind+" samples="+seen+" above="+top+" beside="+beside+" transparent="+through+" swat="+pressed+" took focus="+focus);
   Check(error==null&&seen>5&&top==seen&&beside==seen&&through==seen&&pressed&&!focus,"native menu "+error);
  }
 }
 sealed class TestSurface:Form{
  protected override bool ShowWithoutActivation{get{return true;}}
 }
 static void Layer(){
  var prev=GetForegroundWindow();
  using(var f=new TestSurface{StartPosition=FormStartPosition.CenterScreen,Text="DeskAlive   /   Cursor test",ClientSize=new Size(500,210),ShowInTaskbar=false,TopMost=true,BackColor=Color.Lavender})
  using(var pet=new PetWindow()){
   f.Show();Application.DoEvents();
   var box=f.RectangleToScreen(f.ClientRectangle);var m=new CursorMotion();
   int checks=0;
   for(int i=0;i<140;i++){
    var p=new Point(box.Left+250+(int)(130*Math.Sin(i*.08)),box.Top+155);
    m.Step(p,box,1,.016f,0,0);pet.DrawBuddy(m,i/20,1,true);Application.DoEvents();
    Check(Host.IsWindowVisible(pet.Handle)&&(Host.Style(pet.Handle,-20)&0x08080020)==0x08080020,"layer");
    Check(GetForegroundWindow()!=pet.Handle,"overlay took focus");
    if(Host.WindowFromPoint(new Point((int)m.X,(int)m.Y))==f.Handle)checks++;
    Thread.Sleep(15);
   }
   Console.WriteLine("CURSOR native hits on test window "+checks+"/140, foreground unchanged "+(GetForegroundWindow()==prev));
   Check(checks==140,"hit tests");
  }
 }
 [STAThread] static int Main(string[] args){
  string root=args.Length>=2&&args[0]=="--profile-root"?Path.GetFullPath(args[1]):Path.GetTempPath();
  string dir=Directory.CreateDirectory(Path.Combine(root,"DeskAlive-cursor-"+Guid.NewGuid().ToString("N"))).FullName;
  try{
   Application.EnableVisualStyles();
   if(args.Length==3&&args[2]=="--motion"){Motion();Actions();Pump();Render();return 0;}
   if(args.Length==3&&args[2]=="--popup"){Popup();return 0;}
   if(args.Length==3&&args[2]=="--layer"){Layer();return 0;}
   var display=new[]{new DisplayInfo("A",new Rectangle(0,0,1920,1080),true,96)};
   using(var host=new Lagoon(false,dir,display))host.TestCursor(args.Length==3?args[2]:null);
   Motion();Actions();Pump();Render();return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
  finally{Directory.Delete(dir,true);}
 }
}
sealed partial class Lagoon {
 internal void TestCursor(string dest){
  Opacity=0;ShowInTaskbar=false;Show();timer.Stop();Preview();
  CursorTests.Check(!book.CursorBuddy&&!active&&buddy==null,"default off");
  foreach(bool persian in new[]{true,false}){
   fa=persian;Labels();
   if(dest!=null)using(var snap=new Bitmap(Width,Height)){
    DrawToBitmap(snap,new Rectangle(Point.Empty,snap.Size));snap.Save(Path.Combine(dest,persian?"home-fa.png":"home-en.png"));
   }
   using(var picker=new CursorPicker(this)){
    picker.Opacity=0;picker.Show();Application.DoEvents();
    for(int i=0;i<7;i++){
     picker.SelectAnimal(i);
     foreach(Control c in picker.Controls){
      CursorTests.Check(picker.ClientRectangle.Contains(c.Bounds),"outside");
      foreach(Control d in picker.Controls)if(d!=c&&c.Visible&&d.Visible)
       CursorTests.Check(!c.Bounds.IntersectsWith(d.Bounds),"picker overlap "+c.Text+" and "+d.Text);
     }
     if(dest!=null){
      Application.DoEvents();Thread.Sleep(60);Application.DoEvents();
      using(var snap=new Bitmap(picker.Width,picker.Height)){
       picker.DrawToBitmap(snap,new Rectangle(Point.Empty,snap.Size));snap.Save(Path.Combine(dest,(persian?"fa":"en")+i+".png"));
      }
     }
    }
   }
   ToggleAppearance();
  }
  book.CursorSpecies=6;book.CursorEffects=false;book.CursorSize=132;SetBuddy(true);
  var copy=StyleBook.Read(bookFile);
  CursorTests.Check(!profileError,"profile write");
  CursorTests.Check(copy.CursorBuddy&&copy.CursorSpecies==6&&!copy.CursorEffects&&copy.CursorSize==132&&!active&&buddy==null,"profile");
  SetBuddy(false);
  CursorTests.Check(!StyleBook.Read(bookFile).CursorBuddy,"off persists");
  Console.WriteLine("CURSOR bilingual picker, seven animals and isolated preferences OK");
 }
}
