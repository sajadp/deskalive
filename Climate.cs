using System;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

sealed class WorldOptions {
 public WorldPreset Look=new WorldPreset();
 public bool Focus,Listen,Manual,Eco,Restorable;
 public int Audio=2;
 public int Start=9,End=17,Cpu=3,Ram=240,Gain=55;
 public string City="";
 public bool Valid(){
  return Audio>=0&&Audio<=2&&Look!=null&&Look.Valid()&&Start>=0&&Start<=23&&End>=0&&End<=23&&Cpu>=1&&Cpu<=10&&Ram>=80&&Ram<=512
   &&Gain>=0&&Gain<=100&&City!=null&&City.Length<=80&&City.IndexOfAny(new[]{'\r','\n','\0'})<0;
 }
 public bool Working(int hour){
  return Focus&&(Start==End||(End>Start?hour>=Start&&hour<End:hour>=Start||hour<End));
 }
 static T Read<T>(string path){
  var serializer=new JavaScriptSerializer{MaxJsonLength=8192,RecursionLimit=6};
  using(var s=File.OpenRead(path)){
   if(s.Length>8192)throw new InvalidDataException();
   var data=new byte[(int)s.Length];
   using(var b=new BinaryReader(s)){
    if(b.Read(data,0,data.Length)!=data.Length)throw new InvalidDataException();
   }
   string json=new UTF8Encoding(false,true).GetString(data).TrimStart('\ufeff');
   if(json.IndexOf("__type",StringComparison.OrdinalIgnoreCase)>=0)throw new InvalidDataException();
   if(typeof(T)==typeof(WorldPreset)){
    var obj=serializer.Deserialize<System.Collections.Generic.Dictionary<string,object>>(json);
    if(obj==null||!obj.ContainsKey("Schema")||!obj.ContainsKey("Theme")||!obj.ContainsKey("Behavior"))throw new InvalidDataException();
    foreach(var key in obj.Keys){
     var field=typeof(WorldPreset).GetField(key);
     if(field==null||key!="Behavior"&&!(obj[key] is int))throw new InvalidDataException();
    }
   }
   return serializer.Deserialize<T>(json);
  }
 }
 public static WorldOptions Load(string path){
  if(path!=null&&File.Exists(path))try{
   var v=Read<WorldOptions>(path);if(v!=null&&v.Valid())return v;
  }catch(Exception){}
  return new WorldOptions();
 }
 public static WorldPreset Import(string path){
  var v=Read<WorldPreset>(path);
  if(v==null||!v.Valid())throw new InvalidDataException();
  return v;
 }
 public static void Save(string path,object data){
  if(String.IsNullOrEmpty(path))throw new InvalidDataException();
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   File.WriteAllText(tmp,new JavaScriptSerializer().Serialize(data),new UTF8Encoding(false));
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }finally{if(File.Exists(tmp))File.Delete(tmp);}
 }
}
