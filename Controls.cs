using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;

static class Palette {
 public static bool Dark{get;private set;}
 public static Color Canvas,Panel,Field,Hover,Line,Muted,Text,Accent,Active,OnAccent,
  ButtonHover,ButtonDown,Alert,Knob,SwitchTrack,SwitchHover,BrandTop,BrandBottom;
 static Palette(){Use(false);}
 public static void Use(bool dark){
  Dark=dark;
  if(dark){
   Canvas=Color.FromArgb(16,22,31);Panel=Color.FromArgb(23,31,43);
   Field=Color.FromArgb(32,43,58);Hover=Color.FromArgb(43,58,76);Line=Color.FromArgb(54,70,89);
   Muted=Color.FromArgb(173,190,209);Text=Color.FromArgb(239,245,250);Accent=Color.FromArgb(101,229,206);
   Active=Color.FromArgb(23,66,69);OnAccent=Color.FromArgb(8,39,41);
   ButtonHover=Color.FromArgb(142,243,221);ButtonDown=Color.FromArgb(57,193,170);
   Alert=Color.FromArgb(255,155,136);Knob=Text;SwitchTrack=Line;SwitchHover=Hover;
   BrandTop=Color.FromArgb(114,246,208);BrandBottom=Color.FromArgb(58,185,207);
  }else{
   Canvas=Color.White;Panel=Color.FromArgb(246,246,253);
   Field=Color.FromArgb(251,251,255);Hover=Color.FromArgb(239,235,254);Line=Color.FromArgb(224,222,240);
   Muted=Color.FromArgb(91,89,120);Text=Color.FromArgb(29,28,53);Accent=Color.FromArgb(102,68,219);
   Active=Color.FromArgb(235,229,255);OnAccent=Color.White;
   ButtonHover=Color.FromArgb(83,50,198);ButtonDown=Color.FromArgb(77,47,181);
   Alert=Color.FromArgb(164,52,32);Knob=Color.White;
   SwitchTrack=Color.FromArgb(142,136,163);SwitchHover=Color.FromArgb(113,105,141);
   BrandTop=Color.FromArgb(143,113,249);BrandBottom=Color.FromArgb(86,54,203);
  }
 }
 [DllImport("gdi32.dll")]static extern IntPtr AddFontMemResourceEx(byte[] data,uint length,IntPtr reserved,ref uint count);
 static readonly System.Drawing.Text.PrivateFontCollection fonts=new System.Drawing.Text.PrivateFontCollection();
 static readonly System.Collections.Generic.List<System.Runtime.InteropServices.GCHandle> pinned=new System.Collections.Generic.List<System.Runtime.InteropServices.GCHandle>();
 static FontFamily family;
 public static FontFamily Typeface(){
  if(family!=null)return family;
  family=new FontFamily("Segoe UI");
  try{
   foreach(string name in new[]{"regular","bold"})using(var s=typeof(Palette).Assembly.GetManifestResourceStream(name))
   using(var reader=new BinaryReader(s)){
    uint n=0;var b=reader.ReadBytes((int)s.Length);
    var handle=GCHandle.Alloc(b,GCHandleType.Pinned);pinned.Add(handle);
    fonts.AddMemoryFont(handle.AddrOfPinnedObject(),b.Length);
    if(AddFontMemResourceEx(b,(uint)b.Length,IntPtr.Zero,ref n)==IntPtr.Zero)return family;
   }
   foreach(var type in fonts.Families)if(type.IsStyleAvailable(FontStyle.Regular)&&type.IsStyleAvailable(FontStyle.Bold)){family=type;break;}
  }catch(Exception){}
  return family;
 }
 public static void Surface(Graphics g,Rectangle r,float u,bool active,bool hot){
  g.SmoothingMode=SmoothingMode.AntiAlias;
  r.Inflate(-2,-2);
  using(var shape=Studio.Round(r,9*u))
  using(var fill=new SolidBrush(hot?Hover:Field))
  using(var pen=new Pen(active?Accent:hot?Muted:Line,active?2*u:u)){
   g.FillPath(fill,shape);g.DrawPath(pen,shape);
  }
 }
 public static void Arrow(Graphics g,float x,float y,float u,int sign,Color color){
  using(var p=new Pen(color,1.8f*u)){
   p.StartCap=p.EndCap=LineCap.Round;
   g.DrawLines(p,new[]{new PointF(x-4*u,y-2*u*sign),new PointF(x,y+2*u*sign),new PointF(x+4*u,y-2*u*sign)});
  }
 }
}

