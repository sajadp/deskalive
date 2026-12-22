using System;
using System.Drawing;
using System.Drawing.Drawing2D;

// One 24-unit outline grid, rendered at the monitor's effective scale. Avoid
// font-dependent icon glyphs and extra font or network dependencies.
enum Mark {None,Close,Minimize,Globe,Tune,Power,Back,Clock,Leaf,Auto,Speed,Play,Pause,Monitor,Window,
 Truck,Reset,Ball,Photo,Grid,Update,Link,Info,Snow,Check,Wave,Home,Pointer,Span,One,Two,Sun,Moon}
static class Symbols {
 static void Line(Graphics g,Pen p,params int[] v){
  var points=new Point[v.Length/2];for(int i=0;i<points.Length;i++)points[i]=new Point(v[i*2],v[i*2+1]);g.DrawLines(p,points);
 }
 public static void Draw(Graphics g,Mark icon,float x,float y,float size,Color color){
  var state=g.Save();g.SmoothingMode=SmoothingMode.AntiAlias;g.TranslateTransform(x-size/2,y-size/2);g.ScaleTransform(size/24f,size/24f);
  using(var p=new Pen(color,1.8f)){
   p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
   switch(icon){
    case Mark.Sun:
     g.DrawEllipse(p,7,7,10,10);
     for(int i=0;i<8;i++){
      double a=i*Math.PI/4;float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);
      g.DrawLine(p,12+dx*8,12+dy*8,12+dx*10,12+dy*10);
     }
     break;
    case Mark.Moon:
     g.DrawBezier(p,10,2.5f,0,5,1,20,12,21);
     g.DrawBezier(p,12,21,17,21,20,18,21.5f,14);
     g.DrawBezier(p,21.5f,14,13,17,7,10,10,2.5f);
     break;
    case Mark.Minimize:g.DrawLine(p,5,12,19,12);break;
    case Mark.Close:g.DrawLine(p,6,6,18,18);g.DrawLine(p,18,6,6,18);break;
    case Mark.Globe:g.DrawEllipse(p,2,2,20,20);g.DrawEllipse(p,8,2,8,20);g.DrawLine(p,2,12,22,12);break;
    case Mark.Tune:
     for(int i=0;i<2;i++){
      int xx=8+i*8,yy=7+i*10;g.DrawLine(p,2,yy,xx-3,yy);g.DrawEllipse(p,xx-3,yy-3,6,6);g.DrawLine(p,xx+3,yy,22,yy);
     }break;
    case Mark.Power:g.DrawArc(p,3,3,18,18,-54,288);g.DrawLine(p,12,2,12,11);break;
    case Mark.Back:Line(g,p,11,5,4,12,11,19);g.DrawLine(p,4,12,21,12);break;
    case Mark.Clock:g.DrawEllipse(p,2,2,20,20);Line(g,p,12,6,12,12,16,14);break;
    case Mark.Leaf:g.DrawBezier(p,4,17,0,2,15,7,21,2);g.DrawBezier(p,21,2,21,15,16,23,4,17);g.DrawBezier(p,2,22,5,16,12,14,15,10);break;
    case Mark.Auto:Line(g,p,14,2,4,14,11,14,10,22,20,10,13,10,14,2);break;
    case Mark.Speed:g.DrawArc(p,2,5,20,20,150,240);g.DrawLine(p,12,15,17,10);g.DrawEllipse(p,11,14,2,2);break;
    case Mark.Play:Line(g,p,6,4,20,12,6,20,6,4);break;
    case Mark.Pause:p.Width=3;g.DrawLine(p,8,5,8,19);g.DrawLine(p,16,5,16,19);break;
    case Mark.Window:case Mark.Monitor:case Mark.One:case Mark.Two:case Mark.Span:
     using(var r=Studio.Round(new RectangleF(2,4,20,14),2))g.DrawPath(p,r);
     if(icon==Mark.Window){g.DrawLine(p,2,8,22,8);g.DrawLine(p,5,6,6,6);}
     else if(icon==Mark.Span)g.DrawLine(p,12,4,12,18);
     else{g.DrawLine(p,9,21,15,21);g.DrawLine(p,12,18,12,21);
      if(icon==Mark.One)Line(g,p,10,10,12,8,12,14);
      if(icon==Mark.Two)Line(g,p,10,9,11,8,13,8,14,9,10,14,14,14);
     }break;
    case Mark.Truck:Line(g,p,4,15,6,15,6,10,11,10,12,5,18,5,18,10,21,11,21,16,20,16);g.DrawLine(p,6,11,19,11);g.DrawLine(p,11,16,16,16);
     g.DrawEllipse(p,7,14,4,4);g.DrawEllipse(p,16,14,4,4);Line(g,p,4,11,2,18,5,18);break;
    case Mark.Reset:g.DrawArc(p,4,4,16,16,210,312);Line(g,p,4,3,4,9,10,9);break;
    case Mark.Ball:g.DrawEllipse(p,4,3,16,16);g.DrawArc(p,5,0,19,13,90,64);g.DrawArc(p,0,2,16,14,10,101);g.DrawLine(p,10,4,19,13);g.DrawBezier(p,12,19,15,23,18,17,22,21);break;
    case Mark.Photo:g.DrawRectangle(p,3,4,18,16);g.DrawEllipse(p,7,7,3,3);Line(g,p,4,18,9,13,12,16,17,10,21,14);break;
    case Mark.Grid:for(int i=0;i<4;i++)g.DrawRectangle(p,3+i%2*11,3+i/2*11,7,7);break;
    case Mark.Update:Line(g,p,12,2,12,15,7,10);g.DrawLine(p,12,15,17,10);Line(g,p,3,16,3,21,21,21,21,16);break;
    case Mark.Link:Line(g,p,11,4,20,4,20,13);g.DrawLine(p,20,4,5,19);break;
    case Mark.Info:g.DrawEllipse(p,2,2,20,20);g.DrawLine(p,12,11,12,17);g.DrawLine(p,12,7,12,7.3f);break;
    case Mark.Snow:g.TranslateTransform(12,12);for(int i=0;i<6;i++){g.RotateTransform(60);g.DrawLine(p,0,0,0,-10);Line(g,p,-3,-8,0,-5,3,-8);}break;
    case Mark.Check:Line(g,p,4,12,10,18,20,6);break;
    case Mark.Wave:p.Width=2.2f;for(int i=0;i<2;i++)g.DrawBezier(p,3,10+i*5,10,2+i*5,15,17+i*5,22,8+i*5);break;
    case Mark.Home:Line(g,p,3,12,12,3,21,12,21,21,3,21,3,12);break;
    case Mark.Pointer:Line(g,p,4,3,21,11,14,13,12,21,4,3);break;
   }
  }
  g.Restore(state);
 }
}
