using System;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
class Compare {
 static void Main(string[] args){
  var pts=new List<Point>();for(int i=0;i<26;i++)pts.Add(new Point(38+76*(i/12),27+84*(i%12)));
  pts.Add(new Point(970,420));pts.Add(new Point(1210,420));
  using(var scene=new Scene(new Size(1920,1080),1)){
   scene.Set(pts,true);
   var p=Process.GetCurrentProcess();
   Console.WriteLine(Environment.OSVersion+" processors="+Environment.ProcessorCount);
   foreach(var mode in args.Length>0?args:new[]{"21","13","20","10","11","16","0"}){
    scene.Change(int.Parse(mode));scene.Eco=false;
    var target=new Point(1200,410);
    for(int j=0;j<180;j++)scene.Tick(target,.05f);
    long first=scene.Renders;
    var start=p.TotalProcessorTime;
    var sw=Stopwatch.StartNew();
    int count=0,tick=40,ms=10000;
    double sum=0,max=0;long stamp=0,move=2500,prev=0;
    while(sw.ElapsedMilliseconds<ms){
     long t=sw.ElapsedMilliseconds;
     {
      target=new Point(980+(int)(650*Math.Sin(t*.003)),520+(int)(370*Math.Cos(t*.005)));
      if(t>=move&&mode=="0"){pts[27]=new Point(pts[27].X==1210?1046:1210,420);scene.Set(pts,false);move+=5000;}
     }
     scene.Tick(target,Math.Max(1,t-prev)*.001f);prev=t;
     if(t>=stamp){p.Refresh();double val=p.WorkingSet64/1048576.0;sum+=val;max=Math.Max(max,val);count++;stamp+=500;}
     Thread.Sleep(Math.Max(1,tick-(int)(sw.ElapsedMilliseconds-t)));
    }
    Console.WriteLine("{0} {1} {2:F2}s  cpu={3:F3}% avg={4:F2}MiB max={5:F2}MiB frames={6}",p.ProcessName,mode,sw.Elapsed.TotalSeconds,100*(p.TotalProcessorTime-start).TotalSeconds/sw.Elapsed.TotalSeconds/Environment.ProcessorCount,sum/count,max,scene.Renders-first);
   }
  }
 }
}
