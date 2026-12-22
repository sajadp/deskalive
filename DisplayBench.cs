// Compile with Measure-Displays.ps1 only. Tick runs on synthetic input, without
// a message loop, window handles for the layers, any Shell or a live desktop.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;
class DisplayBench {
 [STAThread] static int Main(string[] args){
  try{
   Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
#if EVOLUTION
   using(var app=new Lagoon(false,Environment.CurrentDirectory,new[]{new DisplayInfo("A",new Rectangle(0,0,1920,1080),true,96)}))app.Measure(args);
#else
   using(var app=new Lagoon())app.Measure(args);
#endif
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}
 }
}
sealed partial class Lagoon {
 Point benchmarkPointer;
 readonly List<Scene> measured=new List<Scene>();
 long Frames(){long sum=0;foreach(var view in measured)sum+=view.Renders;return sum;}
 public void Measure(string[] args){
  string layout=args[1];
  var primary=new Rectangle(0,0,1920,1080);
  var secondary=new Rectangle(-1920,0,1920,1080);
  var area=layout=="span"?Rectangle.Union(primary,secondary):primary;
  chosen=0;manual=true;low=saver=false;
  // Keep the same synthetic folders, radius, power mode and content per screen.
#if BASELINE
  if(layout!="single")throw new ArgumentException();
  scene=new Scene(area.Size,1,0,64);
  layer=new Layer(IntPtr.Zero,area.Size){Frame=scene.Frame};
  measured.Add(scene);
#elif ORIGINAL_PR
  choices.Themes=new[]{0,0,0};
  AddView(area,layout=="span"?0:1,1);
  if(layout=="independent")AddView(secondary,2,1);
  foreach(var s in panels){
   measured.Add(s.view);
   s.window=new Layer(IntPtr.Zero,s.bounds.Size){Frame=s.view.Frame};
  }
  scene=panels[0].view;layer=panels[0].window;
#else
  var devices=new List<DisplayInfo>{new DisplayInfo("A",primary,true,96)};
  if(layout!="single")devices.Add(new DisplayInfo("B",secondary,false,96));
  displays=devices.ToArray();
  profiles.Themes=new[]{0,0,0};
#if EVOLUTION
  profiles.Themes[1]=int.Parse(args[5]);
#if V5
  options.Look.Weather=1;options.Look.Clock=0;options.Look.Season=2;
  if(args[6]=="eco")low=true;
  RefreshWorld(DateTime.Now);
#endif
#endif
  DisplayPlan[] plan;
  if(DisplayPlan.Create(displays,layout=="span"?DisplayRole.Span:DisplayRole.Primary,out plan)!=AttachmentIssue.None)throw new Exception("invalid plan");
  PrepareSurfaces(plan);
  foreach(var s in surfaces){
   measured.Add(s.Scene);
#if V5
   if(s.Scene.ThemeId==22)s.Scene.SnowLayer().Sync(new[]{new Lip(-1,0,1920,1040,true),new Lip(1,285,1460,331)});
#endif
   s.Window=new Layer(IntPtr.Zero,s.Plan.Area.Size){Frame=s.Scene.Frame};
  }
  topologyDirty=false;nextProbe=long.MaxValue;
#endif
  foreach(var view in measured){
   var icons=new List<Point>();
   for(int x=0;x<view.Frame.Width;x+=1920)
    for(int j=0;j<20;j++)icons.Add(new Point(x+50+76*(j/10),48+85*(j%10)));
   view.Set(icons,true);
  }
  active=true;check=powerCheck=scan=long.MaxValue;
  try{
#if EVOLUTION
   RunPhase(args,"warmup",7000);
#else
   RunPhase(args,"warmup",3500);
#endif
   RunPhase(args,"idle",int.Parse(args[2]));
   RunPhase(args,"moving",int.Parse(args[2]));
   RunPhase(args,"covered",int.Parse(args[2]));
  }finally{End();}
 }
 void RunPhase(string[] args,string mode,int duration){
  bool move=mode=="moving"||mode=="covered";
  visible=mode!="covered";
#if !BASELINE && !ORIGINAL_PR
  foreach(var s in surfaces)s.Exposed=visible;
#endif
  var p=Process.GetCurrentProcess();long before=Frames();
  double total=0,peak=0,priv=0;int samples=0;long sample=0;
  var cpu=p.TotalProcessorTime;var time=Stopwatch.StartNew();
  while(time.ElapsedMilliseconds<duration){
   long t=time.ElapsedMilliseconds;
   benchmarkPointer=move?new Point(1100+(int)(550*Math.Sin(t*.003)),520+(int)(350*Math.Cos(t*.005))):new Point(1100,520);
   Tick();
   if(!active||recover||paused||saver)throw new Exception("unexpected lifecycle state");
   if(t>=sample){
    p.Refresh();
    double working=p.WorkingSet64/1048576.0;
    total+=working;peak=Math.Max(peak,working);priv+=p.PrivateMemorySize64/1048576.0;
    samples++;sample=t+240;
   }
   int delay=Math.Min(timer.Interval,(int)(duration-t));
   Thread.Sleep(Math.Max(1,delay-(int)(time.ElapsedMilliseconds-t)));
  }
  var cpuSeconds=(p.TotalProcessorTime-cpu).TotalSeconds;
  double seconds=time.Elapsed.TotalSeconds;
  if(mode=="warmup")return;
  long updates=Frames()-before;
  if((mode=="covered"&&updates!=0)||(mode=="moving"&&updates==0))throw new Exception("invalid frame count");
  var row=String.Format("{0},{1},{2},{3},{4:F3},{5:F4},{6:F2},{7:F2},{8:F2},{9},{10},{11}",
   args[0],args[1],args[3],mode,seconds,100*cpuSeconds/seconds/Environment.ProcessorCount,
   total/samples,peak,priv/samples,updates,samples,Environment.ProcessorCount);
#if EVOLUTION
  row+=","+args[5]+","+args[6];
#endif
  Console.WriteLine(row);File.AppendAllText(args[4],row+Environment.NewLine);
 }
}
