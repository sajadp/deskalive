using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Reflection;
using System.Runtime.InteropServices;
class Chip:Button{
 public static Color Purple=Color.FromArgb(97,75,222),Ink=Color.FromArgb(35,35,59);
 public int Tile=-1;
 public bool Selected,Primary;
 public Bitmap Catalog;
 bool hot;
 public Chip(){
  FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;UseVisualStyleBackColor=false;
  SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);
 }
 protected override void OnMouseEnter(EventArgs e){hot=true;Invalidate();base.OnMouseEnter(e);}
 protected override void OnMouseLeave(EventArgs e){hot=false;Invalidate();base.OnMouseLeave(e);}
 protected override void OnPaint(PaintEventArgs e){
  var g=e.Graphics;g.Clear(Parent.BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
  float u=Tile>=0?Width/150f:Math.Min(Height/36f,2);
  var r=new RectangleF(1,1,Width-2,Height-2);
  Color fill=Primary?(hot?Color.FromArgb(77,53,206):Purple):Selected?Color.FromArgb(233,231,255):hot?Color.FromArgb(241,241,253):Color.White;
  using(var path=Studio.Round(r,11*u))using(var b=new SolidBrush(fill))
  using(var pen=new Pen(Selected||Primary?Purple:Color.FromArgb(222,224,237),Selected?2*u:1)){
   g.FillPath(b,path);g.DrawPath(pen,path);
  }
  var label=ClientRectangle;
  if(Tile>=0){
   int gap=(int)(4*u);int cut=(int)(Height-27*u);
   var frame=new Rectangle(gap,gap,Width-2*gap,cut-gap);var st=g.Save();
   using(var p=Studio.Round(frame,8*u))g.SetClip(p);
   g.DrawImage(Catalog,frame,new Rectangle(Tile%2*280,Tile/2*158,280,158),GraphicsUnit.Pixel);g.Restore(st);
   if(Selected){
    float x=Width-18*u,y=17*u;
    g.FillEllipse(Brushes.White,x-9*u,y-9*u,18*u,18*u);
    using(var pen=new Pen(Purple,2*u))g.DrawLines(pen,new[]{new PointF(x-4*u,y),new PointF(x-u,y+3*u),new PointF(x+4*u,y-3*u)});
   }
   label=new Rectangle(0,cut,Width,Height-cut);
  }
  TextRenderer.DrawText(g,Text,Font,label,Primary?Color.White:Selected?Purple:Ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix);
  if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(ClientRectangle,-5,-5));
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
  int y=Height/2,x=10+(Width-20)*(Value-Minimum)/(Maximum-Minimum);
  using(var p=new Pen(Color.FromArgb(221,222,238),Height*.16f)){
   p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,10,y,Width-10,y);p.Color=Chip.Purple;g.DrawLine(p,10,y,x,y);
   g.FillEllipse(Brushes.White,x-7,y-7,14,14);p.Width=3;g.DrawEllipse(p,x-7,y-7,14,14);
  }
 }
}
sealed partial class Lagoon{
 readonly Color Paper=Color.FromArgb(248,248,253),Muted=Color.FromArgb(95,99,123);
 Chip[] tiles=new Chip[Worlds.Ids.Length];
 Chip autostart=new Chip(),checkBtn=new Chip(),credit=new Chip();
 Label startupText=new Label(),releaseInfo=new Label(),version=new Label(),bendText=new Label(),curveText=new Label(),subtitle=new Label();
 Dial bend=new Dial{Value=68},curve=new Dial{Minimum=5,Maximum=44,Value=27};
 Chip boy=new Chip(),girl=new Chip(),choose=new Chip(),windows=new Chip(),min=new Chip(),close=new Chip();
 Label library=new Label(),option=new Label(),blurText=new Label(),tintText=new Label(),tag=new Label(),modeTitle=new Label();
 Label glassGap=new Label();
 Dial gap=new Dial{Minimum=0,Maximum=34,Value=13};
 Dial blur=new Dial{Minimum=1,Maximum=34,Value=7},tint=new Dial{Minimum=0,Maximum=160,Value=38};
 Bitmap catalog;
 string family,photo;
 int current=0;
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int msg,IntPtr w,IntPtr l);
 Font Face(float px,bool bold=false){return new Font(family,unit*px,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
 void Place(Control c,int x,int y,int w,int h){
  c.Bounds=new Rectangle(U(x),U(y),U(w),U(h));c.BackColor=Paper;c.ForeColor=Chip.Ink;
  if(c is Label)((Label)c).TextAlign=ContentAlignment.MiddleRight;
  Controls.Add(c);
 }
 void LayoutUi(){
  using(var g=CreateGraphics())unit=Math.Min(g.DpiX/96f,Math.Min((Screen.PrimaryScreen.WorkingArea.Height-12)/674f,(Screen.PrimaryScreen.WorkingArea.Width-12)/1040f));
  AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;MaximizeBox=false;
  ClientSize=new Size(U(1040),U(674));StartPosition=FormStartPosition.CenterScreen;
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);Text="DeskAlive";
  using(var f=new Font("Vazir",12))family=f.Name=="Vazir"?"Vazir":"Segoe UI";
  BackColor=Paper;Font=Face(14);DoubleBuffered=true;
  using(var path=Studio.Round(ClientRectangle,U(17)))Region=new Region(path);
  using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("catalog"))using(var img=Image.FromStream(s))catalog=new Bitmap(img);
  Place(close,20,15,34,32);close.Text="×";close.Font=Face(21);close.Click+=delegate{Close();};
  Place(min,61,15,34,32);min.Text="−";min.Font=Face(19);min.Click+=delegate{WindowState=FormWindowState.Minimized;};
  Place(language,112,15,87,32);language.Font=Face(13,true);
  Place(privacy,209,15,164,32);privacy.Font=Face(12,true);privacy.Click+=delegate{UsageInfo();};
  Place(resources,383,14,193,35);resources.Font=Face(12);resources.ForeColor=Muted;
  Place(subtitle,586,14,231,35);subtitle.Font=Face(13);subtitle.ForeColor=Muted;
  Place(autostart,709,456,92,34);Place(startupText,804,455,214,36);
  autostart.Click+=delegate{ToggleLogin();};
  Place(checkBtn,709,509,144,36);Place(version,856,509,162,36);
  version.Text="DeskAlive   "+Releases.VersionText;version.Font=Face(14,true);
  checkBtn.Click+=delegate{CheckRelease();};
  Place(releaseInfo,709,549,309,29);releaseInfo.ForeColor=Muted;releaseInfo.Font=Face(13);
  Place(credit,709,604,309,44);credit.Font=Face(13,true);
  credit.Click+=delegate{Visit(Releases.Author);};
  Place(library,715,72,303,34);library.Font=Face(18,true);
  for(int i=0;i<tiles.Length;i++){
   int key=i;var item=tiles[i]=new Chip{Tile=i,Catalog=catalog};
   Place(item,709+(1-i%2)*159,115+i/2*109,150,100);
   item.Font=Face(13,true);item.Click+=delegate{Pick(key,Worlds.Ids[key]);};
  }
  Place(title,208,74,448,33);title.Font=Face(21,true);
  Place(tag,29,75,160,29);tag.ForeColor=Chip.Purple;tag.TextAlign=ContentAlignment.MiddleLeft;tag.Font=Face(13,true);
  DisplayControls();
  Place(art,29,115,627,352);
  using(var p=Studio.Round(art.ClientRectangle,U(16)))art.Region=new Region(p);
  Place(tip,29,474,627,29);tip.ForeColor=Muted;tip.Font=Face(13);
  Place(option,410,514,246,36);option.Font=Face(14,true);
  Place(boy,179,514,130,38);Place(girl,29,514,140,38);
  Place(paddingTitle,359,517,297,32);Place(padding,30,517,298,31);
  Place(choose,29,505,96,32);Place(windows,130,505,106,32);
  Place(gap,29,540,119,27);Place(glassGap,152,540,84,27);
  Place(blur,244,506,115,27);Place(blurText,360,506,89,27);
  Place(tint,244,540,115,27);Place(tintText,360,540,89,27);
  Place(bend,455,506,115,27);Place(bendText,570,506,86,27);
  Place(curve,455,540,115,27);Place(curveText,570,540,86,27);
  foreach(var control in new Control[]{choose,windows,blurText,tintText,bendText,curveText,glassGap})control.Font=Face(12);
  Place(modeTitle,390,575,266,27);modeTitle.ForeColor=Muted;modeTitle.Font=Face(13);
  Place(autoPower,389,608,82,42);Place(eco,477,608,83,42);Place(balanced,566,608,90,42);
  autoPower.Click+=delegate{manual=false;CheckPower();Labels();QueueSave();};
  Place(go,29,603,222,48);go.Primary=true;go.Font=Face(16,true);
  Place(exit,260,603,112,48);
  Place(status,29,567,359,29);status.ForeColor=Muted;status.Font=Face(12);
  boy.Click+=delegate{Pick(0,10);};girl.Click+=delegate{Pick(0,20);};
  choose.Click+=delegate{using(var dialog=new OpenFileDialog{Filter="Images|*.jpg;*.jpeg;*.png;*.bmp",CheckFileExists=true})if(dialog.ShowDialog(this)==DialogResult.OK)Photo(dialog.FileName);};
  windows.Click+=delegate{Photo(Backdrop.WindowsImage());};
  padding.Changed=delegate{radius=padding.Value;UpdateStyle(false);QueueSave();};
  gap.Changed=blur.Changed=tint.Changed=bend.Changed=curve.Changed=delegate{Glass(false);QueueSave();};
  MouseDown+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left&&e.Y<U(62)){ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);}};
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
 void Photo(string file){
  var old=photo;
  try{
   if(string.IsNullOrWhiteSpace(file))throw new System.IO.IOException();
   photo=file;Glass(true);SaveRole();QueueSave();
  }catch{photo=old;MessageBox.Show(T("عکس باز نشد. یک فایل محلی JPG یا PNG انتخاب کن.","Choose a readable local JPG or PNG."));}
 }
 void Glass(bool reload){
  if(chosen!=11)return;
  bendText.Text=T("شکست  ","Bend  ")+bend.Value;curveText.Text=T("گردی  ","Corners  ")+curve.Value;
  glassGap.Text=T("فاصله  ","Gap  ")+gap.Value;
  blurText.Text=T("ماتی  ","Blur  ")+blur.Value;
  tintText.Text=T("تیرگی  ","Tint  ")+(int)(tint.Value/1.6f)+"%";
  if(demo!=null){demo.Glass(photo,blur.Value,tint.Value,gap.Value,reload,bend.Value,curve.Value);demo.Tick(art.PointToClient(Cursor.Position),.04f);art.Invalidate();}
  foreach(var s in surfaces)if(ThemeFor(s)==11&&(!reload||s.Plan.Role==selected))
   s.Scene.Glass(reload?photo:profiles.Photos[(int)s.Plan.Role],blur.Value,tint.Value,gap.Value,reload,bend.Value,curve.Value);
 }
 void Pick(int index,int id){
  current=index;chosen=id;drag=-1;
  if(chosen==11&&photo==null)photo=Backdrop.WindowsImage();
  SaveRole();UpdateStyle(true);Labels();QueueSave();
 }
 string AttachmentMessage(){
  switch(issue){
   case AttachmentIssue.Monitors:return T("یک یا دو نمایشگر در حالت گسترش لازم است.","Use one display or two in Extend mode.");
   case AttachmentIssue.Resolution:return T("حداکثر وضوح هر نمایشگر ۳۸۴۰ در ۲۱۶۰ است.","Up to 3840 × 2160 per display.");
   case AttachmentIssue.SpanBudget:return T("سرتاسری از سقف ۹۶ مگابایت گذشت. «اصلی» را بزن.","Span exceeds 96 MiB. Select Primary or Secondary.");
   case AttachmentIssue.Memory:return T("حافظه کافی نیست. وضوح را کاهش بده.","Not enough memory. Reduce display resolution.");
   case AttachmentIssue.Scaling:return T("مقیاس نمایشگر را بین ۱۰۰ تا ۱۵۰ درصد بگذار.","Set display scaling to 100–150%.");
   case AttachmentIssue.Icons:return T("نمایش آیکن‌های دسکتاپ را روشن کن.","Enable Show desktop icons.");
   default:return T("اتصال ممکن نیست. فقط پیش‌نمایش فعال است.","Attachment unavailable. Preview only.");
  }
 }
 void Decorate(){
  for(int i=0;i<tiles.Length;i++){
   tiles[i].Text=fa?Worlds.Fa[i]:Worlds.En[i];tiles[i].Selected=i==current;tiles[i].Invalidate();
  }
  bool cast=chosen==10||chosen==20,glass=chosen==11,faces=Studio.Faces(chosen);
  title.Text=cast?(chosen==10?T("میلو","Milo"):T("میرو","Miro")):tiles[current].Text;
  library.Text=T("مجموعهٔ والپیپرها","Wallpaper gallery");
  tag.Text=T("●   پیش‌نمایش زنده","●   Live preview");
  DisplayLabels();
  tip.Text=faces?T("ماوس را روی تصویر حرکت بده تا شخصیت با نگاهش دنبالت کند.","Move across the preview to see the character follow your pointer."):
   glass?T("عکس خودت یا تصویر فعلی ویندوز را انتخاب کن. پوشه‌های نمونه را جابه‌جا کن.","Choose a photo or the Windows wallpaper. Drag the sample folders to regroup the glass."):
   T("پوشه‌های نمونه را روی تصویر بکش و رها کن.","Drag and release sample folders in the preview.");
  subtitle.Text=T("والپیپر تعاملی ویندوز","Interactive wallpapers for Windows");
  LoginText();UpdateText();UsageLabels();
  credit.Text=T("ساختهٔ سجاد پروانه   ↗","Made by Sajad Parvaneh   ↗");
  modeTitle.Text=manual?T("حالت مصرف","Performance"):low?T("خودکار · کم‌مصرف","Auto · Eco"):T("خودکار · متعادل","Auto · Balanced");
  foreach(var l in new[]{title,library,tip,status,option,modeTitle,paddingTitle,blurText,tintText,glassGap,bendText,curveText,releaseInfo,startupText}){l.RightToLeft=fa?RightToLeft.Yes:RightToLeft.No;l.TextAlign=ContentAlignment.MiddleLeft;}
  boy.Text=T("پسر","Boy");girl.Text=T("دختر","Girl");option.Text=T("انتخاب شخصیت","Character");
  boy.Visible=girl.Visible=option.Visible=cast;
  girl.Selected=chosen==20;boy.Selected=chosen==10;boy.Invalidate();girl.Invalidate();
  padding.Visible=paddingTitle.Visible=chosen==0||chosen==16;
  option.Bounds=new Rectangle(U(410),U(514),U(246),U(36));option.ForeColor=Chip.Ink;
  if(faces)tip.Text=T("ماوس را حرکت بده و کمی مکث کن تا لبخندش را ببینی.","Move the pointer, then pause for a smile.");
  if(chosen==16)tip.Text=T("نور فانوس را بچرخان یا پوشه‌ها را به هم نزدیک کن تا یخ‌ها یکی شوند.","Guide the beam or drag folders together to join the ice.");
  if(chosen==21||chosen==13){
   option.Visible=true;option.Bounds=new Rectangle(U(29),U(509),U(627),U(45));option.ForeColor=Chip.Purple;
   if(chosen==21)tip.Text=T("روی گل‌ها حرکت کن و کنار یکی از آن‌ها مکث کن.","Brush past the flowers, then pause beside one.");
   option.Text=chosen==21?T("شب‌تاب‌ها دور نزدیک‌ترین گل جمع می‌شوند و گل باز می‌شود.","Fireflies gather around the nearest flower as it blooms."):T("غول برفی با چشم‌هایش رد ماوس را می‌گیرد و گاهی پلک می‌زند.","Snow Puff tracks the pointer and blinks occasionally.");
  }
  bend.Visible=curve.Visible=bendText.Visible=curveText.Visible=gap.Visible=glassGap.Visible=blurText.Visible=blur.Visible=tintText.Visible=tint.Visible=windows.Visible=choose.Visible=glass;
  choose.Text=T("انتخاب عکس","Choose photo");windows.Text=T("تصویر ویندوز","Windows photo");
  bendText.Text=T("شکست  ","Bend  ")+bend.Value;curveText.Text=T("گردی  ","Corners  ")+curve.Value;
  glassGap.Text=T("فاصله  ","Gap  ")+gap.Value;
  blurText.Text=T("ماتی  ","Blur  ")+blur.Value;tintText.Text=T("تیرگی  ","Tint  ")+(int)(tint.Value/1.6f)+"%";
  eco.Text=T("کم‌مصرف","Eco");balanced.Text=T("متعادل","Balanced");
  eco.Selected=manual&&low;balanced.Selected=manual&&!low;eco.Invalidate();balanced.Invalidate();
  status.ForeColor=error?Color.FromArgb(161,47,37):Muted;
  status.Text=error?AttachmentMessage():saver?T("ذخیرهٔ باتری روشن است","Battery Saver is enabled"):paused?T("توقف موقت","Paused"):active?T("فعال در منوی کنار ساعت","Running in the tray"):T("با فعال‌سازی، آمار هفتگی خودکار ارسال می‌شود.","Activation starts automatic weekly usage reports.");
  go.Text=active?T("بازگشت به دسکتاپ","Hide settings"):T("فعال‌کردن والپیپر","Activate wallpaper");
  Invalidate();
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
  using(var p=new Pen(Color.FromArgb(224,225,238),1)){g.DrawLine(p,0,U(62),Width,U(62));g.DrawLine(p,U(684),U(62),U(684),Height);g.DrawLine(p,U(709),U(446),U(1018),U(446));g.DrawLine(p,U(709),U(498),U(1018),U(498));g.DrawLine(p,U(29),U(571),U(656),U(571));}
  using(var f=new Font("Segoe UI",21*unit,FontStyle.Bold,GraphicsUnit.Pixel))TextRenderer.DrawText(g,"DeskAlive",f,new Rectangle(U(793),U(8),U(176),U(46)),Chip.Ink,TextFormatFlags.Right|TextFormatFlags.VerticalCenter);
  using(var b=new SolidBrush(Chip.Purple))using(var path=Studio.Round(new Rectangle(U(980),U(12),U(38),U(38)),U(12)))g.FillPath(b,path);
  using(var p=new Pen(Color.White,2.4f*unit)){p.StartCap=p.EndCap=LineCap.Round;for(int j=0;j<2;j++){int y=30+j*6;g.DrawBezier(p,U(988),U(y),U(996),U(y-9),U(1001),U(y+9),U(1010),U(y-2));}}
  using(var brush=new SolidBrush(Color.Aquamarine))g.FillEllipse(brush,U(1003),U(19),U(5),U(5));
 }
}
