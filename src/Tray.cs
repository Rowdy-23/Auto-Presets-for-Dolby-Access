// Copyright (C) 2026 Volodymyr Kikena
// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Linq;

partial class Pilot {
 int matchedPid,knownProfile=-1,pauseKind;
 Guid sessionDevice;
 Process pausedProcess;
 DateTime deadline;
 ToolStripMenuItem pauseMenu,resumeMenu,checkMenu,dailyMenu;
 string[] pauseLabels {get{return new[]{T.Quarter,T.Hour,T.UntilExit,T.UntilRestart};}}
 static string Local(string name){return Path.Combine(Config.Folder,name);}
 void AddTools(ContextMenuStrip menu){
   pauseMenu=new ToolStripMenuItem();resumeMenu=new ToolStripMenuItem();
   AddPauseItems(pauseMenu.DropDownItems);
   resumeMenu.Click+=(s,e)=>Resume();
   checkMenu=new ToolStripMenuItem();checkMenu.Click+=(s,e)=>CheckUpdates(true);
   dailyMenu=new ToolStripMenuItem{Checked=!File.Exists(Local("no-update-check"))};
   dailyMenu.Click+=(s,e)=>{
     try{
       if(dailyMenu.Checked)File.WriteAllText(Local("no-update-check"),"1");
       else File.Delete(Local("no-update-check"));
       dailyMenu.Checked=!dailyMenu.Checked;
     }catch(Exception ex){Log(ex.Message);}
   };
   menu.Items.AddRange(new ToolStripItem[]{pauseMenu,resumeMenu,new ToolStripSeparator(),checkMenu,dailyMenu,new ToolStripSeparator()});
   tray.BalloonTipClicked+=(s,e)=>{if(tray.BalloonTipTitle.StartsWith("Atmos AutoSwitch v"))CheckUpdates(true);else Settings();};
   LocalizeMenu();
 }
 void LocalizeMenu(){
   pauseMenu.Text=T.Pause;resumeMenu.Text=T.Resume;dailyMenu.Text=T.Daily;
   for(int i=0;i<4;i++)pauseMenu.DropDownItems[i].Text=pauseLabels[i];
   RefreshMenu();
 }
 internal bool OnPause {get{return pauseKind!=0;}}
 internal bool CanPause {get{return cfg.Auto&&manual<0&&!busy&&!installing&&!OnPause;}}
 void AddPauseItems(ToolStripItemCollection items){
   for(int i=1;i<=4;i++){int k=i;items.Add(pauseLabels[i-1],null,(s,e)=>{if(CanPause)Pause(k);});}
 }
 void SetSessionItem(ToolStripItemCollection items){
   items[2].Enabled=matchedPid>0;
   items[2].Text=T.UntilExit+(matchedPid>0?" • "+Short(from,36):"");
 }
 void Resume(){EndPause();Tick();RefreshTip();if(options!=null&&!options.IsDisposed)options.RefreshStatus();}
 internal ContextMenuStrip TogglePause(Button anchor){
   if(OnPause){Resume();return null;}
   if(!CanPause)return null;
   var choices=new ContextMenuStrip{Font=anchor.Font,ShowImageMargin=false};
   AddPauseItems(choices.Items);SetSessionItem(choices.Items);Skin.Menu(choices);
   choices.Closed+=(s,e)=>{if(!anchor.IsDisposed)anchor.BeginInvoke(new Action(choices.Dispose));};
   choices.Show(anchor,new System.Drawing.Point(anchor.Width,anchor.Height+4),ToolStripDropDownDirection.BelowLeft);
   return choices;
 }
 void RefreshMenu(){
   pauseMenu.Enabled=CanPause;
   SetSessionItem(pauseMenu.DropDownItems);
   resumeMenu.Visible=pauseKind!=0;
   checkMenu.Text=CheckLabel;checkMenu.Enabled=!checking&&!installing;
 }
 void Pause(int kind){
   if(kind==3){
     try{pausedProcess=Process.GetProcessById(matchedPid);if(pausedProcess.HasExited){EndPause();return;}}
     catch{if(pausedProcess!=null)pausedProcess.Dispose();pausedProcess=null;return;}
   }
   pauseKind=kind;deadline=DateTime.UtcNow.AddMinutes(kind==1?15:60);
   Tick();RefreshTip();if(options!=null&&!options.IsDisposed)options.RefreshStatus();
 }
 void EndPause(){
   if(pausedProcess!=null)pausedProcess.Dispose();
   pausedProcess=null;pauseKind=0;candidate=-9;retry=DateTime.MinValue;
 }
 bool Paused(){
   if(pauseKind==0)return false;
   if(pauseKind==4||(pauseKind==3?!pausedProcess.HasExited:DateTime.UtcNow<deadline))return true;
   EndPause();return false;
 }
 static string Short(string s,int n){
   if(s.Length<=n)return s;
   return s.Substring(0,n-1-(char.IsHighSurrogate(s[n-2])?1:0))+"…";
 }
 internal static string Tip(string state,string preset,string source,string device){
   // NotifyIcon in .NET Framework accepts at most 63 UTF-16 units.
   string heading="Atmos "+Short(state,10)+" · "+Short(preset,12);
   int room=61-heading.Length;
   string name=Short(source,Math.Max(room/2,room-device.Length));
   return heading+"\n"+name+"\n"+Short(device,room-name.Length);
 }
 bool reading;
 int idleProfile=-1,profileGeneration;
 bool liveProfile;
 DateTime lastObservation;
 internal string DisplayStatus {
   get {
     if(status!=T.Idle&&status!=T.Disabled)return status;
     if(idleProfile<0)return status;
     return (liveProfile?T.Profile:T.LastProfile)+" → "+Access.Names[idleProfile];
   }
 }
 void ConfirmProfile(int id){
   profileGeneration++;
   idleProfile=knownProfile=id;liveProfile=true;
   lastObservation=DateTime.UtcNow;
   try{File.WriteAllText(Local("last-profile"),Access.Keys[id]);}catch(Exception ex){Log(ex.Message);}
 }
 internal static int ReadLastProfile(string folder,DateTime after){
   try{
     var files=new DirectoryInfo(folder).GetFiles("DolbyAccess_????????.log")
       .Where(f=>f.LastWriteTimeUtc>after).OrderByDescending(f=>f.LastWriteTimeUtc).Take(3);
     foreach(var f in files){
       using(var stream=new FileStream(f.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
         stream.Position=Math.Max(0,stream.Length-262144);
         using(var reader=new StreamReader(stream)){
           foreach(var line in reader.ReadToEnd().Split('\n').Reverse()){
             const string marker="::Selected profile: ";
             int at=line.IndexOf(marker,StringComparison.Ordinal);
             if(at<0||!line.Contains("AudioPipelineControllerBase"))continue;
             return Array.IndexOf(Access.Keys,line.Substring(at+marker.Length).Trim().ToLowerInvariant());
           }
         }
       }
     }
   }catch(IOException){}catch(UnauthorizedAccessException){}
   return -1;
 }
 void LoadIdleProfile(){
   try{
     var cache=Local("last-profile");
     if(File.Exists(cache)){
       idleProfile=Array.IndexOf(Access.Keys,File.ReadAllText(cache).Trim());
       if(idleProfile>=0)lastObservation=File.GetLastWriteTimeUtc(cache);
     }
   }catch(IOException){}catch(UnauthorizedAccessException){}
   ReadHistory();
 }
 void ReadHistory(){
   var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
      @"Packages\DolbyLaboratories.DolbyAccess_rz1tebttyb220\LocalCache");
   var now=DateTime.UtcNow;
   int id=ReadLastProfile(folder,lastObservation);
   if(id>=0){idleProfile=id;lastObservation=now;}
 }
 DateTime nextRead;
 internal void RefreshMode(){profileGeneration++;nextRead=DateTime.MinValue;applied=-1;ProbeProfile();}
 async void ProbeProfile(){
   if(reading||busy||DateTime.UtcNow<nextRead)return;
   reading=true;nextRead=DateTime.UtcNow.AddSeconds(6);
   try{
     int generation=profileGeneration;
     bool bg=cfg.Background;
     int p=await Task.Run(()=>bg?BackgroundProfiles.Read():Access.VisibleProfile());
     if(busy||generation!=profileGeneration)return;
     if(p>=0){
       if(p!=idleProfile||!liveProfile)ConfirmProfile(p);
     }else{
       liveProfile=false;
       if(bg)idleProfile=knownProfile=-1;
       else if(status==T.Idle||status==T.Disabled)ReadHistory();
     }
     if(options!=null&&!options.IsDisposed)options.RefreshStatus();
   }finally{reading=false;}
 }
 void RefreshTip(){
   ProbeProfile();
   string mode="?",device=T.Unknown;
   try{var id=Spatial.DefaultDevice();device=Spatial.Name(id);mode=T.AtmosState(Spatial.Read(id)==Spatial.Dolby);}catch{}
   string profile=idleProfile>=0?Access.Names[idleProfile]:"—";
   string source=manual>=0?T.Manual:matchedPid>0?from:cfg.Auto?T.Idle:T.Disabled;
   if(pauseKind!=0)source=T.Pause+" • "+source;
   string tip=Tip(mode,profile,source,device);
   if(tray.Text!=tip)tray.Text=tip;
 }
}
