using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

// Original overhead reef scene. Terrain details are baked only on layout changes.
static class Gulf {
 static Color C(int rgb,int alpha=255){return Habitat.C(rgb,alpha);}
 static float Sin(double t){return (float)Math.Sin(t);}
 static void Dot(Graphics g,int c,float x,float y,float r,int a=255){
  using(var brush=new SolidBrush(C(c,a)))g.FillEllipse(brush,x-r,y-r,r*2,r*2);
 }
 static void Rim(Graphics g,GraphicsPath path,int c,float width,int alpha){
  using(var p=new Pen(C(c,alpha),width)){p.LineJoin=LineJoin.Round;g.DrawPath(p,path);}
 }
 public static void Beach(Graphics g,GraphicsPath path,List<PointF[]> loops,List<Point> icons,float s,bool moving){
  // Shallow shelf, sea foam, wet sand and the dry upper beach.
  for(int j=16;j>=1;j--)Rim(g,path,0x76f5db,s*(12+j*5),17);
  Rim(g,path,0xb4fff0,32*s,71);
  Rim(g,path,0xf1fffb,11*s,160);
  using(var sand=new LinearGradientBrush(path.GetBounds(),C(0xfffae4),C(0xfad99d),62))g.FillPath(sand,path);
  Rim(g,path,0xcb916b,26*s,48);
  Rim(g,path,0xe5b090,15*s,116);
  Rim(g,path,0xfff6d9,6*s,152);
  Rim(g,path,0xfffff6,2*s,208);
  if(moving)return;
  var shades=new List<PointF>();
  foreach(var loop in loops){
   var rand=new Random((int)(loop[0].X+loop[0].Y)*541);
   var previous=new PointF(-10000,-10000);
   for(int i=0;i<loop.Length;i+=2){
    PointF shore=loop[i];
    if(!g.VisibleClipBounds.Contains(shore))continue;
    for(int j=0;j<6;j++){
     PointF grain=Coast.Shift(loop,i,-rand.Next(-6,26)*s);
     Dot(g,j<3?0xffffff:0xad7653,grain.X+rand.Next(-5,6)*s,grain.Y+rand.Next(-4,5)*s,(float)(.4+rand.NextDouble()*1.25)*s,j<3?156:61);
    }
    if(i%32==6||i%32==8&&rand.Next(3)!=0){
     PointF reef=Coast.Shift(loop,i,rand.Next(23,41)*s);
     if(!path.IsVisible(reef)){
      var st=g.Save();g.TranslateTransform(reef.X,reef.Y);g.ScaleTransform(s,s);
      g.RotateTransform(rand.Next(360));Coral(g,rand);g.Restore(st);
     }
    }
    if(i%12!=0)continue;
    var spot=Coast.Shift(loop,i,-19*s);
    if(Math.Abs(previous.X-spot.X)<103*s&&Math.Abs(previous.Y-spot.Y)<103*s)continue;
    bool clear=path.IsVisible(spot);
    foreach(var a in icons)if(Math.Abs(a.X-spot.X)<43*s&&Math.Abs(a.Y-spot.Y)<45*s){clear=false;break;}
    foreach(var at in shades)if(Math.Abs(at.X-spot.X)<77*s&&Math.Abs(at.Y-spot.Y)<77*s){clear=false;break;}
    if(!clear)continue;
    shades.Add(spot);previous=spot;
    var save=g.Save();g.TranslateTransform(spot.X,spot.Y);g.ScaleTransform(s,s);
    g.RotateTransform((float)(Math.Atan2(shore.Y-spot.Y,shore.X-spot.X)*180/Math.PI)-90);
    Umbrella(g,rand.Next(2)==0?0xf74e37:0x009ca9);g.Restore(save);
   }
  }
 }
 static void Coral(Graphics g,Random r){
  Dot(g,0x015675,0,2,16,27);
  for(int j=0;j<13;j++){
   float x=r.Next(-16,17),y=r.Next(-9,10),radius=r.Next(2,7);
   Dot(g,0x044867,x+1,y+2,radius+1,88);
   Dot(g,j%2==0?0x137a87:0x328e83,x,y,radius,170);
   Dot(g,0x89e4c5,x-1,y-1,radius*.68f,115);
  }
  g.RotateTransform(r.Next(360));
  int c=r.Next(2)==0?0xfe8673:0xf9ac56;
  using(var branch=new Pen(C(c,224),2.6f)){
   branch.StartCap=branch.EndCap=LineCap.Round;
   for(int i=-2;i<=2;i++){
    g.RotateTransform(34);
    float y=-r.Next(9,18);
    g.DrawBezier(branch,0,2,2,-3,-3,y/2,0,y);
    g.DrawLine(branch,-.7f,y*.49f,4,y*.72f);
    g.DrawLine(branch,-.7f,y*.67f,-4,y*.94f);
    Dot(g,0xffefc9,0,y,1.35f,217);
   }
  }
 }
 static void Umbrella(Graphics g,int c){
  using(var shadow=new SolidBrush(C(0x79522e,76))){
   g.FillEllipse(shadow,-8,-8,30,29);
   g.FillRectangle(shadow,-14,1,9,20);g.FillRectangle(shadow,9,1,9,20);
  }
  foreach(int x in new[]{-16,7}){
   g.FillRectangle(Brushes.WhiteSmoke,x,-1,9,20);
   using(var towel=new SolidBrush(C(c)))g.FillRectangle(towel,x+1,1,7,16);
   g.FillRectangle(Brushes.WhiteSmoke,x,13,9,2);
  }
  using(var ink=new SolidBrush(C(c)))for(int i=0;i<10;i++){
   g.FillPie(i%2==1?Brushes.FloralWhite:ink,-14,-18,28,28,i*36,37);
  }
  Dot(g,0xdb9935,0,-4,2);Dot(g,0xfffded,0,-4,1);
 }
 public static void Dolphin(Graphics g,float t,float effort,float turn){
  float wag=Sin(t*.66f)*(2+effort*4)+turn*6;
  using(var body=new GraphicsPath()){
   body.AddBezier(-26,wag,-13,-2,7,-16,21,-6);
   body.AddBezier(21,-6,25,-4,21,-2,30,-1.8f);
   body.AddBezier(30,-1.8f,35,2,27,1.6f,23,3);
   body.AddBezier(23,3,16,14,2,8,-5,6);
   body.AddBezier(-5,6,-18,1+wag,-24,3+wag,-26,wag);body.CloseFigure();
   var st=g.Save();g.TranslateTransform(4,7);
   using(var shadow=new SolidBrush(C(0x03315a,91)))g.FillPath(shadow,body);g.Restore(st);
   using(var fin=new SolidBrush(C(0x294965))){
    foreach(int side in new[]{-1,1}){
     g.FillClosedCurve(fin,new[]{new PointF(8,side*5),new PointF(-8,side*17),new PointF(-5,side*11),new PointF(-3,side*6)});
     g.FillClosedCurve(fin,new[]{new PointF(-22,wag),new PointF(-29,wag+side*7),new PointF(-39,wag+side*11),new PointF(-34,wag+side*3),new PointF(-34,wag)});
    }
    using(var fur=new LinearGradientBrush(new Point(0,-9),new Point(0,10),C(0xa8d6e6),C(0x315e82)))g.FillPath(fur,body);
    g.FillClosedCurve(fin,new[]{new PointF(2,-1),new PointF(-10,-6),new PointF(-7,0),new PointF(-12,2)});
   }
   foreach(int side in new[]{-1,1})Dot(g,0x0b2231,18,side*5,1.45f);
   using(var glint=new Pen(C(0xd5f7ff,204),1.6f))g.DrawBezier(glint,-9,-4,1,-8,14,-10,20,-5);
   if(effort>.15f)for(int j=0;j<7;j++)Dot(g,0xedffff,-34-j*2,wag+Sin(t+j*7)*6,1+j%2,(int)(effort*(162-20*j)));
  }
 }
 public static void Lenj(Graphics g,float t){
  g.TranslateTransform(0,Sin(t*1.4)*1.6f);
  g.RotateTransform(2.6f*Sin(t*.8));
  using(var hull=new GraphicsPath()){
   hull.AddBezier(-47,-13,-24,-21,25,-19,53,0);
   hull.AddBezier(53,0,25,19,-24,21,-47,13);hull.CloseFigure();
   var st=g.Save();g.TranslateTransform(4,6);
   using(var shadow=new SolidBrush(C(0x00324d,111)))g.FillPath(shadow,hull);g.Restore(st);
   using(var wood=new LinearGradientBrush(new Point(0,-18),new Point(0,18),C(0xe4974c),C(0x813c27)))g.FillPath(wood,hull);
   using(var keel=new Pen(C(0x4d2720),4))g.DrawPath(keel,hull);
   using(var line=new Pen(C(0xffdd9b),1.6f))g.DrawPath(line,hull);
   st=g.Save();g.SetClip(hull,CombineMode.Intersect);
   using(var plank=new Pen(C(0x562213,123),1))for(int i=-14;i<=14;i+=4)g.DrawLine(plank,-45,i,49,i);
   g.Restore(st);
  }
  for(int i=-42;i<=12;i+=18)foreach(int side in new[]{-1,1}){
   Dot(g,0x212835,i,side*16,3.2f);Dot(g,0x996439,i,side*16,1.3f);
  }
  g.FillRectangle(Brushes.FloralWhite,-39,-12,26,24);
  g.FillRectangle(Brushes.Teal,-38,-11,23,22);
  for(int i=-8;i<=8;i+=4)g.FillRectangle(Brushes.LightSeaGreen,-38,i,22,2);
  for(int i=-8;i<=8;i+=6)g.FillRectangle(Brushes.DarkSlateGray,-16,i,3,4);
  g.FillRectangle(Brushes.SaddleBrown,-5,-9,19,18);
  for(int k=-3;k<=10;k+=7)for(int j=-7;j<=4;j+=8)g.FillRectangle(Brushes.Peru,k,j,6,7);
  using(var rope=new Pen(C(0xffdd96),1.5f)){
   g.DrawLine(rope,49,0,11,10);g.DrawLine(rope,49,0,-4,-13);
  }
  using(var mast=new Pen(C(0x632d1a),2.4f))g.DrawLine(mast,-8,8,39,-11);
  g.FillPolygon(Brushes.FloralWhite,new[]{new Point(-7,7),new Point(37,-12),new Point(26,-14),new Point(-8,3)});
  Dot(g,0x512b20,9,0,3);
  using(var ring=new Pen(Brushes.OrangeRed,2.5f))g.DrawEllipse(ring,-34,-5,10,10);
  g.FillRectangle(Brushes.White,-55,-7,10,9);
  g.FillRectangle(Brushes.SeaGreen,-55,-7,10,3);g.FillRectangle(Brushes.Firebrick,-55,-1,10,3);
 }
 public static void Swim(Graphics g,float t,bool tube){
  float q=Sin(t*3);
  using(var p=new Pen(C(0xe6ffff,130),1.1f))for(int j=0;j<2;j++)g.DrawArc(p,-17-j*3,-8-j*2,26+j*3,16+j*4,100,156);
  if(tube){
   using(var ring=new Pen(Brushes.FloralWhite,5))g.DrawEllipse(ring,-9,-9,18,18);
   using(var band=new Pen(Brushes.Coral,5))for(int i=0;i<4;i++)g.DrawArc(band,-9,-9,18,18,i*90,46);
  }
  using(var arm=new Pen(C(0xedaa77),3)){
   arm.StartCap=arm.EndCap=LineCap.Round;
   foreach(int d in new[]{-1,1}){
    g.DrawBezier(arm,1,d*2,-1,d*8,6,d*10,6+6*q*d,d*8);
    g.DrawLine(arm,-4,d*2,-12,d*3+q*2);
   }
  }
  g.FillEllipse(Brushes.RoyalBlue,-8,-4,10,8);
  Dot(g,0xfbc596,4,0,4.5f);Dot(g,0x482d27,3,-.5f,4);
 }
 public static void Kayak(Graphics g,float t){
  using(var hull=new SolidBrush(C(0xffb326)))g.FillEllipse(hull,-25,-6,50,12);
  g.FillEllipse(Brushes.DarkSlateGray,-9,-4,17,8);
  Dot(g,0xff6433,0,0,5);Dot(g,0x533329,1,0,3);
  g.RotateTransform(Sin(t*2.5)*29);
  g.DrawLine(Pens.DarkSlateGray,0,-15,0,15);
  foreach(int i in new[]{-1,1})g.FillEllipse(Brushes.White,-2,i*15-4,4,9);
 }
}
