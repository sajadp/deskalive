using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
class Catalog{
 static void Main(){
  using(var b=new Bitmap(280*2,158*((Worlds.Ids.Length+1)/2)))using(var g=Graphics.FromImage(b)){
   g.InterpolationMode=InterpolationMode.HighQualityBicubic;
   int[] order=Worlds.Ids;
   for(int n=0;n<order.Length;n++){
    int i=order[n];
    using(var scene=new Scene(new Size(560,316),.94f,i)){
     var pts=new List<Point>{new Point(110,110),new Point(186,110),new Point(110,194),new Point(186,194),new Point(436,195)};
     scene.Set(pts,true);
     for(int k=0;k<8;k++)scene.Tick(new Point(i==16?430:i>=10?328:312,i==16?50:110),.045f);
     if(i==24)using(var p=Graphics.FromImage(scene.Frame))Carpet.SampleImage(p,new Rectangle(Point.Empty,scene.Frame.Size),0);
     g.DrawImage(scene.Frame,n%2*280,n/2*158,280,158);
    }
   }
   b.Save("catalog.png");
  }
 }
}


