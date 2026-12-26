using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Threading;
using System.Runtime.InteropServices;

class CursorTests {
 internal static void Check(bool ok,string detail){if(!ok)throw new Exception(detail);}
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
  Check(m.Joy>.5f,"gentle petting");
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
     for(int j=0;j<size;j+=4)
      Check(bmp.GetPixel(j,0).A==0&&bmp.GetPixel(j,size-1).A==0&&bmp.GetPixel(0,j).A==0&&bmp.GetPixel(size-1,j).A==0,"clipped "+k+" at "+i);
     seen++;
    }
   }
   Console.WriteLine("CURSOR "+seen+" sprite frames OK");
  }
 }
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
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
   if(args.Length==3&&args[2]=="--layer"){Layer();return 0;}
   var display=new[]{new DisplayInfo("A",new Rectangle(0,0,1920,1080),true,96)};
   using(var host=new Lagoon(false,dir,display))host.TestCursor(args.Length==3?args[2]:null);
   Motion();Render();return 0;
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
     foreach(Control c in picker.Controls)CursorTests.Check(picker.ClientRectangle.Contains(c.Bounds),"outside");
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
