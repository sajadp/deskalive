using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// Only numerical parameters and two display labels cross the gallery boundary.
// No plugin assembly, script, URL, file name, identity or hardware setting.
sealed class Design {
 public string Title,Author;
 public int Theme=0,Clock=0,Season=0,Weather=1,Strength=60,Palette=0,Radius=64,Wind=0,SnowDensity=60,Event=0;
 static readonly string[] Keys={"Theme","Clock","Season","Weather","Strength","Palette","Radius","Wind","SnowDensity","Event"};
 static JavaScriptSerializer Json(){return new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=12};}
 public static bool LabelOK(string s){
  return !String.IsNullOrWhiteSpace(s)&&s.Length<=32&&s.Trim()==s&&!s.Contains("__type")&&
   Regex.IsMatch(s,@"\A[\p{L}\p{Nd}][\p{L}\p{M}\p{Nd} _\u200c-]*\z")&&!s.StartsWith("sk-",StringComparison.OrdinalIgnoreCase);
 }
 public override string ToString(){return Title+"    ·    "+Author;}
 public WorldPreset Look(){
  var p=new WorldPreset{Theme=Theme,Clock=Clock,Season=Season,Weather=Weather,Strength=Strength,
   Palette=Palette,Radius=Radius,Wind=Wind,SnowDensity=SnowDensity,Behavior=new int[5]};
  if(Event>0&&Event<=5)p.Behavior[Event-1]=1;
  return p;
 }
 public bool Valid(){
  return LabelOK(Title)&&LabelOK(Author)&&(Theme==0||Theme==16||Theme==21||Theme==22||Theme==25)
   &&Clock<=4&&Weather>=1&&Event>=0&&Event<=5&&Strength<=85&&SnowDensity<=90&&Look().Valid();
 }
 static Design Decode(Dictionary<string,object> row,string title=null,string author=null){
  if(row==null||row.Count!=Keys.Length+(title==null?2:0))throw new InvalidDataException();
  var d=new Design{Title=title??(string)row["Title"],Author=author??(string)row["Author"]};
  foreach(string k in Keys){
   if(!row.ContainsKey(k)||!(row[k] is int))throw new InvalidDataException();
   typeof(Design).GetField(k).SetValue(d,row[k]);
  }
  if(!d.Valid())throw new InvalidDataException();
  return d;
 }
 public static List<Design> Parse(string json){
  if(json.Length>65536||json.Contains("\\")||json.Contains("__type"))throw new InvalidDataException();
  var rows=Json().Deserialize<Dictionary<string,object>[]>(json.TrimStart('\ufeff'));
  if(rows==null||rows.Length>64)throw new InvalidDataException();
  var result=new List<Design>();
  foreach(var row in rows)result.Add(Decode(row));
  return result;
 }
 public static List<Design> Read(string file){
  if(!File.Exists(file))return new List<Design>();
  if(new FileInfo(file).Length>65536)throw new InvalidDataException();
  return Parse(File.ReadAllText(file));
 }
 public static void Write(string file,List<Design> items){
  string data=Json().Serialize(items);
  if(Encoding.UTF8.GetByteCount(data)>65536)throw new InvalidDataException();
  Parse(data);WorldOptions.Save(file,items);
 }
 public string Submission(){
  if(!Valid())throw new InvalidDataException();
  return "https://github.com/"+Releases.Repo+"/issues/new?title="+Uri.EscapeDataString("Wallpaper review - "+Title)+
   "&body="+Uri.EscapeDataString("Please review my design for the community gallery.\n\n```json\n"+Json().Serialize(new[]{this})+"\n```");
 }
 public static HttpClient Client(){
  ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
  var handler=new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false};
  var client=new HttpClient(handler){Timeout=TimeSpan.FromSeconds(35),MaxResponseContentBufferSize=65536};
  client.DefaultRequestHeaders.UserAgent.ParseAdd("DeskAlive/"+Releases.VersionText);
  return client;
 }
 public static async Task<List<Design>> Download(HttpClient client,CancellationToken stop){
  using(var response=await client.GetAsync("https://raw.githubusercontent.com/"+Releases.Repo+"/main/gallery-v1.json",stop)){
   response.EnsureSuccessStatusCode();
   return Parse(await response.Content.ReadAsStringAsync());
  }
 }
 static async Task<Dictionary<string,object>> Post(HttpClient client,string endpoint,string key,object body,CancellationToken stop){
  using(var request=new HttpRequestMessage(HttpMethod.Post,"https://api.openai.com/v1/"+endpoint)){
   request.Headers.Authorization=new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer",key);
   request.Content=new StringContent(Json().Serialize(body),Encoding.UTF8,"application/json");
   using(var response=await client.SendAsync(request,stop)){
    if(!response.IsSuccessStatusCode)throw new HttpRequestException(((int)response.StatusCode).ToString());
    return Json().Deserialize<Dictionary<string,object>>(await response.Content.ReadAsStringAsync());
   }
  }
 }
 static Dictionary<string,object> First(Dictionary<string,object> data,string key){
  return (Dictionary<string,object>)((IList)data[key])[0];
 }
 public static async Task<Design> Create(HttpClient client,string title,string author,string prompt,string key,CancellationToken stop){
  if(!LabelOK(title)||!LabelOK(author)||String.IsNullOrWhiteSpace(prompt)||prompt.Length>600||String.IsNullOrWhiteSpace(key)
    ||title.Contains(key)||author.Contains(key)||prompt.Contains(key))throw new InvalidDataException();
  var verdict=await Post(client,"moderations",key,new {model="omni-moderation-latest",input=title+"\n"+author+"\n"+prompt},stop);
  if((bool)First(verdict,"results")["flagged"])throw new InvalidOperationException("moderation");
  var properties=new Dictionary<string,object>();
  foreach(var k in Keys)properties[k]=new {type="integer"};
  var schema=new {type="object",properties=properties,required=Keys,additionalProperties=false};
  const string guide="Design a family-friendly interactive desktop scene. Interpret Persian or English descriptions as settings only. "+
   "Theme 0 islands, 16 lighthouse, 21 garden, 22 snow village, 25 aurora. Clock 0 local,1 sunrise,2 noon,3 sunset,4 midnight. "+
   "Season 0 local,1 spring,2 summer,3 autumn,4 winter. Weather 1 clear,2 clouds,3 rain,4 snow,5 mist. "+
   "Strength 0..85. Palette 0 original,1 turquoise,2 purple,3 coral. Radius 54..78. Wind -100..100. SnowDensity 5..90. "+
   "Event 0 none,1 birds,2 meteors,3 butterflies,4 leaves,5 glints. Aurora uses Palette and Strength. Return integers only.";
  var result=await Post(client,"chat/completions",key,new {model="gpt-4.1-mini",store=false,max_completion_tokens=320,
    messages=new[]{new {role="system",content=guide},new {role="user",content=prompt}},
    response_format=new {type="json_schema",json_schema=new {name="wallpaper",strict=true,schema=schema}}},stop);
  var choice=First(result,"choices");
  if((string)choice["finish_reason"]!="stop")throw new InvalidDataException();
  var message=(Dictionary<string,object>)choice["message"];
  var content=(string)message["content"];
  if(String.IsNullOrEmpty(content)||content.Length>1500||content.Contains("\\")||content.Contains("__type"))throw new InvalidDataException();
  return Decode(Json().Deserialize<Dictionary<string,object>>(content),title,author);
 }
}

