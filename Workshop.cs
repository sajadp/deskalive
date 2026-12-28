using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

sealed partial class Lagoon {
 void OpenWorkshop(int startPage=0){
  Remember();editing=true;
  try{using(var window=new Workshop(this,startPage))window.ShowDialog(this);}
  finally{editing=false;nextSchedule=0;PetLabel();if(!book.Companion)StopPet();}
 }
 sealed class Workshop:Form {
  readonly Lagoon host;
  readonly int slot;
  readonly DisplayInfo[] original;
  readonly Chip saveLook,loadLook,applyLook;
  readonly Chip[] tabs=new Chip[4];
  readonly Panel body=new Panel();
  readonly PictureBox proof=new PictureBox{SizeMode=PictureBoxSizeMode.Zoom,BackColor=Palette.Panel};
  readonly Label title=new Label(),message=new Label();
  readonly System.Windows.Forms.Timer delay=new System.Windows.Forms.Timer{Interval=260};
  readonly Random rng=new Random();
  readonly List<Action> shuffle=new List<Action>();
  int tab,format;
  WorldPreset p;
  bool busy,watermark=true;
  CancellationTokenSource cancel;
  Gallery catalog;
  string cache;
  string L(string f,string e){return host.T(f,e);}
  int D(int a){return host.U(a);}
  string NameOf(int id){if(Worlds.Cast(id))return (host.fa?Worlds.PalsFa:Worlds.PalsEn)[Array.IndexOf(Worlds.Pals,id)];return id==20?L("میرو","Miro"):(host.fa?Worlds.Fa:Worlds.En)[Array.IndexOf(Worlds.Ids,id)];}
  TControl Put<TControl>(Control parent,TControl c,int x,int y,int w,int h) where TControl:Control{
   c.Bounds=new Rectangle(D(x),D(y),D(w),D(h));
   c.RightToLeft=host.fa&&!(c is EntryBox)?RightToLeft.Yes:RightToLeft.No;
   parent.Controls.Add(c);return c;
  }
  Label TextAt(string text,int y,int h=32){
   return Put(body,new Label{Text=text,ForeColor=host.Muted,TextAlign=ContentAlignment.MiddleLeft},12,y,430,h);
  }
  Chip Btn(Control parent,string text,int x,int y,int w,Action act,bool accent=false){
   var b=Put(parent,new Chip{Unit=host.unit,Primary=accent,Text=text,AccessibleName=text},x,y,w,42);
   b.Click+=delegate{if(!busy)try{act();}catch(Exception){Notice(L("انجام نشد. فایل و دسترسی را بررسی کن.","Could not complete. Check file and permissions."));}};
   return b;
  }
  void Notice(string text){message.Text=text;}
  public Workshop(Lagoon app,int startPage=0){
   host=app;slot=(int)app.selected;original=app.displays;p=app.options.Look.Copy();
   cache=Path.Combine(Path.GetDirectoryName(host.bookFile),"approved.dag");
   Text="DeskAlive   /   "+L("استودیو","Studio");Icon=app.Icon;
   AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(D(964),D(586));BackColor=Palette.Canvas;DoubleBuffered=true;
   StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.None;
   using(var shape=Studio.Round(ClientRectangle,D(19)))Region=new Region(shape);
   MouseDown+=delegate(object o,MouseEventArgs a){if(a.Button==MouseButtons.Left){ReleaseCapture();SendMessage(Handle,161,(IntPtr)2,IntPtr.Zero);}};
   KeyPreview=true;KeyDown+=delegate(object o,KeyEventArgs a){if(a.KeyCode==Keys.Escape&&!busy&&!(ActiveControl is Panel))Close();};
   ShowInTaskbar=false;MaximizeBox=MinimizeBox=false;Font=host.Face(15);ForeColor=Chip.Ink;
   var labels=host.fa?new[]{"تنظیمات تم","عکس و ویدیو","زمان‌بندی","گالری"}:new[]{"Scene settings","Photo & video","Schedule","Gallery"};
   var icons=new[]{Mark.Tune,Mark.Photo,Mark.Clock,Mark.Grid};
   for(int i=0;i<4;i++){
    int n=i;var tabButton=tabs[i]=Btn(this,labels[i],(host.fa?94:20)+(host.fa?3-i:i)*212,15,205,()=>Page(n));
    tabButton.Glyph=icons[i];tabButton.Quiet=true;tabButton.Font=host.Face(15,true);
   }
   var close=Put(this,new Chip{Unit=host.unit,Quiet=true,IconOnly=true,Glyph=Mark.Close,AccessibleName=L("بستن","Close")},host.fa?14:904,15,44,42);
   close.Click+=delegate{Close();};
   Put(this,title,24,73,434,42);title.Font=host.Face(21,true);title.TextAlign=ContentAlignment.MiddleLeft;
   Put(this,proof,24,124,434,246);
   using(var shape=Studio.Round(proof.ClientRectangle,D(15)))proof.Region=new Region(shape);

   Put(this,message,24,385,434,92);message.TextAlign=ContentAlignment.MiddleLeft;message.ForeColor=Chip.Accent;
   saveLook=Btn(this,L("ذخیرهٔ طرح","Save preset"),24,520,140,SavePreset);
   loadLook=Btn(this,L("باز کردن","Import"),170,520,132,Import);
   applyLook=Btn(this,L("اعمال","Apply"),308,520,150,Apply,true);applyLook.Glyph=Mark.Check;
   Put(this,body,482,76,462,496);body.BackColor=Palette.Panel;body.RightToLeft=RightToLeft.No;
   delay.Tick+=delegate{delay.Stop();Preview();};
   FormClosing+=delegate(object o,FormClosingEventArgs ev){if(busy&&ev.CloseReason==CloseReason.UserClosing){ev.Cancel=true;if(cancel!=null)cancel.Cancel();}};
   Page(startPage);
  }
  protected override void OnPaint(PaintEventArgs e){
   base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
   using(var rule=new Pen(Palette.Line,host.unit))g.DrawLine(rule,0,D(67),Width,D(67));
   using(var border=Studio.Round(new Rectangle(D(475),D(74),D(479),D(502)),D(16)))
   using(var b=new SolidBrush(Palette.Panel))g.FillPath(b,border);
  }
  protected override void Dispose(bool disposing){
   if(disposing){delay.Dispose();if(proof.Image!=null){proof.Image.Dispose();proof.Image=null;}}
   base.Dispose(disposing);
  }
  void Preview(){
   if(busy)return;
   try{
    Size size=tab==1?new[]{new Size(640,360),new Size(480,480),new Size(360,640)}[format]:new Size(640,360);
    using(var source=new ShareScene(p,size,tab==1&&watermark)){
     var old=proof.Image;proof.Image=source.Next(20);if(old!=null)old.Dispose();
    }
    title.Text=NameOf(p.Theme)+"   ·   "+host.DisplayName(slot);
   }catch(Exception){Notice(L("پیش‌نمایش در دسترس نیست","Preview unavailable"));}
  }
  bool Ready(){
   if(!DisplayInfo.Same(original,host.displays)||host.topologyDirty||slot!=(int)host.selected){
    MessageBox.Show(this,L("نمایشگرها تغییر کرده‌اند. استودیو را دوباره باز کن.","Displays changed. Reopen Studio."));return false;
   }
   return true;
  }
  void Apply(){
   if(!Ready()||!host.ConfirmTarget(false)||!Ready())return;
   host.ApplyPreset(p);Close();
  }
  void SavePreset(){
   using(var d=new SaveFileDialog{FileName="DeskAlive-"+p.Theme+".deskalive",Filter="DeskAlive|*.deskalive",DefaultExt="deskalive"}){
    if(d.ShowDialog(this)!=DialogResult.OK)return;
    WorldOptions.Save(d.FileName,p);Notice(L("طرح ذخیره شد. فقط تنظیمات عددی در فایل است.","Saved. Only numeric settings are included."));
   }
  }
  void Import(){
   using(var d=new OpenFileDialog{Filter="DeskAlive|*.deskalive"}){
    if(d.ShowDialog(this)!=DialogResult.OK)return;
    p=WorldOptions.Import(d.FileName);Page(0);Notice(L("طرح باز شد. برای تأیید «اعمال طرح» را بزن.","Preview loaded. Choose Apply look to confirm."));
   }
  }
  internal void Page(int n){

   saveLook.Visible=loadLook.Visible=applyLook.Visible=n==0||n==3;
   delay.Stop();tab=n;Notice("");shuffle.Clear();body.SuspendLayout();
   while(body.Controls.Count>0)body.Controls[0].Dispose();
   for(int i=0;i<4;i++){tabs[i].Selected=i==n;tabs[i].Invalidate();}
   try{
    if(n==0)ControlsPage();
    if(n==1)ExportPage();
    if(n==2)PlanPage();
    if(n==3)GalleryPage();
   }finally{body.ResumeLayout();Preview();}
  }
  int row;
  void Field(string name,string label,int lo,int hi,string[] values=null){
   var f=typeof(WorldPreset).GetField(name);
   int y=9+row++*54;
   Put(body,new Label{Text=label,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft},host.fa?284:8,y,160,43);
   if(values!=null){
    var box=Put(body,new Choice(host.unit),host.fa?10:176,y+3,263,40);
    box.Items.AddRange(values);box.SelectedIndex=(int)f.GetValue(p)-lo;
    box.SelectedIndexChanged+=delegate{f.SetValue(p,lo+box.SelectedIndex);delay.Stop();delay.Start();};box.AccessibleName=label;
   }else{
    var dial=Put(body,new Dial{Minimum=lo,Maximum=hi,Value=(int)f.GetValue(p),AccessibleName=label},host.fa?86:174,y,180,42);
    var value=Put(body,new EntryBox(host.unit,lo,hi,dial.Value){AccessibleName=label},host.fa?10:368,y+2,70,38);
    value.Changed+=delegate(int n){dial.Value=n;dial.Invalidate();dial.Changed();};
    dial.Changed=delegate{value.Value=dial.Value;f.SetValue(p,dial.Value);delay.Stop();delay.Start();};
   }
   shuffle.Add(delegate{f.SetValue(p,rng.Next(lo,hi+1));});
  }
  void ControlsPage(){
   row=0;int id=p.Theme;
   if(id!=24&&id!=11&&id!=22)Field("Motion",L("سرعت حرکت","Motion speed"),40,160);
   if(id==0||id==9||id==16)Field("Radius",L("شعاع جزیره","Island radius"),54,78);
   if(id==16){
    Field("BeaconLeft",L("فانوس افقی","Beacon X"),0,10000);
    Field("BeaconTop",L("فانوس عمودی","Beacon Y"),0,10000);
   }
   if(id==9){Field("Boats",L("لنج و کایاک","Lenj & kayaks"),0,5);Field("Birds",L("مرغ دریایی","Seabirds"),0,9);}
   if(id==21||id==9||id==0){
    Field("Clock",L("زمان","Time"),0,5,host.fa?new[]{"ویندوز","طلوع","ظهر","غروب","شب","نور اصلی"}:new[]{"Windows","Sunrise","Noon","Sunset","Night","Original"});
    Field("Season",L("فصل","Season"),0,4,host.fa?new[]{"خودکار با تقویم","بهار","تابستان","پاییز","زمستان"}:new[]{"Auto","Spring","Summer","Autumn","Winter"});
   }
   if(id==21){
    Field("Clouds",L("سایهٔ ابر","Cloud shade"),0,100);
    Field("WindFlow",L("نسیم","Breeze"),0,100);
    Field("Swarm",L("تعداد حشرات","Insect limit"),1,5);
   }
   if(id==23){Field("CatSize",L("اندازهٔ پیشی","Kitten size"),55,115);Field("Sleep",L("خواب پس از (ثانیه)","Sleep after (s)"),3,40);}
   if(id==25){
    Field("Palette",L("طیف نور","Palette"),0,3,host.fa?new[]{"قطبی","فیروزه‌ای","بنفش","کهربایی"}:new[]{"Polar","Turquoise","Violet","Amber"});
    Field("Strength",L("شدت نور","Brightness"),0,100);
   }
   if(id==24){
    Field("RugDesign",L("طرح فرش","Pattern"),0,2,host.fa?new[]{"ترنج","نیلوفر","چهارباغ"}:new[]{"Toranj","Lotus","Chaharbagh"});
    Field("RugScale",L("اندازه","Size"),25,95);Field("Fold",L("سرعت تا شدن","Fold speed"),40,160);
    Field("RugLeft",L("موقعیت افقی","Position X"),0,10000);Field("RugTop",L("موقعیت عمودی","Position Y"),0,10000);
   }
   if(id==11){
    Field("Blur",L("ماتی","Blur"),1,34);Field("Gap",L("فاصله","Gap"),0,34);Field("Tint",L("تیرگی","Tint"),0,160);
    Field("Bend",L("شکست","Refraction"),0,100);Field("Curve",L("گردی","Corners"),5,44);
   }
   if(id==22){
    Field("SnowDensity",L("تراکم","Density"),5,100);Field("Wind",L("باد","Wind"),-100,100);
    Field("FlakeSize",L("اندازه دانه‌ها","Flake size"),50,140);Field("FlakeSpeed",L("سرعت بارش","Fall speed"),50,150);
   }
   if(Studio.Faces(id))Field("Clock",L("نور محیط","Lighting"),0,5,host.fa?new[]{"خودکار","صبح","ظهر","عصر","شب","نور اصلی"}:new[]{"Auto","Morning","Noon","Evening","Night","Original"});
   if(id==0||id==9||id==16||id==21||Studio.Faces(id)){
    Field("Weather",L("آب‌وهوا","Weather"),0,5,host.fa?new[]{"خودکار","صاف","ابری","باران","برف","مه"}:new[]{"Auto","Clear","Cloudy","Rain","Snow","Fog"});
    Field("Frequency",L("تکرار جلوه‌ها","Scene events"),0,3,host.fa?new[]{"خاموش","کم","معمولی","زیاد"}:new[]{"Off","Rare","Normal","Often"});
   }
   Btn(body,L("ترکیب تصادفی","Randomize"),12,450,216,delegate{foreach(var action in shuffle)action();Page(0);});
   Btn(body,L("بازنشانی","Reset"),234,450,212,delegate{p=new WorldPreset{Theme=p.Theme,Weather=1};Page(0);}).Glyph=Mark.Reset;
  }
  Choice Box(int x,int y,int w,string[] entries,int index){
   var box=Put(body,new Choice(host.unit),x,y,w,38);
   box.Items.AddRange(entries);box.SelectedIndex=index;return box;
  }
  CheckBox Check(string caption,int y,bool value){
   return Put(body,new SwitchRow(host.unit){Text=caption,Checked=value},12,y,430,36);
  }
  void ExportPage(){
   TextAt(L("ابعاد خروجی","Output format"),8);
   var aspect=Box(12,47,432,new[]{"1920 × 1080    /    16:9","1080 × 1080    /    1:1","1080 × 1920    /    9:16"},format);
   aspect.RightToLeft=RightToLeft.No;
   aspect.SelectedIndexChanged+=delegate{format=aspect.SelectedIndex;Preview();};
   TextAt(L("عکس یا ویدیوی بدون صدا","Still or silent video"),92);
   var duration=Box(12,132,432,new[]{"PNG","MP4    /    10 s","MP4    /    15 s","MP4    /    30 s"},0);
   var mark=Check(L("نمایش نشان DeskAlive","Include DeskAlive watermark"),185,watermark);
   mark.CheckedChanged+=delegate{watermark=mark.Checked;Preview();};
   TextAt(L("فقط صحنهٔ نمونه ذخیره می‌شود.","Only the sample scene is exported."),226,82);
   var bar=Put(body,new ExportMeter(),12,330,432,6);
   Btn(body,L("ذخیرهٔ خروجی","Export"),12,376,275,async delegate{
    int seconds=new[]{0,10,15,30}[duration.SelectedIndex];
    var size=new[]{new Size(1920,1080),new Size(1080,1080),new Size(1080,1920)}[format];
    using(var d=new SaveFileDialog{Filter=seconds==0?"PNG|*.png":"MP4|*.mp4",FileName="DeskAlive-"+p.Theme+(seconds==0?".png":".mp4")}){
     if(d.ShowDialog(this)!=DialogResult.OK)return;
     busy=true;aspect.Enabled=duration.Enabled=mark.Enabled=false;
     cancel=new CancellationTokenSource();bar.Value=0;
     var token=cancel.Token;
     var progress=new Progress<int>(v=>{if(!bar.IsDisposed&&busy)bar.Value=v;});
     Notice(L("در حال ساخت…","Rendering…"));
     try{
      var file=d.FileName;await Task.Run(()=>ShareScene.Export(file,p,size,seconds,watermark,token,progress));
      bar.Value=100;Notice(L("ذخیره شد","Saved"));
     }catch(OperationCanceledException){Notice(L("لغو شد","Cancelled"));}
     catch(Exception){Notice(L("ذخیره نشد. مسیر، فضای دیسک و Media Foundation را بررسی کن.","Export failed. Check destination, disk space and Media Foundation."));}
     finally{cancel.Dispose();cancel=null;busy=false;aspect.Enabled=duration.Enabled=mark.Enabled=true;}
    }
   },true);
   var stop=Put(body,new Chip{Unit=host.unit,Text=L("لغو","Cancel")},295,376,150,42);
   stop.Click+=delegate{if(cancel!=null)cancel.Cancel();};
  }
  void PlanPage(){
   var originalPlan=host.book.Plans[slot];
   var enabled=Check(L("تغییر خودکار با ساعت محلی این نمایشگر","Daily schedule for this display"),4,originalPlan.Enabled);
   var clocks=new EntryBox[5];var ids=new Choice[5];
   for(int i=0;i<5;i++){
    clocks[i]=Put(body,new EntryBox(host.unit,0,1439,originalPlan.Minutes[i],true){AccessibleName=L("ساعت شروع ","Start time ")+(i+1)},12,48+i*44,110,39);
    ids[i]=Box(132,48+i*44,312,host.fa?Worlds.Fa:Worlds.En,Array.IndexOf(Worlds.Ids,originalPlan.Themes[i]));
   }
   var pin=Check(L("حفظ تنظیمات با شناسهٔ نمایشگر","Keep settings with physical monitors"),270,host.book.Pin);
   var pet=Check(L("پیشی سیاه روی لبهٔ پنجره‌ها و تسک‌بار","Black kitten on windows and taskbar"),311,host.book.Companion);
   TextAt(L("پیشی فقط با والپیپر فعال نمایش داده می‌شود.","The kitten needs an active wallpaper."),351,72);
   Btn(body,L("ذخیره","Save"),12,449,432,delegate{
    if(!Ready())return;
    var plan=new DayPlan{Enabled=enabled.Checked};
    for(int i=0;i<5;i++){
     clocks[i].Commit();plan.Minutes[i]=clocks[i].Value;
     plan.Themes[i]=Worlds.Ids[ids[i].SelectedIndex];
    }
    if(!plan.Valid()){Notice(L("ساعت‌ها باید متفاوت باشند.","Each start time must be different."));return;}
    if(plan.Enabled&&!host.ConfirmTarget(false)||!Ready())return;
    host.book.Plans[slot]=plan;host.book.Pin=pin.Checked;host.book.Companion=pet.Checked;
    host.lastSlot[slot]=-1;host.SaveBook();Close();
   },true);
  }
  void GalleryPage(){
   if(catalog==null)catalog=Gallery.Offline(cache);
   TextAt(L("فهرست تأییدشده","Approved collection")+"   /   "+catalog.Revision,4);
   var list=Put(body,new ListBox{BorderStyle=BorderStyle.None,BackColor=Palette.Panel,ForeColor=Palette.Text,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=D(72),IntegralHeight=false},12,50,432,218);
   list.RightToLeft=RightToLeft.No;
   list.DrawItem+=delegate(object sender,DrawItemEventArgs e){
    if(e.Index<0)return;
    var item=(Gallery.Entry)list.Items[e.Index];var r=e.Bounds;var g=e.Graphics;
    var active=(e.State&DrawItemState.Selected)!=0;
    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    using(var bg=new SolidBrush(Palette.Panel))g.FillRectangle(bg,r);
    using(var path=Studio.Round(Rectangle.Inflate(r,-D(2),-D(3)),D(12)))
    using(var fill=new SolidBrush(active?Palette.Active:Palette.Field))g.FillPath(fill,path);
    int tile=Worlds.Tile(item.Look.Theme);
    var image=new Rectangle(host.fa?r.Right-D(103):D(11),r.Top+D(11),D(92),D(50));
    var state=g.Save();
    using(var clip=Studio.Round(image,D(8)))g.SetClip(clip);
    g.DrawImage(host.catalog,image,new Rectangle(280*(tile%2),158*(tile/2),280,158),GraphicsUnit.Pixel);g.Restore(state);
    var flags=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix;
    if(host.fa)flags|=TextFormatFlags.Right;
    var box=new Rectangle(host.fa?D(14):D(114),r.Top+D(10),r.Width-D(128),D(28));
    TextRenderer.DrawText(g,item.Title,Font,box,active?Palette.Accent:Palette.Text,flags);
    box.Y+=D(24);using(var small=host.Face(13))TextRenderer.DrawText(g,item.Author,small,box,Palette.Muted,flags);
   };
   foreach(var item in catalog.Items)list.Items.Add(item);
   list.SelectedIndexChanged+=delegate{
    var item=list.SelectedItem as Gallery.Entry;if(item==null)return;
    p=item.Look.Copy();Preview();Notice(L("پیش‌نمایش","Preview"));
   };
   TextAt(L("طرح‌های تأییدشده آفلاین هم در دسترس‌اند.","Approved presets work offline."),278,80);
   Btn(body,L("دریافت تازه‌ها","Refresh"),12,378,213,async delegate{
    busy=true;Notice(L("در حال دریافت…","Checking…"));
    try{catalog=await Gallery.Refresh(cache,catalog.Revision);busy=false;Page(3);Notice(L("فهرست به‌روز است.","Collection is current."));}
    catch(Exception){Notice(L("دریافت یا اعتبارسنجی ناموفق بود. فهرست محلی حفظ شد.","Refresh failed. The local collection is unchanged."));}
    finally{busy=false;}
   },true);
   Btn(body,L("ارسال برای بررسی","Submission guide"),232,378,212,delegate{
    MessageBox.Show(this,L("با «ذخیرهٔ طرح» فایل را بساز. در صفحهٔ Issues پروژه، نام نمایشی، عنوان و فایل طرح را در ZIP عمومی بفرست. هیچ فایلی خودکار ارسال نمی‌شود. انتشار بعد از بررسی محتوا و مصرف منابع است.","Save the preset, then open a public GitHub issue with your display name, title and preset ZIP. Nothing is uploaded automatically. Publication requires content and resource review.")+"\nhttps://github.com/sajadp/deskalive/issues","DeskAlive");
   });
  }
 }
}
