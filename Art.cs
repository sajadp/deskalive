using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
class Art {
 static void Main(){
  using(var b=new Bitmap(64,64))using(var g=Graphics.FromImage(b))using(var m=new MemoryStream()){
   g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var shape=Studio.Round(new RectangleF(1,1,62,62),18))using(var bg=new SolidBrush(Color.FromArgb(97,75,222)))g.FillPath(bg,shape);
   using(var pen=new Pen(Color.White,4)){
    pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;
    for(int y=30;y<=40;y+=10)g.DrawBezier(pen,13,y,26,y-15,37,y+15,51,y-3);
   }
   g.FillEllipse(Brushes.Aquamarine,39,12,8,8);
   b.Save(m,ImageFormat.Png);
   using(var f=new BinaryWriter(File.Create("lagoon.ico"))){
    f.Write(new byte[]{0,0,1,0,1,0,64,64,0,0,1,0,32,0});f.Write((int)m.Length);f.Write(22);f.Write(m.ToArray());
   }
  }
  foreach(float scale in new[]{1f,1.25f,1.5f}){
   using(var s=new Scene(new Size(1920,1080),scale)){
    foreach(int d in new[]{94,103,114,105,95}){
     s.Set(new List<Point>{new Point(600,400),new Point(600+(int)(d*scale),400)},false);
     for(int i=0;i<16;i++)s.Tick(new Point(1200,480),.04f);
     if(s.Links!=((d==114||d==105)?0:1))throw new Exception("threshold");
    }
    var grid=new List<Point>();
    int rows=(int)(1080/(84*scale));
    for(int i=0;i<3;i++)for(int j=0;j<(i==2?5:rows);j++)
     grid.Add(new Point((int)((38+76*i)*scale),(int)((27+84*j)*scale)));
    s.Set(grid,true);s.Tick(new Point(500,500),.05f);
    for(int i=0;i<2;i++)for(int j=0;j<(i==1?4:rows-1);j++){
     int cx=(int)((76+76*i)*scale),cy=(int)((69+84*j)*scale);
     for(int dx=-8;dx<=8;dx++)for(int dy=-10;dy<=10;dy++){
      Color c=s.Land.GetPixel(cx+dx,cy+dy);
      if(c.G<=c.B)throw new Exception("water inside grid at "+scale);
     }
    }
    if(scale==1)using(var snap=s.Land.Clone(new Rectangle(0,0,320,650),s.Land.PixelFormat))snap.Save("grid.png");
    s.Eco=true;
    for(int i=0;i<130;i++)s.Tick(new Point(500,500),.05f);
    long rendered=s.Renders;
    for(int i=0;i<1200;i++)s.Tick(new Point(500,500),.05f);
    if(rendered!=s.Renders)throw new Exception("idle");
    grid.Clear();grid.Add(new Point(380,380));grid.Add(new Point(800,380));
    s.Set(grid,false);
    for(int i=0;i<11;i++)s.Tick(new Point(500,500),.05f);
    if(s.Links!=0||s.Land.GetPixel(590,380)!=s.Water.GetPixel(590,380))throw new Exception("separation");
    Console.WriteLine("scale {0} OK",scale);
   }
  }
 }
}
