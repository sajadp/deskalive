using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Procedural weave, front and lining. Texture storage is independent of display size.
sealed class Carpet {
 public const int W=680,H=436;
 // Folding is a non-expanding map. Even the rotated flap fits inside
 // a square of side ceil(sqrt(W*W + H*H)), plus pixel rounding.
 public const int BufferSide=812;
 const int S=2;
 public readonly PointF Corner=new PointF(W,H);
 readonly int[] front=new int[W*H], reverse=new int[W*H];
 Color ink,field,teal,linen,gold,rose;
 static Color Hex(int rgb){return Color.FromArgb(unchecked((int)0xff000000)|rgb);}
 static float Cos(double a){return (float)Math.Cos(a);}
 static float Sin(double a){return (float)Math.Sin(a);}
 static void Fill(Graphics g,Color c,params PointF[] p){using(var b=new SolidBrush(c))g.FillPolygon(b,p);}
 static void Ring(Graphics g,int pad,Color c,float w){using(var p=new Pen(c,w))g.DrawRectangle(p,pad+12,pad,W-24-2*pad-1,H-2*pad-1);}
 static void Dot(Graphics g,float x,float y,float r,Color c){using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,r*2,r*2);}
 static void Star(Graphics g,float x,float y,float size,int sides,float dent,Color c,float rotate=0){
  var a=new PointF[sides*2];for(int i=0;i<a.Length;i++){
   double phi=i*Math.PI/sides+rotate;float r=i%2==0?size:size*dent;
   a[i]=new PointF(x+r*Cos(phi),y+r*Sin(phi));
  }Fill(g,c,a);
 }
 void Blossom(Graphics g,float x,float y,float s,Color c){
  Star(g,x,y,s,8,.55f,linen);Star(g,x,y,s*.81f,8,.55f,c);
  Star(g,x,y,s*.56f,4,.65f,gold,.7854f);Dot(g,x,y,s*.20f,ink);
 }
 void Paisley(Graphics g,float x,float y,float angle,float k){
  var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(k,k);
  using(var pen=new Pen(gold,1.2f)){
   g.DrawBezier(pen,-19,17,-1,14,24,-4,8,-24);
   g.DrawBezier(pen,-4,12,-20,4,-22,-21,-4,-16);
   g.DrawBezier(pen,3,6,24,12,31,-4,21,-7);
  }
  Star(g,-11,6,8,4,.4f,teal,.48f);Star(g,4,-7,8,4,.46f,linen,.45f);
  Blossom(g,9,-23,10,rose);Blossom(g,-4,-16,7,teal);Blossom(g,22,-7,6,ink);
  Dot(g,-19,16,2,linen);g.Restore(state);
 }
 // Curled boteh with a gold vine, almond leaves and a small rosette.
 void Boteh(Graphics g,float x,float y,float angle,float scale){
  var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(angle);g.ScaleTransform(scale,scale);
  using(var path=new GraphicsPath()){
   path.AddBezier(0,24,-23,24,-24,0,-8,-13);
   path.AddBezier(-8,-13,2,-23,14,-36,20,-16);
   path.AddBezier(20,-16,9,-24,6,-12,13,1);
   path.AddBezier(13,1,19,14,9,24,0,24);
   using(var b=new SolidBrush(ink))g.FillPath(b,path);
   using(var p=new Pen(gold,2))g.DrawPath(p,path);
   using(var p=new Pen(linen,1))g.DrawBezier(p,0,19,-17,9,-7,-9,10,-21);
   Blossom(g,2,8,10,rose);
   for(int i=0;i<4;i++)Star(g,-8+i*4,-2-i*4,3.6f,4,.5f,i%2==0?teal:linen,.35f);
  }
  g.Restore(state);
 }
 void Border(Graphics g,int x,int y,float a,int length){
  var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(a);
  int n=Math.Max(1,(int)Math.Round(length/22.0));
  for(int i=0;i<n;i++){
   float dx=(i+.5f)*length/n;
   float side=i%2==0?1:-1;
   using(var vine=new Pen(gold,1))g.DrawBezier(vine,dx-11,0,dx-5,side*12,dx+5,side*12,dx+11,0);
   Blossom(g,dx,0,8.6f,i%2==0?rose:teal);
   for(int sign=-1;sign<=1;sign+=2){
    Star(g,dx-10,sign*4,3.4f,4,.53f,gold);
    Star(g,dx,sign*15,3.5f,4,.51f,linen);
    Star(g,dx+6,sign*15,2,4,.6f,gold);
    Star(g,dx-6,sign*15,2,4,.6f,gold);
   }
  }g.Restore(state);
 }
 void Garden(Graphics g){
  for(int j=0;j<4;j++)for(int i=0;i<7;i++){
   float x=102+i*79.25f,y=92+j*84;
   Color tint=new[]{rose,teal,ink,field}[(Math.Min(i,6-i)+Math.Min(j,3-j)*2)%4];
   for(int n=0;n<3;n++){
    using(var b=new SolidBrush(new[]{gold,ink,tint}[n]))g.FillRectangle(b,x-39+2*n,y-41+2*n,78-4*n,82-4*n);
   }
   Star(g,x,y,35,4,.77f,linen);Star(g,x,y,33,4,.77f,ink);
   if((i+j)%2==0){
    for(int k=0;k<5;k++)Star(g,x,y+13-7*k,14-2*k,4,.59f,k%2==0?teal:gold);
    Dot(g,x,y+21,3,gold);Dot(g,x,y-23,2,rose);
   }else{Boteh(g,x,y,i%2==0?15:-15,1.18f);}
   for(int k=0;k<4;k++)Blossom(g,x+(k%2==0?-25:25),y+(k<2?-27:27),7,k%2==0?field:ink);
  }
 }
 void Lotus(Graphics g){
  for(int j=0;j<3;j++){
   float x=W/2+(j-1)*197,y=H/2,m=j==1?1:.56f;
   for(int k=0;k<16;k++){
    var s=g.Save();g.TranslateTransform(x,y);g.RotateTransform(22.5f*k);g.ScaleTransform(m,m);
    for(int n=0;n<3;n++)using(var b=new SolidBrush(new[]{gold,ink,k%2==0?teal:rose}[n]))
     g.FillEllipse(b,-18+n*2,35+n*3,36-n*4,115-n*6);
    Blossom(g,0,129,11,field);Star(g,0,98,12,4,.39f,linen);g.Restore(s);
   }
   for(int k=0;k<7;k++)Star(g,x,y,(90-k*9)*m,12,.8f,new[]{gold,ink,linen,field,teal,ink,gold}[k]);
   Blossom(g,x,y,26*m,rose);
   if(j!=1)for(int k=0;k<2;k++)for(int n=-1;n<=1;n++){
    float dy=y+(k==0?-1:1)*(126+12*(n%2));
    Boteh(g,x+n*58,dy,30+n*55,.98f);Blossom(g,x+n*58+21,dy+16,10,ink);
   }
  }
 }
 public Carpet(int style){
  bool blue=style==1;
  ink=Hex(0x102239);field=Hex(blue?0x0e5862:0x9e1933);teal=Hex(blue?0xc54039:0x16717a);
  linen=Hex(0xfde0ae);gold=Hex(0xd1965a);rose=Hex(0xd65142);
  if(blue){field=Hex(0x03787b);teal=Hex(0x5ab6af);rose=Hex(0xc66543);}
  if(style==2){ink=Hex(0x171835);field=Hex(0x2b4981);rose=Hex(0xaf3a58);teal=Hex(0x1a7971);}
  using(var bm=new Bitmap(W*S,H*S,PixelFormat.Format32bppArgb))
  using(var g=Graphics.FromImage(bm)){
   g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(S,S);
   var rng=new Random(671);
   for(int j=2;j<H-2;j+=2)for(int i=0;i<2;i++){
    int sign=i==0?1:-1,edge=i==0?12:W-12;
    using(var p=new Pen(j%8==0?gold:linen,1.28f))g.DrawLine(p,edge,j,edge-sign*(7+rng.Next(6)),j+rng.Next(-1,2));
   }
   using(var b=new SolidBrush(field))g.FillRectangle(b,12,0,W-24,H);
   Ring(g,1,ink,3);Ring(g,4,gold,1);Ring(g,7,ink,3);Ring(g,11,linen,1.6f);
   Ring(g,23,ink,21);Ring(g,13,gold,1);Ring(g,33,gold,1);Ring(g,36,rose,2);
   Ring(g,42,ink,4);Ring(g,45,linen,1.3f);Ring(g,48,gold,1.1f);
   Border(g,35,23,0,W-70);Border(g,W-35,H-23,180,W-70);
   Border(g,W-35,23,90,H-46);Border(g,35,H-23,-90,H-46);
   if(style==2)Garden(g);
   else if(style==1)Lotus(g);
   else{
   for(int i=0;i<4;i++){
    float sx=i%2==0?1:-1,sy=i<2?1:-1;
    var save=g.Save();g.TranslateTransform(W/2,H/2);g.ScaleTransform(sx,sy);
    for(int row=0;row<4;row++)for(int col=0;col<5;col++){
     float x=34+col*53,y=20+row*40;
     if(x*x+y*y<13000)continue;
     if((row+col)%2==0)Boteh(g,x,y,151,.75f);else Paisley(g,x,y,33+col*33+row*47,.71f);Blossom(g,x-23,y+12,4.2f,teal);
    }
    for(int r=0;r<5;r++){
     float len=121-r*7;
     Fill(g,new[]{linen,ink,teal,gold,ink}[r],new PointF(278,168),new PointF(278-len*1.25f,168),new PointF(278-len*.73f,165-len*.26f),new PointF(278-len*.53f,168-len*.58f),new PointF(278-len*.3f,168-len*.58f),new PointF(278,168-len));
    }
    for(int j=0;j<5;j++){
     double a=.13+j*.325;
     Blossom(g,278-Cos(a)*77,168-Sin(a)*54,8+j%2*2,teal);
    }
    Blossom(g,252,148,23,rose);
    using(var vine=new Pen(gold,1.5f)){
     g.DrawBezier(vine,22,149,125,180,91,50,224,57);
     g.DrawBezier(vine,22,149,112,156,72,72,125,78);
    }
    for(int k=0;k<4;k++)Blossom(g,35+k*18,149-k*k*3,5,rose);
    g.Restore(save);
   }
   for(int i=-1;i<=1;i+=2){
    for(int j=0;j<3;j++){
     Star(g,W/2+i*192,H/2,48-j*7,8,.73f,new[]{gold,ink,teal}[j]);
    }
    Blossom(g,W/2+i*192,H/2,27,rose);Blossom(g,W/2+i*251,H/2,14,ink);
   }
   int[] rings={162,160,154,150,142,139,123,119,111,108,94,91,84,81,73,68,62,55,50,41,36,26,21,15,8};
   Color[] colors={ink,linen,ink,gold,ink,teal,linen,ink,gold,field,linen,ink,rose,ink,linen,teal,ink,linen,field,gold,ink,teal,linen,rose,ink};
   for(int j=0;j<rings.Length;j++)Star(g,W/2,H/2,rings[j],j<10?16:12,j<10?.87f:.77f,colors[j],j<10?0:.26f);
   for(int j=0;j<32;j++){
    double a=j*Math.PI/16;
    float r=j%2==0?130:114;
    Blossom(g,W/2+r*Cos(a),H/2+r*Sin(a),j%2==0?6.5f:4.8f,ink);
    r=j%2==0?101:90;Dot(g,W/2+r*Cos(a),H/2+r*Sin(a),2,linen);
   }
   Blossom(g,W/2,H/2,15,field);
   }
   Sample(bm,rng);
  }
 }
 unsafe void Sample(Bitmap b,Random rng){
  var src=b.LockBits(new Rectangle(Point.Empty,b.Size),ImageLockMode.ReadOnly,b.PixelFormat);
  try{for(int y=0;y<H;y++)for(int x=0;x<W;x++){
   int red=0,green=0,blue=0,alpha=0;
   for(int j=0;j<S;j++){
    int* p=(int*)((byte*)src.Scan0+(y*S+j)*src.Stride)+x*S;
    for(int i=0;i<S;i++){int v=p[i];red+=v>>16&255;green+=v>>8&255;blue+=v&255;alpha+=(int)((uint)v>>24);}
   }
   if(alpha<290)continue;
   float nap=(float)rng.NextDouble();
   float fibre=.826f+.044f*(x%2)+.066f*(y%2)+nap*.202f+.021f*Cos(y*.063)+.036f*Sin(x*.115+y*.033);
   // The warp changes direction every few rows. The backing is coarser,
   // more matte and less saturated than the cut pile.
   float knot=((x+(y/3))%3==0?.86f:1.06f)*(y%3==1?1.08f:.94f);
   int r=Math.Min(255,(int)(red*fibre/4)),g=Math.Min(255,(int)(green*fibre/4)),a=Math.Min(255,(int)(blue*fibre/4));
   front[W*y+x]=r<<16|g<<8|a;
   int grey=(r*3+g*6+a)/10;
   int rr=(int)((r*.32f+grey*.29f+37)*knot),gg=(int)((g*.32f+grey*.29f+27)*knot),bb=(int)((a*.32f+grey*.29f+23)*knot);
   reverse[W*y+x]=rr<<16|gg<<8|bb;
  }}finally{b.UnlockBits(src);}
 }
 static int Light(int p,float amount){
  int k=(int)(amount*256);
  return unchecked((int)0xff000000)|Math.Min(255,((p>>16&255)*k)>>8)<<16|Math.Min(255,((p>>8&255)*k)>>8)<<8|Math.Min(255,((p&255)*k)>>8);
 }
 float nx,ny,h;
 public void Set(PointF tip){
  float x=Math.Max(1,Corner.X-tip.X),y=Math.Max(1,Corner.Y-tip.Y);
  float length=(float)Math.Sqrt(x*x+y*y);
  nx=x/length;ny=y/length;h=length*.5f;
 }
 public float Distance(float x,float y){return (x-W)*nx+(y-H)*ny+h;}
 // Clip the original cloth on both sides of the crease, then reflect
 // the lifted half. Reverse its winding so the overlapping parts add
 // instead of punching holes in the native window's hit region.
 public GraphicsPath Outline(Size size){
  PointF[] corners={new PointF(0,0),new PointF(W,0),new PointF(W,H),new PointF(0,H)};
  var path=new GraphicsPath(FillMode.Winding);
  for(int side=0;side<2;side++){
   var polygon=new System.Collections.Generic.List<PointF>(5);
   for(int i=0;i<4;i++){
    PointF a=corners[i],b=corners[(i+1)%4];
    float u=Distance(a.X,a.Y),v=Distance(b.X,b.Y);
    if(side==0?u<=0:u>0)polygon.Add(side==0?a:new PointF(a.X-2*u*nx,a.Y-2*u*ny));
    if((u<=0)!=(v<=0))polygon.Add(new PointF(a.X+(b.X-a.X)*u/(u-v),a.Y+(b.Y-a.Y)*u/(u-v)));
   }
   if(side==1)polygon.Reverse();
   if(polygon.Count>=3)path.AddPolygon(polygon.ToArray());
  }
  using(var m=new Matrix()){m.Scale(size.Width/(float)W,size.Height/(float)H);path.Transform(m);}
  return path;
 }
 public Rectangle TextureBounds(){
  using(var shape=Outline(new Size(W,H))){
   var b=shape.GetBounds();
   return Rectangle.FromLTRB((int)Math.Floor(b.Left),(int)Math.Floor(b.Top),(int)Math.Ceiling(b.Right),(int)Math.Ceiling(b.Bottom));
  }
 }
 public Rectangle Destination(Rectangle box,Rectangle source){
  double sx=box.Width/(double)W,sy=box.Height/(double)H;
  return Rectangle.FromLTRB(box.Left+(int)Math.Floor(sx*source.Left),box.Top+(int)Math.Floor(sy*source.Top),
    box.Left+(int)Math.Ceiling(sx*source.Right),box.Top+(int)Math.Ceiling(sy*source.Bottom));
 }
 public static void Draw(Graphics g,Bitmap image,Rectangle src,Rectangle dest){
  g.InterpolationMode=InterpolationMode.Bilinear;
  g.PixelOffsetMode=PixelOffsetMode.Half;
  g.DrawImage(image,dest,0,0,src.Width,src.Height,GraphicsUnit.Pixel);
 }
 public static Rectangle Fit(Rectangle area,int percent,int x,int y){
  double k=Math.Min(area.Width/(double)W,area.Height/(double)H)*percent*.01;
  int w=Math.Max(1,(int)(W*k)),h=Math.Max(1,(int)(H*k));
  return new Rectangle(area.Left+(int)Math.Round((area.Width-w)*x/10000.0),area.Top+(int)Math.Round((area.Height-h)*y/10000.0),w,h);
 }
 public static void SampleImage(Graphics g,Rectangle box,int style){
  var rug=new Carpet(style);
  rug.Set(new PointF(W*.63f,H*.48f));
  var r=Fit(box,88,5000,5000);
  using(var image=new Bitmap(BufferSide,BufferSide))using(var clip=rug.Outline(r.Size)){
   Rectangle pixels=rug.TextureBounds();rug.Paint(image,pixels);
   var s=g.Save();g.TranslateTransform(r.Left,r.Top);g.SetClip(clip,CombineMode.Intersect);
   Draw(g,image,pixels,rug.Destination(new Rectangle(Point.Empty,r.Size),pixels));g.Restore(s);
  }
 }
 public bool BackAt(float x,float y){
  float d=Distance(x,y);
  if(d>0)return false;
  x-=2*nx*d;y-=2*ny*d;
  return x>=0&&y>=0&&x<W&&y<H;
 }
 public bool Covered(Point p){
  return Distance(p.X,p.Y)<=0&&((p.X>=0&&p.X<W&&p.Y>=0&&p.Y<H)||BackAt(p.X,p.Y));
 }
 // Inverse projection across the perpendicular bisector of the lifted
 // corner. A cylindrical bend compresses the weave at the fold and casts
 // a shadow on the exposed desktop. Original icon data stays untouched.
 public unsafe void Paint(Bitmap canvas,Rectangle src){
  if(src.Width>canvas.Width||src.Height>canvas.Height||src.Width<=0||src.Height<=0||
     Image.GetPixelFormatSize(canvas.PixelFormat)!=32)throw new ArgumentException("rug canvas");
  var data=canvas.LockBits(new Rectangle(Point.Empty,src.Size),ImageLockMode.WriteOnly,canvas.PixelFormat);
  try{
   float radius=Math.Min(25,h*.29f);
   for(int j=0;j<src.Height;j++){
    int* row=(int*)((byte*)data.Scan0+j*data.Stride);
    int y=j+src.Top;
    float d=Distance(src.Left+.5f,y+.5f);
    for(int i=0;i<src.Width;i++,d+=nx){
     int x=i+src.Left;
     int baseInk=x>=0&&x<W&&y>=0&&y<H?front[y*W+x]:0;
     // Region edges can be rounded outwards by GDI. Use a dark bound
     // thread there, never an uninitialized or stale texture sample.
     row[i]=unchecked((int)0xff352635);
     if(d>1)continue;
     float t=Math.Max(0,Math.Min(1,-d/Math.Max(1,radius)));
     float curl=1-t;
     float distance=-2*d;
     float bx=x+.5f+nx*distance,by=y+.5f+ny*distance;
     if(bx>=0&&by>=0&&bx<W&&by<H){
      float hem=Math.Min(Math.Min(bx,W-bx),Math.Min(by,H-by));
      // Compress the pattern along a rounded bend. Keep the silhouette
      // and both ends of the fold fixed so no border can tear away.
      float bend=radius*.54f*t*curl*curl*Math.Min(1,hem*.15f);
      int u=Math.Min(W-1,(int)(bx+nx*bend)),v=Math.Min(H-1,(int)(by+ny*bend));
      int lining=reverse[v*W+u];
      if(lining!=0){
       float lip=Math.Max(0,1-hem/5);
       float gleam=Math.Max(0,1-Math.Abs(t-.43f)*2.16f);
       float shine=.89f-.31f*curl*curl+.28f*gleam*gleam*(3-2*gleam)+.17f*lip*lip;
       row[i]=Light(lining,shine);continue;
      }
     }
     if(baseInk!=0){
      float edge=Math.Max(Math.Max(bx-W,by-H),Math.Max(-bx,-by));
      float shadow=1-Math.Min(1,Math.Max(0,edge)/(14+Math.Min(24,-d*.17f)));
      row[i]=Light(baseInk,1-.48f*shadow*shadow*(3-2*shadow));continue;
     }
    }
   }
  }finally{canvas.UnlockBits(data);}
 }
}
