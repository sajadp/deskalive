using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;

sealed partial class Lagoon {
 // Cached illustration on the home page. No animation timer is needed here.
 sealed class CompanionCard:Chip {
  public int Pet;
  public string Detail;
  int featured=-1;
  Bitmap figures;
  void PaintPets(Graphics target,bool rtl){
   int w=(int)(148*Unit);
   if(figures==null||figures.Width!=w||featured!=Pet){
    if(figures!=null)figures.Dispose();
    figures=new Bitmap(w,Height);featured=Pet;
    using(var art=new CursorArt())using(var canvas=Graphics.FromImage(figures)){
     var pose=new CursorMotion();
     pose.Step(new Point(145,140),new Rectangle(0,0,300,250),1,.02f,0,0);
     art.Draw(canvas,pose,Pet==2?1:2,31*Unit,53*Unit,.74f*Unit,false);
     art.Draw(canvas,pose,Pet==5?3:5,115*Unit,49*Unit,.84f*Unit,false);
     art.Draw(canvas,pose,Pet,73*Unit,47*Unit,1.02f*Unit,false);
    }
   }
   target.DrawImageUnscaled(figures,rtl?(int)(6*Unit):Width-w-(int)(6*Unit),0);
  }
  protected override void Dispose(bool disposing){
   if(disposing&&figures!=null)figures.Dispose();
   base.Dispose(disposing);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
   bool rtl=RightToLeft==RightToLeft.Yes,hover=ClientRectangle.Contains(PointToClient(Cursor.Position));
   var r=Rectangle.Inflate(ClientRectangle,-2,-2);
   using(var path=Studio.Round(r,17*Unit))
   using(var fill=new LinearGradientBrush(r,Palette.Dark?Color.FromArgb(33,74,86):Color.FromArgb(92,59,204),
    Palette.Dark?Color.FromArgb(42,50,91):Color.FromArgb(137,99,234),rtl?190:10)){
    g.FillPath(fill,path);
    var save=g.Save();g.SetClip(path);
    float mid=rtl?76*Unit:Width-76*Unit;
    using(var halo=new SolidBrush(Color.FromArgb(24,Color.White))){
     g.FillEllipse(halo,mid-86*Unit,10*Unit,172*Unit,155*Unit);
     g.FillEllipse(halo,mid-67*Unit,30*Unit,134*Unit,135*Unit);
     if(hover)g.FillPath(halo,path);
    }
    using(var pen=new Pen(Color.FromArgb(165,Color.White),1.4f*Unit)){
     for(int i=0;i<2;i++){
      float px=mid+(i==0?-42:48)*Unit,py=(i==0?16:23)*Unit;
      g.DrawLine(pen,px,py-4*Unit,px,py+4*Unit);g.DrawLine(pen,px-4*Unit,py,px+4*Unit,py);
     }
    }
    PaintPets(g,rtl);g.Restore(save);
    if(ShowFocusCues&&Focused)using(var pen=new Pen(Palette.Text,2*Unit))g.DrawPath(pen,path);
   }
   int x=rtl?(int)(153*Unit):(int)(20*Unit),width=(int)(182*Unit);
   var flags=TextFormatFlags.NoPadding|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|
    (rtl?TextFormatFlags.RightToLeft|TextFormatFlags.Right:TextFormatFlags.Left);
   TextRenderer.DrawText(g,Text,Font,new Rectangle(x,(int)(12*Unit),width,(int)(36*Unit)),Color.White,flags);
   using(var f=new Font(Font.FontFamily,13.5f*Unit,FontStyle.Regular,GraphicsUnit.Pixel)){
    var size=TextRenderer.MeasureText(g,Detail,f,new Size(width,Height),flags);
    TextRenderer.DrawText(g,Detail,f,new Rectangle(x,(int)(47*Unit),width,(int)(28*Unit)),Color.White,flags);
    var state=g.Save();
    g.TranslateTransform(rtl?x+width-size.Width-12*Unit:x+size.Width+12*Unit,61*Unit);
    g.RotateTransform(rtl?90:-90);Palette.Arrow(g,0,0,Unit,1,Color.White);g.Restore(state);
   }
  }
 }
 sealed class PetTile:Button {
  public int Kind;public bool Chosen;public float ScaleUnit;
  public CursorArt Painter;
  readonly CursorMotion pose=new CursorMotion();
  public PetTile(){
   FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;DoubleBuffered=true;
   pose.Step(new Point(100,120),new Rectangle(0,0,200,200),1,.02f,0,0);
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(Palette.Canvas);
   Palette.Surface(g,ClientRectangle,ScaleUnit,Chosen||Focused,ClientRectangle.Contains(PointToClient(Cursor.Position)));
   if(Chosen){
    using(var shape=Studio.Round(new RectangleF(3,3,Width-6,Height-6),9*ScaleUnit))
    using(var fill=new SolidBrush(Palette.Active))g.FillPath(fill,shape);
   }
   Painter.Draw(g,pose,Kind,Width/2f,Height*.39f,.79f*ScaleUnit,false);
   TextRenderer.DrawText(g,Text,Font,new Rectangle(1,(int)(Height*.68f),Width-2,(int)(Height*.26f)),
    Chosen?Palette.Accent:Palette.Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
   if(Chosen)Symbols.Draw(g,Mark.Check,Width-13*ScaleUnit,13*ScaleUnit,13*ScaleUnit,Palette.Accent);
  }
  protected override void OnMouseEnter(EventArgs e){Invalidate();base.OnMouseEnter(e);}
  protected override void OnMouseLeave(EventArgs e){Invalidate();base.OnMouseLeave(e);}
 }
 sealed class PlayArea:Control {
  public CursorMotion Pose=new CursorMotion();
  public CursorArt Painter;
  public float Zoom,Unit;
  public int Kind;
  public bool Effects,Bones,TypeDemo;
  public Point Pointer;
  public bool Inside;
  int wheel,buttons,taps;
  public PlayArea(){DoubleBuffered=true;TabStop=true;AccessibleRole=AccessibleRole.Graphic;}
  protected override void OnMouseDown(MouseEventArgs e){
   Focus();buttons|=e.Button==MouseButtons.Left?1:e.Button==MouseButtons.Right?2:4;taps|=buttons;
   base.OnMouseDown(e);
  }
  protected override void OnMouseUp(MouseEventArgs e){buttons=0;base.OnMouseUp(e);}
  protected override void OnMouseWheel(MouseEventArgs e){wheel=CursorMotion.WheelInput(wheel,e.Delta);base.OnMouseWheel(e);}
  protected override void OnMouseLeave(EventArgs e){buttons=0;base.OnMouseLeave(e);}
  public void Advance(float dt){
   Point p=PointToClient(Cursor.Position);Inside=ClientRectangle.Contains(p);
   if(!Inside){
    p=new Point(Width/2,(int)(Height*.46f+55*Zoom));
    if(!TypeDemo){
     float t=Pose.Time%8.6f;
     // Demonstrate a swat, a held pull, a drop and a wheel reversal.
     float start=Math.Min(1,t/2.85f),back=Math.Min(1,Math.Max(0,(t-3.8f)/1.3f));
     float home=Math.Min(1,Math.Max(0,(t-6.05f)/1.7f));
     p.X+=(int)(Width*(.32f*(start-2*back+home)));
     if(t>=3.09f&&t<3.19f||t>=3.67f&&t<5.14f)taps|=1;
     if(t>=5.43f&&t<5.99f){
      int tick=(int)((t-5.43f)*10);
      if(t-dt<5.43f+tick*.1f)wheel=tick<3?1:-1;
     }
    }
   }
   Pose.Bird=Kind==4||Kind==5;
   Pose.Step(p,ClientRectangle,Zoom,dt,buttons|taps,wheel,TypeDemo&&!Inside);wheel=taps=0;Pointer=p;Invalidate();
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(Palette.Canvas);
   using(var shape=Studio.Round(ClientRectangle,18*Unit))
   using(var fill=new LinearGradientBrush(ClientRectangle,Palette.Dark?Color.FromArgb(32,39,62):Color.FromArgb(229,223,255),
    Palette.Dark?Color.FromArgb(28,68,74):Color.FromArgb(216,239,252),22)){
    g.FillPath(fill,shape);
    var state=g.Save();g.SetClip(shape);
    using(var wash=new SolidBrush(Color.FromArgb(Palette.Dark?13:65,Color.White))){
     g.FillEllipse(wash,-Width*.28f,Height*.68f,Width*1.14f,Height*1.6f);
     g.FillEllipse(wash,Width*.37f,Height*.78f,Width*.84f,Height);
    }
    g.Restore(state);
   }
   int d=Math.Max(8,(int)(22*Unit));
   using(var dot=new SolidBrush(Color.FromArgb(32,Palette.Accent)))
    for(int y=d;y<Height*.69f;y+=d)for(int x=d;x<Width-4;x+=d)g.FillRectangle(dot,x,y,1.35f*Unit,1.35f*Unit);
   Painter.Draw(g,Pose,Kind,Pose.X,Pose.Y,Zoom,Effects,Bones);
   if(!Inside&&!TypeDemo)Symbols.Draw(g,Mark.Pointer,Pointer.X,Pointer.Y,21*Unit,Palette.Accent);
  }
 }
 sealed class CursorPicker:Form{
  readonly Lagoon owner;
  readonly CursorArt painter=new CursorArt();
  readonly PlayArea arena=new PlayArea();
  readonly PetTile[] animals=new PetTile[PetRig.Count];
  readonly Chip apply=new Chip{Primary=true,DialogResult=DialogResult.OK,Glyph=Mark.Check};
  readonly Chip power=new Chip{Toggle=true},fx=new Chip{Toggle=true};
  readonly Dial scale=new Dial{Minimum=65,Maximum=145};
  readonly Label percent=new Label(),statusLine=new Label();
  readonly Timer tick=new Timer();
  readonly Stopwatch elapsed=Stopwatch.StartNew();
  long previous;
  readonly Label hint=new Label();
  public int Species{get;private set;}
  public bool Effects{get{return fx.Selected;}}
  public bool On{get{return power.Selected;}}
  public int SizePercent{get{return scale.Value;}}
  int D(int n){return owner.U(n);}
  string L(string a,string b){return owner.T(a,b);}
  void Put(Control c,int x,int y,int w,int h,string text,int size=14,bool bold=false){
   c.SetBounds(D(owner.fa?824-x-w:x),D(y),D(w),D(h));
   c.BackColor=Palette.Canvas;c.ForeColor=Palette.Text;c.Font=owner.Face(size,bold);
   c.RightToLeft=owner.fa?RightToLeft.Yes:RightToLeft.No;c.Text=c.AccessibleName=text;
   if(c is Label)((Label)c).TextAlign=ContentAlignment.MiddleLeft;
   if(c is Chip)((Chip)c).Unit=owner.unit;
   Controls.Add(c);
  }
  public CursorPicker(Lagoon host){
   owner=host;Text=L("همراه ماوس","Cursor pets");Icon=host.Icon;ShowInTaskbar=false;
   AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterParent;
   FormBorderStyle=FormBorderStyle.None;MaximizeBox=MinimizeBox=false;
   BackColor=Palette.Canvas;ClientSize=new Size(D(824),D(636));DoubleBuffered=true;
   using(var p=Studio.Round(ClientRectangle,D(21)))Region=new Region(p);
   var name=new Label{Cursor=Cursors.SizeAll};
   Put(name,30,15,430,39,Text,23,true);
   MouseEventHandler move=delegate(object s,MouseEventArgs e){
    if(e.Button==MouseButtons.Left&&e.Y<D(82)){
     ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);
    }
   };
   name.MouseDown+=move;MouseDown+=move;
   Put(new Label(),30,55,512,25,L("برای نمایش کنار نشانگر، کلید بالا رو روشن کن و ذخیره کن.","Turn on the switch above and save to show your pet across apps."),14);
   var dismiss=new Chip{Quiet=true,IconOnly=true,Glyph=Mark.Close,DialogResult=DialogResult.Cancel};
   Put(dismiss,754,22,44,44,L("بستن","Close"));
   Put(power,680,22,54,44,Text);
   Put(statusLine,584,22,90,44,"",14,true);
   statusLine.TextAlign=ContentAlignment.MiddleCenter;
   power.Selected=host.book.CursorBuddy;
   power.Click+=delegate{power.Selected=!power.Selected;UpdatePicker();};
   var names=host.fa?new[]{"پیشی","سگ","هشت‌پا","خرگوش","مرغ","اردک","گوسفند","روباه"}:
    new[]{"Cat","Dog","Octopus","Rabbit","Hen","Duck","Sheep","Fox"};
   for(int i=0;i<animals.Length;i++){
    int k=i;var item=animals[i]=new PetTile{Painter=painter,Kind=i,ScaleUnit=host.unit};
    Put(item,28+97*i,94,89,108,names[i],14,true);
    item.Click+=delegate{SelectAnimal(k);};
   }
   arena.Painter=painter;arena.Unit=host.unit;
   Put(arena,28,218,768,222,L("پیش‌نمایش تعاملی","Interactive preview"));
   Put(hint,28,447,466,39,"",13);
   var bones=new Chip();var type=new Chip();
   Put(bones,506,447,139,39,L("نمای اسکلت","Show bones"),13,true);
   Put(type,653,447,143,39,L("آزمایش تایپ","Try typing"),13,true);
   bones.Click+=delegate{arena.Bones=bones.Selected=!arena.Bones;bones.Invalidate();};
   type.Click+=delegate{arena.TypeDemo=type.Selected=!arena.TypeDemo;type.Invalidate();};
   hint.ForeColor=Palette.Muted;hint.TextAlign=ContentAlignment.MiddleCenter;
   Put(new Label(),30,500,76,43,L("اندازه","Size"),15,true);
   Put(scale,112,500,248,43,L("اندازهٔ همراه","Pet size"));scale.RightToLeft=RightToLeft.No;
   Put(percent,370,500,70,43,"");percent.RightToLeft=RightToLeft.No;
   percent.TextAlign=ContentAlignment.MiddleCenter;
   Put(new Label(),559,500,170,43,L("قلب و ستاره","Hearts and stars"),14,true);
   Put(fx,740,500,54,43,L("جلوه‌ها","Effects"));
   fx.Selected=host.book.CursorEffects;fx.Click+=delegate{fx.Selected=!fx.Selected;UpdatePicker();};
   scale.Value=host.book.CursorSize;scale.Changed=UpdatePicker;

