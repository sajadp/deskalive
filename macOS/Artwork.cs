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
 static Bitmap MakeBall(){
  const float u=3;
  var img=new Bitmap(240,240);
  using(var g=Graphics.FromImage(img)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(u,u);g.TranslateTransform(40,40);
   using(var circle=new GraphicsPath()){
    circle.AddEllipse(-36,-36,72,72);
    using(var b=new PathGradientBrush(circle)){
     b.CenterPoint=new PointF(-14,-16);b.CenterColor=Color.FromArgb(255,154,121);
     b.SurroundColors=new[]{Color.FromArgb(144,31,55)};b.FocusScales=new PointF(.24f,.24f);g.FillPath(b,circle);
    }
    g.SetClip(circle);
    var rng=new Random(40);
    for(int set=0;set<5;set++){
     g.RotateTransform(set==0?-30:71);
     for(int i=0;i<(set==0?25:10);i++){
      int j=-35+i*3;
      using(var p=new Pen(Color.FromArgb(128,97,11,36),3.7f)){
       g.DrawBezier(p,-38,j+8,-16,j-5,17,j-6,38,j+6);
       p.Color=Color.FromArgb(255,220+rng.Next(33),69+rng.Next(33),87);p.Width=2.6f;
       g.DrawBezier(p,-38,j+8,-16,j-5,17,j-6,38,j+6);
       p.Color=Color.FromArgb(154,255,203,166);p.Width=.8f;
       g.DrawBezier(p,-38,j+7,-16,j-6,17,j-7,38,j+5);
      }
     }
    }
    using(var b=new LinearGradientBrush(new Point(-14,-31),new Point(10,32),Color.FromArgb(27,255,220,181),Color.FromArgb(157,76,0,33)))g.FillPath(b,circle);
   }
  }
  return img;
 }
 static void Island(int id){
  using(var scene=new Scene(new Size(640,640),2,id,72)){
   scene.Set(new List<Point>{new Point(320,320)},true);
   using(var tile=new Bitmap(640,640)){
    for(int y=0;y<640;y++)for(int x=0;x<640;x++){
     var a=scene.Land.GetPixel(x,y);var b=scene.Water.GetPixel(x,y);
     int alpha=Math.Min(255,Math.Max(0,Math.Abs(a.R-b.R)+Math.Abs(a.G-b.G)+Math.Abs(a.B-b.B)-3)*6);
     if(alpha>0)tile.SetPixel(x,y,Color.FromArgb(alpha,a));
    }
    Save(tile,"island"+id+".png",384,384);
   }
  }
 }
 static void Main(string[] args){
  dir=args[0];
  using(var yarn=MakeBall())Save(yarn,"wool.png");
  foreach(int type in new[]{0,9,16})Island(type);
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
  foreach(int id in Worlds.Ids.Concat(new[]{14,15,17,20})){
   int w=1600,h=900;
   using(var s=new Scene(new Size(w,h),1.45f,id,69)){
    var points=new List<Point>{new Point(296,255),new Point(398,255),new Point(296,358),new Point(398,358),
     new Point(1218,550),new Point(1320,550),new Point(1218,651),new Point(485,675)};
    s.Set(points,true);
    if(id==0||id==9||id==16)Save(s.Water,"sea"+id+".jpg");
    for(int f=0;f<16;f++)s.Tick(new Point(922,376),.05f);
    if(id==21||id==25)Save(s.Frame,"world"+id+".jpg");
    else if(!Studio.Faces(id))Save(s.Land,"world"+id+".jpg");
    if(id==24)using(var g=Graphics.FromImage(s.Frame))Carpet.SampleImage(g,new Rectangle(0,0,w,h),0);
    Save(s.Frame,"tile"+id+".jpg",320,180);
    Console.WriteLine("Rendered scene "+id);
   }
  }
  foreach(int id in new[]{10,13,14,15,17,20}){
   using(var r=new BinaryReader(File.OpenRead("models/"+id+".bin"))){
    int n=0;
    while(r.BaseStream.Position<r.BaseStream.Length){
     int length=r.ReadInt32();
     using(var bytes=new MemoryStream(r.ReadBytes(length)))using(var image=Image.FromStream(bytes)){
       if(id==13&&n>0){
        if(image.Width>960||image.Height>1378||image.Width<42)throw new InvalidDataException("bear");
       }else if(Worlds.Cast(id)&&n>0){
        if(image.Width>960||image.Height>1310||image.Width<80)throw new InvalidDataException("plush");
       }else if(image.Width!=(n==0?960:352)||image.Height!=(n==0?540:416))throw new InvalidDataException("pose");
     }
     n++;
    }
    if(n!=(id==13?7:Worlds.Cast(id)?5:590))throw new InvalidDataException("pose count");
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
   for(int frame=0;frame<2;frame++){
    Sprite("plow"+frame,80,48,g=>{g.TranslateTransform(0,24);Snow.Truck(g,frame*.1f);});
   }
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
  Console.WriteLine("PASS 11 worlds, four desk pals and both human portraits, "+Directory.GetFiles(dir).Length+" textures");
 }
}