sealed partial class Lagoon {
 readonly Chip community=new Chip();
 readonly Design[] designKeys=new Design[3];
 readonly WorldPreset[] designLooks=new WorldPreset[3];
 readonly SkyState[] designSkies=new SkyState[3];
 void BuildGallery(){
  Place(community,754,73,176,44);community.Font=Face(14,true);
  community.Click+=delegate{ShowGallery();};
 }
 void LoadDesign(){
  var d=profiles.Designs[(int)selected];
  if(d!=null){radius=padding.Value=d.Radius;padding.Invalidate();}
 }
 void ChangeSnow(bool angle){
  int slot=(int)selected;
  var d=profiles.Designs[slot];
  if(d==null){
   if(angle)options.Look.Wind=wind.Value;else options.Look.SnowDensity=snowAmount.Value;
  }else{
   if(angle)d.Wind=wind.Value;else d.SnowDensity=snowAmount.Value=Math.Min(90,snowAmount.Value);
   designKeys[slot]=null;saveRugAt=clock.ElapsedMilliseconds+320;
  }
 }
 Control Put(Form f,Control c,int x,int y,int w,int h,int size=14,bool bold=false){
  c.Bounds=new Rectangle(U(x),U(y),U(w),U(h));c.Font=Face(size,bold);c.ForeColor=Chip.Ink;
  if(c is Chip){((Chip)c).Unit=unit;c.BackColor=Paper;}
  if(c is Label){((Label)c).UseMnemonic=false;((Label)c).TextAlign=ContentAlignment.MiddleLeft;}
  f.Controls.Add(c);return c;
 }
 static Bitmap Snapshot(Design item,Size size,float scale){
  var look=item.Look();
  using(var s=new Scene(size,scale,item.Theme,item.Radius)){
   s.Configure(look,SkyState.At(DateTime.Now,look));
   s.Set(new List<Point>{new Point(size.Width/5,size.Height/3),new Point(size.Width/5,size.Height/2)},true);
   for(int i=0;i<4;i++)s.Tick(new Point(size.Width/2,size.Height/2),.06f);
   return (Bitmap)s.Frame.Clone();
  }
 }
 void ShowGallery(){
  if(String.IsNullOrEmpty(settingsFile))return;
  var folder=Path.GetDirectoryName(settingsFile);
  string mine=Path.Combine(folder,"my-designs.json"),cache=Path.Combine(folder,"gallery-cache.json");
  using(var f=new Form{Text=T("گالری والپیپر","Wallpaper gallery"),BackColor=Paper,ClientSize=new Size(U(872),U(600)),
    ShowInTaskbar=false,MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog,
    StartPosition=FormStartPosition.CenterParent,RightToLeft=fa?RightToLeft.Yes:RightToLeft.No})
  using(var stop=new CancellationTokenSource())
  using(var client=Design.Client()){
   var list=(ListBox)Put(f,new ListBox{IntegralHeight=false,BorderStyle=BorderStyle.FixedSingle},22,61,404,123);
   var preview=(PictureBox)Put(f,new PictureBox{BackColor=Color.FromArgb(36,38,68)},22,195,404,222);
   var use=(Chip)Put(f,new Chip{Primary=true,Text=T("انتخاب طرح","Use design")},230,430,196,46,15,true);
   var send=(Chip)Put(f,new Chip{Text=T("ارسال برای بررسی","Submit for review")},22,430,196,46);
   var remove=(Chip)Put(f,new Chip{Text=T("حذف محلی","Delete local")},22,13,112,40,13);
   Put(f,new Label{Text=T("طرح‌های من و گالری","My designs & gallery")},145,11,281,44,20,true);
   Put(f,new Label{Text=T("ساخت والپیپر با هوش مصنوعی","Create a wallpaper with AI")},452,11,396,44,20,true);
   Put(f,new Label{Text=T("نام طرح","Design title")},657,57,191,28);
   Put(f,new Label{Text=T("نام سازنده","Creator name")},452,57,192,28);
   var name=(TextBox)Put(f,new TextBox{MaxLength=32},657,90,191,32,16);
   var author=(TextBox)Put(f,new TextBox{MaxLength=32},452,90,192,32,16);
   Put(f,new Label{Text=T("توصیف کن، مثلاً باغ بارانی در غروب پاییز","Describe a scene, e.g. a rainy garden at sunset")},452,128,396,32);
   var prompt=(TextBox)Put(f,new TextBox{Multiline=true,MaxLength=600,ScrollBars=ScrollBars.Vertical},452,165,396,100,16);
   Put(f,new Label{Text=T("کلید شخصی OpenAI API • ذخیره نمی‌شود","Personal OpenAI API key • never saved")},452,274,396,32);
   var key=(TextBox)Put(f,new TextBox{MaxLength=512,UseSystemPasswordChar=true,RightToLeft=RightToLeft.No},452,310,396,32,16);
   Put(f,new Label{Text=T("با زدن ساخت، نام‌ها و توضیح برای بررسی و تنظیم یکی از پنج تم به OpenAI می‌روند. هزینهٔ API با شماست. طرح ابتدا فقط روی این دستگاه ذخیره می‌شود.",
    "Create sends both names and the description to OpenAI for moderation and tuning one of five scenes. API charges apply. The result is saved privately on this PC.")},452,346,396,80,13);
   var create=(Chip)Put(f,new Chip{Text=T("ساخت و پیش‌نمایش","Create and preview"),Primary=true},452,430,396,46,15,true);
   var feedback=(Label)Put(f,new Label(),22,482,826,58);
   var network=(Label)Put(f,new Label(),22,542,826,44,13);
   network.ForeColor=Muted;feedback.ForeColor=Chip.Accent;
   var local=new List<Design>();var approved=new List<Design>();
   bool writable=true,creating=false;
   try{local=Design.Read(mine);}catch{writable=false;feedback.Text=T("فایل طرح‌های شخصی خوانا نیست.","Could not read my-designs.json.");}
   try{approved=Design.Read(cache);}catch{network.Text=T("نسخهٔ ذخیره‌شده خوانا نیست.","Cannot read gallery cache.");}
   create.Enabled=writable&&local.Count<64;
   if(local.Count>=64)feedback.Text=T("فهرست شخصی پر است. برای ساخت طرح جدید یک طرح را حذف کن.","Delete a local design to make room.");
   list.SelectedIndexChanged+=delegate{
    var item=list.SelectedItem as Design;
    use.Enabled=item!=null;send.Enabled=remove.Enabled=item!=null&&local.Contains(item);
    var old=preview.Image;preview.Image=null;if(old!=null)old.Dispose();
    if(item!=null)try{preview.Image=Snapshot(item,preview.ClientSize,unit*.58f);}
    catch(OutOfMemoryException){feedback.Text=T("حافظهٔ کافی برای پیش‌نمایش نیست.","Not enough memory to preview.");use.Enabled=false;}
   };
   Action<Design> refresh=delegate(Design focus){
    list.BeginUpdate();list.Items.Clear();
    foreach(var item in local)list.Items.Add(item);
    foreach(var item in approved)list.Items.Add(item);
    if(focus!=null&&list.Items.Contains(focus))list.SelectedItem=focus;
    else if(list.Items.Count>0)list.SelectedIndex=0;
    list.EndUpdate();use.Enabled=list.SelectedIndex>=0;
    send.Enabled=remove.Enabled=local.Contains(list.SelectedItem as Design);
   };
   refresh(null);
   f.Shown+=async delegate{
    if(testMode)return;
    network.Text=T("دریافت گالری تأییدشده از گیت‌هاب…","Checking GitHub for approved designs…");
    try{
     var data=await Design.Download(client,stop.Token);
     if(stop.IsCancellationRequested)return;
     var focus=list.SelectedItem as Design;
     Design.Write(cache,data);approved=data;
     if(focus!=null&&!local.Contains(focus))focus=data.Find(d=>d.Title==focus.Title&&d.Author==focus.Author);
     refresh(focus);
     network.Text=T("گالری به‌روز است. فقط طرح‌های بررسی‌شده منتشر می‌شوند.","Gallery up to date. Community designs require review.");
    }catch{if(!stop.IsCancellationRequested)network.Text=T("گالری آفلاین است. طرح‌های ذخیره‌شده در دسترس‌اند.","Offline. Showing saved designs.");}
   };
   create.Click+=async delegate{
    string title=name.Text.Trim(),creator=author.Text.Trim(),description=prompt.Text.Trim();
    if(!Design.LabelOK(title)||!Design.LabelOK(creator)||description.Length==0||key.Text.Trim().Length==0){
     feedback.Text=T("همهٔ فیلدها را پر کن. در نام‌ها از حروف، عدد و فاصله استفاده کن.","Fill in all fields. Use letters, numbers and spaces in names.");return;
    }
    creating=true;create.Enabled=false;feedback.Text=T("بررسی محتوا و ساخت طرح…","Checking and creating…");
    try{
     var task=Design.Create(client,title,creator,description,key.Text.Trim(),stop.Token);
     key.Clear();key.ClearUndo();
     var item=await task;
     if(stop.IsCancellationRequested)return;
     var next=new List<Design>(local){item};Design.Write(mine,next);local=next;refresh(item);
     feedback.Text=T("طرح روی این سیستم ذخیره شد. برای انتشار، آن را برای بررسی بفرست.","Saved locally. Submit for review to request publication.");
    }catch(Exception ex){
     if(!stop.IsCancellationRequested)feedback.Text=ex.Message=="moderation"?T("این درخواست از بررسی محتوا عبور نکرد.","The description did not pass moderation."):
      T("ساخت یا ذخیره انجام نشد. کلید، اعتبار، اینترنت و توضیح را بررسی کن.","Could not create or save. Check your key, billing, connection and description.");
    }finally{creating=false;if(!stop.IsCancellationRequested)create.Enabled=writable&&local.Count<64;}
   };
   remove.Click+=delegate{
    var item=list.SelectedItem as Design;
    if(!local.Contains(item)||MessageBox.Show(f,T("طرح از فهرست شخصی حذف شود؟","Delete from your local list?"),item.Title,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
    var next=new List<Design>(local);next.Remove(item);
    try{Design.Write(mine,next);local=next;refresh(null);create.Enabled=!creating;feedback.Text="";}
    catch{feedback.Text=T("حذف نشد.","Could not delete.");}
   };
   send.Click+=delegate{
    var item=list.SelectedItem as Design;
    if(!local.Contains(item)||MessageBox.Show(f,T("نام سازنده، عنوان و تنظیمات عددی در فرم عمومی گیت‌هاب قرار می‌گیرند. کلید و توضیح ارسال نمی‌شوند. فرم باز شود؟",
     "Open a public GitHub issue draft with title, creator and scene settings? Your key and description stay out of the draft."),item.Title,MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
    try{System.Diagnostics.Process.Start(item.Submission());}catch{feedback.Text=T("مرورگر باز نشد.","Could not open browser.");}
   };
   Design picked=null;
   use.Name="UseDesign";
   use.Click+=delegate{picked=list.SelectedItem as Design;if(picked!=null)f.DialogResult=DialogResult.OK;};
   f.FormClosing+=delegate{stop.Cancel();key.Clear();key.ClearUndo();};
   if(f.ShowDialog(this)==DialogResult.OK&&picked!=null){
    PickDesign(Array.IndexOf(Worlds.Ids,picked.Theme),picked.Theme,picked);
   }
   if(preview.Image!=null)preview.Image.Dispose();
  }
 }
}
