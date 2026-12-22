using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;

class DisplayTest {
 public static void Check(bool ok,string label){
  if(!ok)throw new Exception(label);
  Console.WriteLine("PASS "+label);
 }
 public static DisplayInfo ScreenAt(int x,int y,int dpi,bool primary=false,string name=null,int w=960,int h=540){
  return new DisplayInfo(name??(primary?"A":"B"),new Rectangle(x,y,w,h),primary,dpi);
 }
 public static DisplayPlan[] Plan(DisplayInfo[] devices,DisplayRole role){
  DisplayPlan[] result;
  var reason=DisplayPlan.Create(devices,role,out result);
  if(reason!=AttachmentIssue.None)throw new Exception(reason.ToString());
  return result;
 }
 static void Coordinates(){
  var a=ScreenAt(0,0,96,true);
  var b=ScreenAt(-960,0,144);
  var left=new[]{a,b};
  var plans=Plan(left,DisplayRole.Secondary);
  var origin=new Point(-960,0);
  var icons=new List<Point>{new Point(120,60),new Point(1080,60),new Point(960,0),new Point(959,200)};
  var p=plans[0].Icons(left,icons,origin,76);
  var q=plans[1].Icons(left,icons,origin,76);
  Check(plans.Length==2&&plans[0].Scale==1&&plans[1].Scale==1.5f,"100/150 independent scale");
  Check(p.Count==2&&p[0]==new Point(136,85)&&p[1]==new Point(16,25),"primary icon and seam");
  Check(q.Count==2&&q[0]==new Point(128,81)&&q[1]==new Point(959,221),"left icon and boundary ownership");
  Check(plans[1].Local(new Point(-800,100))==new Point(160,100),"negative X pointer");
  var span=Plan(left,DisplayRole.Span);
  var joined=span[0].Icons(left,icons,origin,76);
  Check(span.Length==1&&span[0].Area==new Rectangle(-960,0,1920,540)&&joined.Count==4&&
        joined[0]==q[0]&&joined[1]==new Point(1096,85)&&span[0].Local(Point.Empty)==new Point(960,0),"span coordinates");
  var above=new[]{ScreenAt(0,0,144,true,"B"),ScreenAt(-70,-540,96,false,"A")};
  var stacked=Plan(above,DisplayRole.Primary);
  Check(stacked[0].Scale==1.5f&&stacked[1].Scale==1&&stacked[1].Local(new Point(66,-400))==new Point(136,140),"negative Y and exchanged scale");
  var all=new List<Point>{new Point(30,40),new Point(100,570),new Point(1010,10)};
  var top=stacked[1].Icons(above,all,new Point(-70,-540),76);
  Check(top.Count==1&&top[0]==new Point(46,65),"above icon in offset layout");
  Check(Plan(above,DisplayRole.Span)[0].Icons(above,all,new Point(-70,-540),76).Count==2,"skip empty virtual desktop gap");
  Check(!DisplayInfo.Same(left,new[]{a,ScreenAt(-960,0,96)})&&
        !DisplayInfo.Same(left,new[]{ScreenAt(0,0,96,true,"B"),ScreenAt(-960,0,144,false,"A")}),"detect DPI and identity changes with unchanged union");
  Check(!DisplayInfo.Same(left,new[]{a})&&DisplayInfo.Same(left,new[]{a,b}),"stable and disconnected snapshots");
  DisplayPlan[] unused;
  Check(DisplayPlan.Create(new[]{a,ScreenAt(960,0,0)},DisplayRole.Primary,out unused)==AttachmentIssue.Scaling&&
        DisplayPlan.Create(new[]{a,ScreenAt(960,0,336)},DisplayRole.Primary,out unused)==AttachmentIssue.Scaling,"bad or unsupported secondary scale");
  Check(DisplayPlan.Create(new[]{a,b,above[1]},DisplayRole.Primary,out unused)==AttachmentIssue.Monitors,"three displays unsupported");
 }
 public static DisplayInfo[] Pair4K(){
  return new[]{ScreenAt(0,0,144,true,"A",3840,2160),ScreenAt(3840,0,96,false,"B",3840,2160)};
 }
 static void Budget(){
  DisplayPlan[] plan;
  foreach(var size in new[]{new Size(5120,1440),new Size(1920,1920),new Size(1080,1920),new Size(2160,3840),new Size(5120,2880),new Size(7680,4320),new Size(4320,7680)}){
   foreach(int dpi in new[]{96,120,144,168,192,240,288}){
    var p=Plan(new[]{ScreenAt(0,0,dpi,true,"variable",size.Width,size.Height)},DisplayRole.Primary)[0];
    if(!DisplayPlan.WithinBudget(p.Canvas)||p.Scale*p.Factor!=dpi/96f||p.Local(new Point(size.Width-1,size.Height-1))!=new Point(p.Canvas.Width-1,p.Canvas.Height-1))throw new Exception("scaled display");
   }
   Check(true,"native or bounded canvas and pointer at seven DPIs "+size);
  }
  using(var layer=new Layer(IntPtr.Zero,new Size(40,30)){Factor=2})
  using(var src=new Bitmap(20,15))
  using(var dst=new Bitmap(40,30)){
   layer.Frame=src;src.SetPixel(19,14,Color.Purple);src.SetPixel(7,5,Color.Tomato);
   using(var g=Graphics.FromImage(dst)){layer.Copy(g,new Rectangle(7,5,13,10));}
   Check(dst.GetPixel(39,29).ToArgb()==Color.Purple.ToArgb()&&dst.GetPixel(14,10).ToArgb()==Color.Tomato.ToArgb()&&dst.GetPixel(13,10).A==0,"scaled dirty rectangle to final pixel");
  }
  Check(DisplayPlan.WithinBudget(new Size(4096,2048))&&!DisplayPlan.WithinBudget(new Size(4097,2048))&&
        !DisplayPlan.WithinBudget(new Size(int.MaxValue,int.MaxValue))&&!DisplayPlan.WithinBudget(new Size(0,1)),"96 MiB inclusive and overflow guard");
  Check(DisplayPlan.Create(Pair4K(),DisplayRole.Span,out plan)==AttachmentIssue.SpanBudget&&plan==null,"two 4K span rejected before allocating");
  Check(Plan(Pair4K(),DisplayRole.Primary).Length==2&&Plan(new[]{Pair4K()[0]},DisplayRole.Primary).Length==1,"independent and single 4K preflight only");
  var offset=new[]{ScreenAt(0,0,96,true,"A",2560,1440),ScreenAt(-2560,1100,96,false,"B",2560,1440)};
  Check(DisplayPlan.Create(offset,DisplayRole.Span,out plan)==AttachmentIssue.SpanBudget,"include unused bounding pixels");
  Check(Plan(new[]{ScreenAt(0,0,120,true,"A",3440,1440)},DisplayRole.Primary)[0].Scale==1.25f,"single ultrawide at 125 percent");
 }
 [STAThread] static int Main(){
  var root=Path.Combine(Path.GetTempPath(),"DeskAlive-Tests-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(root);
  try{
   Check(Environment.Is64BitProcess,"x64");
   Coordinates();Budget();
   var real=DisplayInfo.Capture();
   foreach(var d in real)Console.WriteLine("Physical display probe only {0} DPI={1} primary={2}",d.Bounds,d.Dpi,d.Primary);
   Check(real.Length>0&&real[0].Primary&&real[0].Dpi>0,"read-only native monitor probe");
   var devices=new[]{ScreenAt(0,0,96,true),ScreenAt(-960,0,144)};
   var single=new[]{devices[0]};
   using(var form=new Lagoon(false,root,single))form.CheckSingle();
   var store=new Startup(Application.ExecutablePath,root,root);
   store.Enable(new Preferences{Theme=16,Radius=72,Persian=false,Photo="sample",Wallpaper=true});
   try{
    using(var form=new Lagoon(false,root,devices))form.CheckDisplays(root,devices);
    using(var form=new Lagoon(false,root,single))form.CheckReopen(devices);
   }finally{store.Disable();}
   string path=Path.Combine(root,"bad.json");bool failed;
   foreach(var json in new[]{"null","{","{\"Slot\":3}","{\"Themes\":[13,999,10],\"Photos\":[null,null,null]}","{\"Photos\":null}"}){
    File.WriteAllText(path,json);
    var settings=DisplaySettings.Load(path,10,null,out failed);
    if(!failed||settings.Themes[1]!=10)throw new Exception("settings validation");
   }
   Check(true,"invalid saved profiles fall back to legacy settings");
   return 0;
  }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
  finally{Directory.Delete(root,true);}
 }
}

sealed partial class Lagoon {
 public void CheckSingle(){
  DisplayTest.Check(!login&&selected==DisplayRole.Primary&&!displayButtons[2].Enabled,"single screen secondary disabled");
  ChooseRole(DisplayRole.Secondary);Pick(4,0);
  DisplayTest.Check(selected==DisplayRole.Primary&&!File.Exists(settingsFile),"single screen cannot select Secondary or create a profile");
  ApplyPower(0,0);
  DisplayTest.Check(low&&!saver,"simulated unplug selects Eco");
  Mode(false);ApplyPower(0,1);
  DisplayTest.Check(!low&&saver,"manual mode persists while Battery Saver pauses");
  manual=false;ApplyPower(1,0);
  DisplayTest.Check(!low&&!saver,"simulated AC resumes automatic Balanced");
 }
 public void CheckDisplays(string root,DisplayInfo[] devices){
  DisplayTest.Check(login&&!restore&&chosen==16&&radius==72&&!fa&&photo=="sample","restore v0.3.1 settings without activating");
  Pick(0,10);ChooseRole(DisplayRole.Secondary);Pick(1,13);
  PrepareSurfaces(DisplayTest.Plan(devices,selected));
  try{
   var a=surfaces[0];var b=surfaces[1];
   a.Exposed=true;b.Exposed=false;
   var pointer=new Point(-800,100);
   DisplayTest.Check(b.Pointer(pointer)==new Point(160,100)&&b.Pointer(new Point(20,50))==new Point(160,100),"pointer stays on its own screen");
   a.Draw(pointer,.04f,false);b.Draw(pointer,.04f,false);
   DisplayTest.Check(a.Scene.Renders>0&&b.Scene.Renders==0,"covered independent surface skipped");
   b.Exposed=true;b.Draw(pointer,.04f,false);
   DisplayTest.Check(b.Scene.Renders>0&&b.Scene.Scale==1.5f,"re-exposed surface resumes at its DPI");
   Pick(0,20);
   DisplayTest.Check(a.Scene.ThemeId==10&&b.Scene.ThemeId==20,"independent offscreen scene choices");
   // Simulate loss of the second screen during pause. No window is ever
   // attached and the actual retry timer never runs in this fixture.
   active=paused=true;
   ReplaceDisplays(new[]{devices[0]});
   DisplayTest.Check(paused&&recover&&surfaces.Count==0&&!tray.Visible&&!displayButtons[2].Enabled,"paused unplug releases old views and schedules retry");
   ReplaceDisplays(devices);
   DisplayTest.Check(recover&&selected==DisplayRole.Secondary&&surfaces.Count==0,"reconnect before retry uses fresh topology");
  }finally{End();}
  ChooseRole(DisplayRole.Span);Pick(3,16);
  PrepareSurfaces(DisplayTest.Plan(devices,selected));
  try{
   var span=surfaces[0];span.Exposed=true;
   span.Scene.Set(new List<Point>{new Point(930,200),new Point(990,200)},true);
   span.Draw(Point.Empty,.04f,false);
   DisplayTest.Check(surfaces.Count==1&&span.Scene.Links==1&&span.Scene.Renders>0,"span renders linked islands across seam");
  }finally{End();}
  var testImage=Path.Combine(root,"test.png");
  using(var bmp=new Bitmap(16,12)){bmp.Save(testImage,System.Drawing.Imaging.ImageFormat.Png);}
  ChooseRole(DisplayRole.Primary);Pick(2,11);Photo(testImage);
  ChooseRole(DisplayRole.Secondary);
  DisplayTest.Check(!profileError&&chosen==20&&photo=="sample"&&profiles.Photos[1]==testImage&&profiles.Themes[0]==16,"separate photo paths and span theme");
  var swapped=new[]{DisplayTest.ScreenAt(0,0,144,true,"B"),DisplayTest.ScreenAt(960,0,96,false,"A")};
  ReplaceDisplays(swapped);
  DisplayTest.Check(selected==DisplayRole.Secondary&&chosen==20&&displays[0].Device=="B","choices follow role on primary switch");
  ReplaceDisplays(new[]{swapped[0]});
  DisplayTest.Check(selected==DisplayRole.Primary&&!displayButtons[2].Enabled&&photo==testImage,"disconnect falls back to primary");
  ReplaceDisplays(devices);
  DisplayTest.Check(selected==DisplayRole.Secondary&&displayButtons[2].Enabled&&chosen==20,"reconnection restores secondary");
  ReplaceDisplays(DisplayTest.Pair4K());
  ChooseRole(DisplayRole.Span);
  DisplayTest.Check(issue==AttachmentIssue.SpanBudget&&error&&selected==DisplayRole.Secondary&&surfaces.Count==0&&
                    status.Text.Contains("96")&&displayButtons[1].Enabled,"rejected span keeps independent settings available");
  Preview();
  DisplayTest.Check(demo!=null&&!active,"preview still available");
  DropDemo();
 }
 public void CheckReopen(DisplayInfo[] devices){
  DisplayTest.Check(!profileError&&File.Exists(settingsFile),"valid display profile after restart");
  DisplayTest.Check(selected==DisplayRole.Primary&&chosen==11&&!displayButtons[2].Enabled,"restart with one display");
  DisplayTest.Check(File.Exists(photo),"restore synthetic primary photo");
  ReplaceDisplays(devices);
  DisplayTest.Check(selected==DisplayRole.Secondary&&chosen==20&&profiles.Themes[0]==16&&profiles.Themes[1]==11,"round trip all roles");
 }
}
