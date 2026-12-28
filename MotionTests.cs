using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// No Explorer attachment, real keystrokes, endpoint capture or user profile.
static class MotionTests {
 static void Check(bool value,string label){
  if(!value)throw new Exception(label);
  Console.WriteLine("MOTION "+label+" OK");
 }
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int id,IntPtr w,IntPtr l);
 static void ReturnToDesktop(){
  foreach(int scale in new[]{1,2}){
   var size=new Size(375,251);
   var viewport=new Size(size.Width*scale,size.Height*scale);
   using(var frame=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb))
   using(var layer=new Layer(IntPtr.Zero,viewport){Frame=frame,Factor=scale})
   using(var capture=new Bitmap(viewport.Width,viewport.Height)){
    using(var g=Graphics.FromImage(frame)){
     g.Clear(Color.MidnightBlue);
     g.FillRectangle(Brushes.Coral,32,14,100,60);
     g.FillRectangle(Brushes.SpringGreen,291,190,84,61);
    }
    foreach(int msg in new[]{0x317,0x318}){
     using(var g=Graphics.FromImage(capture)){
      g.Clear(Color.Pink);
      IntPtr dc=g.GetHdc();
      try{SendMessage(layer.Handle,msg,dc,(IntPtr)4);}
      finally{g.ReleaseHdc(dc);}
     }
     for(int y=0;y<viewport.Height;y+=7)for(int x=0;x<viewport.Width;x+=7){
      if((capture.GetPixel(x,y).ToArgb()&0xffffff)!=(frame.GetPixel(x/scale,y/scale).ToArgb()&0xffffff))
       throw new Exception("incomplete frame "+x+","+y+" at scale "+scale);
     }
    }
    Check(!layer.Visible,"both shell capture requests restore full offscreen frame x"+scale);
   }
  }
 }
 static void Portraits(){
  var size=new Size(804,452);
  foreach(int id in Worlds.Pals){
   var preset=new WorldPreset{Theme=id,Weather=1,Clock=0,Strength=0};
   var at=new DateTime(2026,6,6,1,7,0);
   using(var scene=new Scene(size,1,id)){
    var point=new Point(796,450);
    scene.Configure(preset,SkyState.At(at,preset));scene.Set(new List<Point>(),true);
    for(int k=0;k<57;k++)scene.Tick(point,.05f);
    var old=scene.Portrait.Grip;
    int passes=scene.TerrainPasses;
    scene.Configure(preset,SkyState.At(at.AddMinutes(1),preset));
    scene.Tick(point,.05f);
    Check(!old.IsEmpty&&Math.Abs(scene.Portrait.Grip.X-old.X)<1&&passes==scene.TerrainPasses,"minute boundary preserves actor "+id);
    scene.Configure(preset,SkyState.At(at.AddHours(11),preset));scene.Tick(point,.05f);
    Check(Math.Abs(scene.Portrait.Grip.X-old.X)<1,"relighting preserves stride "+id);
    var rigLayout=CornerRig.Layout.At(new Rectangle(Point.Empty,size),id,5000,5000);
    using(var reference=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb))
    using(var actual=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppPArgb))
    using(var rig=new CornerRig(id)){
     using(var g=Graphics.FromImage(reference)){
      g.Clear(Color.CadetBlue);g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
      rig.Draw(g,rigLayout,1.3f,.3f,.3f,-1,1,0,9,.5f,false);
     }
     using(var g=Graphics.FromImage(actual))g.Clear(Color.CadetBlue);
     rig.Compose(actual,rigLayout,1.3f,.3f,.3f,-1,1,0,9,.5f,false,0);
     int pixels=0;long sum=0;
     for(int y=0;y<size.Height;y+=2)for(int x=0;x<size.Width;x+=2){
      var a=actual.GetPixel(x,y);var b=reference.GetPixel(x,y);
      if(b.ToArgb()==Color.CadetBlue.ToArgb()&&a.ToArgb()==b.ToArgb())continue;
      pixels++;sum+=Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B);
     }
     Check(pixels>700&&sum<36L*pixels,"composited actor matches GDI reference "+id+" sampled pixels "+pixels);
    }
   }
  }
  for(int i=0;i<360;i++){
   float x=(float)Math.Sin(i),y=(float)Math.Cos(i);
   var a=CornerRig.ChickPupil(true,x,y);var b=CornerRig.ChickPupil(false,x,y);
   if(a.X<176||a.X>228||a.Y>484||a.X+a.Y>700||b.X<343||b.X>441||b.Y>477)
    throw new Exception("pupil crossed eye edge "+a+" "+b);
  }
  Check(true,"chick pupil bounds in 360 directions");
 }
 static void Timing(){
  var size=new Size(641,361);
  using(var scene=new Scene(size,1,25)){
   scene.Set(new List<Point>(),true);var pos=new Point(100,50);
   for(int i=0;i<165;i++)scene.Tick(pos,.034f);
   var baseline=scene.Renders;
   for(int i=0;i<60;i++){
    scene.AudioLevel=i%7==0?1:.1f;
    scene.Tick(pos,.034f);
   }
   Check(scene.Renders-baseline==60&&scene.Frame.GetPixel(640,350).A==255,"no dropped music ticks after idle, odd-width scaler");
  }
  var p=new WorldPreset{Theme=21,Clock=2,Season=2,Weather=1,Strength=0};
  using(var scene=new Scene(size,1,21)){
   scene.Configure(p,SkyState.At(DateTime.Today,p));scene.Set(new List<Point>(),true);
   for(int i=0;i<72;i++)scene.Tick(new Point(i%2==0?0:640,i%3==0?0:360),.034f);
   Check(scene.Renders>=70,"garden tracks direction reversals");
  }
 }
 static unsafe void SpectrumTest(){
  foreach(int hz in new[]{70,800,7800}){
   var f=new BandFilter();f.Reset(48000);
   float[] data=new float[4096];
   for(int i=0;i<data.Length;i++)data[i]=.07f*(float)Math.Sin(2*Math.PI*hz*i/48000);
   fixed(float* src=data)f.Feed((IntPtr)src,data.Length,4,32,true,100);
   Bands b=f.Read(100);
   Check(b.Peak>.5f&&b.Peak==(hz==70?b.Low:hz==800?b.Mid:b.High)&&f.Read(1100).Peak<.001f,"spectrum isolating "+hz+" Hz and decay");
  }
  var size=new Size(1281,721);
  using(var scene=new Scene(size,1,25))
  using(var layer=new Layer(IntPtr.Zero,size){SkyScene=scene,Frame=scene.Frame})
  using(var screen=new Bitmap(size.Width,size.Height,PixelFormat.Format32bppRgb)){
   scene.DirectSky=true;scene.Listening=true;scene.Set(new List<Point>(),true);scene.Eco=true;
   for(int k=0;k<110;k++)scene.Tick(Point.Empty,.05f);
   var before=scene.Renders;
   int dim=0,bright=0;
   for(int k=0;k<24;k++){
    bool on=k<12;
    scene.Spectrum=on?new Bands(.86f,.49f,.31f):new Bands();
    scene.AudioLevel=scene.Spectrum.Peak;var r=scene.Tick(Point.Empty,.05f);
    if(k==11||k==23){
     using(var g=Graphics.FromImage(screen))layer.Copy(g,r);
     for(int y=4;y<360;y+=7)for(int x=17;x<size.Width;x+=15){
      if(on)bright+=screen.GetPixel(x,y).G;else dim+=screen.GetPixel(x,y).G;
     }
    }
   }
   Check(bright>dim*1.35&&dim>0&&scene.Renders>=before+18,"direct aurora lights, decays and wakes from Eco silence");
   scene.Change(0);Check(scene.SkyFrame==null,"release presentation buffer on scene switch");
  }
 }
 static void Migration(string dir){
  var file=Path.Combine(dir,"profiles.json");bool bad;
  File.WriteAllText(file,"{\"Slot\":1,\"Themes\":[22,22,25],\"Photos\":[null,null,null]}");
  var p=DisplaySettings.Load(file,0,"",out bad);
  Check(!bad&&p.Themes[1]==0&&p.Themes[2]==25,"retired display selection migrates independently");
  var styles=new StyleBook{CursorSpecies=6,Companion=true};
  styles.Looks[1][22]=new WorldPreset{Theme=22};
  styles.Looks[1][0]=new WorldPreset{Theme=0,Season=2};
  styles.Plans[1].Themes[0]=22;
  WorldOptions.Save(file,styles);styles=StyleBook.Read(file);
  Check(styles.Companion&&styles.CursorSpecies==6&&styles.Plans[1].Themes[0]==0&&
        styles.Looks[1][0].Season==2&&styles.Looks[1][22]==null,"old schedule retains other settings and pinned summer");
  Check(Releases.InstalledVersion(Application.ExecutablePath)==new Version(Releases.VersionText),"installed file version metadata");
 }
 [STAThread]static int Main(){
  var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"DeskAlive-motion-"+Guid.NewGuid().ToString("N"))).FullName;
  try{
   Application.EnableVisualStyles();SpectrumTest();ReturnToDesktop();Portraits();Timing();Migration(dir);return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
  finally{Directory.Delete(dir,true);}
 }
}
