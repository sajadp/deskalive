using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
class RevisionTests {
 public static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("REV "+name+" OK");}
 static DisplayInfo[] Dual(){
  return new[]{new DisplayInfo("A",new Rectangle(0,0,1920,1080),true,96),
    new DisplayInfo("B",new Rectangle(-2560,-200,2560,1440),false,144)};
 }
 static void Models(){
  var settings=new DisplaySettings();var screens=Dual();
  var pt=settings.Beacon(screens,DisplayRole.Span,new Size(4480,1440),1,false);
  Check(pt.X==3520&&pt.Y==740,"span beacon primary with negative origin");
  settings.BeaconDisplay=1;
  Check(settings.Beacon(screens,DisplayRole.Span,new Size(4480,1440),1,false).X==1280,"span second panel");
  screens[1]=new DisplayInfo("B",new Rectangle(0,-1080,1920,1080),false,96);
  Check(settings.Beacon(screens,DisplayRole.Span,new Size(1920,2160),1,false).Y==540,"vertical span");
  var a=new List<Point>{new Point(40,30),new Point(120,31)};
  var icons=new IconSnapshot();var none=new List<Point>();var half=new List<Point>{a[0]};
  Check(icons.Accept(a,true,0)&&!icons.Accept(none,false,200)&&!icons.Accept(a,false,300)&&
   !icons.Accept(half,false,500)&&!icons.Accept(a,false,800)&&!icons.Accept(half,false,1100)&&icons.Accept(half,false,2000)&&
   !icons.Accept(none,false,2200)&&icons.Accept(none,false,3900),"ignore Explorer churn but accept persistent removals");
  var quick=new IconSnapshot();
  Check(quick.Accept(half,true,0)&&quick.Accept(new List<Point>{new Point(450,130)},false,1)&&
   quick.Accept(a,false,2)&&!quick.Accept(half,false,3)&&quick.Accept(half,false,230),"instant single move, batch add and stable removal");
  foreach(int theme in new[]{0,9,16})using(var shore=new Scene(new Size(960,540),1,theme)){
   shore.Set(a,true);shore.Tick(Point.Empty,.033f);
   var pass=shore.TerrainPasses;var changed=new List<Point>(a){new Point(639,264)};
   shore.Set(changed,false);shore.Tick(Point.Empty,.033f);
   Check(shore.Revealing&&shore.TerrainPasses==pass+1,"one contour pass "+theme);
   for(int k=0;k<8;k++)shore.Tick(Point.Empty,.033f);
   Check(!shore.Revealing&&shore.TerrainPasses==pass+1&&shore.Water.GetPixel(639,264)!=shore.Land.GetPixel(639,264),"finished shore reveal "+theme);
   shore.Set(half,false);shore.Tick(Point.Empty,.033f);
   shore.Set(changed,false);shore.Tick(Point.Empty,.033f);
   shore.Change(11);shore.Tick(Point.Empty,.033f);
   Check(!shore.Revealing,"interrupted reveal cleared "+theme);
  }
  using(var s=new Scene(new Size(800,450),1,16)){
   s.polar.Move(new PointF(200,200),true);s.Set(a,true);s.Tick(Point.Empty,.04f);
   s.polar.Move(new PointF(600,200),false);
   for(int i=0;i<8;i++)s.Tick(Point.Empty,.05f);
   var m=s.polar.Center;Check(m.X>200&&m.X<600&&m.Y<200,"animated lighthouse lift");
   for(int i=0;i<24;i++)s.Tick(Point.Empty,.05f);
   Check(s.polar.Center==new PointF(600,200),"lighthouse settled");
  }
  using(var aurora=new Aurora(new Size(5120,1440))){
   var sz=aurora.Resolution;
   Check(sz.Width>=2300&&sz.Height>=410&&sz.Width*sz.Height<=1150000,"panoramic aurora field budget");
  }
  using(var aa=new Aurora(new Size(640,360)))using(var ab=new Aurora(new Size(640,360)))
  using(var light=new Bitmap(640,360))using(var quiet=new Bitmap(640,360)){
   aa.Draw(light,Point.Empty,.05f,true,false,1);ab.Draw(quiet,Point.Empty,.05f,true,false,0);
   float delta=0;for(int y=4;y<250;y+=5)for(int x=4;x<640;x+=5)delta+=light.GetPixel(x,y).GetBrightness()-quiet.GetPixel(x,y).GetBrightness();
   Check(delta>10&&new WorldOptions().Audio==1,"pulse brightens rear curtain, playback default");
  }
  using(var s=new Scene(new Size(640,360),1,21)){
   s.Set(none,true);var p=new WorldPreset{Theme=21,Weather=1};
   var garden=((Studio)typeof(Scene).GetField("studio",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(s)).garden;
   foreach(int hour in new[]{12,0}){
    s.Configure(p,SkyState.At(new DateTime(2026,4,10,hour,0,0),p));
    for(int j=0;j<16;j++)s.Tick(new Point(100,120),.05f);
    float x=garden.Leader.X;
    for(int j=0;j<23;j++)s.Tick(new Point(530,120),.05f);
    Check(garden.Leader.X>x+120&&garden.Followers==(hour==12?3:5),"garden chase at hour "+hour);
   }
  }
 }
 [STAThread]static int Main(){
  string dir=Path.Combine(Path.GetTempPath(),"DeskAlive-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try{
   Models();
   Application.EnableVisualStyles();
   using(var form=new Lagoon(false,dir,Dual()))form.ExerciseDisplays();
   using(var form=new Lagoon(false,dir,Dual()))form.RestoredDisplays();
   return 0;
  }catch(Exception ex){Console.WriteLine(ex);return 1;}
  finally{Directory.Delete(dir,true);}
 }
}
sealed partial class Lagoon{
 internal void ExerciseDisplays(){
  ShowInTaskbar=false;Opacity=0;Show();timer.Stop();Preview();
  RevisionTests.Check(autostart.Visible&&startupText.Visible&&!autostart.Bounds.IntersectsWith(resources.Bounds),"startup switch on main view");
  RevisionTests.Check(tiles.Length==10&&Array.TrueForAll(tiles,t=>t.Visible),"all ten built-in wallpapers visible");
  RevisionTests.Check(!book.Companion&&petToggle.Visible&&!petToggle.Selected,"window kitten off by default");
  petToggle.PerformClick();RevisionTests.Check(book.Companion&&petToggle.Selected&&!active,"one click kitten preference");
  Pick(Worlds.Tile(25),25);
  RevisionTests.Check(audioMode.Visible&&sensitivity.Visible&&options.Audio==1,"aurora meter controls");
  audioMode.PerformClick();RevisionTests.Check(options.Audio==2&&options.MicSelected,"both sources selected");
  audioMode.PerformClick();RevisionTests.Check(options.Audio==3,"microphone alone");
  audioMode.PerformClick();
  RevisionTests.Check(options.Audio==0&&!sensitivity.Enabled,"audio can be disabled");
  ChooseRole(DisplayRole.Secondary);Pick(Worlds.Tile(24),24);
  RevisionTests.Check(windows.Visible&&choose.Visible,"rug desktop source controls");
  ChooseRole(DisplayRole.Span);Pick(3,16);
  RevisionTests.Check(beaconSide.Visible&&beaconHome.Visible,"beacon span display switch");
  beaconSide.PerformClick();
  PositionBeacon(new Point(art.Width/4,art.Height/2));
  RevisionTests.Check(profiles.BeaconDisplay==1&&profiles.BeaconX[0]>=2470&&profiles.BeaconX[0]<=2500,"span positioning through preview");
  ChooseRole(DisplayRole.Primary);
  RevisionTests.Check(chosen==25&&profiles.Themes[2]==24&&profiles.Themes[0]==16,"role changes preserve choices");
  SaveWorld();Close();
 }
 internal void RestoredDisplays(){
  RevisionTests.Check(chosen==25&&profiles.Themes[2]==24&&profiles.Themes[0]==16,"per-screen themes persist");
  RevisionTests.Check(profiles.BeaconDisplay==1&&profiles.BeaconX[0]>=2470&&profiles.BeaconX[0]<=2500,"beacon position persists");
  RevisionTests.Check(options.Audio==0,"audio preference persists");
  RevisionTests.Check(book.Companion&&petToggle.Selected,"window kitten toggle saved");
  TogglePet();RevisionTests.Check(!book.Companion&&!petToggle.Selected,"window kitten off");
 }
}
