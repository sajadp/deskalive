using System;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

sealed partial class Lagoon {
 int page;
 readonly List<Control> settingsPanel=new List<Control>();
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
  Setting(periodTitle,69,303,275,40);Setting(focus,0,302,53,44);focus.Toggle=true;
  Setting(workStart,176,346,168,42);Setting(workEnd,0,346,168,42);
  workStart.Glyph=workEnd.Glyph=Mark.Clock;
  focus.Click+=delegate{options.Focus=!options.Focus;ChangedWorld();Labels();};
  workStart.Click+=delegate{ChooseHour(true);};workEnd.Click+=delegate{ChooseHour(false);};
  Place(autostart,531,10,55,44);autostart.Toggle=true;Place(startupText,589,10,218,44);
  startupText.Font=Face(14,true);startupText.Cursor=Cursors.Hand;startupText.Click+=delegate{ToggleLogin();};
  autostart.Click+=delegate{ToggleLogin();};
  Setting(checkBtn,0,458,164,44);checkBtn.Glyph=Mark.Update;Setting(version,171,455,173,26);
  version.Text="DeskAlive   "+Releases.VersionText;version.Font=Face(14,true);
  checkBtn.Click+=delegate{CheckRelease();};
  Setting(releaseInfo,167,481,177,28);releaseInfo.ForeColor=Muted;releaseInfo.Font=Face(12);
  Setting(privacy,0,528,344,43);privacy.Glyph=Mark.Info;privacy.Quiet=true;privacy.Click+=delegate{UsageInfo();};
  Setting(credit,0,587,344,52);credit.Font=Face(14,true);credit.Click+=delegate{Visit(Releases.Author);};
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
  workshop.Visible=page==0;
  Labels();ResumeLayout();Invalidate();
 }
 void InspectorText(){
  if(page==0)return;
  NameButton(back,T("والپیپرها","Wallpapers"),Mark.Grid,true);
  back.Left=U(fa?756:1056);library.SetBounds(U(fa?810:758),U(73),U(287),U(45));
  periodTitle.Text=T("کم‌مصرف در ساعات کار","Eco during work hours");
  focus.Text=options.Focus?T("روشن","On"):T("خاموش","Off");focus.Selected=options.Focus;focus.Invalidate();
  focus.AccessibleName=periodTitle.Text+" "+focus.Text;
  autostart.AccessibleName=startupText.Text+" "+autostart.Text;
  workStart.Text=T("از  ","From  ")+options.Start.ToString("00")+":00";
  workEnd.Text=T("تا  ","To  ")+options.End.ToString("00")+":00";
  workStart.Left=U(fa?932:756);workEnd.Left=U(fa?756:932);
  cpuCap.Value=options.Cpu;ramCap.Value=options.Ram;cpuCap.Invalidate();ramCap.Invalidate();
  PerformanceText();
 }
 void PerformanceText(){
  cpuTitle.RightToLeft=memTitle.RightToLeft=RightToLeft.No;
  cpuTitle.Text="CPU   "+options.Cpu+" %";memTitle.Text="RAM   "+options.Ram+" MiB";
  cpuCap.AccessibleName=cpuTitle.Text;ramCap.AccessibleName=memTitle.Text;
  hints.SetToolTip(cpuCap,T("آستانهٔ کاهش جلوه‌ها","Reduce detail above this CPU target"));
  hints.SetToolTip(ramCap,T("آستانهٔ کاهش جلوه‌ها","Reduce detail above this memory target"));
 }
}
