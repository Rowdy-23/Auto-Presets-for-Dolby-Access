// Copyright (C) 2026 Volodymyr Kikena
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Windows.Forms;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Xml.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using Timer=System.Windows.Forms.Timer;

public class Rule {
 public string SteamId;
 public string Exe;
 public string DisplayName;
 public int Profile;
 public int Atmos; // 0 inherit, 1 headphones, 2 off
 public Rule(){}
 public Rule(string e,int p){Exe=e;Profile=p;}
}
public class Config {
 public string Language="en";
 public string Theme="dark";
 public bool Background=false;
 public bool Auto=true, Restore=true, Steam=true;
 public int Delay=2;
 public Rule[] Rules;
 public Rule[] SteamHistory=new Rule[0];
 public string[] HiddenGames=new string[0];
 public static Config Defaults(){return new Config{Language="en",Rules=new[]{
 new Rule("mpv",1),new Rule("vlc",1),new Rule("mpc-hc64",1),new Rule("PotPlayerMini64",1),
 new Rule("Spotify",2),new Rule("AIMP",2),new Rule("foobar2000",2)}};}
 public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PresetPilot");
 public static string FileName=Path.Combine(Folder,"settings.xml");
 public static Config Load(){
  if(File.Exists(FileName))using(var f=File.OpenRead(FileName)){
   var loaded=(Config)new XmlSerializer(typeof(Config)).Deserialize(f);
   SteamLibrary.Migrate(loaded);return loaded;
  }
  var c=Defaults();c.Save();return c;
 }
 public void Save(){
  Directory.CreateDirectory(Folder);
  string tmp=FileName+".new";
  using(var f=File.Create(tmp))new XmlSerializer(typeof(Config)).Serialize(f,this);
  if(File.Exists(FileName))File.Replace(tmp,FileName,FileName+".bak");else File.Move(tmp,FileName);
 }
}
partial class Pilot:ApplicationContext {
 public Config cfg;
 public string status=T.Idle;
 public bool busy;
 public int manual=-1;
 Guid profileDevice;
 int previous=-1,applied=-1,candidate=-9;
 string last="",from="";
 DateTime since=DateTime.MinValue,retry=DateTime.MinValue;
 NotifyIcon tray=new NotifyIcon();
 Timer timer=new Timer{Interval=1200};
 Options options;
 public static Screen Target(){return Access.PreferredDisplay(Screen.AllScreens);}
 static string LogFile=Path.Combine(Config.Folder,"status.log");
 public static void Log(string s){try{Directory.CreateDirectory(Config.Folder);if(File.Exists(LogFile)&&new FileInfo(LogFile).Length>150000)File.Delete(LogFile);File.AppendAllText(LogFile,DateTime.Now.ToString("s")+" "+s+Environment.NewLine);}catch{}}
 void Status(string s){if(status!=s){status=s;Log(s);if(options!=null)options.RefreshStatus();}}
 public static string Normalize(string n){return n.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)?n.Substring(0,n.Length-4):n;}
 static bool SteamGame(int pid,string name){
  if(new[]{"obs64","steam","steamwebhelper","wallpaper32","wallpaper64","losslessscaling","soundpad","gameoverlayui","launcher","crashreportclient","steamerrorreporter","steamservice","vrmonitor","beam-eye-tracker"}.Contains(name,StringComparer.OrdinalIgnoreCase))return false;
  try{using(var p=Process.GetProcessById(pid)){
    string path=p.MainModule.FileName.ToLowerInvariant();
    if(!path.Contains(@"\steamapps\common\"))return false;
    return !new[]{@"\lossless scaling\",@"\wallpaper_engine\",@"\obs studio\",@"\soundpad\",@"\beam eye tracker\",@"\steamworks shared\"}.Any(x=>path.Contains(x));
  }}catch{return false;}
 }
 readonly Spatial spatial=new Spatial();
 int requestedMode;
 string Matched(Rule r,int pid){
  if(r.Atmos==1||r.Atmos==2)requestedMode=r.Atmos;
  matchedPid=pid;last=r.Exe;
  if(!string.IsNullOrEmpty(r.DisplayName))return r.DisplayName;
  return Titles.Running(r.Exe,pid);
 }
 int Match(){
  int pid;Access.GetWindowThreadProcessId(Access.GetForegroundWindow(),out pid);
  var active=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
  var ids=new Dictionary<int,string>();
  string fore="";
  Access.EnumWindows(delegate(IntPtr h,IntPtr ignored){
    if(!Access.IsWindowVisible(h))return true;
    try{int id;Access.GetWindowThreadProcessId(h,out id);
     string name;if(!ids.TryGetValue(id,out name)){
       using(var proc=Process.GetProcessById(id))name=proc.ProcessName;
       ids[id]=name;
     }
     if(id==pid)fore=name;
    if((name==last||cfg.Rules.Any(q=>q.Exe.Equals(name,StringComparison.OrdinalIgnoreCase)))&&Access.Title(h).Length>0)active[name]=id;
    }catch{}return true;
  },IntPtr.Zero);
  foreach(int old in gameOutputs.Keys.Where(k=>!ids.ContainsKey(k)).ToArray())gameOutputs.Remove(old);
  var r=cfg.Rules.FirstOrDefault(x=>x.Exe.Equals(fore,StringComparison.OrdinalIgnoreCase));
  if(r!=null){from=Matched(r,pid);return r.Profile;}
  if(cfg.Steam&&fore!=""&&SteamGame(pid,fore)){last=fore;matchedPid=pid;from=Titles.Running(fore,pid);return 0;}
  if(last!=""&&active.ContainsKey(last)){
    r=cfg.Rules.FirstOrDefault(x=>x.Exe.Equals(last,StringComparison.OrdinalIgnoreCase));
    if(r!=null){from=Matched(r,active[last]);return r.Profile;}
    if(cfg.Steam&&SteamGame(active[last],last)){matchedPid=active[last];from=Titles.Running(last,matchedPid);return 0;}
  }
  last="";
  r=cfg.Rules.FirstOrDefault(x=>active.ContainsKey(x.Exe));
  if(r!=null){from=Matched(r,active[r.Exe]);return r.Profile;}
  from="";return -1;
 }
 public void Reset(){candidate=-9;applied=-1;last="";retry=DateTime.MinValue;manual=-1;}
 public void Choose(int m){
  if(busy||installing)return;
  if(m>=0&&options!=null&&options.BackgroundPending){
    MessageBox.Show(options,T.SaveBackground,"Atmos AutoSwitch",MessageBoxButtons.OK,MessageBoxIcon.Information);return;
  }
  EndPause();Reset();manual=m;
  if(m<0){cfg.Auto=true;cfg.Save();}else ClearRestore();
  if(options!=null)options.ModeChanged(m);
  Tick();
 }
 int expectedProfile=-1;
 string RestorePath {get{return Local("pending-profile.txt");}}
 void ClearRestore(){
   previous=expectedProfile=-1;profileDevice=Guid.Empty;
   try{File.Delete(RestorePath);}catch(Exception ex){Log(ex.Message);}
 }
 void LoadRestore(){
   try{
     if(!File.Exists(RestorePath))return;
     if(!cfg.Restore||!cfg.Auto){ClearRestore();return;}
     string[] data=File.ReadAllLines(RestorePath);
     Guid id;
     if(data.Length!=3||!Guid.TryParse(data[0],out id)||id==Guid.Empty)return;
     int start=Array.IndexOf(Access.Keys,data[1]),lastSet=Array.IndexOf(Access.Keys,data[2]);
     if(start<0||lastSet<0)return;
     previous=start;expectedProfile=lastSet;profileDevice=id;
   }catch(Exception ex){Log(ex.Message);}
 }
 void RememberRestore(Guid device,int current,int goal){
   if(device==Guid.Empty)throw new IOException(T.ChangedOutput);
   if(previous>=0&&profileDevice!=device)throw new IOException(T.ChangedOutput);
   int start=previous>=0&&current==expectedProfile?previous:current;
   if(start==goal&&current==goal){if(previous>=0)ClearRestore();return;}
   string tmp=RestorePath+".new";
   Directory.CreateDirectory(Config.Folder);
   File.WriteAllLines(tmp,new[]{device.ToString(),Access.Keys[start],Access.Keys[goal]});
   if(File.Exists(RestorePath))File.Replace(tmp,RestorePath,null);else File.Move(tmp,RestorePath);
   previous=start;expectedProfile=goal;profileDevice=device;
 }
 readonly Dictionary<int,Guid> gameOutputs=new Dictionary<int,Guid>();
 internal bool AcceptDevice(int pid,Guid id){
  if(!gameOutputs.TryGetValue(pid,out sessionDevice))gameOutputs[pid]=sessionDevice=id;
  return id==sessionDevice;
 }
 void Tick(){
  if(busy||installing)return;
  if(Paused()){Status(T.Pause+" • "+pauseLabels[pauseKind-1]);return;}
  int want;requestedMode=0;matchedPid=0;
  if(Target()==null){Status(T.NoDisplay);return;}
  if(manual>=0){from=T.Manual;want=manual;}
  else if(cfg.Auto)want=Match();else {gameOutputs.Clear();if(spatial.Active){if(DateTime.UtcNow>=retry)SwitchSound(0,Guid.Empty);return;}Status(T.Disabled);return;}
  bool returning=want<0;
  bool pin=cfg.Background&&manual<0&&!returning&&matchedPid>0;
  if(requestedMode==0&&!pin)sessionDevice=Guid.Empty;
  if(requestedMode!=0||pin){
    try{
      var output=Spatial.DefaultDevice();
      if(!AcceptDevice(matchedPid,output)){
        if(spatial.Active&&DateTime.UtcNow>=retry)SwitchSound(0,Guid.Empty);
        Status(T.ChangedOutput);return;
      }
    }catch(Exception){Status(T.ChangedOutput);return;}
  }
  if(returning&&!spatial.Active){
   if(previous<0||!cfg.Restore){if(previous>=0)ClearRestore();applied=-1;candidate=-9;Status(T.Idle);return;}
   if(profileDevice!=Guid.Empty){
    try{if(Spatial.DefaultDevice()!=profileDevice){Status(T.ChangedOutput);return;}}
    catch{Status(T.ChangedOutput);return;}
   }
   want=previous;from=T.RestoreStatus;
  }
  int token=returning?100+previous:want+10*requestedMode;
  if(candidate!=token){since=DateTime.UtcNow;candidate=token;retry=DateTime.MinValue;}
  if(manual<0&&(DateTime.UtcNow-since).TotalSeconds<cfg.Delay)return;
  if(DateTime.UtcNow<retry)return;
  if(spatial.Active||requestedMode!=0){
    Guid id=requestedMode==0?Guid.Empty:sessionDevice;
    if(spatial.Needs(requestedMode,id)){SwitchSound(requestedMode,id);return;}
    if(requestedMode==2){Status(from+" → Dolby Atmos "+T.AtmosModes[2]);return;}
  }
  if(want<0||want>=Access.Keys.Length)return;
  if(applied==want&&(knownProfile<0||knownProfile==want||!returning)){
    if(returning)ClearRestore();
    Status(from+"  →  "+Access.Names[cfg.Background&&knownProfile>=0?knownProfile:want]);return;
  }
  if(!cfg.Background&&Access.Window()==IntPtr.Zero)Status(T.Launching);
  Apply(want,returning,from);
 }
 void SoundError(Exception ex){
  Log(ex.Message);Status("Atmos • "+T.AtmosError);retry=DateTime.UtcNow.AddSeconds(20);
 }
 async void SwitchSound(int mode,Guid id){
  busy=true;var stamp=candidate;
  try{
    await Task.Run(()=>spatial.Change(mode,id));
    retry=DateTime.MinValue;
    if(candidate==stamp&&mode!=0)Status(from+" → Dolby Atmos "+T.AtmosModes[mode]);
  }catch(Exception ex){SoundError(ex);}
  finally{busy=false;}
 }
 async void Apply(int goal,bool returning,string source){
  busy=true;var stamp=candidate;
  bool remember=!returning&&manual<0&&cfg.Restore;
  Guid applyDevice=Guid.Empty;
  try{applyDevice=Spatial.DefaultDevice();}catch{}
  try{
    bool backgroundMode=cfg.Background;
    Action<int> capture=x=>{
      if(returning||remember){
        if(Spatial.DefaultDevice()!=applyDevice||(returning&&applyDevice!=profileDevice))throw new IOException(T.ChangedOutput);
        if(remember)RememberRestore(applyDevice,x,goal);
      }
    };
    int expected=returning?expectedProfile:-1;
    if(backgroundMode&&!returning&&sessionDevice!=Guid.Empty&&sessionDevice!=applyDevice)throw new IOException(T.ChangedOutput);
    int result=await Task.Run(()=>backgroundMode?BackgroundProfiles.Set(applyDevice,goal,capture,expected):Access.Set(goal,capture,expected));
    ConfirmProfile(result);
    if(returning||manual>=0||!cfg.Restore)ClearRestore();
    applied=stamp==candidate?result:-1;
    Status(source+"  →  "+Access.Names[result]);
  }catch(Exception e){Status(T.Error+e.Message);retry=DateTime.UtcNow.AddSeconds(cfg.Background?6:120);}
  finally{busy=false;}
 }
 public void LanguageChanged(){
  var items=tray.ContextMenuStrip.Items;
  LocalizeMenu();
  items[0].Text=T.Settings;items[1].Text=T.Automatic;items[items.Count-1].Text=T.Exit;
  for(int i=0;i<7;i++)items[3+i].Text=Access.Names[i];
  Status(applied>=0?(manual>=0?T.Manual:from)+"  →  "+Access.Names[applied]:(cfg.Auto?T.Idle:T.Disabled));
 }
 internal void SettingsClosed(Options closed){
  // LanguageChanged and background probes may immediately refresh the status.
  // Detach the closed form before either can reach its disposed tooltip.
  if(options==closed)options=null;
  T.Use(cfg.Language);Skin.Night=Skin.Dark(cfg.Theme);StyleMenu();LanguageChanged();
 }
 public void Settings(){
  var screen=Target();if(screen==null){Status(T.NoDisplay);return;}
  if(options==null||options.IsDisposed)options=new Options(this);
  var a=screen.WorkingArea;
  options.AutoScroll=true;
  options.Size=new Size(Math.Min(options.PreferredWindow.Width,a.Width),Math.Min(options.PreferredWindow.Height,a.Height));
  options.Location=new Point(a.Left+(a.Width-options.Width)/2,a.Top+(a.Height-options.Height)/2);
  options.Show();options.WindowState=FormWindowState.Normal;options.Activate();options.RefreshStatus();ExplainSwitching();
 }
 public void StyleMenu(){Skin.Menu(tray.ContextMenuStrip);}
 string NoticeFile {get{return Path.Combine(Config.Folder,"access-notice-v1.seen");}}
 bool noticePending;
 void ExplainSwitching(){
  if(!noticePending||options==null||!options.Visible)return;
  timer.Stop();
  try{
    using(var notice=new SwitchNotice())notice.ShowDialog(options);
    noticePending=false;
    try{File.WriteAllText(NoticeFile,"1");}catch(Exception ex){Log(ex.Message);}
  }finally{timer.Start();}
 }
 public Pilot(bool show,bool explain=false){
  cfg=Config.Load();Skin.Night=Skin.Dark(cfg.Theme);T.Use(cfg.Language);status=T.Idle;
  if(cfg.Background){int actual=BackgroundProfiles.Read();if(actual>=0)ConfirmProfile(actual);}
  else LoadIdleProfile();
  LoadRestore();
  var menu=new ContextMenuStrip();menu.Font=new Font("Segoe UI",10);
  var edit=menu.Items.Add(T.Settings,null,(s,e)=>Settings());
  edit.Font=new Font(menu.Font,FontStyle.Bold);
  var auto=(ToolStripMenuItem)menu.Items.Add(T.Automatic,null,(s,e)=>Choose(-1));
  menu.Items.Add(new ToolStripSeparator());
  for(int i=0;i<7;i++){int k=i;menu.Items.Add(Access.Names[k],null,(s,e)=>Choose(k));}
  menu.Items.Add(new ToolStripSeparator());
  AddTools(menu);
  menu.Items.Add(T.Exit,null,(s,e)=>{if(busy||installing)return;try{spatial.Change(0,Guid.Empty);}catch(Exception ex){SoundError(ex);}
   timer.Stop();tray.Visible=false;tray.Dispose();ExitThread();});
  menu.Opening+=(s,e)=>{RefreshMenu();auto.Checked=manual<0&&cfg.Auto&&pauseKind==0;for(int i=0;i<7;i++)((ToolStripMenuItem)menu.Items[3+i]).Checked=manual==i;};
  tray.ContextMenuStrip=menu;StyleMenu();tray.Text="Atmos AutoSwitch";tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  tray.DoubleClick+=(s,e)=>Settings();tray.Visible=true;
  timer.Tick+=(s,e)=>{try{if(signal!=null&&signal.WaitOne(0))Settings();
   if(options!=null&&!options.IsDisposed){options.SyncTheme();options.UpdateIndicators();}
   else if(cfg.Theme=="system"&&Skin.Dark("system")!=Skin.Night){Skin.Night=!Skin.Night;StyleMenu();}
   Tick();if(options!=null&&!options.IsDisposed)options.RefreshStatus();RefreshTip();if(explain)DailyUpdate();}catch(Exception ex){Log(ex.Message);}};timer.Start();
  noticePending=explain&&!File.Exists(NoticeFile);
  if(show)Settings();
  else if(noticePending)tray.ShowBalloonTip(10000,"Atmos AutoSwitch",T.Notice,ToolTipIcon.Info);
  if(explain&&cfg.Steam)ScanSteam(false);
 }
 static EventWaitHandle signal;
 [STAThread]static void Main(string[] args){
  if(args.Length==2&&args[0]=="/updated"){
    int pid;if(int.TryParse(args[1],out pid))try{using(var old=Process.GetProcessById(pid))old.WaitForExit(15000);}catch(ArgumentException){}
  }
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  bool fresh;
  using(var m=new Mutex(true,@"Local\PresetPilot_Dolby_1",out fresh)){
   signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\PresetPilot_Show_1");
   if(!fresh){if(!args.Contains("/tray"))signal.Set();return;}
   try{Application.Run(new Pilot(!args.Contains("/tray"),true));}catch(Exception e){Log(e.ToString());}
  }
 }
}
internal sealed class SwitchNotice:Form {
 internal SwitchNotice(){
   Text="Atmos AutoSwitch";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
   FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterParent;
   MinimizeBox=MaximizeBox=ShowInTaskbar=false;
   BackColor=Skin.Bg;ClientSize=new Size(530,280);
   Controls.Add(new Label{Text=T.NoticeTitle,Font=new Font("Segoe UI",15,FontStyle.Bold),ForeColor=Skin.Accent,Bounds=new Rectangle(22,18,486,40)});
   Controls.Add(new Label{Text=T.Notice,Font=new Font("Segoe UI",11),ForeColor=Skin.Ink,Bounds=new Rectangle(23,68,482,94)});
   Controls.Add(new Label{Text=T.AlreadyOpen,Font=new Font("Segoe UI",10),ForeColor=Skin.Muted,Bounds=new Rectangle(23,166,482,48)});
   var ok=new ActionButton{Text="OK",Primary=true,Font=new Font("Segoe UI",10,FontStyle.Bold),Bounds=new Rectangle(379,220,126,38),DialogResult=DialogResult.OK};
   Controls.Add(ok);AcceptButton=ok;
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Skin.Caption(Handle);}
}
partial class Options:Form {
 public Size PreferredWindow {get; private set;}
 Pilot app; Label status,profileStatus;
 sealed class StatusLabel:Label {
   protected override void OnPaint(PaintEventArgs e){
     Skin.Text(e.Graphics,Text,Font,ClientRectangle,ForeColor);
   }
 }
 string displayedStatus;
 CheckBox auto,restore,steam,start,background;
 Label setupState;
 bool calibrated;
 DateTime checkSetup;
 Stepper delay; DataGridView grid;
 readonly ToolTip tips=new ToolTip();
 readonly string[] modes={"dark","light","system"};
 readonly ActionButton[] themes=new ActionButton[3];
 int mode;
 static readonly Icon headerIcon=LoadHeaderIcon();
 static Icon LoadHeaderIcon(){
   using(var stream=typeof(Options).Assembly.GetManifestResourceStream("Logo.ico"))
    return stream==null?Icon.ExtractAssociatedIcon(Application.ExecutablePath):new Icon(stream,48,48);
 }
 Label hint,count,heading,versionLabel;
 Button updateButton;
 public void RefreshUpdate(){if(!IsDisposed&&updateButton!=null)updateButton.Text=app.CheckLabel;}
 SoundIndicator atmosState;
 ActionButton pauseButton;
 void RefreshPause(){
   if(pauseButton==null||IsDisposed)return;
   var kind=app.OnPause?ToolAction.Resume:ToolAction.Pause;
   if(pauseButton.ActionKind!=kind){pauseButton.ActionKind=kind;pauseButton.Invalidate();}
   pauseButton.Text=app.OnPause?T.Resume:T.Pause;
   pauseButton.Enabled=app.OnPause||app.CanPause;
 }
 public void UpdateIndicators(){
   RefreshPause();
   if(IsDisposed)return;
   if(!app.busy&&setupState!=null&&DateTime.UtcNow>=checkSetup){
     checkSetup=DateTime.UtcNow.AddSeconds(6);
     calibrated=BackgroundProfiles.Ready();
     setupState.Text=calibrated?T.ReadyProfiles:T.NeedSetup;
   }
   try{
     bool on=Spatial.Read(Spatial.DefaultDevice())==Spatial.Dolby;
     atmosState.ShowState(on,T.AtmosState(on));
   }catch{atmosState.ShowState(null,T.Unknown);}
 }
 protected override void OnPaint(PaintEventArgs e){
  base.OnPaint(e);var g=e.Graphics;
  g.TranslateTransform(AutoScrollPosition.X,AutoScrollPosition.Y);
  Skin.Round(g,new Rectangle(24,158,832,52),12,Skin.Panel,Skin.Line);
  using(var p=new Pen(Skin.Line)){
    for(int x=232;x<856;x+=208)g.DrawLine(p,x,172,x,196);
    g.DrawLine(p,602,225,602,241);
    g.DrawLine(p,24,701,856,701);
  }
  Skin.Round(g,new Rectangle(24,303,832,277),11,Skin.Panel,Skin.Line);
  Skin.Round(g,new Rectangle(24,588,832,50),12,Skin.Panel,Skin.Line);
  Skin.Symbol(g,"\uE946",36,734,Skin.Accent,13);
  g.DrawIcon(headerIcon,new Rectangle(24,22,48,48));
  using(var b=new SolidBrush(auto.Checked?Skin.Accent:Skin.Muted))g.FillEllipse(b,90,61,10,10);
  Skin.Round(g,new Rectangle(741,261,115,32),8,Skin.Panel,Skin.Line);
  Skin.Round(g,new Rectangle(647,23,209,43),9,Skin.Panel,Skin.Line);
 }
 protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);Skin.Caption(Handle);}
 void PaintTheme(){
   Skin.Night=Skin.Dark(modes[mode]);BackColor=Skin.Bg;ForeColor=Skin.Ink;
   foreach(Control c in Controls)if(c is Label){c.BackColor=Skin.Bg;c.ForeColor=Skin.Ink;}
   versionLabel.ForeColor=Skin.Pair(0x707C8F,0x7D8898);
   status.ForeColor=Skin.Ink;profileStatus.ForeColor=Skin.Accent;
   hint.ForeColor=Skin.Ink;count.ForeColor=Skin.Accent;
   setupState.BackColor=Skin.Panel;setupState.ForeColor=Skin.Muted;
   heading.Width=TextRenderer.MeasureText(T.Rules,heading.Font).Width+3;
   count.Location=new Point(heading.Right+9,261);
   count.BackColor=Skin.Selected;
   delay.BackColor=language.BackColor=Skin.Panel;delay.ForeColor=language.ForeColor=Skin.Ink;
   for(int i=0;i<3;i++){
    themes[i].Chosen=i==mode;
    themes[i].AccessibleName=T.Theme+" • "+T.Modes[i];tips.SetToolTip(themes[i],themes[i].AccessibleName);
   }
   tips.SetToolTip(language,T.Language);language.AccessibleName=T.Language;delay.AccessibleName=T.Delay;
   ((RulesTable)grid).Restyle();
   if(IsHandleCreated)Skin.Caption(Handle);
   UpdateIndicators();app.StyleMenu();Invalidate(true);
 }
 public void SyncTheme(){if(!IsDisposed&&mode==2&&Skin.Dark("system")!=Skin.Night)PaintTheme();}
 void DrawLanguage(object sender,DrawItemEventArgs e){
  if(e.Index<0)return;
  bool sel=(e.State&DrawItemState.Selected)!=0&&(e.State&DrawItemState.ComboBoxEdit)==0;
  using(var b=new SolidBrush(sel?Skin.Selected:Skin.Panel))e.Graphics.FillRectangle(b,e.Bounds);
  Skin.Text(e.Graphics,language.Items[e.Index].ToString(),Font,e.Bounds,sel?Skin.Accent:Skin.Ink);
 }
 void EditProfile(object sender,DataGridViewEditingControlShowingEventArgs e){
  var c=e.Control as ComboBox;if(c==null)return;
  c.FlatStyle=FlatStyle.Flat;c.BackColor=Skin.Raised;c.ForeColor=Skin.Ink;
  c.DrawMode=DrawMode.OwnerDrawFixed;c.ItemHeight=25;c.DrawItem-=DrawProfile;c.DrawItem+=DrawProfile;
  c.DropDownClosed-=CommitProfile;c.DropDownClosed+=CommitProfile;
 }
 void CommitProfile(object sender,EventArgs e){BeginInvoke(new Action(()=>{if(!IsDisposed&&grid.EditingControl==sender)grid.EndEdit();}));}
 void DrawProfile(object sender,DrawItemEventArgs e){
   bool spatial=grid.CurrentCell!=null&&grid.CurrentCell.ColumnIndex==2;
   var choices=spatial?T.AtmosModes:T.Profiles;
   if(e.Index<0||e.Index>=choices.Length)return;
   bool sel=(e.State&DrawItemState.Selected)!=0;
   using(var b=new SolidBrush(sel?Skin.Selected:Skin.Panel))e.Graphics.FillRectangle(b,e.Bounds);
   Skin.Text(e.Graphics,choices[e.Index],Font,e.Bounds,spatial?Skin.SpatialMark(e.Index):Skin.Mark(e.Index));
 }

 const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 ComboBox language;
 readonly List<Action> translate=new List<Action>();
 Label Txt(Func<string> get,int x,int y,int w,int h,float size,bool bold=false){
  var label=Txt(get(),x,y,w,h,size,bold);
  translate.Add(()=>label.Text=get()); return label;
 }
 Label Txt(string s,int x,int y,int w,int h,float size,bool bold=false){
  var t=new Label{Text=s,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=Skin.Ink,TextAlign=ContentAlignment.MiddleLeft};Controls.Add(t);return t;
 }
 CheckBox Box(Func<string> get,int x,int y,bool value){
  var t=new SwitchBox{Text=get(),Checked=value,Location=new Point(x,y),Size=new Size(374,38),ForeColor=Skin.Ink};Controls.Add(t);translate.Add(()=>t.Text=get());return t;
 }
 Button ToolButton(ToolAction kind,Func<string> label,int x,int width,Action click){
   var b=(ActionButton)Btn(label,x,648,width,false,click);
   b.ActionKind=kind;b.Height=41;b.Font=new Font("Segoe UI Semibold",10);
   return b;
 }
 Button Btn(Func<string> get,int x,int y,int w,bool primary,Action click){
  var b=new ActionButton{Text=get(),Primary=primary,Location=new Point(x,y),Size=new Size(w,38)};
  b.Click+=(o,e)=>click();Controls.Add(b);translate.Add(()=>b.Text=get());return b;
 }
 readonly ActionButton[] quick=new ActionButton[8];
 internal bool BackgroundPending {get{return background.Checked&&!app.cfg.Background;}}
 CheckBox Compact(int i,string icon,bool value){
   var b=new SwitchBox{Symbol=icon,Bounds=new Rectangle(30+i*208,165,196,38),Font=new Font("Segoe UI",9.25f),Checked=value};
   Action label=()=>{b.Text=T.QuickLabels[i];b.AccessibleName=T.QuickHints[i];tips.SetToolTip(b,b.AccessibleName);};
   label();translate.Add(label);Controls.Add(b);return b;
 }
 internal void ModeChanged(int selected){
   if(selected<0)auto.Checked=true;
   RefreshQuick();
 }
 void RefreshQuick(){
   for(int i=0;i<quick.Length;i++){
    var b=quick[i];if(b==null)continue;
    bool selected=!app.OnPause&&(i==0?app.manual<0&&app.cfg.Auto:app.manual==i-1);
    if(b.Primary!=selected){b.Primary=selected;b.Invalidate();}
    b.Enabled=!app.busy;
   }
 }
 void QuickButtons(){
   string[] icons={"\uE8AB","\uE7FC","\uE714","\uE8D6","\uE720","","",""};
   var custom=Txt(()=>T.CustomGroup,611,218,99,30,9.5f);
   custom.TextAlign=ContentAlignment.MiddleCenter;
   for(int i=0;i<8;i++){
    int preset=i-1;
    int x=i<5?24+115*i:714+49*(i-5);
    int width=i<5?111:44;
    var b=(ActionButton)Btn(()=>T.QuickName(preset),x,218,width,false,()=>app.Choose(preset));
    b.PresetTab=true;b.Glyph=icons[i];b.Height=30;b.Font=new Font("Segoe UI Semibold",10);
    Action label=()=>{b.AccessibleName=preset<0?T.Automatic:T.Profiles[preset];tips.SetToolTip(b,b.AccessibleName);};
    label();translate.Add(label);quick[i]=b;
   }
   RefreshQuick();
 }
 public void RefreshStatus(){
   if(IsDisposed)return;
   RefreshQuick();
   RefreshPause();
   string value=app.DisplayStatus??"";
   if(displayedStatus==value)return;
   displayedStatus=value;
   int split=value.LastIndexOf(" → ",StringComparison.Ordinal);
   string source=split<0?value:value.Substring(0,split).TrimEnd();
   string target=split<0?"":"→  "+value.Substring(split+3).TrimStart();
   // Keep the profile visible even when the game title needs an ellipsis.
   int available=370;
   int reserved=split<0?0:Math.Min(250,TextRenderer.MeasureText(target,profileStatus.Font).Width+6);
   status.Width=split<0?available:Math.Min(available-reserved,TextRenderer.MeasureText(source,status.Font).Width+3);
   status.Text=source;
   profileStatus.SetBounds(status.Right,status.Top,available-status.Width,status.Height);
   profileStatus.Text=target;profileStatus.Visible=split>=0;
   tips.SetToolTip(status,value);tips.SetToolTip(profileStatus,value);
 }
 void Add(string exe,int id,string title=null,int atmosphere=0,string steamId=null){
  int index=grid.Rows.Add(exe,id,atmosphere==1||atmosphere==2?atmosphere:0);
  grid.Rows[index].Tag=steamId;
  var cell=grid.Rows[index].Cells[0];
  cell.Tag=title;cell.ToolTipText=exe+".exe";
 }
 void Rebind(){
   var names=T.Profiles.Select((n,i)=>new {Id=i,Name=n}).ToList();
   var col=(DataGridViewComboBoxColumn)grid.Columns[1];
   col.DisplayMember="Name";col.ValueMember="Id";col.DataSource=names;
   var spatial=(DataGridViewComboBoxColumn)grid.Columns[2];
   spatial.DisplayMember="Name";spatial.ValueMember="Id";
   spatial.DataSource=T.AtmosModes.Select((n,i)=>new {Id=i,Name=n}).ToList();
   grid.Columns[0].HeaderText=T.App;col.HeaderText=T.Profile;
   grid.Columns[3].HeaderText=T.SupportHeading;
 }
 void ChangeLanguage(){
   if(language.SelectedIndex<0)return;
   grid.EndEdit();
   T.Use(T.Codes[language.SelectedIndex]);
   language.Items[0]=T.System;
   foreach(var action in translate)action();
   Rebind();app.LanguageChanged();RefreshStatus();PaintTheme();
 }
 void Save(){
  try{
   if(app.busy||(background.Checked!=app.cfg.Background&&!app.CanSetup))throw new Exception(T.WaitIdle);
   if(background.Checked&&!app.cfg.Background&&!BackgroundProfiles.Ready())throw new Exception(T.NeedSetup);
   grid.EndEdit();var rules=new List<Rule>();var known=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(DataGridViewRow row in grid.Rows){
    var n=Pilot.Normalize(Convert.ToString(row.Cells[0].Value).Trim());
    if(n.Length==0||n.IndexOfAny(Path.GetInvalidFileNameChars())>=0||!known.Add(n))throw new Exception(T.InvalidExe);
    int i=row.Cells[1].Value is int?(int)row.Cells[1].Value:-1;
    if(i<0)throw new Exception(T.MissingProfile);
    rules.Add(new Rule(n,i){SteamId=row.Tag as string,Atmos=Convert.ToInt32(row.Cells[2].Value),DisplayName=Titles.Saved(n,row.Cells[0].Tag as string)});
   }
   var c=new Config{Background=background.Checked,Theme=modes[mode],Language=T.Codes[language.SelectedIndex],Rules=rules.ToArray(),Auto=auto.Checked,Restore=restore.Checked,Steam=steam.Checked,Delay=(int)delay.Value};
   c.HiddenGames=hiddenGames.ToArray();c.SteamHistory=app.cfg.SteamHistory;
   using(var k=Registry.CurrentUser.CreateSubKey(Run)){
    if(start.Checked)k.SetValue("PresetPilot","\""+Application.ExecutablePath+"\" /tray");
    else if(k.GetValue("PresetPilot")!=null)k.DeleteValue("PresetPilot",false);
   }
   int selected=auto.Checked&&!app.cfg.Auto?-1:app.manual;
   c.Save();app.cfg=c;app.Reset();app.manual=selected;app.RefreshMode();Close();
  }catch(Exception e){MessageBox.Show(this,e.Message,"Atmos AutoSwitch");}
 }
 public Options(Pilot p){
   app=p;var c=p.cfg;Text="Atmos AutoSwitch";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);StartPosition=FormStartPosition.Manual;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
   DoubleBuffered=true;
   Font=new Font("Segoe UI",10);ClientSize=new Size(880,770);PreferredWindow=Size;
   var title=Txt("Atmos AutoSwitch",85,16,395,39,17,true);
   title.Width=TextRenderer.MeasureText(title.Text,title.Font).Width+3;
   versionLabel=Txt("v"+typeof(Pilot).Assembly.GetName().Version.ToString(3),title.Right+3,29,86,21,8.5f);
   status=new StatusLabel{Bounds=new Rectangle(105,49,370,33),Font=new Font("Segoe UI",12.5f,FontStyle.Bold)};
   profileStatus=new StatusLabel{Bounds=new Rectangle(105,49,0,33),Font=status.Font};
   Controls.Add(status);Controls.Add(profileStatus);
   mode=Math.Max(0,Array.IndexOf(modes,c.Theme));
   string[] symbols={"\uE708","\uE706","\uE7F8"};
   for(int i=0;i<3;i++){
     int k=i;
     themes[i]=new ActionButton{Location=new Point(486+i*46,24),Size=new Size(41,41),Glyph=symbols[i]};
     themes[i].Click+=(s,e)=>{grid.EndEdit();mode=k;PaintTheme();};
     Controls.Add(themes[i]);
   }
   language=new LocalePicker{FlatStyle=FlatStyle.Flat,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=26,DropDownStyle=ComboBoxStyle.DropDownList,Location=new Point(655,29),Width=193};
   language.Items.AddRange(T.Labels);language.Items[0]=T.System;
   language.SelectedIndex=Math.Max(0,Array.IndexOf(T.Codes,c.Language));Controls.Add(language);
   language.DrawItem+=DrawLanguage;tips.SetToolTip(language,T.Language);
   auto=Compact(0,"\uE8AB",c.Auto);
   auto.CheckedChanged+=(s,e)=>Invalidate();
   restore=Compact(1,"\uE7A7",c.Restore);
   steam=Compact(2,"\uE7FC",c.Steam);
   using(var k=Registry.CurrentUser.OpenSubKey(Run))start=Compact(3,"\uE7E8",k!=null&&k.GetValue("PresetPilot")!=null);
   QuickButtons();
   heading=Txt(()=>T.Rules,21,257,247,37,14,true);
   scanButton=Btn(()=>app.Scanning?T.Scanning:T.ScanSteam,335,260,209,false,()=>app.ScanSteam(true));
   scanButton.Height=34;scanButton.Enabled=!app.Scanning;
   count=Txt("",270,261,36,27,9,true);count.TextAlign=ContentAlignment.MiddleCenter;count.BringToFront();
   Txt(()=>T.Delay,572,259,155,35,10).TextAlign=ContentAlignment.MiddleRight;
   delay=new Stepper{BorderStyle=BorderStyle.None,TextAlign=HorizontalAlignment.Center,Value=c.Delay,Location=new Point(779,267),Width=39};Controls.Add(delay);
   var minus=new ActionButton{Text="−",Location=new Point(741,261),Size=new Size(33,32)};
   var plus=new ActionButton{Text="+",Location=new Point(823,261),Size=new Size(33,32)};
   minus.Click+=(s,e)=>delay.DownButton();plus.Click+=(s,e)=>delay.UpButton();
   Controls.Add(minus);Controls.Add(plus);
   grid=new RulesTable{Location=new Point(27,306),Size=new Size(826,271),BorderStyle=BorderStyle.None,RowHeadersVisible=false,AllowUserToAddRows=false,AllowUserToResizeRows=false,AllowUserToResizeColumns=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,EnableHeadersVisualStyles=false,ColumnHeadersHeight=33,ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing,CellBorderStyle=DataGridViewCellBorderStyle.None,ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None,EditMode=DataGridViewEditMode.EditOnKeystrokeOrF2};
   grid.RowTemplate.Height=36;
   grid.ColumnHeadersDefaultCellStyle.Padding=new Padding(13,0,0,0);
   grid.DefaultCellStyle.Padding=new Padding(8,0,0,0);
   grid.EditingControlShowing+=EditProfile;
   grid.CellValueChanged+=(s,e)=>{
    if(e.RowIndex<0)return;
    if(e.ColumnIndex==0){
     RememberRemoved(grid.Rows[e.RowIndex]);
     var cell=grid.Rows[e.RowIndex].Cells[0];
     cell.Tag=null;cell.ToolTipText=Pilot.Normalize(Convert.ToString(cell.Value))+".exe";
    }
    grid.InvalidateRow(e.RowIndex);
   };
   grid.CellDoubleClick+=(s,e)=>{if(e.ColumnIndex==0&&e.RowIndex>=0)grid.BeginEdit(true);};
   grid.CellClick+=(s,e)=>{if(e.ColumnIndex==3){ShowGuide(e.RowIndex);return;}if(e.ColumnIndex>=1&&e.RowIndex>=0&&grid.BeginEdit(true)){
     var combo=grid.EditingControl as ComboBox;if(combo!=null)combo.DroppedDown=true;
   }};
   grid.RowsAdded+=(s,e)=>count.Text=grid.Rows.Count.ToString();
   grid.RowsRemoved+=(s,e)=>count.Text=grid.Rows.Count.ToString();
   grid.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=T.App,FillWeight=45,SortMode=DataGridViewColumnSortMode.NotSortable});
   grid.Columns.Add(new DataGridViewComboBoxColumn{HeaderText=T.Profile,ValueType=typeof(int),FillWeight=27,FlatStyle=FlatStyle.Flat});
   grid.Columns.Add(new DataGridViewComboBoxColumn{HeaderText="Dolby Atmos",ValueType=typeof(int),FillWeight=28,FlatStyle=FlatStyle.Flat});Controls.Add(grid);
   AddGuides();
   hiddenGames=new HashSet<string>(c.HiddenGames);
   Rebind();foreach(var r in c.Rules)Add(r.Exe,r.Profile,r.DisplayName,r.Atmos,r.SteamId);
   ToolButton(ToolAction.Browse,()=>T.Add,24,178,()=>{using(var f=new OpenFileDialog{Filter=T.Files+"|*.exe",Multiselect=true,RestoreDirectory=true})if(f.ShowDialog(this)==DialogResult.OK)foreach(var file in f.FileNames){string exe=Pilot.Normalize(Path.GetFileName(file));Add(exe,0,Titles.Resolve(exe,file));grid.FirstDisplayedScrollingRowIndex=grid.Rows.Count-1;}});
   ToolButton(ToolAction.Manual,()=>T.NewRow,212,196,()=>{Add("program",0);grid.CurrentCell=grid.Rows[grid.Rows.Count-1].Cells[0];grid.BeginEdit(true);});
   var remove=ToolButton(ToolAction.Remove,()=>T.Remove,418,148,()=>{if(grid.CurrentRow!=null){RememberRemoved(grid.CurrentRow);grid.Rows.RemoveAt(grid.CurrentRow.Index);}});
   remove.Enabled=grid.CurrentRow!=null;
   grid.SelectionChanged+=(s,e)=>remove.Enabled=grid.CurrentRow!=null&&grid.SelectedRows.Count>0;
   tips.SetToolTip(remove,T.RemoveHint);translate.Add(()=>tips.SetToolTip(remove,T.RemoveHint));
   atmosState=new SoundIndicator(24,"Dolby Atmos","\uE7F6");
   atmosState.Width=628;
   Controls.Add(atmosState);
   pauseButton=new ActionButton{Bounds=new Rectangle(664,90,192,56),Font=new Font("Segoe UI Semibold",11)};
   pauseButton.Click+=(s,e)=>app.TogglePause(pauseButton);
   Controls.Add(pauseButton);
   background=Box(()=>T.Background,45,594,c.Background);
   calibrated=BackgroundProfiles.Ready();
   setupState=Txt(()=>calibrated?T.ReadyProfiles:T.NeedSetup,429,594,200,38,9);
   setupState.TextAlign=ContentAlignment.MiddleCenter;
   Action setup=async ()=>{
     if(await app.SetupProfiles(this)&&!IsDisposed){
       calibrated=true;setupState.Text=T.ReadyProfiles;background.Checked=true;
       MessageBox.Show(this,T.SetupDone+(BackgroundPending?Environment.NewLine+Environment.NewLine+T.SaveBackground:""),
         "Atmos AutoSwitch",MessageBoxButtons.OK,MessageBoxIcon.Information);
     }
   };
   Btn(()=>T.Setup,634,594,210,false,setup);
   hint=Txt(()=>BackgroundPending?T.SaveBackground:background.Checked?T.BackgroundHint:T.Hint,53,706,526,58,9);
   background.CheckedChanged+=(s,e)=>{
     hint.Text=BackgroundPending?T.SaveBackground:background.Checked?T.BackgroundHint:T.Hint;
     if(background.Checked&&!BackgroundProfiles.Ready()){background.Checked=false;setup();}
   };
   updateButton=ToolButton(ToolAction.Update,()=>app.CheckLabel,596,260,()=>app.CheckUpdates(true));
   Btn(()=>T.Cancel,590,716,120,false,()=>Close());
   Btn(()=>T.Save,720,716,136,true,Save);
   language.SelectionChangeCommitted+=(s,e)=>ChangeLanguage();
   PaintTheme();
   FormClosed+=(s,e)=>{try{app.SettingsClosed(this);}finally{tips.Dispose();}};
 }
}
