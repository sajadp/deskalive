using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

// A single height contour for all connected islands. Coordinates use a small
// apron so that coastlines crossing the edge of the monitor stay continuous.
sealed class Coast {
 const int pad=42;
 readonly int w,h;
 readonly float cell,s;
 readonly byte[] mask;
 readonly int[] queue;
 readonly Dictionary<int,int> edges=new Dictionary<int,int>();
 readonly Habitat palette;
 public Coast(Size size,float scale,Habitat theme){
  palette=theme;
  s=scale;cell=3*s;
  w=(int)Math.Ceiling(size.Width/cell)+2*pad;h=(int)Math.Ceiling(size.Height/cell)+2*pad;
  mask=new byte[w*h];queue=new int[mask.Length];
 }
 public void Reset(){Array.Clear(mask,0,mask.Length);}
 public void Stamp(float x,float y,float radius){
  x=x/cell+pad;y=y/cell+pad;float r=radius/cell;
  for(int j=Math.Max(2,(int)(y-r));j<=Math.Min(h-3,y+r);j++){
   double a=r*r-(j-y)*(j-y);if(a<0)continue;
   float dx=(float)Math.Sqrt(a);
   int from=Math.Max(2,(int)Math.Ceiling(x-dx)),to=Math.Min(w-3,(int)(x+dx));
   for(int i=from;i<=to;i++)mask[j*w+i]=1;
  }
 }
 public void Join(Point a,Point b,float radius){
  if(radius<1)return;
  int n=1+(int)(Math.Sqrt(Math.Pow(b.X-a.X,2)+Math.Pow(b.Y-a.Y,2))/(6*s));
  for(int i=1;i<n;i++)Stamp(a.X+(b.X-a.X)*i/(float)n,a.Y+(b.Y-a.Y)*i/(float)n,radius);
 }
 void Push(int i,ref int end){
  if(mask[i]!=0)return;
  mask[i]=2;queue[end++]=i;
 }
 void Seal(){
  // Fill enclosed pockets smaller than a desktop grid cell. Keep open bays.
  for(int i=0;i<w;i++)mask[i]=mask[mask.Length-1-i]=2;
  for(int j=0;j<h;j++)mask[j*w]=mask[j*w+w-1]=2;
  for(int i=w+1;i<mask.Length-w;i++){
   if(mask[i]!=0)continue;
   int end=0;
   Push(i,ref end);
   for(int k=0;k<end;k++){
    int u=queue[k];Push(u-1,ref end);Push(u+1,ref end);Push(u-w,ref end);Push(u+w,ref end);
   }
   if(i>w+1&&end<960)for(int k=0;k<end;k++)mask[queue[k]]=1;
  }
 }
 static Color C(int rgb,int alpha=255){return Color.FromArgb(alpha,(rgb>>16)&255,(rgb>>8)&255,rgb&255);}
 static void Stroke(Graphics g,GraphicsPath path,int rgb,float width,int alpha){
  using(var pen=new Pen(C(rgb,alpha),width)){pen.LineJoin=LineJoin.Round;g.DrawPath(pen,path);}
 }
 static void Fill(Graphics g,GraphicsPath path,int c){using(var b=new SolidBrush(C(c)))g.FillPath(b,path);}
 List<PointF[]> Contours(){
  Seal();edges.Clear();
  for(int i=w+1;i<mask.Length-w-1;i++)if(mask[i]==1){
   if(mask[i-w]!=1)edges[i]=i+1;
   if(mask[i+1]!=1)edges[i+1]=i+1+w;
   if(mask[i+w]!=1)edges[i+w+1]=i+w;
   if(mask[i-1]!=1)edges[i+w]=i;
  }
  var result=new List<PointF[]>();
  while(edges.Count>0){
   var it=edges.Keys.GetEnumerator();it.MoveNext();int start=it.Current,u=start,next;
   var raw=new List<PointF>();
   while(edges.TryGetValue(u,out next)){
    edges.Remove(u);raw.Add(new PointF((u%w-pad-.5f)*cell,(u/w-pad-.5f)*cell));u=next;
   }
   int count=raw.Count;if(count<8)continue;
   var pts=new PointF[(count+1)/2];
   for(int k=0;k<pts.Length;k++){
    float x=0,y=0;
    for(int j=-8;j<=8;j++){
     PointF p=raw[(2*k+j+count)%count];float weight=9-Math.Abs(j);x+=weight*p.X;y+=weight*p.Y;
    }
    x/=81;y/=81;
    float wave=(float)(Math.Sin((x+y)*.056/s)*1.35+Math.Sin((x-y)*.112/s)*.44);
    pts[k]=new PointF(x+wave*s,y+(float)Math.Cos((x-y)*.07/s)*1.1f*s);
   }
   result.Add(pts);
  }
  return result;
 }
 internal readonly List<PointF[]> Shores=new List<PointF[]>();
 public readonly List<PointF[]> Surf=new List<PointF[]>();
 public Rectangle[] Boxes=new Rectangle[0];
 public bool Dry(float x,float y){
  int i=(int)(x/cell+pad),j=(int)(y/cell+pad);
  return i>=0&&i<w&&j>=0&&j<h&&mask[j*w+i]==1;
 }
 internal static PointF Shift(PointF[] edge,int i,float dist){
  int n=edge.Length;i%=n;PointF a=edge[(i+n-2)%n],b=edge[(i+2)%n];
  double theta=Math.Atan2(b.Y-a.Y,b.X-a.X);
  return new PointF(edge[i].X+(float)Math.Sin(theta)*dist,edge[i].Y-(float)Math.Cos(theta)*dist);
 }
 public void Paint(Graphics g,bool moving,List<Point> icons){
  var loops=Contours();Shores.Clear();if(palette.Id==9)Shores.AddRange(loops);Surf.Clear();var bounds=new List<Rectangle>();Boxes=new Rectangle[0];
  if(loops.Count==0)return;
  using(var path=new GraphicsPath(FillMode.Alternate)){
   foreach(var loop in loops)path.AddClosedCurve(loop,.43f);
   if(palette.Id==9)Gulf.Beach(g,path,loops,icons,s,moving);
   else{
   var state=g.Save();
   g.TranslateTransform(3*s,5*s);
   Stroke(g,path,0x001222,37*s,31);Stroke(g,path,0x001728,21*s,65);
   g.Restore(state);
   for(int i=5;i>0;i--)Stroke(g,path,palette[8],(9+i*6)*s,14);
   Stroke(g,path,palette[8],13*s,118);
   Stroke(g,path,palette[2],10*s,230);
   Fill(g,path,palette[2]);
   using(var b=new LinearGradientBrush(path.GetBounds(),C(palette[4]),C(palette[3]),51f))g.FillPath(b,path);
   Stroke(g,path,palette[2],8*s,190);
   Stroke(g,path,palette[2],15*s,65);
   Stroke(g,path,palette[2],21*s,33);

   if(palette.Id==16){
    var save=g.Save();g.SetClip(path);
    var random=new Random(761);
    var region=path.GetBounds();
    for(float j=region.Y;j<region.Bottom;j+=26*s)for(float i=region.X;i<region.Right;i+=32*s){
     if(!Dry(i,j))continue;
     float x=i+random.Next(24)*s,y=j+random.Next(20)*s;
     using(var b=new SolidBrush(C(0xffffff,random.Next(18,65))))g.FillPolygon(b,new[]{new PointF(x,y),new PointF(x+27*s,y-9*s),new PointF(x+8*s,y+21*s)});
     if(random.Next(4)==1)using(var pen=new Pen(C(0x6da6cd,85),s))g.DrawLines(pen,new[]{new PointF(x,y),new PointF(x+11*s,y+5*s),new PointF(x+23*s,y+2*s)});
    }
    g.Restore(save);Stroke(g,path,0xefffff,4*s,245);
   }else{
   var inside=g.Save();g.SetClip(path,CombineMode.Intersect);
   var rect=path.GetBounds();
   using(var shade=new SolidBrush(C(0x001d29,21)))using(var light=new SolidBrush(C(0xffee8e,18)))using(var grass=new Pen(C(0xdfff94,91),1.25f*s)){
    for(int j=(int)(rect.Top/(10*s))-1;j<rect.Bottom/(10*s)+1;j++)for(int i=(int)(rect.Left/(10*s))-1;i<rect.Right/(10*s)+1;i++){
     float u=i*10*s,v=j*10*s;if(!Dry(u,v))continue;
     int hash=(i*41479+j*35317+i*j*2111)&65535;
     u+=s*((hash%13)-6);v+=s*(((hash>>4)%13)-6);
     float r=(1+hash%6)*s;
     g.FillEllipse((hash&32)==0?shade:light,u-r,v-r*.6f,2*r,1.3f*r);
     if(hash%4==0&&palette.Id!=4&&palette.Id!=9){
      g.DrawLine(grass,u,v,u-s*1.6f,v-s*3);g.DrawLine(grass,u+s*1.3f,v,u+3*s,v-2*s);
     }
    }
   }
   g.Restore(inside);
   }
   }
   foreach(var edge in loops){
    for(int i=0;i<edge.Length;i+=21){
     if(Surf.Count>=24)break;
     PointF c=Shift(edge,i+6,15*s);int size=(int)(61*s);
     var box=new Rectangle((int)c.X-size,(int)c.Y-size,size*2,size*2);
     if(!g.VisibleClipBounds.IntersectsWith(box))continue;
     var pts=new PointF[13*2];
     for(int k=0;k<13;k++){pts[k]=Shift(edge,i+k,9*s);pts[k+13]=Shift(edge,i+k,22*s);}
     Surf.Add(pts);bounds.Add(box);
    }
    if(palette.Id==16||palette.Id==9)continue;
    for(int i=3;i<edge.Length;i+=6){
     PointF p=Shift(edge,i,-(9+(i*17%8))*s);
     bool tree=i%24==3;
     if(!tree&&(i*37%19)<7)continue;
     if(!g.VisibleClipBounds.Contains(p))continue;
     foreach(var icon in icons)if(Math.Abs(p.X-icon.X)<s*(tree?46:32)&&Math.Abs(p.Y-icon.Y)<s*(tree?48:32)){tree=false;break;}
     var st=g.Save();g.TranslateTransform(p.X,p.Y);g.ScaleTransform(s,s);
     if(tree){
      float size=.79f+(i*37%35)/100f;
      g.ScaleTransform(size,size);Tree(g,i);
     }else Rocks(g,i);
     g.Restore(st);
    }
   }
   Boxes=bounds.ToArray();
  }
 }
 public void Waves(Graphics g,float time,float alpha){
  using(var pen=new Pen(Color.White,1.35f*s)){
   pen.StartCap=pen.EndCap=LineCap.Round;
   var line=new PointF[13];
   for(int i=0;i<Surf.Count;i++){
    PointF[] a=Surf[i];
    float q=(time*.48f+i*.38197f)%1f;
    pen.Color=C(palette[8],(int)(165*alpha*Math.Sin(Math.PI*q)));
    for(int j=0;j<13;j++){
     float f=1-q+.06f*(float)Math.Sin(time*2.7+j*.65+i);
     line[j]=new PointF(a[j].X+(a[j+13].X-a[j].X)*f,a[j].Y+(a[j+13].Y-a[j].Y)*f);
    }
    g.DrawCurve(pen,line);
   }
  }
 }
 void Rocks(Graphics g,int seed){
  Random rand=new Random(seed*169);
  for(int j=0;j<1+seed%4;j++){
   float x=rand.Next(-6,7),y=rand.Next(-4,5),r=rand.Next(2,7);
   using(var b=new SolidBrush(C(0x061818,99)))g.FillEllipse(b,x-r+2,y-r+3,2*r,1.9f*r);
   using(var b=new LinearGradientBrush(new RectangleF(x-r,y-r,2*r,2*r),C(palette.Id==4?0xffffff:palette.Id==7?0x998380:0xd9d3b0),C(palette.Id==7?0x291e34:0x37484a),49f))g.FillEllipse(b,x-r,y-r,2*r,1.85f*r);
  }
 }
 void Tree(Graphics g,int seed){
  var r=new Random(seed+palette.Id*541);
  for(int i=6;i>=0;i--)using(var b=new SolidBrush(C(0x031c21,23)))g.FillEllipse(b,-8-i,-5-i,29+2*i,27+2*i);
  if(palette.Id==4||palette.Id==8){
   // Overhead evergreen canopy. Branch tiers shorten toward the sunlit tip.
   for(int tier=0;tier<4;tier++){
    g.TranslateTransform(-.85f,-.95f);
    for(int i=0;i<11;i++){
     g.RotateTransform(32.72f);
     int len=r.Next(15,21)-tier*4;
     using(var b=new LinearGradientBrush(new Rectangle(0,-5,len,10),C(palette[5]),C(palette[tier>=2||i%4==0?7:6]),0f)){
      g.FillPolygon(b,new[]{new Point(0,-3),new Point(len/2,-4),new Point(len,0),new Point(len/2,4),new Point(0,2)});
     }
    }
   }
  }else if(palette.Id==0||palette.Id==6){
   g.RotateTransform(seed*71);
   for(int i=0;i<10;i++){
    g.RotateTransform(r.Next(29,43));float length=r.Next(14,24);
    var a=new PointF(0,0);var b=new PointF(length*.52f,-6);
    var c=new PointF(length,1);var d=new PointF(length*.6f,2);
    using(var brush=new LinearGradientBrush(new RectangleF(0,-6,length,9),C(palette[5]),C(palette[i%3==0?7:6]),0f))g.FillClosedCurve(brush,new[]{a,b,c,d});
    using(var pen=new Pen(C(palette[7],150),.85f))g.DrawBezier(pen,0,0,6,-3,length*.7f,-3,length,1);
    using(var pen=new Pen(C(palette[5],160),.75f))for(int j=5;j<length-3;j+=3)g.DrawLine(pen,j,-2,j+3,2);
   }
  }else{
   for(int k=0;k<15;k++){
    double theta=k*2.4;float f=(float)Math.Sqrt(14-k)*3.2f;
    float x=(float)Math.Cos(theta)*f-1,y=(float)Math.Sin(theta)*f-2;
    float radius=r.Next(5,9);
    using(var b=new LinearGradientBrush(new RectangleF(x-radius,y-radius,radius*2,radius*2),C(palette[k>10?7:6]),C(palette[5]),48f))g.FillEllipse(b,x-radius,y-radius,2*radius,2*radius);
    using(var b=new SolidBrush(C(palette[7],135)))g.FillEllipse(b,x-radius*.68f,y-radius*.72f,radius*.7f,radius*.48f);
   }
  }
 }
}