// Use one owner-drawn field for display and a keyboard-navigable popup.
sealed class Choice:Control {
 readonly float u;
 bool over;
 int index=-1;
 public readonly System.Collections.Generic.List<string> Items=new System.Collections.Generic.List<string>();
 public event EventHandler SelectedIndexChanged;
 public int SelectedIndex{
  get{return index;}
  set{
   if(value<0||value>=Items.Count||value==index)return;
   index=value;Text=Items[index];AccessibleDescription=Text;Invalidate();
   if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);
  }
 }
 readonly ContextMenuStrip menu=new ContextMenuStrip();
 sealed class PopupRenderer:ToolStripProfessionalRenderer {
  public PopupRenderer(){RoundedEdges=false;}
  protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Palette.Panel);}
  protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
   using(var p=new Pen(Palette.Line))e.Graphics.DrawRectangle(p,0,0,e.ToolStrip.Width-1,e.ToolStrip.Height-1);
  }
  protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e){
   if(!e.Item.Selected)return;
   using(var fill=new SolidBrush(Palette.Active))
   using(var path=Studio.Round(Rectangle.Inflate(new Rectangle(Point.Empty,e.Item.Size),-2,-1),6))e.Graphics.FillPath(fill,path);
  }
  protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
   e.TextColor=e.Item.Selected?Palette.Accent:e.Item.ForeColor;base.OnRenderItemText(e);
  }
 }
 public Choice(float scale){
  u=scale;DoubleBuffered=true;TabStop=true;AccessibleRole=AccessibleRole.ComboBox;
  Cursor=Cursors.Hand;menu.Renderer=new PopupRenderer();menu.ShowImageMargin=false;
  menu.Closed+=delegate{Invalidate();};
 }
 protected override void Dispose(bool disposing){if(disposing)menu.Dispose();base.Dispose(disposing);}
 protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){over=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
 protected override bool IsInputKey(Keys key){
  return key==Keys.Down||key==Keys.Up||key==Keys.Enter||key==Keys.Home||key==Keys.End||base.IsInputKey(key);
 }
 protected override void OnKeyDown(KeyEventArgs e){
  switch(e.KeyCode){
   case Keys.Up:SelectedIndex--;break;
   case Keys.Down:if(e.Alt)Open();else SelectedIndex++;break;
   case Keys.Home:SelectedIndex=0;break;
   case Keys.End:SelectedIndex=Items.Count-1;break;
   case Keys.Space:case Keys.Enter:case Keys.F4:Open();break;
   default:base.OnKeyDown(e);return;
  }
  e.SuppressKeyPress=true;
 }
 protected override void OnClick(EventArgs e){Focus();Open();base.OnClick(e);}
 internal void CloseMenu(){if(menu.Visible)menu.Close();}
 internal void Open(){
  if(menu.Visible)return;
  while(menu.Items.Count>0)menu.Items[0].Dispose();
  menu.Font=Font;menu.RightToLeft=RightToLeft;menu.Padding=new Padding(4);
  for(int i=0;i<Items.Count;i++){
   int id=i;
   var item=new ToolStripMenuItem(Items[i]){AutoSize=false,Width=Width-7,Height=(int)(34*u),
    ForeColor=index==i?Palette.Accent:Palette.Text,TextAlign=ContentAlignment.MiddleLeft};
   item.Click+=delegate{SelectedIndex=id;};menu.Items.Add(item);
  }
  menu.Show(this,new Point(0,Height));
  if(index>=0)menu.Items[index].Select();
  Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.Clear(Parent==null?Palette.Panel:Parent.BackColor);
  Palette.Surface(g,ClientRectangle,u,Focused||menu.Visible,over);
  var r=ClientRectangle;
  bool rtl=RightToLeft==RightToLeft.Yes;
  int pad=(int)(12*u);r.Inflate(-pad,0);r.Width-=2*pad;if(rtl)r.X+=2*pad;
  var flags=TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix;
  if(rtl)flags|=TextFormatFlags.RightToLeft|TextFormatFlags.Right;
  TextRenderer.DrawText(g,Text,Font,r,Enabled?Palette.Text:Palette.Muted,flags);
  Palette.Arrow(g,rtl?18*u:Width-18*u,Height*.5f,u,menu.Visible?-1:1,Palette.Muted);
 }
}