   var cancel=new Chip{Quiet=true,DialogResult=DialogResult.Cancel};
   Put(apply,572,571,225,48,L("ذخیره","Save"),15,true);
   Put(cancel,452,571,110,48,L("انصراف","Cancel"));
   AcceptButton=apply;CancelButton=cancel;
   SelectAnimal(host.book.CursorSpecies);
   tick.Tick+=delegate{
    long now=elapsed.ElapsedMilliseconds;
    if(host.locked||host.sleep||host.saver||host.loadGuard.Critical){tick.Interval=300;previous=now;return;}
    arena.Advance((now-previous)*.001f);previous=now;
    int delay=host.Throttle?32:arena.Pose.Animating?15:32;
    if(tick.Interval!=delay)tick.Interval=delay;
   };
   Shown+=delegate{arena.Advance(.02f);tick.Interval=30;tick.Start();};
  }
  internal void SelectAnimal(int choice){
   Species=choice;
   for(int i=0;i<animals.Length;i++){animals[i].Chosen=i==choice;animals[i].Invalidate();}
   arena.Kind=choice;arena.Pose=new CursorMotion();UpdatePicker();
  }
  void UpdatePicker(){
   arena.Zoom=owner.unit*SizePercent*.01f;arena.Effects=Effects;
   hint.Text=hint.AccessibleName=Species==4||Species==5?
    L("کلیک چپ با نوک، راست‌کلیک با بال. ماوس رو تند ببر تا پر بزنه.","Left to peck or drag, right for a wing tap. Move fast to flap."):
    Effects?L("ماوس رو تند دایره‌وار بچرخون یا برای قلب دوبار کلیک کن.","Circle quickly for a tumble. Double-click for hearts."):
    L("کلیک کن، بکش، اسکرول کن یا ماوس رو تند دایره‌وار بچرخون.","Click, drag, scroll or trace a quick circle.");
   percent.Text=SizePercent+"%";
   statusLine.Text=On?L("روشن","On"):L("خاموش","Off");
   statusLine.ForeColor=On?Palette.Accent:Palette.Muted;
   apply.Text=apply.AccessibleName=On?L("ذخیره و فعال‌سازی","Save and enable"):
    owner.book.CursorBuddy?L("خاموش کردن همراه","Turn off pet"):L("ذخیرهٔ انتخاب","Save selection");
   power.AccessibleName=Text+" "+statusLine.Text;
   power.Invalidate();fx.Invalidate();arena.Invalidate();
  }
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);
   var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
   using(var pen=new Pen(Palette.Line,owner.unit)){
    g.DrawLine(pen,D(28),D(556),D(796),D(556));
    using(var p=Studio.Round(Rectangle.Inflate(ClientRectangle,-1,-1),D(21)))g.DrawPath(pen,p);
   }
  }
  protected override void Dispose(bool disposing){
   if(disposing){tick.Dispose();painter.Dispose();}
   base.Dispose(disposing);
  }
 }
}
