using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading;

// Run once per scene and mode in a fresh process. See TEST-0.7.0.md.
static class SceneBench {
 static int Main(string[] args){
  int id;
  if(args.Length!=2||!Int32.TryParse(args[0],out id)||
     Array.IndexOf(new[]{0,9,13,16,21,22,23,25},id)<0||
     (args[1]!="balanced"&&args[1]!="eco"))return 2;
  var style=new WorldPreset{Theme=id,Clock=2,Season=1,Weather=1};
  using(var scene=new Scene(new Size(1920,1080),1,id))
  using(var process=Process.GetCurrentProcess()){
   scene.Eco=args[1]=="eco";scene.Configure(style,SkyState.At(new DateTime(2026,4,1,12,0,0),style));
   var icons=new List<Point>();
   if(id==0||id==9||id==16)for(int i=0;i<24;i++)icons.Add(new Point(90+94*(i/8),92+111*(i%8)));
   scene.Set(icons,true);
   if(id==16)scene.polar.Move(new PointF(960,540),true);
   if(id==22)scene.SnowLayer().Sync(new[]{new Lip(1,360,1100,435),new Lip(-1,0,1919,1030,true)});
   const int ticks=120;
   long bytes=0;
   var timer=new Stopwatch();
   var start=TimeSpan.Zero;
   for(int i=-40;i<ticks;i++){
    if(i==0){process.Refresh();start=process.TotalProcessorTime;timer.Start();}
    var target=new Point(960+(int)(610*Math.Sin(i*.08)),540+(int)(305*Math.Cos(i*.14)));
    if(id==25)scene.AudioLevel=.35f+.29f*(float)Math.Cos(i*.29);
    scene.Tick(target,.05f);
    if(i<0)continue;
    if(i%10==0){process.Refresh();bytes+=process.WorkingSet64;}
    int delay=(i+1)*50-(int)timer.ElapsedMilliseconds;
    if(delay>0)Thread.Sleep(delay);
   }
   timer.Stop();process.Refresh();
   double cpu=(process.TotalProcessorTime-start).TotalSeconds*100/timer.Elapsed.TotalSeconds/Environment.ProcessorCount;
   Console.WriteLine(String.Format(CultureInfo.InvariantCulture,"{0},{1},{2:F3},{3:F2},{4:F2},{5}",id,args[1],cpu,bytes/12.0/1048576,timer.Elapsed.TotalSeconds,Environment.ProcessorCount));
  }
  return 0;
 }
}