// Numeric values and 24-hour time fields support Persian, Arabic and ASCII digits.
sealed class EntryBox:UserControl {
 readonly TextBox input;
 readonly int low,high;
 readonly float u;
 readonly bool clock;
 int value;
 public event Action<int> Changed;
 public int Value{get{return value;}set{UpdateNumber(value,false);}}
 public EntryBox(float unit,int min,int max,int initial,bool time=false){
  u=unit;clock=time;low=min;high=max;
  RightToLeft=RightToLeft.No;BackColor=Palette.Panel;DoubleBuffered=true;TabStop=false;
  input=new TextBox{BorderStyle=BorderStyle.None,ForeColor=Palette.Text,BackColor=Palette.Field,
   TextAlign=HorizontalAlignment.Center,RightToLeft=RightToLeft.No,MaxLength=6,Font=new Font("Segoe UI",15*u,FontStyle.Regular,GraphicsUnit.Pixel)};
  Controls.Add(input);
  input.Enter+=delegate{input.SelectAll();Invalidate();};
  input.Leave+=delegate{Commit();Invalidate();};
  input.KeyDown+=Key;
  input.TextChanged+=delegate{int n;input.ForeColor=Parse(input.Text,out n)?Palette.Text:Palette.Alert;};
  Value=initial;
 }
 protected override void OnLayout(LayoutEventArgs e){
  base.OnLayout(e);if(input==null)return;
  input.SetBounds((int)(7*u),(Height-input.PreferredHeight)/2,Math.Max(5,Width-(int)((clock?35:14)*u)),input.PreferredHeight);
  input.AccessibleName=AccessibleName;
 }
 bool Parse(string s,out int n){
  n=0;string normalized="";
  foreach(char c in s.Trim()){
   if(c>='۰'&&c<='۹')normalized+=(char)('0'+c-'۰');
   else if(c>='٠'&&c<='٩')normalized+=(char)('0'+c-'٠');
   else normalized+=c;
  }
  if(clock){
   if(normalized.Length==4&&normalized.IndexOf(':')<0)normalized=normalized.Insert(2,":");
   int hour,minute;var parts=normalized.Split(':');
   if(parts.Length!=2||parts[0].Length>2||parts[1].Length!=2||!Int32.TryParse(parts[0],out hour)||!Int32.TryParse(parts[1],out minute)||hour<0||hour>23||minute<0||minute>59)return false;
   n=hour*60+minute;
  }else if(!Int32.TryParse(normalized,out n))return false;
  return n>=low&&n<=high;
 }
 void UpdateNumber(int n,bool notify){
  n=Math.Max(low,Math.Min(high,n));bool diff=n!=value;value=n;
  string text=clock?(n/60).ToString("00")+":"+(n%60).ToString("00"):n.ToString();
  if(input.Text!=text)input.Text=text;
  if(diff&&notify&&Changed!=null)Changed(n);
 }
 public void Commit(){int n;UpdateNumber(Parse(input.Text,out n)?n:value,true);}
 void Step(int d){
  bool hours=clock&&input.SelectionStart<3;
  Commit();int v=value+d*(hours?60:1);
  UpdateNumber(clock?(v+1440)%1440:v,true);
  if(clock)input.Select(hours?0:3,2);else input.SelectAll();
 }
 void Key(object o,KeyEventArgs e){
  if(e.KeyCode==Keys.Up||e.KeyCode==Keys.Down)Step(e.KeyCode==Keys.Up?1:-1);
  else if(e.KeyCode==Keys.Enter){Commit();input.SelectAll();}
  else if(e.KeyCode==Keys.Escape)UpdateNumber(value,false);
  else return;
  e.SuppressKeyPress=true;
 }
 protected override void OnMouseDown(MouseEventArgs e){
  input.Focus();if(clock&&e.X>Width-27*u)Step(e.Y<Height/2?1:-1);base.OnMouseDown(e);
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);Palette.Surface(e.Graphics,ClientRectangle,u,ContainsFocus,false);
  if(clock)for(int k=-1;k<=1;k+=2)Palette.Arrow(e.Graphics,Width-16*u,Height*.5f+k*6*u,u*.8f,k,Palette.Muted);
 }
}

sealed class SwitchRow:CheckBox {
 readonly float u;
 public SwitchRow(float scale){
  u=scale;DoubleBuffered=true;Cursor=Cursors.Hand;
  SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint,true);
 }
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;
  bool rtl=RightToLeft==RightToLeft.Yes;
  int pad=(int)(58*u);
  var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix;
  if(rtl)flags|=TextFormatFlags.RightToLeft|TextFormatFlags.Right;
  TextRenderer.DrawText(g,Text,Font,new Rectangle(rtl?pad:0,0,Width-pad,Height),Enabled?Palette.Text:Palette.Muted,flags);
  float x=rtl?3*u:Width-46*u,y=Height/2f-11*u;
  using(var path=Studio.Round(new RectangleF(x,y,42*u,22*u),11*u))
  using(var brush=new SolidBrush(Checked?Palette.Accent:Palette.SwitchTrack))g.FillPath(brush,path);
  using(var knob=new SolidBrush(Checked?Palette.OnAccent:Palette.Knob))g.FillEllipse(knob,x+(Checked?23:3)*u,y+3*u,16*u,16*u);
  if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Palette.Accent,Palette.Panel);
 }
}
sealed class ExportMeter:Control {
 int value;
 public int Value {get{return value;}set{this.value=value;Invalidate();}}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var path=Studio.Round(ClientRectangle,Height/2))using(var b=new SolidBrush(Palette.Line)){
   g.FillPath(b,path);g.SetClip(path);b.Color=Palette.Accent;g.FillRectangle(b,0,0,Width*value/100,Height);
  }
 }
}
