using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

sealed partial class Lagoon {
 int page;
 readonly List<Control> settingsPanel=new List<Control>();
 readonly Chip planQuick=new Chip(),sceneQuick=new Chip();
 readonly Chip back=new Chip(),focus=new Chip(),workStart=new Chip(),workEnd=new Chip();
 readonly Label periodTitle=new Label(),cpuTitle=new Label(),memTitle=new Label();
 readonly Dial cpuCap=new Dial{Minimum=1,Maximum=10},ramCap=new Dial{Minimum=80,Maximum=512};
 void Setting(Control c,int x,int y,int w,int h){
  Place(c,756+x,y,w,h);settingsPanel.Add(c);c.Visible=false;
 }
 void BuildInspector(){
  Setting(back,0,73,46,44);back.Quiet=true;back.Click+=delegate{OpenPage(0);};
  Setting(modeTitle,0,120,344,26);modeTitle.Font=Face(15,true);
  Setting(autoPower,233,149,113,44);Setting(eco,117,149,112,44);Setting(balanced,0,149,114,44);
  autoPower.Glyph=Mark.Auto;eco.Glyph=Mark.Leaf;balanced.Glyph=Mark.Speed;
  autoPower.Click+=delegate{manual=false;CheckPower();Labels();QueueSave();ChangedWorld(false);};
  Setting(cpuTitle,178,206,165,29);Setting(memTitle,0,206,165,29);
  Setting(cpuCap,178,237,166,39);Setting(ramCap,0,237,166,39);
  cpuCap.Changed=delegate{options.Cpu=cpuCap.Value;ChangedWorld(false);};
  ramCap.Changed=delegate{options.Ram=ramCap.Value;ChangedWorld(false);};
  Setting(periodTitle,69,328,275,40);Setting(focus,0,326,53,44);focus.Toggle=true;
  Setting(workStart,176,378,168,42);Setting(workEnd,0,378,168,42);
  workStart.Glyph=workEnd.Glyph=Mark.Clock;
  focus.Click+=delegate{options.Focus=!options.Focus;ChangedWorld();Labels();};
  workStart.Click+=delegate{ChooseHour(true);};workEnd.Click+=delegate{ChooseHour(false);};
  Setting(resources,0,279,344,30);resources.Font=Face(13);resources.TextAlign=ContentAlignment.MiddleCenter;
  Place(autostart,667,10,52,44);autostart.Toggle=true;Place(startupText,723,10,176,44);
  startupText.Font=Face(14,true);startupText.Cursor=Cursors.Hand;startupText.Click+=delegate{ToggleLogin();};
  autostart.Click+=delegate{ToggleLogin();};
  Setting(sceneQuick,176,454,168,44);Setting(planQuick,0,454,168,44);
  sceneQuick.Click+=delegate{OpenWorkshop();};planQuick.Click+=delegate{OpenWorkshop(2);};
  Setting(checkBtn,0,532,164,44);checkBtn.Glyph=Mark.Update;Setting(version,171,527,173,26);
  version.Text="DeskAlive   "+Releases.VersionText;version.Font=Face(14,true);
  checkBtn.Click+=delegate{CheckRelease();};
  Setting(releaseInfo,167,554,177,28);releaseInfo.ForeColor=Muted;releaseInfo.Font=Face(12);
  Setting(privacy,0,593,344,40);privacy.Glyph=Mark.Info;privacy.Quiet=true;privacy.Click+=delegate{UsageInfo();};
  Setting(credit,0,638,344,40);credit.Quiet=true;credit.Font=Face(14);credit.Click+=delegate{Visit(Releases.Author);};
  OpenPage(0);
 }
 void ChooseHour(bool from){
  var anchor=from?workStart:workEnd;
  using(var picker=new Form()){
   picker.FormBorderStyle=FormBorderStyle.FixedDialog;picker.MinimizeBox=picker.MaximizeBox=false;
   picker.ShowInTaskbar=false;picker.StartPosition=FormStartPosition.CenterParent;
   picker.Text=from?T("آغاز تمرکز","Quiet hours begin"):T("پایان تمرکز","Quiet hours end");
   picker.ForeColor=Chip.Ink;picker.BackColor=Paper;picker.ClientSize=new Size(U(416),U(204));
   for(int i=0;i<24;i++){
    int hour=i;var b=new Chip{Unit=unit,Text=hour.ToString("00")+":00",Font=anchor.Font,Selected=hour==(from?options.Start:options.End)};
    b.Bounds=new Rectangle(U(12+i%6*66),U(14+i/6*45),U(62),U(40));
    b.Click+=delegate{if(from)options.Start=hour;else options.End=hour;picker.DialogResult=DialogResult.OK;};
    picker.Controls.Add(b);
   }
   if(picker.ShowDialog(this)==DialogResult.OK){ChangedWorld();Labels();}
  }
 }
 void OpenPage(int next){
  page=next;SuspendLayout();
  foreach(var c in settingsPanel)c.Visible=page==1;
  foreach(var b in tiles)b.Visible=page==0;
  exportQuick.Visible=workshop.Visible=page==0;
  Labels();ResumeLayout();Invalidate();
 }
 void InspectorText(){
  if(page==0)return;
  NameButton(back,T("والپیپرها","Wallpapers"),Mark.Grid,true);
  back.Left=U(fa?756:1056);library.SetBounds(U(fa?810:758),U(73),U(287),U(45));
  NameButton(sceneQuick,T("تنظیمات تم","Scene settings"),Mark.Tune);
  NameButton(planQuick,T("زمان‌بندی","Schedule"),Mark.Clock);
  sceneQuick.Left=U(fa?932:756);planQuick.Left=U(fa?756:932);
  periodTitle.Left=U(fa?825:756);focus.Left=U(fa?756:1047);
  periodTitle.Text=T("کاهش جلوه‌ها در ساعات تمرکز","Reduce effects during quiet hours");
  focus.Text=options.Focus?T("روشن","On"):T("خاموش","Off");focus.Selected=options.Focus;focus.Invalidate();
  focus.AccessibleName=periodTitle.Text+" "+focus.Text;
  autostart.AccessibleName=startupText.Text+" "+autostart.Text;
  workStart.Enabled=workEnd.Enabled=options.Focus;
  workStart.Text=T("از  ","From  ")+options.Start.ToString("00")+":00";
  workEnd.Text=T("تا  ","To  ")+options.End.ToString("00")+":00";
  workStart.Left=U(fa?932:756);workEnd.Left=U(fa?756:932);
  cpuCap.Value=options.Cpu;ramCap.Value=options.Ram;cpuCap.Invalidate();ramCap.Invalidate();
  PerformanceText();
 }
 void PerformanceText(){
  cpuTitle.RightToLeft=memTitle.RightToLeft=RightToLeft.No;
  cpuTitle.Text="CPU   "+options.Cpu+" %";memTitle.Text="RAM   "+options.Ram+" MiB";
  cpuTitle.TextAlign=memTitle.TextAlign=ContentAlignment.MiddleCenter;
  cpuCap.AccessibleName=cpuTitle.Text;ramCap.AccessibleName=memTitle.Text;
  hints.SetToolTip(cpuCap,T("آستانهٔ کاهش جلوه‌ها","Reduce detail above this CPU target"));
  hints.SetToolTip(ramCap,T("آستانهٔ کاهش جلوه‌ها","Reduce detail above this memory target"));
 }
}
