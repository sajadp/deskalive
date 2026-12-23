using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Collections.Generic;
using System.Linq;

// The asset build runs on Windows CI only. The native Mac bundle contains no
// CLR, Windows binaries, Explorer APIs, network services or browser runtime.
class Artwork {
 static string dir;
 static string PathFor(string file){return Path.Combine(dir,file);}
 static void Save(Bitmap b,string file,int w=0,int h=0) {
  using(var scaled=new Bitmap(w>0?w:b.Width,h>0?h:b.Height,PixelFormat.Format32bppPArgb)){
   using(var g=Graphics.FromImage(scaled)){
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.DrawImage(b,0,0,scaled.Width,scaled.Height);
   }
   if(file.EndsWith(".jpg")){
    using(var par=new EncoderParameters(1)){
     par.Param[0]=new EncoderParameter(Encoder.Quality,91L);
     scaled.Save(PathFor(file),ImageCodecInfo.GetImageEncoders().First(x=>x.MimeType=="image/jpeg"),par);
    }
   }else scaled.Save(PathFor(file),ImageFormat.Png);
  }
 }
 static void Sprite(string name,int w,int h,Action<Graphics> paint){
  using(var b=new Bitmap(w*2,h*2)){
   using(var g=Graphics.FromImage(b)){
    g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(2,2);g.TranslateTransform(w/2,h/2);paint(g);
   }
   Save(b,name+".png");
  }
 }
 static void Main(string[] args){
  dir=args[0];
  using(var icon=new Bitmap(1024,1024)){
   using(var g=Graphics.FromImage(icon)){
    g.SmoothingMode=SmoothingMode.AntiAlias;
    g.ScaleTransform(14,14);g.TranslateTransform(4.57f,4.57f);
    using(var shape=Studio.Round(new RectangleF(1,1,62,62),18))
    using(var bg=new SolidBrush(Color.FromArgb(97,75,222)))g.FillPath(bg,shape);
    using(var pen=new Pen(Color.White,4)){
     pen.StartCap=pen.EndCap=LineCap.Round;
     for(int y=30;y<=40;y+=10)g.DrawBezier(pen,13,y,26,y-15,37,y+15,51,y-3);
    }
    g.FillEllipse(Brushes.Aquamarine,39,12,8,8);
   }
   Save(icon,"logo.png");
  }
  foreach(int id in Worlds.Ids.Concat(new[]{20})){
   int w=1600,h=900;
   using(var s=new Scene(new Size(w,h),1.45f,id,69)){
    var points=new List<Point>{new Point(296,255),new Point(398,255),new Point(296,358),new Point(398,358),
     new Point(1218,550),new Point(1320,550),new Point(1218,651),new Point(485,675)};
    s.Set(points,true);
    for(int f=0;f<16;f++)s.Tick(new Point(922,376),.05f);
    if(id==21||id==25)Save(s.Frame,"world"+id+".jpg");
    else if(!Studio.Faces(id))Save(s.Land,"world"+id+".jpg");
    if(id==24)using(var g=Graphics.FromImage(s.Frame))Carpet.SampleImage(g,new Rectangle(0,0,w,h),0);
    Save(s.Frame,"tile"+id+".jpg",320,180);
    Console.WriteLine("Rendered scene "+id);
   }
  }
  foreach(int id in new[]{10,13,20}){
   using(var r=new BinaryReader(File.OpenRead("models/"+id+".bin"))){
    int n=0;
    while(r.BaseStream.Position<r.BaseStream.Length){
     int length=r.ReadInt32();
     using(var bytes=new MemoryStream(r.ReadBytes(length)))using(var image=Image.FromStream(bytes)){
      if(image.Width!=(n==0?960:352)||image.Height!=(n==0?540:416))throw new InvalidDataException("pose");
     }
     n++;
    }
    if(n!=(id==13?1:590))throw new InvalidDataException("pose count");
   }
  }
  for(int style=0;style<3;style++){
   var rug=new Carpet(style);
   using(var tex=new Bitmap(Carpet.W,Carpet.H)){
    rug.Set(rug.Corner);rug.Paint(tex,new Rectangle(0,0,tex.Width,tex.Height));
    Save(tex,"rug"+style+".jpg");
   }
  }
  for(int i=0;i<8;i++){
   float t=i*(float)Math.PI/4;
   Sprite("fish"+i,112,72,g=>Scene.Fish(g,t,false));
   Sprite("dolphin"+i,148,84,g=>Gulf.Dolphin(g,t,.9f,0));
  }
  Sprite("lenj",220,170,g=>Gulf.Lenj(g,0));
  using(var atlas=new Bitmap("models/kitten.png")){
   var crops=new[]{new Rectangle(10,9,798,672),new Rectangle(824,13,693,595),
    new Rectangle(923,612,224,403),new Rectangle(1180,612,223,403),new Rectangle(19,683,794,329)};
   for(int i=0;i<crops.Length;i++)using(var part=atlas.Clone(crops[i],PixelFormat.Format32bppArgb))
    Save(part,"cat"+i+".png",part.Width*2/3,part.Height*2/3);
  }
  foreach(string file in Directory.GetFiles(dir)){
   using(var bmp=new Bitmap(file)){
    var sample=new HashSet<int>();
    for(int i=0;i<30;i++)for(int j=0;j<30;j++)sample.Add(bmp.GetPixel(i*bmp.Width/30,j*bmp.Height/30).ToArgb());
    if(sample.Count<5)throw new InvalidDataException(file);
   }
  }
  Console.WriteLine("PASS 11 worlds, alternate character, 1181 poses, "+Directory.GetFiles(dir).Length+" textures");
 }
}
