using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Diagnostics;
class MotionSample {
 static void Main(){
  var start=new ProcessStartInfo("ffmpeg.exe","-y -loglevel error -f rawvideo -pix_fmt bgra -s 960x540 -r 25 -i pipe:0 -an -c:v libx264 -threads 3 -crf 16 -movflags +faststart -pix_fmt yuv420p DeskAlive.mp4");
  start.UseShellExecute=false;start.RedirectStandardInput=true;start.CreateNoWindow=true;
  using(var ff=Process.Start(start)){
   var buffer=new byte[960*540*4];
   using(var stream=ff.StandardInput.BaseStream)
   using(var s=new Scene(new Size(960,540),1,13)){
    var pts=new List<Point>{new Point(150,205),new Point(226,205),new Point(150,289),new Point(226,289),new Point(771,355),new Point(657,117)};
    s.Set(pts,true);
    foreach(int id in new[]{21,13,20,10,16,11,0}){
     s.Change(id);
     for(int k=0;k<(id==16?165:id==21?130:id==11?70:100);k++){
      double t=k/25.0;
      if(Studio.Faces(id))t=t>2.95?t-1.6:Math.Min(1.35,t);
      else if(id==21)t=t>3.1?Math.Min(2.98,t-1.1):Math.Min(t,2);
      Point pointer=new Point((int)(480+376*Math.Sin(t*3-2)),(int)(270+164*Math.Sin(t*3.1)));
      if(id==21)pointer=new Point((int)(140+340*(1-Math.Cos(t*1.72))), (int)(343+86*Math.Sin(t*5)));
      if(id==16)pointer=new Point((int)(480+380*Math.Cos(t*1.14-1.6)),(int)(270+230*Math.Sin(t*1.14-1.6)));
      if(id==11)pointer=new Point((int)(143+172*t),(int)(200+78*Math.Sin(t*2)));
      s.Tick(pointer,.04f);
      if(k==48||k==57||k==73)s.Frame.Save("demo-"+id+"-"+k+".png");
      var bits=s.Frame.LockBits(new Rectangle(0,0,960,540),ImageLockMode.ReadOnly,s.Frame.PixelFormat);
      Marshal.Copy(bits.Scan0,buffer,0,buffer.Length);s.Frame.UnlockBits(bits);stream.Write(buffer,0,buffer.Length);
     }
    }
   }
   ff.WaitForExit();if(ff.ExitCode!=0)throw new Exception("video encode");
  }
 }
}
