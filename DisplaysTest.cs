using System;
using System.IO;
using System.Drawing;
using System.Reflection;
class DisplayTest {
 [STAThread] static void Main(){using(var form=new Lagoon())form.CheckDisplays();}
}
sealed partial class Lagoon {
 public void CheckDisplays(){
  choicesFile=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".json");
  login=false;
  try{
   choices=new Choices();
   UseChoice(1);Pick(0,10);
   UseChoice(2);Pick(1,13);
   AddView(new Rectangle(0,0,960,540),1,1);
   AddView(new Rectangle(-960,0,960,540),2,1);
   var a=panels[0];var b=panels[1];
   if(b.Local(new Point(-800,100))!=new Point(160,100))throw new Exception("origin");
   foreach(var panel in panels){panel.view.Set(new System.Collections.Generic.List<Point>(),true);panel.view.Tick(Point.Empty,.04f);}
   Pick(0,20);
   var field=typeof(Scene).GetField("theme",BindingFlags.NonPublic|BindingFlags.Instance);
   foreach(var panel in panels){
    var theme=field.GetValue(panel.view);
    if((int)theme.GetType().GetField("Id").GetValue(theme)!=(panel.slot==1?10:20))throw new Exception("theme");
   }
   choices=new Choices();LoadChoices();
   if(target!=2||chosen!=20||choices.Themes[1]!=10||choices.Themes[0]!=13)throw new Exception("save");
   Console.WriteLine("Independent themes, negative origin, saved choices and span OK");
  }finally{End();File.Delete(choicesFile);}
 }
}
