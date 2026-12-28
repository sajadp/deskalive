using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;

class CursorTests {
 internal static void Check(bool ok,string detail){if(!ok)throw new Exception(detail);}
 static void Reactions(){
  var area=new Rectangle(0,0,1800,1024);var p=new Point(710,410);
  foreach(int hz in new[]{30,60,120}){
   float dt=1f/hz;
   foreach(int direction in new[]{-1,1}){
    var m=new CursorMotion();
    for(int j=0;j<=hz*3/4;j++){
     double angle=direction*j*9.15/hz;
     var q=new Point(700+(int)(90*Math.Cos(angle)),400+(int)(90*Math.Sin(angle)));
     m.Step(q,area,1.5f,dt,0,0);
    }
    Check(m.Dizzy>1.8f&&m.Stars()==0,"circle should start a fall before stars "+hz);
    for(int j=0;j<hz*3/4;j++)m.Step(p,area,1.5f,dt,0,0);
    Check(Math.Abs(m.Flip()-direction*Math.PI)<.03&&m.Stars()>.95f,"inverted with stars "+hz);
    using(var art=new CursorArt())using(var bmp=new Bitmap(222,222))using(var g=Graphics.FromImage(bmp)){
     for(int species=0;species<PetRig.Count;species++){
      g.Clear(Color.Transparent);art.Draw(g,m,species,111,111,1.5f,true);
      int gold=0;
      for(int y=8;y<92;y++)for(int x=34;x<188;x++){
       var c=bmp.GetPixel(x,y);
       if(c.A>200&&c.R>245&&c.G>150&&c.G<215&&c.B<90)gold++;
      }
      Check(gold>85,"orbiting stars missing "+species);
     }
    }
    if(direction>0){
     m.Step(p,area,1.5f,dt,1,0);
     Check(m.Dizzy==0&&m.Stars()==0&&m.Flip()==0,"click must interrupt");
    }else{
     for(int j=0;j<hz*2;j++)m.Step(p,area,1.5f,dt,0,0);
     Check(m.Dizzy==0&&m.Faint()==0&&m.Flip()==0&&m.Stars()==0,"recovery");
    }
   }
   for(int mode=0;mode<5;mode++){
    var blocked=new CursorMotion{Bird=true};
    for(int j=0;j<=hz*2;j++){
     double a=j*(mode==0?3.5:10)/hz;
     var q=new Point(780+(int)(76*Math.Cos(a)),420+(int)(76*Math.Sin(a)));
     blocked.Step(q,area,1,dt,mode==1?1:0,mode==2?1:0,mode==3,mode==4?new Rectangle(700,300,90,160):Rectangle.Empty);
     Check(blocked.Dizzy==0&&blocked.Joy==0,"false circle or heart "+mode);
    }
   }
   var pet=new CursorMotion{Bird=true};
   pet.Step(p,area,1,dt,0,0);
   for(int j=1;j<=hz/2;j++)pet.Step(new Point(710+j*900/hz,410),area,1,dt,0,0);
   Check(pet.Flap()>.94f,"fast cursor flap");
   for(int j=0;j<hz;j++)pet.Step(p,area,1,dt,0,0);
   Check(pet.Flap()<.01f,"settled wing");
   for(int j=0;j<2;j++){
    pet.Step(p,area,1,dt,1,0);pet.Step(p,area,1,dt,0,0);
    Check(j==0?pet.Joy==0:pet.Joy>1,"hearts only on second release");
   }
   using(var art=new CursorArt())using(var bmp=new Bitmap(222,222))using(var g=Graphics.FromImage(bmp)){
    for(int j=0;j<hz/2;j++)pet.Step(p,area,1,dt,0,0);
    foreach(bool effects in new[]{false,true}){
     g.Clear(Color.Transparent);art.Draw(g,pet,5,111,111,1.5f,effects);
     int hearts=0;
     for(int y=12;y<83;y++)for(int x=42;x<180;x++){
      var c=bmp.GetPixel(x,y);
      if(c.A>200&&c.R>244&&c.G<103&&c.B>95&&c.B<150)hearts++;
     }
     Check(effects?hearts>120:hearts==0,"heart visibility toggle");
    }
   }
   var drag=new CursorMotion();
   drag.Step(p,area,1,dt,0,0);drag.Step(p,area,1,dt,1,0);drag.Step(p,area,1,dt,0,0);
   drag.Step(p,area,1,dt,1,0);drag.Step(new Point(790,480),area,1,dt,1,0);drag.Step(p,area,1,dt,0,0);
   Check(drag.Joy==0,"returning drag is not a double click");
  }
  PetRig.BirdTest();PetRig.FallTest();
  Console.WriteLine("REACTIONS circle, recovery, interruptions, hearts and birds OK at 30/60/120 Hz");
 }
 static void TimedActions(){
  var area=new Rectangle(0,0,1400,900);
  var p=new Point(620,480);
  foreach(int button in new[]{1,2,4}){
   var m=new CursorMotion();
   for(int j=0;j<40;j++)m.Step(p,area,1,.016f,0,0);
   int side=button==2?-1:1,frames=button==4?20:16;
   float dt=(button==4?.52f:.42f)/(frames-1);
   for(int f=0;f<=frames;f++){
    m.Step(p,area,1,dt,f==0?button:0,0);
    if(f==3)Check(m.Raise(side)>.85f&&m.Strike(side)<.08f,"lift before strike");
    if(f==(button==4?8:6)){
     Check(m.Strike(side)>.96f&&m.Contact>0,"missed contact "+button);
     Check(m.Strike(-side)==(button==4?1:0),"wrong limb");
    }
    Check(Math.Abs(m.Yaw)<.1,"turned away from pointer on release");
   }
   Check(m.Paw==0&&m.Contact==0&&m.Windup==0,"missed recovery");
  }
  foreach(int dir in new[]{-1,1}){
   var m=new CursorMotion();
   for(int j=0;j<100;j++){
    m.Step(p,area,1,.01f,0,j==0?dir:0);
    if(j==24)Check(m.Curl>.96f&&Math.Sign(m.AngularSpeed)==dir,"mid-turn");
    if(j==65)Check(m.Curl==0&&m.Spin==0,"wheel did not settle");
   }
   m.Step(p,area,1,.016f,0,dir);
   for(int j=0;j<10;j++)m.Step(p,area,1,.016f,0,0);
   m.Step(p,area,1,.016f,1,0);
   for(int j=0;j<11;j++)m.Step(p,area,1,.016f,0,0);
   Check(m.Curl==0&&m.Spin==0&&m.Strike(1)>.98f,"wheel swallowed a click");
  }
  Console.WriteLine("CURSOR single, right, two-paw timing, direction and mid-roll interrupt OK");
 }
 static void Actions(){
  TimedActions();Reactions();
  var rect=new Rectangle(0,0,1800,1024);
  Check(!PetWindow.Immersive(rect,rect,true,0xcf0000),"maximized is not immersive");
  Check(!PetWindow.Immersive(rect,new Rectangle(0,30,1800,994),false,0),"framed client is not immersive");
  Check(PetWindow.Immersive(rect,rect,false,unchecked((int)0x80000000)),"protect full screen");
  Check(CursorMotion.WheelInput(0,360)==3&&CursorMotion.WheelInput(3,240)==4&&
    CursorMotion.WheelInput(4,-15)==-1,"coalesce and reverse raw wheel");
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
   Check(m.Spin<0&&m.AngularSpeed<0,"wheel reversal "+rate);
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
   var drag=new CursorMotion();
   for(int j=0;j<rate;j++)drag.Step(new Point(550,330),rect,1,next,0,0);
   for(int j=0;j<rate;j++)drag.Step(new Point(550,330),rect,1,next,1,0);
   Check(330-drag.Y>=24&&330-drag.Y<=34,"bring shoulders to click "+rate);
   Check(drag.Held<.01f,"stationary press became drag "+rate);
   for(int j=0;j<rate;j++)drag.Step(new Point(550+j*410/rate,330),rect,1,next,1,0);
   Check(drag.Held>.94f&&drag.X>900&&drag.Y<322,"drag with two paws and room for the pointer "+rate);
   for(int j=0;j<rate;j++)drag.Step(new Point(960,330),rect,1,next,0,0);
   Check(drag.Held<.01f&&drag.Paw==0&&Math.Abs(960-drag.X)+Math.Abs(330-drag.Y)>50,"back away after drop "+rate);
   var reel=new CursorMotion();
   for(int j=0;j<rate;j++){
    reel.Step(p,rect,1,next,0,j%(rate/10)==0?1:0);
    if(j>rate*.3)Check(reel.Curl>.85f,"uncurled during continuous wheel "+rate);
   }
   Check(reel.AngularSpeed>900,"wheel bursts should accelerate "+rate);
   for(int j=0;j<rate/8;j++)reel.Step(p,rect,1,next,0,j==0?-1:0);
   Check(reel.AngularSpeed<0&&reel.Curl>.85f,"reverse before previous turn finishes "+rate);
   for(int j=0;j<rate;j++)reel.Step(p,rect,1,next,0,0);
   Check(reel.Curl==0&&reel.Spin==0,"did not land upright "+rate);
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
  PetRig.ArticulationTest();PetRig.LedgeTest();
  int size=2*CursorArt.Canvas;
  using(var a=new CursorArt())using(var bmp=new Bitmap(size,size))
  using(var g=Graphics.FromImage(bmp)){
   var m=new CursorMotion();int seen=0;
   for(int i=0;i<300;i++){
    m.Step(new Point(600+(int)(Math.Sin(i*.13)*228),280),new Rectangle(0,0,1200,600),1,.016f,i==15?1:0,i==73?1:0,i>=165&&i<250);
    for(int k=0;k<PetRig.Count;k++){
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
     for(int k=0;k<PetRig.Count;k++){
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
 static bool SwitchForms(Form f,PetWindow pet,Rectangle box){
  // Show two *test-owned* foreground windows in turn. The initial draws
  // intentionally omit KeepAbove to reproduce the old presentation path.
  using(var other=new Form{StartPosition=FormStartPosition.Manual,Bounds=f.Bounds,
    ShowInTaskbar=false,TopMost=true,Text="DeskAlive   /   Drag test",BackColor=Color.AliceBlue}){
   var m=new CursorMotion();var time=Stopwatch.StartNew();
   int occluded=0,above=0,through=0,seen=0,activated=0;bool stolen=false;
   for(int pass=0;pass<4;pass++){
    var form=pass%2==0?other:f;
    if(!form.Visible)form.Show();
    form.Activate();form.BringToFront();Application.DoEvents();
    if(GetForegroundWindow()==form.Handle)activated++;
    long start=time.ElapsedMilliseconds;
    bool reproduced=false;
    while(time.ElapsedMilliseconds-start<600){
     long now=time.ElapsedMilliseconds,elapsed=now-start;
     var p=new Point(box.Left+300+(int)(84*Math.Sin(now*.006)),box.Top+186);
     m.Step(p,box,1,.016f,pass%2==0?1:0,0);
     pet.DrawBuddy(m,pass%2==0?0:5,1,true);
     var front=GetForegroundWindow();
     if(elapsed<110){
      if(Above(form.Handle,pet.Handle))reproduced=true;
     }else{
      pet.KeepAbove(now,front);
      if(GetForegroundWindow()!=front||front==pet.Handle)stolen=true;
      if(elapsed>245){
       seen++;
       if(Above(pet.Handle,form.Handle))above++;
       if(Host.WindowFromPoint(new Point((int)m.X,(int)m.Y))==form.Handle)through++;
      }
     }
     Application.DoEvents();Thread.Sleep(15);
    }
    if(reproduced)occluded++;
   }
   Console.WriteLine("CURSOR foreground: active="+activated+"/4 behind before repair="+occluded+"/4 above="+above+"/"+seen+" pass-through="+through+"/"+seen+" stole focus="+stolen);
   return occluded>0&&activated>0&&seen>20&&seen==through&&seen==above&&!stolen;
  }
 }
 static void Popup(bool switches){
  using(var f=new TestSurface{StartPosition=FormStartPosition.CenterScreen,Text="DeskAlive   /   Menu test",ClientSize=new Size(620,310),ShowInTaskbar=false,TopMost=true,BackColor=Color.Lavender})
  using(var pet=new PetWindow())using(var menu=new ContextMenu())
  using(var tick=new System.Windows.Forms.Timer{Interval=15}){
   foreach(string line in new[]{"View desktop","Sort by","Group by","Refresh","New folder","Show more options","Personalize","Settings"})menu.MenuItems.Add(line);
   f.Show();Application.DoEvents();
   var box=f.RectangleToScreen(f.ClientRectangle);var m=new CursorMotion();
   var origin=new Point(box.Left+255,box.Top+53);
   var pt=new Point(origin.X+50,origin.Y+147);
   m.Step(pt,box,1,.016f,0,0);pet.DrawBuddy(m,0,1,true);
   bool switched=!switches||SwitchForms(f,pet,box);
   if(switches)pet.DrawBuddy(m,0,1,true);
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
     pet.KeepAbove(now+4000,GetForegroundWindow());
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
   Check(switched,"foreground window coverage");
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
   if(args.Length==3&&(args[2]=="--popup"||args[2]=="--foreground")){Popup(args[2]=="--foreground");return 0;}
   if(args.Length==3&&args[2]=="--layer"){Layer();return 0;}
   var display=new[]{new DisplayInfo("A",new Rectangle(0,0,1920,1080),true,96)};
   using(var host=new Lagoon(false,dir,display))host.TestCursor(args.Length==3?args[2]:null);
   Motion();Actions();Pump();Render();return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
  finally{Directory.Delete(dir,true);}
 }
}
// Test against the same screen-space joints and unoutlined geometry that
// produced each frame. The white sticker edge cannot hide a severed limb.
sealed partial class PetRig {
 static float Distance(V a,V b){
  V d=a-b;return (float)Math.Sqrt(d.x*d.x+d.y*d.y);
 }
 void CheckPose(int frame){
  int legs=0,wings=0,arms=0,working=0;
  for(int i=0;i<boneCount;i++){
   if(skeleton[i].paint==0xe94387&&i+3<boneCount&&skeleton[i+1].paint==0x13b7ed){
    bool fore=Distance(skeleton[i].a,chest)<.01f;
    V root=skeleton[i].b,end=skeleton[i+3].b;
    CursorTests.Check(Distance(root,end)<=(fore?23.01f:25.01f),"paw beyond reach "+kind+" at "+frame);
    if(fore&&grip>.95f&&end.y>=root.y+4)working++;
    i+=3;legs++;
   }else if(skeleton[i].paint==0xeb4c80){
    CursorTests.Check(Distance(skeleton[i].a,skeleton[i+1].b)<=22.01f,"wing beyond reach "+frame);
    wings++;i++;
   }else if(skeleton[i].paint==0x68bfca){
    CursorTests.Check(Distance(skeleton[i].b,skeleton[i+8].b)<43.01f,"arm beyond reach "+frame);
    arms++;i+=8;
   }
  }
  bool bird=kind==4||kind==5;
  CursorTests.Check(kind==2?arms==8:bird?wings==2:legs==4,"missing limb "+kind+" at "+frame);
  if(grip>.95f&&!bird&&kind!=2)CursorTests.Check(working==2,"both front paws must pull "+kind+" at "+frame);
 }
 static unsafe int DetachedArea(Bitmap bmp,byte[] mask,int[] queue){
  int n=bmp.Width;
  var bits=bmp.LockBits(new Rectangle(0,0,n,n),System.Drawing.Imaging.ImageLockMode.ReadOnly,bmp.PixelFormat);
  try{
   for(int y=0;y<n;y++){
    byte* row=(byte*)bits.Scan0+y*bits.Stride;
    for(int x=0;x<n;x++)mask[y*n+x]=row[x*4+3]>=76?(byte)1:(byte)0;
   }
  }finally{bmp.UnlockBits(bits);}
  int largest=0,second=0;
  for(int k=0;k<mask.Length;k++){
   if(mask[k]==0)continue;
   int pos=0,end=1;mask[k]=0;queue[0]=k;
   while(pos<end){
    int index=queue[pos++];
    if(index<n||index>=mask.Length-n||index%n==0||index%n==n-1)return int.MaxValue;
    for(int j=index-n;j<=index+n;j+=n)for(int f=j-1;f<=j+1;f++){
     if(mask[f]!=0){mask[f]=0;queue[end++]=f;}
    }
   }
   if(end>largest){second=largest;largest=end;}else if(end>second)second=end;
  }
  return second;
 }
 internal static void FallTest(){
  var area=new Rectangle(0,0,1400,950);
  using(var rig=new PetRig())using(var bmp=new Bitmap(222,222))using(var g=Graphics.FromImage(bmp)){
   var mask=new byte[222*222];var queue=new int[222*222];
   foreach(int direction in new[]{-1,1})for(int species=0;species<PetRig.Count;species++){
    var pose=new CursorMotion{Bird=species==4||species==5};
    for(int i=0;i<185;i++){
     double a=direction*Math.Min(i,45)*9.15/60;
     pose.Step(new Point(680+(int)(90*Math.Cos(a)),460+(int)(90*Math.Sin(a))),area,1,1f/60,0,0);
     g.Clear(Color.Transparent);rig.Paint(g,pose,species,111,1.5f);rig.CheckPose(i);
     CursorTests.Check(DetachedArea(bmp,mask,queue)<=7,"fall anatomy "+species+" at "+i);
     if(i==100){
      V cheek=PosePoint(rig,rig.head.x,rig.head.y);
      CursorTests.Check(rig.lie>.99f&&cheek.y>3&&cheek.y<15,"resting cheek");
      if(species!=2)CursorTests.Check(cheek.x*direction>16&&rig.liftOff < -10,"back on ground");
     }
    }
    CursorTests.Check(rig.lie==0&&pose.Dizzy==0,"stood up");
   }
  }
  Console.WriteLine("FALL 2960 frames, two directions, contact, recovery and anatomy OK");
 }
 internal static void BirdTest(){
  var area=new Rectangle(0,0,1600,900);
  using(var rig=new PetRig())using(var bitmap=new Bitmap(222,222))
  using(var g=Graphics.FromImage(bitmap)){
   var mask=new byte[222*222];var queue=new int[222*222];
   foreach(int species in new[]{4,5})foreach(int hz in new[]{30,60,120}){
    var pose=new CursorMotion{Bird=true};
    float dt=1f/hz,top=100,bottom=-100;
    // A short click must actually reach the floor, even with no button held.
    foreach(int direction in new[]{-1,1}){
     var peck=new CursorMotion{Bird=true};
     for(int k=0;k<hz/2;k++)peck.Step(new Point(650,450),area,1,dt,0,0);
     int point=650+direction*48;
     float startY=0;
     for(int k=0;k<=hz/2;k++){
      peck.Step(new Point(point,450),area,1,dt,k==0?1:0,0);
      g.Clear(Color.Transparent);rig.Paint(g,peck,species,111,1.5f);
      if(k==0)startY=rig.head.y;
      if(k==(int)Math.Round(hz*.2)){
       V tip=PosePoint(rig,rig.head.x+rig.billVector.x,rig.head.y+rig.billVector.y);
       CursorTests.Check(rig.pitchBill*direction>.9f&&rig.head.y-startY>10,"ground nod");
       CursorTests.Check(tip.y>24&&tip.y<30&&Distance(tip,new V(point-peck.X,450-peck.Y,0))<1,"touch ground "+tip.y);
      }
     }
     CursorTests.Check(rig.dip==0&&rig.pitchBill==0,"peck recovery");
    }
    for(int i=0;i<4*hz;i++){
     float time=i*dt;int down=time<.5f?0:time<1.6f?1:time<2?0:time<2.6f?2:0;
     int x=(int)(360+Math.Min(.75f,Math.Max(0,time-.85f))*200+Math.Min(.92f,Math.Max(0,time-3))*850);
     pose.Step(new Point(x,450),area,1,dt,down,0);
     g.Clear(Color.Transparent);rig.Paint(g,pose,species,111,1.5f);rig.CheckPose(i);
     CursorTests.Check(DetachedArea(bitmap,mask,queue)<=7,"bird connection "+species+" at "+i);
     if(time>.76f&&time<1.57f){
      CursorTests.Check(rig.dip>.95f&&rig.WingHit(-1)==0&&rig.WingHit(1)==0,"left uses bill");
      float bx=rig.head.x+rig.billVector.x,by=rig.head.y+rig.billVector.y;
      float err=Distance(PosePoint(rig,bx,by),new V(x-pose.X,450-pose.Y,0));
      CursorTests.Check(err<2,"bill error "+err+" at "+time+" "+species+" "+hz);
      if(time>1.2f)CursorTests.Check(Math.Abs(rig.pitchBill)<.13f&&pose.AimY<13,"raised head while carrying");
     }
     if(time>2.25f&&time<2.56f)
      CursorTests.Check(rig.dip<.005f&&rig.WingHit(-1)>.99f&&rig.WingHit(1)==0,"right uses wing");
     if(time>3.32f&&time<3.88f){
      for(int k=0;k<rig.boneCount-1;k++)if(rig.skeleton[k].paint==0xeb4c80){
       float delta=rig.skeleton[k+1].b.y-rig.skeleton[k].a.y;
       top=Math.Min(top,delta);bottom=Math.Max(bottom,delta);
      }
     }
    }
    CursorTests.Check(bottom-top>18,"wing excursion "+(bottom-top));
    for(int k=0;k<hz/2;k++){
     pose.Step(new Point(1300-k*800/hz,450),area,1,dt,1,0);
     g.Clear(Color.Transparent);rig.Paint(g,pose,species,111,1.5f);rig.CheckPose(k);
     if(k*dt>.30f)CursorTests.Check(rig.air>.9f&&rig.dip>.95f&&rig.WingHit(-1)==0,"flying drag");
    }
   }
  }
 }
 static V PosePoint(PetRig rig,float x,float y){return new V(x*rig.cs-y*rig.ss,y*rig.cs+x*rig.ss-rig.liftOff,0);}
 internal static void LedgeTest(){
  const int n=222;
  var queue=new int[n*n];var mask=new byte[n*n];
  var area=new Rectangle(0,0,1800,1024);var window=new Rectangle(320,270,920,650);
  int hearts=0,climbing=0,playing=0,sleeping=0;
  using(var cat=new LedgeCat())
  using(var frame=new Bitmap(n,n,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
   foreach(int side in new[]{-1,1}){
    for(int i=0;i<480;i++){
     float time=i/30f;
     PetPose p=i<300?PetPose.At(area,window,side,time,.25f):new PetPose{Side=side};
     if(i>=300&&i<360)p.Rig.Tap=.5f+.5f*(float)Math.Cos(i*.22f);
     if(i>=360&&i<400)p.Rig.Wash=PetPose.Ease((i-360)/20f);
     if(i>=400)p.Nap=PetPose.Ease((i-400)/45f);
     cat.Render(frame,p,1f/30,new PointF(.08f,.1f),false);
     if(cat.Joy>0)hearts++;if(p.Grip>.8f)climbing++;if(p.Rig.Tap>.7f)playing++;if(p.Nap>.95f)sleeping++;
     int stray=DetachedArea(frame,mask,queue);
     CursorTests.Check(stray<=7,"window kitten detached pixels "+stray+" at "+i+" side "+side);
    }
   }
  }
  CursorTests.Check(hearts>0&&climbing>0&&playing>0&&sleeping>0,"ledge behaviours");
  Console.WriteLine("LEDGE 960 raw skeleton frames, both walls, hearts, play and sleep OK");
 }
 internal static void ArticulationTest(){
  const int n=222;
  int[] queue=new int[n*n];byte[] mask=new byte[n*n];int maxIsland=0,seen=0;
  using(var rig=new PetRig())using(var b=new Bitmap(n,n,System.Drawing.Imaging.PixelFormat.Format32bppPArgb))
  using(var screen=Graphics.FromImage(b)){
   var pose=new CursorMotion();var area=new Rectangle(0,0,1400,900);
   for(int i=0;i<300;i++){
    int down=i>=20&&i<44?1:i>=50&&i<61?2:i>=72&&i<93?4:i>=100&&i<198?1:0;
    int wheel=i>=211&&i<251&&i%5==0?(i<233?1:-2):0;
    int j=Math.Max(0,Math.Min(i-100,98));
    var p=new Point(680+(int)(287*Math.Sin(j*.076)),477+(int)(160*Math.Sin(j*.121)));
    if(i>=173&&i<194)p=new Point(1388,4);
    pose.Step(p,area,1,1f/60,down,wheel);
    for(int species=0;species<PetRig.Count;species++){
     screen.Clear(Color.Transparent);rig.Paint(screen,pose,species,n*.5f,1.5f);
     rig.CheckPose(i);
     int island=DetachedArea(b,mask,queue);maxIsland=Math.Max(island,maxIsland);
     CursorTests.Check(island<=7,"separate opaque island "+island+" species "+species+" at "+i);
     seen++;
    }
   }
  }
  Console.WriteLine("CURSOR "+seen+" raw poses, anatomy and connectivity OK, largest stray area "+maxIsland+" px");
  RollTest();
 }
 static void RollTest(){
  var area=new Rectangle(0,0,1400,900);
  using(var rig=new PetRig())using(var b=new Bitmap(222,222))
  using(var g=Graphics.FromImage(b)){
   foreach(int heading in new[]{0,-1,1})foreach(int wheel in new[]{1,-1}){
    var m=new CursorMotion();var p=new Point(650,480);
    for(int j=0;j<55;j++){p.X+=heading*5;m.Step(p,area,1,1f/60,0,0);}
    bool back=false,side=false;
    for(int j=0;j<42;j++){
     m.Step(p,area,1,1f/60,0,j==0?wheel:0);
     g.Clear(Color.Transparent);rig.Paint(g,m,0,111,1.5f);
     if(rig.headDepth<-.5f)back=true;
     if(Math.Abs(rig.ss)>.8f)side=true;
     CursorTests.Check(b.GetPixel(111,111).A>0,"missing torso in wheel turn");
    }
    CursorTests.Check(heading==0?back&&!side:!back&&side,"wrong roll axis");
    CursorTests.Check(rig.headDepth>.99f&&m.Curl==0,"face missing after wheel");
   }
  }
  Console.WriteLine("CURSOR rendered frontal and left/right profile rolls in both directions OK");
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
    for(int i=0;i<PetRig.Count;i++){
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
  book.CursorSpecies=PetRig.Fox;book.CursorEffects=false;book.CursorSize=132;SetBuddy(true);
  var copy=StyleBook.Read(bookFile);
  CursorTests.Check(!profileError,"profile write");
  CursorTests.Check(copy.CursorBuddy&&copy.CursorSpecies==PetRig.Fox&&!copy.CursorEffects&&copy.CursorSize==132&&!active&&buddy==null,"profile");
  SetBuddy(false);
  CursorTests.Check(!StyleBook.Read(bookFile).CursorBuddy,"off persists");
  Console.WriteLine("CURSOR bilingual picker, eight animals and isolated preferences OK");
 }
}
