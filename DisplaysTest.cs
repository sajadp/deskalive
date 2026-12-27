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
  for(int n=2;n<=4;n++){
   var monitors=new[]{a,b,ScreenAt(0,-540,144,false,"Top"),ScreenAt(960,0,96,false,"Right")};
   Array.Resize(ref monitors,n);
   var plan=Plan(monitors,DisplayRole.Span)[0];
   var originOnPrimary=plan.Local(monitors[0].Bounds.Location);
   Check(plan.Stage==new Rectangle(originOnPrimary,monitors[0].Bounds.Size),"span actor stays on one screen "+n);
   foreach(int id in Worlds.Pals)foreach(int x in new[]{0,5000,10000})
    Check(plan.Stage.Contains(CornerRig.Layout.At(plan.Stage,id,x,10000-x).Dirty),"bounded anchor "+n+" / "+id);
  }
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
  var aboveThird=ScreenAt(0,-540,120,false,"C");
  var triple=new[]{a,b,aboveThird};
  var extra=Plan(triple,(DisplayRole)3);
  Check(extra.Length==3&&(int)extra[2].Role==3&&extra[2].Scale==1.25f&&extra[2].Local(new Point(56,-436))==new Point(56,104),"third monitor uses local DPI and negative Y");
  var trio=Plan(triple,DisplayRole.Span)[0];
  Check(trio.Area==new Rectangle(-960,-540,1920,1080)&&trio.Area==DisplayPlan.Desktop(triple),"span includes left and top monitors");
  var raw=new List<Point>{new Point(10,30),new Point(1040,24),new Point(40,650),new Point(1100,640)};
  var topIcons=extra[2].Icons(triple,raw,trio.Area.Location,76);
  Check(topIcons.Count==1&&topIcons[0]==new Point(90,45)&&trio.Icons(triple,raw,trio.Area.Location,76).Count==3,"third icon inset and empty quadrant exclusion");
  Check(DisplayPlan.Create(new[]{a,b,ScreenAt(-1100,0,96)},DisplayRole.Primary,out unused)==AttachmentIssue.Monitors&&unused==null,"reject overlap of non-primary screens");
  Check(DisplayPlan.Create(new[]{a,b,ScreenAt(960,0,96,true)},DisplayRole.Primary,out unused)==AttachmentIssue.Monitors,"reject multiple primary screens");
  Check(DisplayPlan.Create(new[]{a,b,ScreenAt(960,0,0)},DisplayRole.Primary,out unused)==AttachmentIssue.Scaling,"check DPI on every screen");
  Check(DisplayPlan.Create(new DisplayInfo[0],DisplayRole.Primary,out unused)==AttachmentIssue.Monitors,"empty snapshot is not a desktop");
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
  foreach(int count in new[]{3,4,6,8,12}){
   var wall=new DisplayInfo[count];
   for(int i=0;i<count;i++)wall[i]=ScreenAt(i%4*3840,i/4*2160,96+24*(i%5),i==0,"4K-"+i,3840,2160);
   Check(DisplayPlan.Create(wall,DisplayRole.Span,out plan)==AttachmentIssue.SpanBudget&&plan==null,"full span refused before allocation x"+count);
   var bounded=Plan(wall,(DisplayRole)count);long bytes=0;
   for(int i=0;i<count;i++){
    var p=bounded[i];bytes+=p.Bytes;
    if(p.Bytes>DisplayPlan.BufferLimit||p.Scale*p.Factor!=wall[i].Scale||
       p.Local(new Point(p.Area.Right-1,p.Area.Bottom-1))!=new Point(p.Canvas.Width-1,p.Canvas.Height-1))throw new Exception("wall bounds");
   }
   Check(bounded.Length==count&&bytes<=DisplayPlan.TotalLimit,"independent wall within total bitmap budget x"+count);
  }
  var hd=new[]{ScreenAt(0,0,96,true,"A",1920,1080),ScreenAt(-1920,0,144,false,"B",1920,1080),
    ScreenAt(1920,0,120,false,"C",1920,1080),ScreenAt(3840,0,192,false,"D",1920,1080)};
  Check(Plan(hd,DisplayRole.Span)[0].Canvas==new Size(7680,1080)&&Array.TrueForAll(Plan(hd,(DisplayRole)4),p=>p.Factor==1),"four HD screens at full resolution");
  var offset=new[]{ScreenAt(0,0,96,true,"A",2560,1440),ScreenAt(-2560,1100,96,false,"B",2560,1440)};
  Check(DisplayPlan.Create(offset,DisplayRole.Span,out plan)==AttachmentIssue.SpanBudget,"include unused bounding pixels");
  Check(Plan(new[]{ScreenAt(0,0,120,true,"A",3440,1440)},DisplayRole.Primary)[0].Scale==1.25f,"single ultrawide at 125 percent");
 }
 public static DisplayInfo[] Quad(){
  return new[]{ScreenAt(0,0,96,true,"A"),ScreenAt(-960,0,144,false,"B"),
   ScreenAt(0,-960,120,false,"C",540,960),ScreenAt(960,0,192,false,"D")};
 }
 static void Many(string root){
  var four=Quad();
  var prior=new[]{four[0],four[1]};
  using(var form=new Lagoon(false,root,prior))form.OldProfile();
  using(var form=new Lagoon(false,root,four))form.MoreDisplays(four);
  using(var form=new Lagoon(false,root,four))form.ReopenMany(four);
 }
 [STAThread] static int Main(){
  var root=Path.Combine(Path.GetTempPath(),"DeskAlive-Tests-"+Guid.NewGuid().ToString("N"));
  Directory.CreateDirectory(root);
  try{
   Check(Environment.Is64BitProcess,"x64");
   Coordinates();Budget();Many(Path.Combine(root,"multiple"));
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
 public void OldProfile(){
  Pick(4,0);ChooseRole(DisplayRole.Secondary);Pick(3,16);
  profiles.RugSize[2]=61;SaveRole();SaveBook();
  DisplayTest.Check(profiles.Themes.Length==3&&book.Looks.Length==3,"write compatible two-display profile");
 }
 public void MoreDisplays(DisplayInfo[] four){
  DisplayTest.Check(profiles.Themes.Length==5&&profiles.RugSize[2]==61&&chosen==16&&profiles.Themes[1]==0,"expand legacy settings on first four-screen start");
  DisplayTest.Check(monitorPicker.Enabled&&monitorPicker.Items.Count==5&&!displayButtons[2].Enabled,"all monitors and Span in the picker");
  foreach(bool persian in new[]{true,false}){
   fa=persian;Labels();
   DisplayTest.Check(!monitorPicker.Bounds.IntersectsWith(title.Bounds)&&!monitorPicker.Bounds.IntersectsWith(play.Bounds)&&
    monitorPicker.Items[3].Contains("540")&&monitorPicker.Items[3].Contains(persian?"بالا":"Above"),"localized non-overlapping picker "+persian);
  }
  monitorPicker.SelectedIndex=3;Pick(9,25);
  profiles.RugX[3]=1620;profiles.RugStyle[3]=2;profiles.RugPhotos[3]="third.png";
  book.Plans[3].Enabled=true;
  monitorPicker.SelectedIndex=4;Pick(5,21);
  DisplayTest.Check((int)selected==4&&profiles.Themes[3]==25&&profiles.Themes[4]==21,"independent selections on third and fourth screens");
  PrepareSurfaces(DisplayTest.Plan(four,selected));
  try{
   var third=surfaces[2];var fourth=surfaces[3];
   var cursor=new Point(40,-600);
   DisplayTest.Check(third.Pointer(cursor)==new Point(40,360)&&third.Pointer(new Point(980,0))==new Point(40,360)&&
      fourth.Pointer(new Point(980,0))==new Point(20,0),"third and fourth keep separate pointers");
   third.Exposed=true;third.Draw(cursor,.04f,false);fourth.Draw(cursor,.04f,false);
   DisplayTest.Check(third.Scene.Renders>0&&fourth.Scene.Renders==0&&fourth.Scene.Scale==2,"render exposed screens only");
   RunSchedule(8000,new DateTime(2026,5,1,7,1,0));
   DisplayTest.Check(third.Scene.ThemeId==21&&profiles.Themes[3]==21&&profiles.Themes[1]==0,"third display daily schedule");
   book.Plans[3].Enabled=false;
  }finally{End();}
  monitorPicker.SelectedIndex=0;Pick(3,16);
  profiles.BeaconDisplay=3;
  var union=DisplayPlan.Desktop(four);
  var pt=profiles.Beacon(four,selected,union.Size,1,false);
  DisplayTest.Check(pt.X==2400&&pt.Y==1230,"lighthouse on fourth screen in Span");
  var pair=new[]{four[0],four[1]};
  ReplaceDisplays(pair);
  DisplayTest.Check(profiles.BeaconIndex(2)==0&&profiles.BeaconDisplay==3&&selected==DisplayRole.Span,"unplugged beacon falls back without losing target");
  ReplaceDisplays(four);
  monitorPicker.SelectedIndex=3;Pick(9,25);book.Pin=true;SaveBook();SaveRole();
  var swapped=new[]{DisplayTest.ScreenAt(0,0,120,true,"C"),four[3],four[1],DisplayTest.ScreenAt(0,-540,96,false,"A")};
  ReplaceDisplays(swapped);
  DisplayTest.Check(selected==DisplayRole.Primary&&chosen==25&&profiles.RugStyle[1]==2&&profiles.RugX[1]==1620&&profiles.RugPhotos[1]=="third.png"&&profiles.BeaconDisplay==1,"pinned settings follow a four-way permutation");
  ReplaceDisplays(new[]{four[0],four[1],four[3]});
  DisplayTest.Check(selected==DisplayRole.Primary&&chosen==0&&profiles.Slot==4,"temporarily disconnected pinned monitor");
  var replacement=new[]{four[0],four[1],DisplayTest.ScreenAt(0,-540,144,false,"E"),four[3]};
  ReplaceDisplays(replacement);ReplaceDisplays(four);
  DisplayTest.Check((int)selected==3&&chosen==25&&profiles.RugX[3]==1620&&profiles.Themes[4]==21,"reconnect restores displaced screen and fourth display");
  ChooseRole((DisplayRole)9);
  DisplayTest.Check((int)selected==3,"reject nonexistent picker target");
  SaveBook();SaveRole();
 }
 public void ReopenMany(DisplayInfo[] four){
  DisplayTest.Check(!profileError&&(int)selected==3&&chosen==25&&book.Pin&&profiles.BeaconDisplay==3&&book.Devices[4]=="D","restart preserves profiles, pinned devices and beacon");
  ChooseRole(DisplayRole.Span);
  var big=new[]{DisplayTest.Pair4K()[0],DisplayTest.Pair4K()[1],DisplayTest.ScreenAt(-3840,0,144,false,"C",3840,2160)};
  book.Pin=false;ReplaceDisplays(big);
  DisplayTest.Check(selected==DisplayRole.Primary&&profiles.Slot==0,"oversize saved Span falls back to independent on docking");
  monitorPicker.SelectedIndex=0;
  DisplayTest.Check(error&&issue==AttachmentIssue.SpanBudget&&monitorPicker.SelectedIndex==1,"oversize Span shows warning and rolls back picker");
  monitorPicker.SelectedIndex=3;
  DisplayTest.Check(!error&&(int)selected==3,"independent mode available after rejection");
  ReplaceDisplays(new[]{four[0]});
  DisplayTest.Check(!monitorPicker.Enabled&&!displayButtons[2].Enabled&&selected==DisplayRole.Primary,"four to one hides unavailable choices");
  ReplaceDisplays(four);
  DisplayTest.Check((int)selected==3&&monitorPicker.Enabled,"one to four restores third selection");
 }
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
