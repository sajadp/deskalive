using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
class Chip:Button{
 public static Color Accent{get{return Palette.Accent;}}
 public static Color Ink{get{return Palette.Text;}}
 public int Tile=-1;
 public bool Selected,Primary,Quiet,IconOnly,Toggle;
 public Mark Glyph=Mark.None;
 public float Unit=1;
 public Bitmap Catalog;
 bool hot,down;
 public Chip(){
  FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;UseVisualStyleBackColor=false;
  SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
 }
 protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hot=down=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=true;Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  float u=Unit;int pad=Math.Max(1,(int)Math.Ceiling(u*1.6f));
  var r=new Rectangle(pad,pad,Width-pad*2,Height-pad*2);
  Color fill=Primary?(hot?Palette.ButtonHover:Accent):Selected?Palette.Active:hot?Palette.Hover:Palette.Field;
  if(down)fill=Primary?Palette.ButtonDown:Palette.Active;
  Color tone=!Enabled?Palette.Muted:Primary?Palette.OnAccent:Selected?Accent:Quiet&&!hot?Palette.Muted:Ink;
  bool rtl=RightToLeft==RightToLeft.Yes;
  var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis;
  if(rtl)flags|=TextFormatFlags.RightToLeft;
  if(Toggle){
   var track=new RectangleF(Width/2-21*u,Height/2-12*u,42*u,24*u);
   using(var t=Studio.Round(track,12*u))using(var b=new SolidBrush(Selected?Accent:hot?Palette.SwitchHover:Palette.SwitchTrack))g.FillPath(b,t);
   using(var knob=new SolidBrush(Selected?Palette.OnAccent:Palette.Knob))g.FillEllipse(knob,Width/2+(Selected?0:-18*u),Height/2-9*u,18*u,18*u);
  }else if(Tile>=0){
   var state=g.Save();
   using(var path=Studio.Round(r,14*u)){
    // Fill the rounded shape directly. No rectangular clip or repeated gradient seam.
    float zoom=Math.Max(r.Width/278f,r.Height/156f);
    using(var picture=new TextureBrush(Catalog)){
     picture.TranslateTransform(r.X+r.Width*.5f,r.Y+r.Height*.5f);
     picture.ScaleTransform(zoom,zoom);
     picture.TranslateTransform(-(Tile%2*280+140),-(Tile/2*158+79));
     g.FillPath(picture,path);
    }
    using(var shade=new LinearGradientBrush(new Point(0,-2),new Point(0,Height+2),Color.Transparent,Color.Black)){
     shade.InterpolationColors=new ColorBlend{
      Positions=new[]{0f,.32f,.64f,1f},
      Colors=new[]{Color.FromArgb(0,7,10,26),Color.FromArgb(0,7,10,26),Color.FromArgb(90,7,10,26),Color.FromArgb(224,7,10,26)}};
     g.FillPath(shade,path);
    }
    if(hot)using(var b=new SolidBrush(Color.FromArgb(22,255,255,255)))g.FillPath(b,path);
    g.Restore(state);
    using(var edge=new Pen(Selected?Accent:Color.FromArgb(hot?170:36,255,255,255),u*(Selected?2.5f:1)))g.DrawPath(edge,path);
   }
   if(Selected){
    float x=rtl?19*u:Width-19*u;
    using(var b=new SolidBrush(Accent))g.FillEllipse(b,x-10*u,9*u,20*u,20*u);
    Symbols.Draw(g,Mark.Check,x,19*u,15*u,Palette.OnAccent);
   }
   TextRenderer.DrawText(g,Text,Font,new Rectangle((int)(13*u),Height-(int)(36*u),Width-(int)(26*u),(int)(29*u)),Color.White,flags|(rtl?TextFormatFlags.Right:TextFormatFlags.Left));
  }else{
   if(!Quiet||hot||Selected||down)using(var path=Studio.Round(r,10*u))using(var b=new SolidBrush(fill)){
    g.FillPath(b,path);
    if(!Primary&&!Quiet)using(var pen=new Pen(Selected?Color.FromArgb(180,Accent):hot?Palette.Muted:Palette.Line,u))g.DrawPath(pen,path);
   }
   int reserve=Glyph==Mark.None?0:(int)(25*u);
   if(Glyph!=Mark.None){
    float word=IconOnly?0:Math.Min(Width-reserve,TextRenderer.MeasureText(g,Text,Font,new Size(3000,1000),TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width)+7*u;
    Symbols.Draw(g,Glyph,(Width+(rtl?word:-word))*.5f,Height*.5f,(IconOnly?21:18)*u,tone);
   }
   if(!IconOnly)TextRenderer.DrawText(g,Text,Font,new Rectangle(rtl?0:reserve,0,Width-reserve,Height),tone,flags|TextFormatFlags.HorizontalCenter);
  }
  if(Focused&&ShowFocusCues)using(var p=new Pen(Primary?Palette.OnAccent:Accent,2*u))using(var edge=Studio.Round(Rectangle.Inflate(r,-3,-3),9*u))g.DrawPath(p,edge);
 }
}
class Dial:Control{
 public int Minimum=0,Maximum=100,Value=50;
 public Action Changed;
 public Dial(){DoubleBuffered=true;Cursor=Cursors.Hand;TabStop=true;AccessibleRole=AccessibleRole.Slider;}
 void Set(int n){n=Math.Min(Maximum,Math.Max(Minimum,n));if(n==Value)return;Value=n;Invalidate();if(Changed!=null)Changed();}
 void Slide(int x){Set(Minimum+(int)Math.Round((x-10)*(Maximum-Minimum)/(float)(Width-20)));}
 protected override void OnMouseDown(MouseEventArgs e){Focus();Capture=true;Slide(e.X);}
 protected override void OnMouseMove(MouseEventArgs e){if(Capture&&e.Button==MouseButtons.Left)Slide(e.X);}
 protected override void OnMouseUp(MouseEventArgs e){Capture=false;}
 protected override bool IsInputKey(Keys k){return k==Keys.Left||k==Keys.Right||base.IsInputKey(k);}
 protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)Set(Value+(e.KeyCode==Keys.Left?-1:1));}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-1,-1),Palette.Accent,BackColor);
  int y=Height/2,x=10+(Width-20)*(Value-Minimum)/(Maximum-Minimum);
  using(var p=new Pen(Palette.Line,Math.Max(3,Height*.102f))){
   p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,10,y,Width-10,y);p.Color=Enabled?Chip.Accent:Palette.Muted;g.DrawLine(p,10,y,x,y);
   float radius=Math.Max(6,Height*.165f);
   using(var knob=new SolidBrush(Focused||Capture||!Palette.Dark?Palette.Accent:Palette.Text))g.FillEllipse(knob,x-radius,y-radius,2*radius,2*radius);
  }
 }
}
sealed partial class Lagoon{
 Color Paper{get{return Palette.Canvas;}}
 Color Muted{get{return Palette.Muted;}}
 readonly Chip appearance=new Chip(),petToggle=new Chip{Toggle=true},exportQuick=new Chip();
 readonly Label petText=new Label();
 void PetLabel(){
  petText.Text=T("پیشی سیاه","Black kitten");
  petToggle.Selected=book!=null&&book.Companion;
  petToggle.Text=petToggle.Selected?T("روشن","On"):T("خاموش","Off");
  petToggle.AccessibleName=petText.Text+" "+petToggle.Text;
  string hint=T("پیشی روی لبهٔ پنجره‌ها بازی می‌کند. ماوس را کنارش نگه دار تا قلب بفرستد.","Activate a wallpaper. Hover near the kitten on a ledge or the taskbar for hearts.");
  hints.SetToolTip(petText,hint);hints.SetToolTip(petToggle,hint);petToggle.Invalidate();
 }
 void TogglePet(){
  if(book==null)return;
  book.Companion=!book.Companion;SaveBook();PetLabel();
  if(book.Companion)AnimatePet(clock.ElapsedMilliseconds);else StopPet();
  if(book.Companion&&!active&&Visible&&!testMode)
   hints.Show(T("برای دیدن پیشی، والپیپر را فعال کن.","Activate a wallpaper to see the kitten."),petToggle,0,petToggle.Height,2400);
 }
 void ApplyAppearance(){
  Palette.Use(book.DarkMode);
  SuspendLayout();
  BackColor=Paper;ForeColor=Chip.Ink;
  foreach(Control c in Controls){
   if(c==art)continue;
   c.BackColor=(settingsPanel.Contains(c)||c==library||c==workshop||c==exportQuick||c is Chip&&((Chip)c).Tile>=0)?Palette.Panel:Paper;
   c.ForeColor=Chip.Ink;
  }
  tip.ForeColor=resources.ForeColor=releaseInfo.ForeColor=Muted;
  tag.ForeColor=Chip.Accent;
  ResumeLayout(false);Invalidate(true);
 }
 void ToggleAppearance(){
  book.DarkMode=!book.DarkMode;ApplyAppearance();Labels();SaveBook();
 }
 readonly Chip[] pals=new Chip[4];
 Chip[] tiles=new Chip[Worlds.Ids.Length];
 Chip autostart=new Chip(),checkBtn=new Chip(),credit=new Chip();
 Label startupText=new Label(),releaseInfo=new Label(),version=new Label(),bendText=new Label(),curveText=new Label();
 Dial bend=new Dial{Value=68},curve=new Dial{Minimum=5,Maximum=44,Value=27};
 Chip boy=new Chip(),girl=new Chip(),choose=new Chip(),windows=new Chip(),min=new Chip(),close=new Chip();
 Label library=new Label(),option=new Label(),blurText=new Label(),tintText=new Label(),tag=new Label(),modeTitle=new Label();
 Label glassGap=new Label();
 Dial gap=new Dial{Minimum=0,Maximum=34,Value=13};
 Dial blur=new Dial{Minimum=1,Maximum=34,Value=7},tint=new Dial{Minimum=0,Maximum=160,Value=38};
 Bitmap catalog;
 FontFamily family;
 string photo;
 int current=0;
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 Font Face(float px,bool bold=false){return new Font(family,unit*px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
 void Place(Control c,int x,int y,int w,int h){
  c.Bounds=new Rectangle(U(x),U(y),U(w),U(h));c.BackColor=x>730&&y>64?Palette.Panel:Paper;c.ForeColor=Chip.Ink;
  if(c is Label)((Label)c).TextAlign=ContentAlignment.MiddleRight;
  if(c is Chip)((Chip)c).Unit=unit;
  c.TabIndex=Controls.Count;
  Controls.Add(c);
 }
 readonly ToolTip hints=new ToolTip{InitialDelay=380,ReshowDelay=120,AutoPopDelay=6500};
 readonly Chip gear=new Chip(),play=new Chip(),sample=new Chip(),plowBtn=new Chip(),clearSnow=new Chip(),toss=new Chip();
 readonly Label density=new Label();
 readonly Dial snowAmount=new Dial{Minimum=5,Maximum=100,Value=60};
 readonly Dial wind=new Dial{Minimum=-100,Maximum=100,Value=-14};
 readonly Label windLabel=new Label();
 void NameButton(Chip b,string label,Mark glyph,bool icon=false){
  b.Glyph=glyph;b.IconOnly=icon;b.Text=b.AccessibleName=label;hints.SetToolTip(b,label);b.Invalidate();
 }
 void LayoutUi(){
  using(var g=CreateGraphics())unit=Math.Min(g.DpiX/96f,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-12)/708f,(Screen.PrimaryScreen.WorkingArea.Width-12)/1128f));
  AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;
  ClientSize=new Size(U(1128),U(708));StartPosition=FormStartPosition.CenterScreen;
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="DeskAlive";
  family=Palette.Typeface();
  BackColor=Paper;ForeColor=Chip.Ink;Font=Face(15);DoubleBuffered=true;
  using(var path=Studio.Round(ClientRectangle,U(19)))Region=new Region(path);
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("catalog"))using(var img=Image.FromStream(s))catalog=new Bitmap(img);
  Place(close,12,10,44,44);close.Click+=delegate{Close();};
  Place(min,57,10,44,44);min.Click+=delegate{WindowState=FormWindowState.Minimized;};
  Place(language,116,10,102,44);language.Glyph=Mark.Globe;
  Place(gear,225,10,117,44);gear.Click+=delegate{OpenPage(1-page);};
  foreach(var b in new[]{close,min,gear,language,exit})b.Quiet=true;
  Place(appearance,346,10,44,44);appearance.Quiet=true;appearance.Click+=delegate{ToggleAppearance();};
  Place(petToggle,460,10,52,44);Place(petText,516,10,136,44);
  petText.Font=Face(14,true);petText.Cursor=Cursors.Hand;
  petText.Click+=delegate{TogglePet();};petToggle.Click+=delegate{TogglePet();};
  Place(library,758,175,342,45);library.Font=Face(19,true);
  int[] order=tileOrder;
  for(int n=0;n<order.Length;n++){
   int key=order[n];var item=tiles[key]=new Chip{Tile=key,Catalog=catalog};
   Place(item,754+(1-n%2)*180,224+n/2*79,172,71);
   item.Font=Face(15,true);item.Click+=delegate{Pick(key,Worlds.Ids[key]);};
  }
  Place(workshop,754,176,164,42);workshop.Quiet=true;workshop.Glyph=Mark.Tune;workshop.Font=Face(14,true);workshop.Click+=delegate{OpenWorkshop();};
  Place(exportQuick,754,619,172,71);exportQuick.Glyph=Mark.Photo;exportQuick.Font=Face(15,true);
  exportQuick.Click+=delegate{OpenWorkshop(1);};
  Place(title,410,73,294,43);title.Font=Face(23,true);
  Place(play,23,73,44,44);play.Click+=delegate{paused=!paused;Labels();};
  Place(tag,74,74,171,42);tag.ForeColor=Chip.Accent;tag.TextAlign=ContentAlignment.MiddleLeft;tag.Font=Face(13,true);
  DisplayControls();RugControls();ExtraControls();
  Place(art,26,125,680,382);art.AccessibleName="DeskAlive";
  using(var p=Studio.Round(art.ClientRectangle,U(16)))art.Region=new Region(p);
  Place(tip,28,511,676,32);tip.ForeColor=Muted;tip.Font=Face(14);
  Place(sample,24,566,46,44);Place(plowBtn,78,566,125,44);Place(clearSnow,211,566,46,44);
  Place(wind,270,566,128,44);Place(windLabel,401,566,75,44);
  Place(snowAmount,483,566,126,44);Place(density,612,566,92,44);
  wind.Changed=delegate{options.Look.Wind=wind.Value;ChangedWorld(false);SnowLabels();};
  snowAmount.Changed=delegate{options.Look.SnowDensity=snowAmount.Value;ChangedWorld(false);SnowLabels();};
  sample.Click+=delegate{ToggleSample();};
  plowBtn.Click+=delegate{if(demo!=null&&demo.Winter!=null)demo.Winter.Sweep();foreach(var s in surfaces)if(s.Scene.Winter!=null)s.Scene.Winter.Sweep();};
  clearSnow.Click+=delegate{if(demo!=null&&demo.Winter!=null)demo.Winter.ResetFigure();foreach(var s in surfaces)if(s.Scene.Winter!=null)s.Scene.Winter.ResetFigure();};
  Place(toss,26,566,162,44);toss.Click+=delegate{if(demo!=null)demo.Toss();foreach(var s in surfaces)s.Scene.Toss();};
  for(int n=0;n<4;n++){
   int i=n;var choice=pals[i]=new Chip();Place(choice,26+171*n,566,165,44);
   choice.Font=Face(15,true);choice.Click+=delegate{Pick(1,Worlds.Pals[i]);};
  }
  Place(option,321,566,383,44);option.Font=Face(14);
  Place(boy,153,566,121,44);Place(girl,26,566,121,44);
  Place(paddingTitle,399,566,305,44);Place(padding,26,566,337,44);
  Place(choose,25,514,108,38);Place(windows,138,514,108,38);
  Place(gap,25,566,126,40);Place(glassGap,152,566,94,40);
  Place(blur,261,517,114,40);Place(blurText,378,517,96,40);
  Place(tint,261,566,114,40);Place(tintText,378,566,96,40);
  Place(bend,491,517,114,40);Place(bendText,608,517,96,40);
  Place(curve,491,566,114,40);Place(curveText,608,566,96,40);
  foreach(var control in new Control[]{choose,windows,blurText,tintText,bendText,curveText,glassGap})control.Font=Face(13);
  Place(go,466,637,242,52);go.Primary=true;go.Font=Face(16,true);go.Glyph=Mark.Monitor;
  Place(exit,20,640,44,46);
  Place(status,72,635,379,55);status.ForeColor=Muted;status.Font=Face(13);status.Click+=delegate{if(!active&&!error)UsageInfo();};status.Cursor=Cursors.Hand;status.AutoEllipsis=false;
  boy.Click+=delegate{Pick(0,10);};girl.Click+=delegate{Pick(0,20);};
  choose.Click+=delegate{using(var dialog=new OpenFileDialog{Filter="Images|*.jpg;*.jpeg;*.png;*.bmp",CheckFileExists=true})if(dialog.ShowDialog(this)==DialogResult.OK)Photo(dialog.FileName);};
  windows.Click+=delegate{Photo(Backdrop.WindowsImage());};
  padding.Changed=QueueShore;
  gap.Changed=blur.Changed=tint.Changed=bend.Changed=curve.Changed=delegate{Glass(false);QueueSave();saveWorldAt=clock.ElapsedMilliseconds+450;};
  MouseDown+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left&&e.Y<U(62)){ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);}};
 }
 static readonly int[] tileOrder={9,7,8,6,5,3,4,2,1,0};
 readonly Chip autoSeason=new Chip(),manualSeason=new Chip();
 void ChooseSeason(int season){
  if(chosen!=0||season<0||season>4)return;
  options.Look.Season=season;ChangedWorld();SaveBook();ExtraLabels();
 }
 readonly Chip beaconSide=new Chip(),beaconHome=new Chip(),audioMode=new Chip(),rugReset=new Chip();
 readonly Dial sensitivity=new Dial();
 readonly Label audioLevel=new Label();
 sealed class SpectrumStrip:Control{
  internal Bands Value;
  internal SpectrumStrip(){DoubleBuffered=true;TabStop=false;}
  protected override void OnPaint(PaintEventArgs e){
   for(int i=0;i<3;i++){
    float band=i==0?Value.Low:i==1?Value.Mid:Value.High;
    int y=Height*i/3,h=Math.Max(2,Height/3-4);
    using(var b=new SolidBrush(Color.FromArgb(48,132,126,180)))e.Graphics.FillRectangle(b,0,y,Width,h);
    using(var b=new SolidBrush(i==0?Color.FromArgb(19,174,158):i==1?Color.FromArgb(79,142,232):Color.FromArgb(148,99,221)))
     e.Graphics.FillRectangle(b,0,y,Math.Max(2,(int)(Width*band)),h);
   }
  }
 }
 readonly SpectrumStrip equalizer=new SpectrumStrip();
 void ExtraControls(){
  Place(autoSeason,26,516,168,41);Place(manualSeason,201,516,116,41);
  autoSeason.Click+=delegate{ChooseSeason(options.Look.Season==0?2:0);};
  manualSeason.Click+=delegate{int season=options.Look.Season;ChooseSeason((season==0?daylight.Season:season)%4+1);};
  Place(beaconSide,26,566,141,44);Place(beaconHome,170,566,45,44);
  beaconSide.Click+=delegate{profiles.BeaconDisplay=(profiles.BeaconIndex(displays.Length)+1)%Math.Max(1,displays.Length);MoveBeacon();};
  beaconHome.Click+=delegate{PositionBeacon(new Point(art.Width/2,art.Height/2));};
  Place(audioMode,26,566,240,44);Place(sensitivity,282,566,245,44);Place(audioLevel,530,566,174,44);
  Place(equalizer,28,522,140,31);
  audioMode.Click+=delegate{options.Audio=(options.Audio+1)%4;options.MicSelected=options.Audio>=2;
   CloseMeters();equalizer.Value=new Bands();equalizer.Invalidate();ChangedWorld(false);Labels();};
  sensitivity.Changed=delegate{options.Gain=sensitivity.Value;ChangedWorld(false);ExtraLabels();};
  Place(rugReset,281,517,118,40);
  rugReset.Click+=delegate{if(!ConfirmTarget(true))return;photo="";LoadGlass();SaveRole();QueueSave();};
 }
 void SetBeacon(Scene scene,DisplayRole role,bool preview,bool instant){
  if(scene.ThemeId==16)scene.polar.Move(profiles.Beacon(displays,role,scene.Frame.Size,scene.Scale,preview),instant);
 }
 void PositionBeacon(Point p){
  int i=(int)selected;
  profiles.BeaconX[i]=Math.Max(0,Math.Min(10000,(int)(10000L*p.X/art.Width)));
  profiles.BeaconY[i]=Math.Max(0,Math.Min(10000,(int)(10000L*p.Y/art.Height)));
  MoveBeacon();
 }
 void MoveBeacon(){
  if(demo!=null)SetBeacon(demo,selected,true,false);
  foreach(var s in surfaces)if(s.Plan.Role==selected)SetBeacon(s.Scene,selected,false,false);
  StoreRug();ExtraLabels();
 }
 void ExtraLabels(){
  bool polar=chosen==16,aurora=chosen==25,rug=chosen==24;
  autoSeason.Visible=manualSeason.Visible=chosen==0;
  if(chosen==0){
   int season=options.Look.Season;
   bool automatic=season==0;
   autoSeason.Selected=automatic;
   autoSeason.Text=autoSeason.AccessibleName=automatic?T("فصل خودکار","Auto season"):T("فصل دستی","Manual season");
   int selectedSeason=automatic?(daylight==null?2:daylight.Season):season;
   manualSeason.Text=manualSeason.AccessibleName=(fa?new[]{"","بهار","تابستان","پاییز","زمستان"}:new[]{"","Spring","Summer","Autumn","Winter"})[selectedSeason];
   hints.SetToolTip(manualSeason,T("برای انتخاب فصل بعد کلیک کن.","Click to pin the next season."));
   tip.SetBounds(U(327),U(517),U(377),U(40));tip.Text=T("پوشه‌ها را به هم نزدیک کن.","Drag folders together.");
   autoSeason.Invalidate();manualSeason.Invalidate();
  }
  beaconSide.Visible=polar&&selected==DisplayRole.Span;beaconHome.Visible=polar;
  beaconHome.Left=U(beaconSide.Visible?170:26);
  int side=profiles.BeaconIndex(displays.Length);
  beaconSide.Text=displays.Length>2?DisplayName(side+1):side==0?T("فانوس روی اصلی","On primary"):T("فانوس روی دوم","On second");
  NameButton(beaconHome,T("وسط نمایشگر","Center beacon"),Mark.Reset,true);
  padding.SetBounds(U(polar?223:26),U(566),U(polar?261:337),U(44));
  paddingTitle.SetBounds(U(polar?487:399),U(566),U(polar?217:305),U(44));
  if(polar)tip.Text=T("با راست‌کلیک جای فانوس را عوض کن.","Right-click to move the lighthouse.");
  if(aurora||chosen==21)tip.SetBounds(U(28),U(516),U(676),U(40));
  if(chosen==21&&daylight!=null){
   option.Visible=true;option.SetBounds(U(26),U(566),U(678),U(40));
   option.Text=(fa?new[]{"","بهار","تابستان","پاییز","زمستان"}:new[]{"","Spring","Summer","Autumn","Winter"})[daylight.Season]+(options.Look.Clock==0?T("  ·  ساعت ویندوز","  ·  Windows local time"):T("  ·  زمان سفارشی","  ·  Custom time"));
  }
  if(chosen!=21)option.SetBounds(U(321),U(566),U(383),U(44));
  if(rug)tip.Text=T("پس‌زمینه","Background");
  choose.Visible=windows.Visible=rug||chosen==11;rugReset.Visible=rug;
  choose.SetBounds(U(rug?26:25),U(517),U(122),U(40));
  windows.SetBounds(U(rug?154:153),U(517),U(121),U(40));
  NameButton(rugReset,T("پیش‌فرض","Default"),Mark.Home);
  if(rug){
   tip.SetBounds(U(408),U(517),U(295),U(40));
   hints.SetToolTip(art,T("وسط فرش را بکش یا گوشهٔ پایین راست را تا کن.","Drag the center or fold the lower-right corner."));
  }else if(chosen==11){
   choose.SetBounds(U(25),U(517),U(108),U(40));windows.SetBounds(U(138),U(517),U(108),U(40));
  }
  audioMode.Visible=sensitivity.Visible=audioLevel.Visible=aurora;
  equalizer.Visible=aurora&&options.Audio!=0;
  if(aurora){
   if(options.Audio!=0)tip.SetBounds(U(180),U(516),U(524),U(40));
   tip.Text=T("صدا روی دستگاه پردازش می‌شود. ذخیره یا ارسال نمی‌شود.","Local analysis only. No audio saved or sent.");
   equalizer.AccessibleName=T("شدت بم، میانی و زیر","Bass, mid and treble levels");
   audioMode.Text=options.Audio==3?T("فقط میکروفون","Microphone only"):options.Audio==2?T("صدای ویندوز + محیط","Windows + microphone"):options.Audio==1?T("فقط صدای ویندوز","Windows audio only"):T("واکنش صوتی خاموش","Audio off");
   audioMode.Selected=options.Audio>0;audioMode.Invalidate();
   sensitivity.Enabled=options.Audio>0;sensitivity.Value=options.Gain;sensitivity.Invalidate();
   sensitivity.AccessibleName=audioLevel.Text=T("حساسیت  ","Sensitivity  ")+options.Gain+"%";
  }
 }
 void DrawFolder(Graphics g,Point p){
  var st=g.Save();g.TranslateTransform(p.X,p.Y);g.ScaleTransform(unit,unit);g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var b=new SolidBrush(Color.FromArgb(50,22,20,45)))using(var shape=Studio.Round(new RectangleF(-16,-11,33,25),3))g.FillPath(b,shape);
  using(var tab=Studio.Round(new RectangleF(-16,-16,16,11),3))g.FillPath(Brushes.Goldenrod,tab);
  using(var back=Studio.Round(new RectangleF(-16,-13,32,22),2.5f))g.FillPath(Brushes.Orange,back);
  g.FillRectangle(Brushes.FloralWhite,-14,-10,28,8);
  using(var face=Studio.Round(new RectangleF(-16,-8,32,20),2.2f))
  using(var b=new LinearGradientBrush(new PointF(0,-8),new PointF(0,12),Color.FromArgb(255,230,121),Color.FromArgb(255,185,46)))g.FillPath(b,face);
  g.Restore(st);
 }
 bool ConfirmTarget(bool image){
  if(displays.Length<2||testMode)return true;
  var role=selected;
  var snapshot=displays;
  string screen=role==DisplayRole.Span?T("همهٔ نمایشگرها به‌صورت سرتاسری","all displays as one"):
    role==DisplayRole.Primary?T("نمایشگر اصلی","the primary display"):DisplayName((int)role);
  string question=T(image?"این عکس روی ":"این تم روی ",image?"Apply this photo to ":"Apply this theme to ")+screen+T(" اعمال شود؟","?");
  return MessageBox.Show(this,question,"DeskAlive",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes
   &&role==selected&&snapshot==displays&&!topologyDirty;
 }
 void Photo(string file){
  if(!ConfirmTarget(true))return;
  var old=photo;
  try{
   if(string.IsNullOrWhiteSpace(file))throw new System.IO.IOException();
   photo=file;Glass(true);SaveRole();QueueSave();
  }catch{photo=old;MessageBox.Show(T("عکس باز نشد. یک فایل محلی JPG یا PNG انتخاب کن.","Choose a readable local JPG or PNG."));}
 }
 void Glass(bool reload){
  if(chosen!=11&&chosen!=24)return;
  bendText.Text=T("شکست  ","Bend  ")+bend.Value;curveText.Text=T("گردی  ","Corners  ")+curve.Value;
  glassGap.Text=T("فاصله  ","Gap  ")+gap.Value;
  blurText.Text=T("ماتی  ","Blur  ")+blur.Value;
  tintText.Text=T("تیرگی  ","Tint  ")+(int)(tint.Value/1.6f)+"%";
  if(demo!=null){demo.Glass(photo,blur.Value,tint.Value,gap.Value,reload,bend.Value,curve.Value);demo.Tick(art.PointToClient(Cursor.Position),.04f);art.Invalidate();}
  foreach(var s in surfaces)if(ThemeFor(s)==chosen&&s.Plan.Role==selected)
   s.Scene.Glass(reload?photo:profiles.Photos[(int)s.Plan.Role],blur.Value,tint.Value,gap.Value,reload,bend.Value,curve.Value);
 }
 void Pick(int index,int id){
  palDrag.Finish(false);
  if(id!=chosen&&active&&selected!=DisplayRole.Span&&!ConfirmTarget(false))return;
  Remember();
  photo=(id==24?profiles.RugPhotos:profiles.Photos)[(int)selected];
  current=index;chosen=id;drag=-1;nextEdges=0;sampleVisible=true;previewLayer=null;sampleShift=Point.Empty;draggingSample=false;
  if(chosen==11&&photo==null)photo=testMode?"":Backdrop.WindowsImage();
  Recall();SaveRole();UpdateStyle(true);Labels();QueueSave();saveWorldAt=clock.ElapsedMilliseconds+450;
 }
 string AttachmentMessage(){
  switch(issue){
   case AttachmentIssue.Monitors:return T("در تنظیمات ویندوز حالت گسترش نمایشگرها را انتخاب کن.","Choose Extend in Windows display settings.");
   case AttachmentIssue.Resolution:return T("وضوح نمایشگر خارج از محدوده است. وضوح پایین‌تری انتخاب کن.","Unsupported display size. Try a lower resolution.");
   case AttachmentIssue.SpanBudget:return T("سرتاسری از سقف ۹۶ مگابایت گذشت. یک نمایشگر را انتخاب کن.","Span exceeds 96 MiB. Choose an individual display.");
   case AttachmentIssue.Memory:return T("حافظه کافی نیست. وضوح را کاهش بده.","Not enough memory. Reduce display resolution.");
   case AttachmentIssue.Scaling:return T("مقیاس نمایشگر را بین ۱۰۰ تا ۳۰۰ درصد بگذار.","Set display scaling to 100–300%.");
   case AttachmentIssue.Icons:return T("نمایش آیکن‌های دسکتاپ را روشن کن.","Enable Show desktop icons.");
   default:return T("اتصال ممکن نیست. فقط پیش‌نمایش فعال است.","Attachment unavailable. Preview only.");
  }
 }
 void SnowLabels(){
  NameButton(sample,sampleVisible?T("جمع کردن پنجرهٔ نمونه","Minimize sample window"):T("نمایش پنجرهٔ نمونه","Show sample window"),Mark.Window,true);
  sample.Selected=sampleVisible;
  hints.SetToolTip(sample,T("روی برف مکث کن، گلوله را جابه‌جا کن و برای رها شدن مکث کن. در پیش‌نمایش می‌توانی از کلیک هم استفاده کنی.","Hover to pick up snow, move it and pause to drop. In preview you can also click and drag."));
  NameButton(plowBtn,T("برف‌روب","Plow"),Mark.Truck);
  NameButton(clearSnow,T("پاک کردن آدم‌برفی","Clear snowman"),Mark.Reset,true);
  density.Text=T("برف","Snow")+"  "+snowAmount.Value+"%";
  windLabel.Text=(wind.Value<0?"← ":wind.Value>0?"→ ":"↓ ")+Math.Round(Math.Abs(wind.Value)*.65)+"°";
  hints.SetToolTip(wind,T("زاویهٔ بارش از عمود، تا ۶۵ درجه در هر جهت","Snow angle from vertical, up to 65° either way"));
  hints.SetToolTip(snowAmount,T("شدت بارش و سرعت نشستن برف","Snow density and accumulation"));
  wind.Invalidate();snowAmount.Invalidate();
  wind.AccessibleName=windLabel.Text;
  snowAmount.AccessibleName=density.Text;
 }
 void Decorate(){
  for(int i=0;i<tiles.Length;i++){
   var b=tiles[i];b.Text=fa?Worlds.Fa[i]:Worlds.En[i];b.Selected=i==current;b.Invalidate();
   int j=Array.IndexOf(tileOrder,i)%2;b.Left=U(754+(fa?1-j:j)*180);
  }
  workshop.Text=T("تنظیمات تم","Scene settings");workshop.Left=U(fa?754:942);workshop.Visible=page==0;
  NameButton(exportQuick,T("عکس و ویدیو","Photo & video"),Mark.Photo);exportQuick.Left=U(fa?754:934);exportQuick.Visible=page==0;
  PetLabel();
  foreach(Control c in Controls)if(c is Chip||c is Label){
   if(c==resources||c==version||c==tag)continue;
   c.RightToLeft=fa?RightToLeft.Yes:RightToLeft.No;
   if(c is Label)((Label)c).TextAlign=ContentAlignment.MiddleLeft;
  }
  bool cast=chosen==10||chosen==20,glass=chosen==11,faces=Studio.Faces(chosen),snow=chosen==22,cat=chosen==23;
  title.Text=cast?(chosen==10?T("میلو","Milo"):T("میرو","Miro")):tiles[current].Text;
  petText.TextAlign=startupText.TextAlign=fa?ContentAlignment.MiddleRight:ContentAlignment.MiddleLeft;
  if(page==0)library.SetBounds(U(fa?933:758),U(175),U(167),U(45));
  library.Text=page==0?T("والپیپرها","Wallpapers"):T("تنظیمات","Settings");
  NameButton(close,T("بستن","Close"),Mark.Close,true);NameButton(min,T("کوچک کردن","Minimize"),Mark.Minimize,true);
  NameButton(appearance,Palette.Dark?T("فعال کردن تم روشن","Switch to light mode"):T("فعال کردن تم تیره","Switch to dark mode"),Palette.Dark?Mark.Sun:Mark.Moon,true);
  NameButton(gear,page==0?T("تنظیمات","Settings"):T("تم‌ها","Wallpapers"),page==0?Mark.Tune:Mark.Grid);gear.Selected=page==1;
  NameButton(exit,T("خروج از برنامه","Quit DeskAlive"),Mark.Power,true);
  NameButton(play,paused?T("ادامه","Resume"):T("مکث","Pause"),paused?Mark.Play:Mark.Pause,true);
  tag.Text=paused?T("مکث","Paused"):T("پیش‌نمایش زنده","Live preview");
  DisplayLabels();RugLabels();
  tip.Visible=!glass;
  bool pal=Worlds.Cast(chosen);
  for(int i=0;i<4;i++){
   var button=pals[i];button.Text=button.AccessibleName=(fa?Worlds.PalsFa:Worlds.PalsEn)[i];
   button.Left=U(26+171*(fa?3-i:i));button.Visible=pal;button.Selected=Worlds.Pals[i]==chosen;button.Invalidate();
  }
  tip.Text=chosen==13?T("روی خرس کلیک کن تا یک جرعه بنوشد.","Click the bear for a big sip."):pal?T("حیوان را بکش و جای دلخواهت رها کن. برای واکنش روی آن کلیک کن.","Drag your pal to place it. Click for a reaction."):faces?T("برای لبخند مکث کن.","Pause for a smile."):
   cat?T("کاموا را به سمت پیشی پرت کن.","Flick the yarn to the kitten."):
   snow?T("پنجره را تکان بده تا برف بریزد.","Shake the window to shed snow."):
   chosen==21?T("کنار گل‌ها مکث کن.","Hover over a flower."):
   chosen==9?T("پوشه‌ها را جابه‌جا کن تا لنج جای تازه‌ای پیدا کند.","Regroup folders to move the boat."):
   T("پوشه‌ها را به هم نزدیک کن.","Drag the folders together.");
  LoginText();UpdateText();UsageLabels();
  NameButton(credit,T("ساختهٔ سجاد پروانه","Made by Sajad Parvaneh"),Mark.Link);
  boy.Text=T("پسر","Boy");girl.Text=T("دختر","Girl");option.Text=T("شخصیت","Character");
  boy.Visible=girl.Visible=option.Visible=cast;
  girl.Selected=chosen==20;boy.Selected=chosen==10;boy.Invalidate();girl.Invalidate();
  padding.Visible=paddingTitle.Visible=chosen==0||chosen==9||chosen==16;
  padding.AccessibleName=paddingTitle.Text;
  hints.SetToolTip(art,null);
  toss.Visible=cat;NameButton(toss,T("پرتاب کاموا","Toss yarn"),Mark.Ball);
  foreach(var control in new Control[]{sample,plowBtn,clearSnow,density,snowAmount,wind,windLabel})control.Visible=snow;
  if(snow){snowAmount.Value=options.Look.SnowDensity;wind.Value=options.Look.Wind;SnowLabels();}
  if(chosen==25||cat){
   tip.SetBounds(U(201),U(522),U(503),U(68));
  }else tip.SetBounds(U(28),U(517),U(676),U(40));
  bend.Visible=curve.Visible=bendText.Visible=curveText.Visible=gap.Visible=glassGap.Visible=blurText.Visible=blur.Visible=tintText.Visible=tint.Visible=windows.Visible=choose.Visible=glass;
  NameButton(choose,T("عکس","Photo"),Mark.Photo);NameButton(windows,T("ویندوز","Windows"),Mark.Grid);
  bendText.Text=T("شکست  ","Bend  ")+bend.Value;curveText.Text=T("گردی  ","Corners  ")+curve.Value;
  glassGap.Text=T("فاصله  ","Gap  ")+gap.Value;
  blurText.Text=T("ماتی  ","Blur  ")+blur.Value;tintText.Text=T("تیرگی  ","Tint  ")+(int)(tint.Value/1.6f)+"%";
  blur.AccessibleName=blurText.Text;gap.AccessibleName=glassGap.Text;tint.AccessibleName=tintText.Text;bend.AccessibleName=bendText.Text;curve.AccessibleName=curveText.Text;
  ExtraLabels();
  eco.Text=T("کم‌مصرف","Eco");balanced.Text=T("متعادل","Balanced");
  eco.Selected=manual&&low;balanced.Selected=manual&&!low;eco.Invalidate();balanced.Invalidate();
  hints.SetToolTip(status,!active&&!error?T("چه اطلاعاتی ارسال می‌شود؟","What is shared?"):null);
  status.ForeColor=error?Palette.Alert:Muted;
  status.Text=error?AttachmentMessage():saver?T("ذخیرهٔ باتری روشن است","Battery Saver is enabled"):paused?T("توقف موقت","Paused"):active?T("فعال در منوی کنار ساعت","Running in the tray"):T("گزارش هفتگی خودکار پس از فعال‌سازی  ·  جزئیات","Automatic weekly report after activation  ·  Details");
  go.Text=active?T("بازگشت به دسکتاپ","Hide settings"):T("فعال‌کردن والپیپر","Activate wallpaper");
  Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var rail=new SolidBrush(Palette.Panel))g.FillRectangle(rail,U(730),U(64),Width-U(730),Height-U(64));
  using(var p=new Pen(Palette.Line,unit)){
   g.DrawLine(p,0,U(64),Width,U(64));g.DrawLine(p,U(730),U(64),U(730),Height);
   g.DrawLine(p,U(27),U(622),U(705),U(622));g.DrawLine(p,U(109),U(21),U(109),U(43));
   g.DrawLine(p,U(411),U(17),U(411),U(47));g.DrawLine(p,U(908),U(17),U(908),U(47));
   if(page==1)foreach(int y in new[]{315,438,514})g.DrawLine(p,U(758),U(y),U(1100),U(y));
  }
  using(var f=new Font("Segoe UI",22*unit,FontStyle.Bold,GraphicsUnit.Pixel))TextRenderer.DrawText(g,"DeskAlive",f,new Rectangle(U(917),U(7),U(137),U(47)),Chip.Ink,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
  var icon=new Rectangle(U(1062),U(13),U(38),U(38));
  using(var b=new LinearGradientBrush(icon,Palette.BrandTop,Palette.BrandBottom,55f))
  using(var path=Studio.Round(icon,U(12)))g.FillPath(b,path);
  Symbols.Draw(g,Mark.Wave,U(1081),U(31),U(29),Palette.OnAccent);
 }
}
