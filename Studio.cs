using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;

sealed class Studio {
 public static bool Faces(int id){return id==10||Worlds.Cast(id)||id==20;}
 static Color C(int rgb,int a=255){return Habitat.C(rgb,a);}
 public static GraphicsPath Round(RectangleF r,float k){
  float d=Math.Min(Math.Min(r.Width,r.Height),k*2);var path=new GraphicsPath();
  path.AddArc(r.X,r.Y,d,d,180,90);path.AddArc(r.Right-d,r.Top,d,d,270,90);
  path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);path.AddArc(r.Left,r.Bottom-d,d,d,90,90);path.CloseFigure();return path;
 }
 public static bool Free(int id){return Faces(id)||id==21||id==22||id==23||id==24||id==25;}
 public static void Background(Bitmap canvas,int id){
  if(Faces(id))Gaze.Draw(canvas,id);
  else if(id==21)Garden.Sky(canvas);
  else if(id==22)Snow.PaintVillage(canvas);
  else if(id==23)Snow.PaintVillage(canvas,"loft");
  else if(id==24||id==25)Aurora.Backdrop(canvas);
  else Glass.Surface(canvas);
 }
 public readonly Gaze gaze=new Gaze();
 public void Release(){gaze.Release();garden.Dispose();}
 public readonly Garden garden=new Garden();
 public readonly Glass Lens=new Glass();
 public Rectangle Update(Bitmap frame,Bitmap land,int id,Point cursor,float dt,bool force,bool eco){
  if(Faces(id))return gaze.Update(frame,land,id,cursor,dt,force,eco);
  if(id==21)return garden.Render(frame,land,cursor,dt,force,eco);
  return Lens.Glint(frame,land,cursor,dt,force);
 }
}
