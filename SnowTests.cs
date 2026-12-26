using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;

class SnowTests {
 [STAThread] static int Main(string[] args){
  Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
  string root=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"DeskAlive-snow-"+Guid.NewGuid().ToString("N"))).FullName;
  try{
   var monitor=new DisplayInfo("Synthetic",new Rectangle(0,0,1920,1080),true,96);
   using(var app=new Lagoon(false,root,new[]{monitor}))app.CheckSnow(args);
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
  finally{Directory.Delete(root,true);}
 }
}
sealed partial class Lagoon {
 static void RequireSnow(bool ok,string message){if(!ok)throw new Exception("Snow: "+message);}
 void Pressure(double cpu,long ram,int system){
  if(loadGuard.Update(cpu,ram,system,options.Cpu,options.Ram))Labels();
 }
 void Scenario(string name){
  Mode(name=="eco");
  if(name=="battery")manual=false;
  ApplyPower((byte)(name=="battery"?0:1),0);
  options.Focus=name=="focus";
  RefreshWorld(new DateTime(2026,1,1,12,0,0));
  for(int i=0;i<4;i++)Pressure(0,90,45);
  if(name=="guard"){
   Pressure(4,90,45);
   RequireSnow(!loadGuard.Limited,"single CPU spike");
   Pressure(4,90,45);
  }
  Labels();
  RequireSnow(Throttle==(name!="balanced")&&workHours==(name=="focus")&&loadGuard.Limited==(name=="guard"),name+" inputs");
 }
 DisplaySurface SnowView(){
  DisplayPlan[] plans;
  RequireSnow(DisplayPlan.Create(displays,DisplayRole.Primary,out plans)==AttachmentIssue.None,"plan");
  var v=new DisplaySurface(plans[0],22,64,low){Exposed=true};
  v.Scene.SnowLayer().Sync(new[]{new Lip(-1,0,1920,1040,true),new Lip(1,285,1460,331)});
  return v;
 }
 void SnowFrame(DisplaySurface v,int x,float dt){
  ApplyWorld(v.Scene);v.Draw(new Point(x,510),dt,Throttle);
 }
 static unsafe long SnowPixels(Bitmap image,bool whole=false){
  // Exclude the two ledges and village lights. A dirty rectangle alone
  // does not establish that the flakes actually moved.
  var rect=new Rectangle(0,0,image.Width,whole?image.Height:560);
  var bits=image.LockBits(rect,System.Drawing.Imaging.ImageLockMode.ReadOnly,image.PixelFormat);
  long h=0;
  try{
   for(int y=0;y<rect.Height;y++){
    if(!whole&&y>=310&&y<=332)continue;
    int* row=(int*)((byte*)bits.Scan0+bits.Stride*y);
    for(int x=0;x<rect.Width;x++)h=unchecked(h*31+row[x]);
   }
  }finally{image.UnlockBits(bits);}
  return h;
 }
 static void SnowEdges(){
  foreach(var size in new[]{new Size(3840,2160),new Size(720,1280),new Size(3440,1440)}){
   using(var img=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb)){
    using(var g=Graphics.FromImage(img))g.Clear(Color.MidnightBlue);
    long before=SnowPixels(img,true);
    var w=new Snow(size,size.Width==720?3f:1.5f){FlakeSize=1.4f,FlakeSpeed=1.5f,Wind=1};
    w.Sync(new[]{new Lip(-1,0,size.Width,size.Height,true),new Lip(2,0,size.Width/2,7)});
    w.Sweep();
    for(int i=0;i<24;i++){
     w.Restore(img);
     w.Render(img,new Point(-1,-1),.09f,false,100,true);
    }
    RequireSnow(w.Changed>0&&w.CacheBytes<=1572864&&SnowPixels(img,true)!=before,"bounded snow "+size);
    w.Restore(img);
    RequireSnow(SnowPixels(img,true)==before,"no stale edge pixels "+size);
   }
  }
  Console.WriteLine("Snow: clipped ledges, 4K, portrait and ultrawide pixel restoration OK");
 }
 void VerifyMode(string english,string persian){
  foreach(bool languageFa in new[]{true,false}){
   fa=languageFa;Labels();
   string s=modeTitle.Text;
   RequireSnow(s.Contains(fa?persian:english)&&tray.Text.Contains(s),"mode and tray "+s);
   RequireSnow(System.Windows.Forms.TextRenderer.MeasureText(s,modeTitle.Font).Width<=modeTitle.Width,"mode width "+s);
  }
 }
 void SnowTransitions(){
  Scenario("balanced");VerifyMode("Balanced","متعادل");
  using(var v=SnowView()){
   var s=v.Scene;
   for(int i=0;i<110;i++)SnowFrame(v,800,.05f);
   Mode(true);SnowFrame(v,800,.05f);
   RequireSnow(s.Winter.activeFlakes==0,"enter Eco without stale snow");
   VerifyMode("Manual","انتخاب شما");
   Mode(false);options.Focus=true;
   RefreshWorld(new DateTime(2026,1,1,10,0,0));SnowFrame(v,800,.05f);
   VerifyMode("Quiet hours","تمرکز");
   RequireSnow(s.Winter.activeFlakes>0,"focus wakes sleeping scene");
   Pressure(4,90,45);Pressure(4,90,45);VerifyMode("CPU","پردازنده");
   Pressure(0,250,45);VerifyMode("App memory","حافظهٔ برنامه");
   Pressure(0,90,89);VerifyMode("System memory","حافظهٔ سیستم");
   Pressure(0,90,95);SnowFrame(v,801,.05f);
   RequireSnow(!s.SnowEnabled&&s.Winter==null,"critical suppresses even with motion");
   VerifyMode("Memory pressure","فشار حافظه");
   for(int i=0;i<3;i++)Pressure(0,90,45);
   RequireSnow(!loadGuard.Critical&&loadGuard.Limited,"hysteresis");
   VerifyMode("System memory","حافظهٔ سیستم");
   Pressure(0,90,45);VerifyMode("Quiet hours","تمرکز");
   RefreshWorld(new DateTime(2026,1,1,17,0,0));SnowFrame(v,801,.05f);
   RequireSnow(!Throttle&&s.Winter.activeFlakes==71,"recover at end of focus");
   ApplyPower(0,1);VerifyMode("Battery Saver","ذخیرهٔ باتری");
   RequireSnow(saver,"battery saver pause");
   manual=false;ApplyPower(0,0);VerifyMode("Battery","باتری");
   ApplyPower(1,0);VerifyMode("Auto","خودکار");
   RequireSnow(!low&&!saver,"AC restored");
   v.Exposed=false;
   long rendered=s.Renders;
   SnowFrame(v,802,.05f);
   RequireSnow(s.Renders==rendered,"covered surface");
   v.Exposed=true;SnowFrame(v,803,.05f);
   RequireSnow(s.Renders>rendered,"uncovered surface");
  }
  Console.WriteLine("Snow: mode transitions, bilingual labels, critical stop and recovery OK");
 }
 void AutoPass(string name){
  Scenario(name);
  using(var s=new Scene(new Size(800,450),1,22)){
   var w=s.SnowLayer();w.Sync(new[]{new Lip(-1,0,800,420,true)});
   ApplyWorld(s);
   var pointer=new Point(50,70);int passes=0;
   for(int i=1;i<=1050;i++){
    bool before=w.Plowing;
    s.Tick(pointer,.08f);
    if(!before&&w.Plowing)passes++;
    if(i==140)RequireSnow(passes==0,name+" no immediate pass");
    if(i==180&&!low)RequireSnow(passes==1&&w.Plowing&&w.Depth(-1,670)<2&&w.Depth(-1,90)>2,name+" blade");
    if(i==400&&!low)RequireSnow(!w.Plowing&&w.Depth(-1,670)>2,name+" refill");
   }
   RequireSnow(low?passes==0:passes>=2,name+" repeat");
   if(low){w.Sweep();s.Tick(pointer,.08f);RequireSnow(w.Plowing&&w.Changed>0,"manual Eco pass");}
   Console.WriteLine("Snow: "+name+" automatic passes in 84 simulated seconds = "+passes);
  }
 }
 internal void CheckSnow(string[] args){
  fa=false;OpenPage(1);
  if(args.Length>0&&args[0]=="measure"){
   Scenario(args[1]);
   using(var v=SnowView()){
    for(int i=0;i<111;i++)SnowFrame(v,800,.05f);
    MeasureSnow(v,false,int.Parse(args[2]),int.Parse(args[3]));
    MeasureSnow(v,true,int.Parse(args[2]),Throttle?50:34);
   }
   return;
  }
  bool trace=args.Length>0&&args[0]=="trace";
  foreach(string name in new[]{"balanced","focus","guard","eco","battery"}){
   Scenario(name);
   using(var v=SnowView()){
    var s=v.Scene;
    SnowFrame(v,800,.05f);
    int start=s.Winter.activeFlakes;
    for(int i=0;i<79;i++)SnowFrame(v,800,.05f);
    int early=s.Winter.activeFlakes;
    for(int i=0;i<5;i++)SnowFrame(v,800,.05f);
    int after=s.Winter.activeFlakes;
    for(int i=0;i<36;i++)SnowFrame(v,800,.05f);
    int idle=s.Winter.activeFlakes;
    long still=SnowPixels(s.Frame);
    long rendered=s.Renders;
    SnowFrame(v,800,.05f);
    bool redraw=s.Renders>rendered;
    long next=SnowPixels(s.Frame);
    SnowFrame(v,801,.05f);
    int moved=s.Winter.activeFlakes;
    Console.WriteLine("{0}: low={1} focus={2} limited={3} start={4} 3.95s={5} 4.2s={6} 6s={7} redraw={8} moved={9} UI={10}",
     name,low,workHours,loadGuard.Limited,start,early,after,idle,redraw,moved,modeTitle.Text);
    if(trace)continue;
    RequireSnow((still!=next)==!low&&SnowPixels(s.Frame)!=next,name+" actual moving pixels");
    RequireSnow(early==start&&start==(Throttle?24:71)&&moved==start&&s.Winter.Changed>0,name+" motion");
    if(low)RequireSnow(after==0&&idle==0&&!redraw,name+" still sleeps");
    else RequireSnow(after>0&&idle>0&&redraw&&(Throttle?idle<start:idle==start),name+" continuous snowfall");
   }
  }
  if(!trace){
   SnowTransitions();SnowEdges();
   foreach(string name in new[]{"balanced","focus","guard","eco"})AutoPass(name);
  }
 }
 void MeasureSnow(DisplaySurface v,bool moving,int ms,int interval){
  using(var proc=Process.GetCurrentProcess()){
   var watch=Stopwatch.StartNew();var cpu=proc.TotalProcessorTime;
   long peak=0,privatePeak=0,frames=0,before=v.Scene.Renders,next=0;
   while(watch.ElapsedMilliseconds<ms){
    long t=watch.ElapsedMilliseconds;
    SnowFrame(v,moving?900+(int)(400*Math.Sin(t*.003)):800,interval*.001f);
    frames++;
    if(t>=next){
     next=t+400;
     proc.Refresh();peak=Math.Max(peak,proc.WorkingSet64);privatePeak=Math.Max(privatePeak,proc.PrivateMemorySize64);
    }
    Thread.Sleep(Math.Max(1,(int)(frames*interval-watch.ElapsedMilliseconds)));
   }
   double elapsed=watch.Elapsed.TotalSeconds;
   Console.WriteLine("{0},{1:F3},{2:F4},{3:F2},{4:F2},{5},{6},{7},{8}",
    moving?"moving":"idle",elapsed,100*(proc.TotalProcessorTime-cpu).TotalSeconds/elapsed/Environment.ProcessorCount,
    peak/1048576.0,privatePeak/1048576.0,frames,v.Scene.Renders-before,v.Scene.Winter.activeFlakes,Environment.ProcessorCount);
  }
 }
}
