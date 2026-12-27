using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Windows.Forms;
sealed class WorldTests {
 internal static void Check(bool pass,string test){
  if(!pass)throw new Exception(test);Console.WriteLine("WORLD "+test+" OK");
 }
 static void CoastAndSky(){
  var size=new Size(1100,640);
  using(var scene=new Scene(size,1,9)){
   var p=new WorldPreset{Theme=9,Weather=1,Boats=5,Birds=9};
   scene.Configure(p,SkyState.At(DateTime.Now,p));
   var points=new List<Point>{new Point(175,215),new Point(260,215),new Point(175,305),new Point(840,195),new Point(785,492)};
   scene.Set(points,true);scene.Tick(Point.Empty,.05f);
   var v=scene.Guests;
   Check(v.Mooring.HasValue&&v.Mooring.Value.X<510&&v.Swimmers>=2&&v.Swimmers<=4,"lenj by largest beach and swimmers by small cays");
   for(int k=0;k<12;k++)scene.Tick(new Point(520,315),.06f);
   Check(v.Count>0&&v.Count<=v.Damage.Length,"bounded guest regions at maximum boat and bird settings");
   points.Clear();points.AddRange(new[]{new Point(215,210),new Point(835,275),new Point(920,275),new Point(920,362)});
   scene.Set(points,false);
   for(int k=0;k<12;k++)scene.Tick(new Point(520,315),.06f);
   Check(v.Mooring.HasValue&&v.Mooring.Value.X>610&&v.Swimmers>=1,"lenj follows regrouped icons");
   scene.Set(new List<Point>(),true);
   Check(!v.Mooring.HasValue&&v.Swimmers==0,"no stale anchorage");
   scene.Change(0);scene.Tick(new Point(300,170),.05f);scene.Tick(new Point(435,170),.05f);
   Check(v.Waves==1&&!v.Mooring.HasValue,"lagoon movement creates local wave");
   for(int k=0;k<48;k++)scene.Tick(new Point(435,170),.05f);
   Check(v.Waves==0&&v.Count==0,"quiet water loses the last ripple");
  }
  using(var still=new Scene(new Size(720,405),1,25))
  using(var music=new Scene(new Size(720,405),1,25)){
   var cursor=new Point(347,187);
   music.AudioLevel=.7f;music.AudioBeat=.9f;
   for(int k=0;k<4;k++){still.Tick(cursor,.06f);music.Tick(cursor,.06f);}
   long lift=0;
   for(int y=0;y<400;y+=5)for(int x=0;x<720;x+=4){
    var a=still.Frame.GetPixel(x,y);var b=music.Frame.GetPixel(x,y);
    if(a.R>b.R||a.G>b.G||a.B>b.B)throw new Exception("audio moved a curtain");
    lift+=b.G-a.G;
   }
   Check(lift>10000&&music.Air.VisibleCount==0,"aurora brightness follows sound without bars or motion changes");
   music.AudioLevel=music.AudioBeat=0;
   for(int k=0;k<22;k++){still.Tick(cursor,.06f);music.Tick(cursor,.06f);}
   Check(Pixels(still.Frame)==Pixels(music.Frame),"aurora returns to the silent frame");
  }
 }
 static void Textile(string dir){
  var legacy=Path.Combine(dir,"legacy.json");bool bad;
  File.WriteAllText(legacy,"{\"Slot\":2,\"Themes\":[10,20,11],\"Photos\":[null,null,null]}");
  var p=DisplaySettings.Load(legacy,22,null,out bad);
  Check(!bad&&p.RugSize[1]==78&&p.Themes[1]==20,"older display settings acquire rug defaults");
  p.RugStyle[2]=2;p.RugSize[1]=95;p.RugX[2]=305;p.RugY[1]=9765;p.Write(legacy);
  p=DisplaySettings.Load(legacy,22,null,out bad);
  Check(!bad&&p.RugStyle[1]==0&&p.RugStyle[2]==2&&p.RugSize[2]==78&&p.RugX[2]==305&&p.RugY[1]==9765,"independent rug profiles");
  p.RugSize[1]=101;Check(!p.Valid(),"invalid rug size");p.RugSize=null;Check(!p.Valid(),"null rug size");
  foreach(var area in new[]{new Rectangle(-1920,0,1920,1040),new Rectangle(0,-3840,2160,3840),new Rectangle(0,0,5120,1440),new Rectangle(-960,0,960,960)}){
   foreach(int size in new[]{25,78,95})foreach(int xy in new[]{0,5000,10000}){
    var r=Carpet.Fit(area,size,xy,xy);
    if(!area.Contains(r)||Math.Abs(r.Width*436.0/680-r.Height)>1.1)throw new Exception("rug overflow");
   }
   Check(true,"rug work area "+area);
  }
  var values=new HashSet<int>();
  for(int style=0;style<3;style++){
   var rug=new Carpet(style);
   using(var b=new Bitmap(Carpet.BufferSide,Carpet.BufferSide)){
    rug.Set(new PointF(590,349));rug.Paint(b,rug.TextureBounds());
    int hash=37;
    for(int i=72;i<600;i+=7)hash=unchecked(hash*113+b.GetPixel(i,196).ToArgb());
    Check(values.Add(hash),"unique weave "+style);
    Check(rug.Covered(new Point(340,218))&&!rug.Covered(new Point(672,430)),"turned corner "+style);
    foreach(var tip in new[]{new PointF(180,-101),new PointF(-132,215),new PointF(-455,-292)}){
     rug.Set(tip);var rect=rug.TextureBounds();
     Check(rect.Contains(Point.Round(tip))&&rect.Width<=Carpet.BufferSide&&rect.Height<=Carpet.BufferSide,"overhang bounds "+tip);
     rug.Paint(b,rect);
     using(var outline=rug.Outline(new Size(Carpet.W,Carpet.H))){
      bool outside=false;
      for(int y=rect.Top+2;y<rect.Bottom-1;y+=6)for(int x=rect.Left+2;x<rect.Right-1;x+=8){
       bool hit=rug.Covered(new Point(x,y));
       if(hit&&(x< -5||y< -5)&&outline.IsVisible(x,y)&&b.GetPixel(x-rect.Left,y-rect.Top).ToArgb()!=unchecked((int)0xff352635))outside=true;
       if(hit!=outline.IsVisible(x,y)&&Math.Abs(rug.Distance(x,y))>2){
        if(rug.Covered(new Point(x-2,y-2))==hit&&rug.Covered(new Point(x+2,y+2))==hit&&
           rug.Covered(new Point(x+2,y-2))==hit&&rug.Covered(new Point(x-2,y+2))==hit)throw new Exception("protruding grip hit region");
       }
      }
      Check(outside,"visible and interactive beyond unfolded rectangle "+tip);
     }
    }
    rug.Set(new PointF(-455,-292));
    using(var path=rug.Outline(new Size(Carpet.W,Carpet.H))){
     Check(!path.IsVisible(350,228)&&path.IsVisible(12,12),"exposed icons and remaining grip "+style);
     for(int y=1;y<436;y+=13)for(int x=1;x<680;x+=11)
      if(rug.Distance(x,y)>2&&path.IsVisible(x,y))throw new Exception("exposed pixels covered");
    }
   }
  }
  using(var a=new Scene(new Size(720,405),1,25)){
   a.Eco=true;
   for(int i=0;i<80;i++)a.Tick(new Point(330,170),.06f);
   Check(a.Tick(new Point(330,170),.07f).IsEmpty,"idle aurora rests in Eco");
   Check(!a.Tick(new Point(610,360),.09f).IsEmpty,"water wakes on motion");
   a.Change(24);a.Tick(Point.Empty,.05f);
   Check(a.Tick(new Point(150,290),.06f).IsEmpty,"rug backdrop needs no continuous refresh");
  }
 }
 static void Climate(){
  var date=new DateTime(2026,3,20);
  var p=new WorldPreset();
  Check(SkyState.SeasonAt(date)==1&&SkyState.SeasonAt(date.AddMonths(3))==2&&SkyState.SeasonAt(date.AddMonths(6))==3&&SkyState.SeasonAt(date.AddMonths(9))==4,"four seasons");
  Check(SkyState.At(date,p,0,-1,-1,true).Season==3,"southern seasons");
  Check(SkyState.At(date,p).Day==0&&SkyState.At(date.AddHours(12),p).Day==1,"midnight to noon");
  Check(SkyState.At(date.AddHours(7),p,3,7,20).Warm>.95f&&SkyState.At(date.AddHours(20),p,3,7,20).Warm>.95f,"sunrise sunset");
  p.Weather=4;p.Clock=2;p.Season=3;
  var overrideSky=SkyState.At(date,p,3);
  Check(overrideSky.Weather==4&&overrideSky.Day==1&&overrideSky.Season==3,"manual overrides");
  var opt=new WorldOptions{Focus=true,Start=22,End=4};
  Check(opt.Working(23)&&opt.Working(1)&&!opt.Working(4)&&!opt.Working(17),"overnight focus");
  var guard=new Governor();
  guard.Update(5,90,50,3,160);Check(!guard.Limited,"one spike ignored");
  guard.Update(5,90,50,3,160);Check(guard.Limited,"sustained pressure");
  guard.Update(1,90,95,3,160);Check(guard.Critical,"RAM guard");
  for(int i=0;i<4;i++)guard.Update(.1,90,50,3,160);
  Check(!guard.Limited&&!guard.Critical,"pressure recovery");
  guard.Update(.1,200,40,3,160);Check(guard.Limited,"process working set target");
  var pulse=new Pulse();pulse.Update(.45f,.034f,55);
  Check(pulse.Level>.2f&&pulse.Beat==1,"audio attack");
  for(int i=0;i<60;i++)pulse.Update(0,.04f,55);
  Check(pulse.Level==0&&pulse.Beat==0,"audio release to zero");
 }
 static unsafe long Pixels(Bitmap b){
  var data=b.LockBits(new Rectangle(Point.Empty,b.Size),ImageLockMode.ReadOnly,b.PixelFormat);
  long sum=0;
  try{
   for(int y=0;y<b.Height;y++){
    int* px=(int*)((byte*)data.Scan0+data.Stride*y);
    for(int x=0;x<b.Width;x++)sum=unchecked(sum*31+px[x]);
   }
  }finally{b.UnlockBits(data);}return sum;
 }
 static void Layers(){
  var p=new WorldPreset{Clock=3,Weather=3,Season=3,Strength=100};
  var state=SkyState.At(DateTime.Now,p);
  using(var img=new Bitmap(640,360,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(img))g.Clear(Color.MidnightBlue);
   var air=new Atmosphere(19);long empty=Pixels(img);
   for(int n=0;n<5;n++){
    air.Trigger(n);
    for(int j=0;j<12;j++){
     air.Step(.09f,true,false,false,.4f);
     air.Render(img,new Point(j*50,j*20),p,state,21,false,false,true,.4f,.9f);
     if(air.VisibleCount<1||air.CacheBytes>524288||Pixels(img)==empty)throw new Exception("missing effect");
     air.Restore(img);if(Pixels(img)!=empty)throw new Exception("patch trail");
    }
   }
   Check(true,"five events and exact reversible compositing");
   p.Behavior=new[]{2,2,2,2,2};p.Weather=1;state=SkyState.At(DateTime.Now,p);air.Reset();
   air.Render(img,new Point(220,200),p,state,10,false,false,true,0,0);
   Check(air.VisibleCount>=5,"simultaneous pointer layers");air.Restore(img);
   air.Render(img,Point.Empty,p,state,10,false,true,true,1,1);
   Check(air.CacheBytes==0,"critical memory drops cache");
   p.Behavior=new[]{0,3,0,0,0};
   int n0=air.EventCount;air.Reset();
   air.Render(img,Point.Empty,p,state,10,false,false,true,.5f,1);
   Check(air.EventCount==n0+1&&air.VisibleCount>0,"beat dispatch");air.Restore(img);
   air.Reset();
   int previous=air.DamageCount;
   Check(air.CompactDamage(new Rectangle(0,0,640,360))==0&&previous>0,"full blit covers all overlay damage");
  }
  using(var view=new Scene(new Size(960,540),1,21)){
   var distinct=new HashSet<long>();
   for(int i=1;i<=4;i++){
    p.Clock=i;p.Season=i;p.Weather=i;
    view.Configure(p.Copy(),SkyState.At(DateTime.Now,p));
    view.Tick(new Point(350,250),.05f);distinct.Add(Pixels(view.Frame));
   }
   Check(distinct.Count==4,"daylight and seasonal pixels");
   view.Eco=true;view.AudioLevel=view.AudioBeat=0;
   for(int i=0;i<160;i++)view.Tick(new Point(350,250),.06f);
   Check(view.Air.VisibleCount==0&&view.Air.DamageCount==0,"Eco quiet weather stops");
   using(var big=new Scene(new Size(3840,2160),1.5f,21)){
    p.Strength=100;p.Weather=3;p.Behavior=new[]{2,2,2,2,2};big.Configure(p,SkyState.At(DateTime.Now,p));
    big.AudioLevel=big.AudioBeat=1;
    for(int i=0;i<6;i++)big.Tick(new Point(i%2==0?0:3839,i%3==0?0:2159),.09f);
    Check(big.Air.VisibleCount>0&&big.Air.CacheBytes<=524288,"4K edge clipping bounded scratch");
   }
   foreach(int id in new[]{0,16,11,10,20,13,21}){
    view.Change(id);view.Set(new List<Point>(),true);view.Eco=false;
    for(int i=0;i<12;i++){view.AudioLevel=.65f;view.AudioBeat=.9f;view.Tick(new Point(75+i*12,250),.06f);}
    Check(view.Air.VisibleCount>0,"audio composite theme "+id);
   }
  }
 }
 static void Interactions(){
  var size=new Size(800,450);var edge=new Lip(71,70,610,201);
  var floor=new Lip(-1,0,800,420,true);
  using(var img=new Bitmap(800,450,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(img))g.Clear(Color.DarkBlue);
   var s=new Snow(size,1);
   s.Sync(new[]{floor,edge});
   long before=Pixels(img);
   Action<int,int,int> frame=delegate(int x,int y,int steps){
    for(int i=0;i<steps;i++){s.Restore(img);s.Render(img,new Point(x,y),.04f,false,86,true);}
   };
   frame(90,196,1);frame(208,196,1);
   var merged=new Rectangle[s.Damage.Length];
   int patches=s.Coalesce(merged);
   bool covered=patches<s.Changed;
   for(int i=0;i<s.Changed;i++){
    bool found=false;
    for(int j=0;j<patches;j++)if(merged[j].Contains(s.Damage[i])){found=true;break;}
    if(!found)covered=false;
   }
   Check(covered,"snow damage coalesced without losing old or new regions");
   Check(s.Depth(71,150)<1&&s.Depth(71,405)>1&&s.DustCount>0,"cursor clears only swept bins");
   long owner=0;bool powder=false;
   for(int i=0;i<10;i++){frame(1,1,1);if(!s.Spill(out owner).IsEmpty&&owner==71)powder=true;}
   Check(powder,"powder crosses the actual lip");
   for(int j=0;j<3;j++){
    frame(420+j*45,194,22);Check(s.Holding,"dwell pickup "+j);
    frame(290,194-j*20,10);Check(s.Parts==j+1&&!s.Holding,"stack "+j);
   }
   float bank=s.Depth(71,95);
   s.Sync(new[]{floor,new Lip(71,110,670,222)});
   Check(s.Depth(71,135)<bank&&s.DustCount>0,"shake sheds snow");
   Check(s.Stack.X==330&&!s.Falling,"follow window move and resize");
   frame(1,1,250);
   for(int i=1;i<=5;i++)s.Sync(new[]{floor,new Lip(71,110+i*3,670+i*3,222)});
   Check(s.DustCount>0&&s.Depth(71,150)<2,"slow window drag sheds snow");
   s.Sync(new[]{floor});Check(s.Falling,"minimize causes gravity");
   frame(0,0,25);Check(!s.Falling&&s.Stack.Y>400&&s.Parts==3,"figure lands on taskbar");
   s.Sweep();frame(0,0,68);
   Check(s.Depth(-1,670)<2&&s.Depth(-1,90)>2,"right-to-left plow trail");
   frame(0,0,290);Check(!s.Plowing&&s.Depth(-1,670)>3,"reaccumulation");
   s.Wind=1;frame(1,1,50);Check(s.Gust>.5f,"wind east");
   s.Wind=-1;frame(1,1,50);Check(s.Gust<-.5f,"wind west");
   bool dark=false;
   for(int i=0;i<100;i++){frame(1,1,1);dark|=s.Dimmed>0;}
   Check(dark,"lit window fade intervals");
   s.Restore(img);Check(Pixels(img)==before&&s.CacheBytes<=1572864,"exact snow restore and scratch limit");
   using(var cat=new Kitten(size))using(var bg=new Bitmap(800,450)){
    using(var g=Graphics.FromImage(bg))g.Clear(Color.SandyBrown);
    for(int i=0;i<100;i++)cat.Render(img,bg,new Point(440,280),.04f,i==0,false);
    Check(cat.Hits>0,"paw strike");
    float y=cat.BallPosition.Y;cat.Toss();cat.Render(img,bg,new Point(440,280),.05f,false,false);
    Check(cat.BallPosition.Y<y,"yarn toss");
    float start=cat.Position;bool moved=false;
    int raised=0;
    for(int i=0;i<65;i++){
     cat.Render(img,bg,new Point(78+i%2,340),.05f,false,false);moved|=Math.Abs(start-cat.Position)>16;
     for(int foot=0;foot<4;foot++)if(cat.Paw(foot).Y<(foot<2?356:367))raised|=1<<foot;
    }
    Check(raised==15,"all four paws lift during chase");
    Check(moved,"kitten walks after yarn");
    for(int i=0;i<14;i++){
     var head=Point.Round(cat.Forehead);head.X+=i%2==0?16:-16;
     cat.Render(img,bg,head,.05f,false,false);
    }
    Check(cat.Purring,"head strokes");
    for(int i=0;i<250;i++)cat.Render(img,bg,new Point(30,150),.05f,false,true);
    Check(cat.Sleeping,"kitten nap");
    Check(cat.Paw(0).X<cat.Paw(1).X&&cat.Paw(1).X<cat.Paw(2).X&&cat.Paw(2).X<cat.Paw(3).X&&
     cat.Paw(2).Y>cat.Paw(0).Y+10,"front paws extend beyond sleeping chin");
    Check(Math.Abs(cat.BallPosition.X-cat.Forehead.X)>55,"resting yarn stays clear of nose");
    Check(cat.Render(img,bg,new Point(30,150),.05f,false,true).IsEmpty,"kitten eco settles");
     cat.Toss();cat.Render(img,bg,new Point(30,150),.08f,false,true);
     Check(!cat.Sleeping,"toss button wakes sleeping kitten in Eco");
     for(int i=0;i<250;i++)cat.Render(img,bg,new Point(30,150),.05f,false,true);
    var ball=Point.Round(cat.BallPosition);
    cat.Hold(true);cat.Render(img,bg,ball,.08f,false,true);
    Check(cat.Carrying,"grab the yarn");
     var lift=cat.Render(img,bg,new Point(ball.X,2),.08f,false,true);
     Check(lift.Top==0,"lifted yarn redraw reaches top edge");
    cat.Hold(false);cat.Render(img,bg,new Point(ball.X+84,ball.Y-38),.08f,false,true);
    Check(!cat.Sleeping&&!cat.Carrying&&cat.Throws>=2,"throw wakes kitten");
   }
  }
 }
 [STAThread]static int Main(){
  string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"DeskAlive-"+Guid.NewGuid().ToString("N"))).FullName;
  try{
   Climate();Layers();Interactions();CoastAndSky();Textile(dir);
   var path=Path.Combine(dir,"saved.deskalive");
   var p=new WorldPreset{Theme=21,Weather=3,Clock=3,Behavior=new[]{1,2,0,3,1},Tint=84,Radius=73};
   WorldOptions.Save(path,p);
   string json=File.ReadAllText(path);
   Check(!json.Contains("City")&&!json.Contains("Listen")&&!json.Contains("Photo")&&!json.Contains("login"),"private choices excluded");
   var copy=WorldOptions.Import(path);
   Check(copy.Theme==21&&copy.Behavior[3]==3&&copy.Tint==84&&copy.Radius==73,"preset round trip");
   foreach(var bad in new[]{"{}",json.Replace("\"Schema\":1","\"Schema\":98"),json.Replace("\"Clock\":3","\"Clock\":-8"),json.Replace("\"Clock\":3","\"City\":\"Lima\""),new string('x',8500)}){
    File.WriteAllText(path,bad);try{WorldOptions.Import(path);throw new Exception("unsafe preset");}catch(InvalidDataException){}
   }
   Check(true,"oversize, unknown and invalid preset rejection");
   if(Directory.Exists("Examples")){
    var files=Directory.GetFiles("Examples","*.deskalive");
    foreach(string file in files)Check(WorldOptions.Import(file).Valid(),Path.GetFileName(file));
   }
   var devices=new[]{new DisplayInfo("A",new Rectangle(0,0,1920,1080),true,96)};
   using(var form=new Lagoon(false,dir,devices))form.TestWorld(copy);
   using(var form=new Lagoon(false,dir,devices))form.CheckWorldRestart();
   return 0;
  }catch(Exception e){Console.WriteLine(e);return 1;}
  finally{Directory.Delete(dir,true);}
 }
}
sealed partial class Lagoon {
 internal void TestWorld(WorldPreset p){
  ShowInTaskbar=false;Opacity=0;Show();timer.Stop();Preview();
  WorldTests.Check(tiles.Length==11&&chosen==22&&!active,"eleven scenes and fresh Snowfall preview");
  WorldTests.Check(demo.Winter!=null&&demo.Winter.Depth(1,200)>0,"sample ledge");
  var r=SampleBounds;
  SnowClick(new MouseEventArgs(MouseButtons.Left,1,r.Left+U(50),r.Top+U(42),0));
  DragSample(new Point(r.Left+U(95),r.Top+U(32)));ReleaseSnow();
  WorldTests.Check(SampleBounds.X>r.X&&demo.Winter.DustCount>0&&sampleVisible,"shake sample window");
  r=SampleBounds;
  wind.Value=76;wind.Changed();ApplyWorld(demo);demo.Tick(Point.Empty,.07f);
  WorldTests.Check(demo.Winter.Wind>.74f,"wind slider");
  int strength=options.Look.Strength;
  snowAmount.Value=87;snowAmount.Changed();
  WorldTests.Check(options.Look.SnowDensity==87&&options.Look.Strength==strength,"isolated snow density");
  using(var dust=new PowderWindow()){
   int flags=Host.Style(dust.Handle,-20);
   WorldTests.Check((flags&0x08080020)==0x08080020&&!dust.Visible,"nonactivating click-through window flags");
  }
  for(int i=0;i<3;i++){
   var m=new Point(r.Left+U(86+41*i),r.Top-U(7));
   SnowClick(new MouseEventArgs(MouseButtons.Left,1,m.X,m.Y,0));
   WorldTests.Check(demo.Winter.Holding,"preview pickup "+i);
   var target=new Point(r.Left+U(86),m.Y-U(i*20));
   ReleaseSnow();PreparePreviewSnow(target);demo.Tick(target,.04f);
  }
  WorldTests.Check(demo.Winter.Parts==3,"preview stack");
  sample.PerformClick();WorldTests.Check(demo.Winter.Falling&&!sampleVisible,"preview minimize");
  plowBtn.PerformClick();WorldTests.Check(demo.Winter.Plowing,"plow control");
  clearSnow.PerformClick();WorldTests.Check(demo.Winter.Parts==0,"clear figure");
  play.PerformClick();WorldTests.Check(paused,"pause preview");play.PerformClick();
  gear.PerformClick();WorldTests.Check(page==1&&autostart.Visible&&!tiles[0].Visible,"settings");
  focus.PerformClick();WorldTests.Check(options.Focus,"quiet hours switch");
  back.PerformClick();WorldTests.Check(page==0&&tiles[0].Visible&&autostart.Visible,"return to gallery");
  tiles[1].PerformClick();
  foreach(int i in new[]{1,2,3,0}){
   pals[i].PerformClick();
   WorldTests.Check(chosen==Worlds.Pals[i]&&pals[i].Visible&&pals[i].Selected&&current==1,"shared portrait selector "+i);
   // Pick up during the pause after a step. Keep the pointer offset on drop.
   for(int f=0;f<52;f++)demo.Tick(Point.Empty,.06f);
   var grip=demo.Portrait.Grip;
   var origin=Point.Round(new PointF(grip.X+grip.Width/2,grip.Y+grip.Height/2));
   origin.Offset(-6,7);
   var gesture=new PortraitDrag();
   WorldTests.Check(!gesture.Start(demo,Point.Empty)&&gesture.Start(demo,origin),"transparent margin + body hit "+i);
   gesture.Move(new Point(origin.X+100,origin.Y-10));bool saved=gesture.Finish(true);
   WorldTests.Check(i==0?!saved:saved&&options.Look.AnchorX>5000,"bear pinned and others draggable "+i);
   if(i!=0){
    demo.Tick(Point.Empty,.06f);
    var dropped=demo.Portrait.Grip;
    WorldTests.Check(Math.Abs(dropped.X-grip.X-100)<1&&Math.Abs(dropped.Y-grip.Y+10)<1,"no jump from a mid-step drag "+i);
    var rest=options.Look.AnchorX;
    WorldTests.Check(gesture.Start(demo,new Point(origin.X+100,origin.Y-10)),"recapture after landing "+i);
    gesture.Move(Point.Empty);gesture.Finish(false);
    WorldTests.Check(options.Look.AnchorX==rest&&!demo.Portrait.Held,"cancel returns to previous position "+i);
    if(chosen==17)demo.Portrait.TestCoffee(demo,gesture,new Point(origin.X+100,origin.Y-10));
   }
   WorldTests.Check(!pals[i].Bounds.IntersectsWith(tip.Bounds)&&!exportQuick.Bounds.IntersectsWith(tiles[1].Bounds),"portrait choices clear of help and export");
  }
  SaveBook();
  var savedPals=StyleBook.Read(bookFile);
  foreach(var id in new[]{14,15,17}){
   var pos=savedPals.Looks[(int)selected][id];
   WorldTests.Check(pos!=null&&pos.AnchorX>5000&&pos.AnchorY<5000,"desktop position survives reload "+id);
  }
  tiles[7].PerformClick();toss.PerformClick();WorldTests.Check(chosen==23&&toss.Visible&&!plowBtn.Visible,"kitten actions");
  tiles[8].PerformClick();weaves[1].PerformClick();rugSize.Value=41;rugSize.Changed();
  WorldTests.Check(previewRug!=null&&chosen==24&&rugSize.Visible&&weaves[1].Selected&&previewRug.Width<art.Width/2,"resize and change weave");
  rugHome.PerformClick();StoreRug();
  tiles[9].PerformClick();
  WorldTests.Check(previewRug==null&&chosen==25&&!rugSize.Visible,"rug removed on theme switch");
  tiles[5].PerformClick();padding.Value=73;radius=73;
  WorldTests.Check(chosen==21&&!options.Listen&&options.City=="","no city or legacy listener");
  SaveWorld();Close();
 }
 internal void CheckWorldRestart(){
  WorldTests.Check(profiles.RugStyle[1]==1&&profiles.RugSize[1]==41,"rug controls survive restart");
  WorldTests.Check(chosen==21&&radius==73&&!options.Listen&&options.City==""&&options.Focus,"offline restart");
  WorldTests.Check(options.Look.Wind==76&&options.Look.SnowDensity==87,"wind and density restored");
 }
}
partial class Gaze {
 internal void TestCoffee(Scene demo,PortraitDrag gesture,Point p){
  WorldTests.Check(!animal.burst.Active&&gesture.Start(demo,p),"cat drag must not spill");
  gesture.Finish(true);
  var spill=animal.burst;
  WorldTests.Check(spill.Active&&CornerRig.Spill.Count==9,"coffee splash on tap");
  for(int i=0;i<9;i++){
   float x,y,r,v;
   WorldTests.Check(spill.Drop(i,.17f,out x,out y,out r,out v)&&v<0&&y<spill.Y,"rising droplet "+i);
   WorldTests.Check(spill.Drop(i,.51f,out x,out y,out r,out v)&&v>0,"falling droplet "+i);
   WorldTests.Check(!spill.Drop(i,1.5f,out x,out y,out r,out v),"drop expiry");
  }
  float first=hit;
  demo.Tick(p,.06f);Tap();
  WorldTests.Check(hit==first,"spill cooldown");
  for(int n=0;n<28;n++)demo.Tick(p,.06f);
  WorldTests.Check(!animal.burst.Active,"clear drops");
  Tap();WorldTests.Check(animal.burst.Active&&hit>first,"spill rearmed");
  Console.WriteLine("COFFEE tap, 9 ballistic drops, cooldown, cleanup, drag OK");
 }
}
