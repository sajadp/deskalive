using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Diagnostics;

sealed partial class Lagoon {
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
  protected override void OnMouseWheel(MouseEventArgs e){wheel=e.Delta;base.OnMouseWheel(e);}
  protected override void OnMouseLeave(EventArgs e){buttons=0;base.OnMouseLeave(e);}
  public void Advance(float dt){
   Point p=PointToClient(Cursor.Position);Inside=ClientRectangle.Contains(p);
   if(!Inside)p=new Point(Width/2,(int)(Height*.49f+45*Zoom));
   if(Bones&&!Inside&&!TypeDemo)p.X+=(int)(Width*.28f*Math.Sin(Pose.Time*1.8f));
   Pose.Step(p,ClientRectangle,Zoom,dt,buttons|taps,wheel,TypeDemo&&!Inside);wheel=taps=0;Pointer=p;Invalidate();
  }
  protected override void OnPaint(PaintEventArgs e){
   var g=e.Graphics;g.Clear(Palette.Canvas);
   using(var shape=Studio.Round(ClientRectangle,18*Unit))
   using(var fill=new LinearGradientBrush(ClientRectangle,Palette.Dark?Color.FromArgb(30,40,60):Color.FromArgb(234,229,255),
    Palette.Dark?Color.FromArgb(26,64,69):Color.FromArgb(217,243,243),22)){
    g.FillPath(fill,shape);
   }
   int d=Math.Max(8,(int)(22*Unit));
   using(var dot=new SolidBrush(Color.FromArgb(32,Palette.Accent)))
    for(int y=d;y<Height-4;y+=d)for(int x=d;x<Width-4;x+=d)g.FillRectangle(dot,x,y,1.35f*Unit,1.35f*Unit);
   Painter.Draw(g,Pose,Kind,Pose.X,Pose.Y,Zoom,Effects,Bones);
   if(!Inside)Symbols.Draw(g,Mark.Pointer,Pointer.X,Pointer.Y,21*Unit,Palette.Accent);
  }
 }
 sealed class CursorPicker:Form{
  readonly Lagoon owner;
  readonly CursorArt painter=new CursorArt();
  readonly PlayArea arena=new PlayArea();
  readonly PetTile[] animals=new PetTile[7];
  readonly Chip power=new Chip{Toggle=true},fx=new Chip{Toggle=true};
  readonly Dial scale=new Dial{Minimum=65,Maximum=145};
  readonly Label percent=new Label(),statusLine=new Label();
  readonly Timer tick=new Timer();
  readonly Stopwatch elapsed=Stopwatch.StartNew();
  long previous;
  public int Species{get;private set;}
  public bool Effects{get{return fx.Selected;}}
  public bool On{get{return power.Selected;}}
  public int SizePercent{get{return scale.Value;}}
  int D(int n){return owner.U(n);}
  string L(string a,string b){return owner.T(a,b);}
  void Put(Control c,int x,int y,int w,int h,string text,int size=14,bool bold=false){
   c.SetBounds(D(owner.fa?720-x-w:x),D(y),D(w),D(h));
   c.BackColor=Palette.Canvas;c.ForeColor=Palette.Text;c.Font=owner.Face(size,bold);
   c.RightToLeft=owner.fa?RightToLeft.Yes:RightToLeft.No;c.Text=c.AccessibleName=text;
   if(c is Label)((Label)c).TextAlign=ContentAlignment.MiddleLeft;
   if(c is Chip)((Chip)c).Unit=owner.unit;
   Controls.Add(c);
  }
  public CursorPicker(Lagoon host){
   owner=host;Text=L("همراه ماوس","Cursor pets");Icon=host.Icon;ShowInTaskbar=false;
   AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterParent;
   FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
   BackColor=Palette.Canvas;ClientSize=new Size(D(720),D(540));
   Put(new Label(),26,12,430,35,Text,21,true);
   Put(new Label{ },26,49,560,26,L("با والپیپر خاموش هم کنارت می‌مونه.","Works even when your wallpaper is off."),14);
   Put(power,640,18,54,42,Text);
   Put(statusLine,550,18,84,42,"",14,true);
   statusLine.TextAlign=ContentAlignment.MiddleCenter;
   power.Selected=host.book.CursorBuddy;
   power.Click+=delegate{power.Selected=!power.Selected;UpdatePicker();};
   var names=host.fa?new[]{"پیشی","سگ","هشت‌پا","خرگوش","مرغ","اردک","گوسفند"}:
    new[]{"Cat","Dog","Octopus","Rabbit","Hen","Duck","Sheep"};
   for(int i=0;i<7;i++){
    int k=i;var item=animals[i]=new PetTile{Painter=painter,Kind=i,ScaleUnit=host.unit};
    Put(item,26+96*i,86,92,98,names[i],14,true);
    item.Click+=delegate{SelectAnimal(k);};
   }
   arena.Painter=painter;arena.Unit=host.unit;
   Put(arena,26,197,668,169,L("پیش‌نمایش تعاملی","Interactive preview"));
   var hint=new Label();
   Put(hint,26,370,399,34,L("ماوس رو حرکت بده، کلیک کن یا اسکرول کن.","Move, click, scroll or gently wiggle the pointer."),13);
   var bones=new Chip();var type=new Chip();
   Put(bones,430,370,128,34,L("نمای اسکلت","Show bones"),13,true);
   Put(type,564,370,130,34,L("آزمایش تایپ","Try typing"),13,true);
   bones.Click+=delegate{arena.Bones=bones.Selected=!arena.Bones;bones.Invalidate();};
   type.Click+=delegate{arena.TypeDemo=type.Selected=!arena.TypeDemo;type.Invalidate();};
   hint.ForeColor=Palette.Muted;hint.TextAlign=ContentAlignment.MiddleCenter;
   Put(new Label(),26,409,75,42,L("اندازه","Size"),15,true);
   Put(scale,102,409,218,42,L("اندازهٔ همراه","Pet size"));scale.RightToLeft=RightToLeft.No;
   Put(percent,330,409,70,42,"");percent.RightToLeft=RightToLeft.No;
   percent.TextAlign=ContentAlignment.MiddleCenter;
   Put(new Label(),485,409,150,42,L("قلب و ستاره","Hearts and stars"),14,true);
   Put(fx,640,409,54,42,L("جلوه‌ها","Effects"));
   fx.Selected=host.book.CursorEffects;fx.Click+=delegate{fx.Selected=!fx.Selected;UpdatePicker();};
   scale.Value=host.book.CursorSize;scale.Changed=UpdatePicker;
   var apply=new Chip{Primary=true,DialogResult=DialogResult.OK,Glyph=Mark.Check};
   var cancel=new Chip{Quiet=true,DialogResult=DialogResult.Cancel};
   Put(apply,515,470,180,48,L("ذخیره","Save"),15,true);
   Put(cancel,400,470,108,48,L("انصراف","Cancel"));
   AcceptButton=apply;CancelButton=cancel;
   SelectAnimal(host.book.CursorSpecies);
   tick.Tick+=delegate{
    long now=elapsed.ElapsedMilliseconds;
    if(host.locked||host.sleep||host.saver||host.loadGuard.Critical){tick.Interval=300;previous=now;return;}
    arena.Advance((now-previous)*.001f);previous=now;
    int delay=host.Throttle?33:arena.Inside||arena.Bones||arena.TypeDemo?15:arena.Pose.Sleeping?180:33;
    if(tick.Interval!=delay)tick.Interval=delay;
   };
   Shown+=delegate{arena.Advance(.02f);tick.Interval=30;tick.Start();};
  }
  internal void SelectAnimal(int choice){
   Species=choice;
   for(int i=0;i<7;i++){animals[i].Chosen=i==choice;animals[i].Invalidate();}
   arena.Kind=choice;arena.Pose=new CursorMotion();UpdatePicker();
  }
  void UpdatePicker(){
   arena.Zoom=owner.unit*SizePercent*.01f;arena.Effects=Effects;
   percent.Text=SizePercent+"%";
   statusLine.Text=On?L("روشن","On"):L("خاموش","Off");
   statusLine.ForeColor=On?Palette.Accent:Palette.Muted;
   power.AccessibleName=Text+" "+statusLine.Text;
   power.Invalidate();fx.Invalidate();arena.Invalidate();
  }
  protected override void Dispose(bool disposing){
   if(disposing){tick.Dispose();painter.Dispose();}
   base.Dispose(disposing);
  }
 }
}
