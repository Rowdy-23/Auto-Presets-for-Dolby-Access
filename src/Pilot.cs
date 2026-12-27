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
 public string Exe;
 public int Profile;
 public Rule(){}
 public Rule(string e,int p){Exe=e;Profile=p;}
}
public class Config {
 public bool Auto=true, Restore=true, Steam=true;
 public int Delay=2;
 public Rule[] Rules;
 public static Config Defaults(){return new Config{Rules=new[]{
 new Rule("mpv",1),new Rule("vlc",1),new Rule("mpc-hc64",1),new Rule("PotPlayerMini64",1),
 new Rule("Spotify",2),new Rule("AIMP",2),new Rule("foobar2000",2),
 new Rule("TslGame",0),new Rule("Cyberpunk2077",0),new Rule("witcher3",0),new Rule("cs2",0),
 new Rule("Stalker2-Win64-Shipping",0),new Rule("ReadyOrNot-Win64-Shipping",0),
 new Rule("VALORANT-Win64-Shipping",0),new Rule("helldivers2",0),new Rule("ArmaReforgerSteam",0)}};}
 public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PresetPilot");
 public static string FileName=Path.Combine(Folder,"settings.xml");
 public static Config Load(){
  if(File.Exists(FileName))using(var f=File.OpenRead(FileName)){return (Config)new XmlSerializer(typeof(Config)).Deserialize(f);}
  var c=Defaults();c.Save();return c;
 }
 public void Save(){
  Directory.CreateDirectory(Folder);
  string tmp=FileName+".new";
  using(var f=File.Create(tmp))new XmlSerializer(typeof(Config)).Serialize(f,this);
  if(File.Exists(FileName))File.Replace(tmp,FileName,FileName+".bak");else File.Move(tmp,FileName);
 }
}
class Pilot:ApplicationContext {
 public Config cfg;
 public string status="Очікую на програму";
 public bool busy;
 public int manual=-1;
 int previous=-1,applied=-1,candidate=-9;
 string last="",from="";
 DateTime since=DateTime.MinValue,retry=DateTime.MinValue;
 NotifyIcon tray=new NotifyIcon();
 Timer timer=new Timer{Interval=1200};
 Options options;
 public static Screen Left(){return Screen.AllScreens.FirstOrDefault(s=>!s.Primary);}
 static string LogFile=Path.Combine(Config.Folder,"status.log");
 public static void Log(string s){try{Directory.CreateDirectory(Config.Folder);if(File.Exists(LogFile)&&new FileInfo(LogFile).Length>150000)File.Delete(LogFile);File.AppendAllText(LogFile,DateTime.Now.ToString("s")+" "+s+Environment.NewLine);}catch{}}
 void Status(string s){if(status!=s){status=s;Log(s);tray.Text="Auto Presets for Dolby Access • "+s.Substring(0,Math.Min(46,s.Length));if(options!=null)options.RefreshStatus();}}
 public static string Normalize(string n){return n.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)?n.Substring(0,n.Length-4):n;}
 static bool SteamGame(int pid,string name){
  if(new[]{"obs64","steam","steamwebhelper","wallpaper32","wallpaper64","losslessscaling","soundpad","gameoverlayui","launcher","crashreportclient","steamerrorreporter","steamservice","vrmonitor","beam-eye-tracker"}.Contains(name,StringComparer.OrdinalIgnoreCase))return false;
  try{using(var p=Process.GetProcessById(pid)){
    string path=p.MainModule.FileName.ToLowerInvariant();
    if(!path.Contains(@"\steamapps\common\"))return false;
    return !new[]{@"\lossless scaling\",@"\wallpaper_engine\",@"\obs studio\",@"\soundpad\",@"\beam eye tracker\",@"\steamworks shared\"}.Any(x=>path.Contains(x));
  }}catch{return false;}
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
  var r=cfg.Rules.FirstOrDefault(x=>x.Exe.Equals(fore,StringComparison.OrdinalIgnoreCase));
  if(r!=null){from=last=r.Exe;return r.Profile;}
  if(cfg.Steam&&fore!=""&&SteamGame(pid,fore)){from=last=fore;return 0;}
  if(last!=""&&active.ContainsKey(last)){
    r=cfg.Rules.FirstOrDefault(x=>x.Exe.Equals(last,StringComparison.OrdinalIgnoreCase));
    if(r!=null){from=last;return r.Profile;}
    if(cfg.Steam&&SteamGame(active[last],last)){from=last;return 0;}
  }
  last="";
  r=cfg.Rules.FirstOrDefault(x=>active.ContainsKey(x.Exe));
  if(r!=null){from=last=r.Exe;return r.Profile;}
  from="";return -1;
 }
 public void Reset(){candidate=-9;applied=-1;last="";retry=DateTime.MinValue;manual=-1;}
 public void Choose(int m){Reset();manual=m;if(m<0){cfg.Auto=true;cfg.Save();}Tick();}
 void Tick(){
  if(busy)return;
  int want;
  if(Left()==null){Status("Немає додаткового монітора");return;}
  if(manual>=0){from="Вручну";want=manual;}
  else if(cfg.Auto)want=Match();else {Status("Автоматичний режим вимкнено");return;}
  bool returning=want<0;
  if(returning){
   if(previous<0||!cfg.Restore){previous=applied=-1;candidate=-9;Status("Очікую на програму");return;}
   want=previous;from="Повернення";
  }
  if(want<0||want>=Access.Keys.Length)return;
  int token=returning?100+want:want;
  if(candidate!=token){since=DateTime.UtcNow;candidate=token;retry=DateTime.MinValue;}
  if(manual<0&&(DateTime.UtcNow-since).TotalSeconds<cfg.Delay)return;
  if(DateTime.UtcNow<retry)return;
  if(applied==want){
    if(returning)previous=-1;
    Status(from+"  →  "+Access.Names[want]);return;
  }
  var h=Access.Window();
  if(h!=IntPtr.Zero&&!Access.Secondary(h)){Status("Перенеси Dolby Access на додатковий монітор");return;}
  if(h==IntPtr.Zero)Status("Запускаю Dolby Access для вибору профілю");
  Apply(want,returning,from);
 }
 async void Apply(int goal,bool returning,string source){
  busy=true;int old=-1;var stamp=candidate;
  try{
    int result=await Task.Run(()=>Access.Set(goal,x=>old=x));
    if(previous<0&&!returning&&manual<0)previous=old;
    if(returning)previous=-1;
    applied=stamp==candidate?result:-1;
    Status(source+"  →  "+Access.Names[result]);
  }catch(Exception e){Status("Помилка • "+e.Message);retry=DateTime.UtcNow.AddMinutes(2);}
  finally{busy=false;}
 }
 public void Settings(){
  var screen=Left();if(screen==null){Status("Немає додаткового монітора");return;}
  if(options==null||options.IsDisposed)options=new Options(this);
  var a=screen.WorkingArea;
  options.Location=new Point(a.Left+(a.Width-options.Width)/2,a.Top+(a.Height-options.Height)/2);
  options.Show();options.WindowState=FormWindowState.Normal;options.Activate();options.RefreshStatus();
 }
 public Pilot(bool show){
  cfg=Config.Load();
  var menu=new ContextMenuStrip();menu.Font=new Font("Segoe UI",10);
  var edit=menu.Items.Add("Налаштування…",null,(s,e)=>Settings());
  edit.Font=new Font(menu.Font,FontStyle.Bold);
  var auto=(ToolStripMenuItem)menu.Items.Add("Автоматично",null,(s,e)=>Choose(-1));
  menu.Items.Add(new ToolStripSeparator());
  for(int i=0;i<7;i++){int k=i;menu.Items.Add(Access.Names[k],null,(s,e)=>Choose(k));}
  menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Вийти",null,(s,e)=>{if(busy)return;timer.Stop();tray.Visible=false;tray.Dispose();ExitThread();});
  menu.Opening+=(s,e)=>{auto.Checked=manual<0&&cfg.Auto;for(int i=0;i<7;i++)((ToolStripMenuItem)menu.Items[3+i]).Checked=manual==i;};
  tray.ContextMenuStrip=menu;tray.Text="Auto Presets for Dolby Access";tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  tray.DoubleClick+=(s,e)=>Settings();tray.Visible=true;
  timer.Tick+=(s,e)=>{try{if(signal.WaitOne(0))Settings();Tick();}catch(Exception ex){Log(ex.Message);}};timer.Start();
  if(show)Settings();
 }
 static EventWaitHandle signal;
 [STAThread]static void Main(string[] args){
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  bool fresh;
  using(var m=new Mutex(true,@"Local\PresetPilot_Dolby_1",out fresh)){
   signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\PresetPilot_Show_1");
   if(!fresh){if(!args.Contains("/tray"))signal.Set();return;}
   try{Application.Run(new Pilot(!args.Contains("/tray")));}catch(Exception e){Log(e.ToString());}
  }
 }
}
class Options:Form {
 Pilot app; Label status;
 CheckBox auto,restore,steam,start;
 NumericUpDown delay; DataGridView grid;
 Color ink=Color.FromArgb(24,36,55),teal=Color.FromArgb(0,102,97);
 const string Run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 Label Txt(string s,int x,int y,int w,int h,float size,bool bold=false){
  var t=new Label{Text=s,Location=new Point(x,y),Size=new Size(w,h),Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=ink,TextAlign=ContentAlignment.MiddleLeft};Controls.Add(t);return t;
 }
 CheckBox Box(string s,int x,int y,bool value){
  var t=new CheckBox{Text=s,Checked=value,Location=new Point(x,y),Size=new Size(340,30),ForeColor=ink};Controls.Add(t);return t;
 }
 Button Btn(string s,int x,int y,int w,bool primary,Action click){
  var b=new Button{Text=s,FlatStyle=FlatStyle.Flat,BackColor=primary?teal:Color.White,ForeColor=primary?Color.White:ink,Location=new Point(x,y),Size=new Size(w,36),Cursor=Cursors.Hand};
  b.FlatAppearance.BorderColor=primary?teal:Color.LightGray;b.Click+=(o,e)=>click();Controls.Add(b);return b;
 }
 public void RefreshStatus(){if(!IsDisposed)status.Text="   "+app.status;}
 void Add(string exe,int id){grid.Rows.Add(exe+".exe",Access.Names[id]);}
 void Save(){
  try{
   grid.EndEdit();var rules=new List<Rule>();var known=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   foreach(DataGridViewRow row in grid.Rows){
    var n=Pilot.Normalize(Convert.ToString(row.Cells[0].Value).Trim());
    if(n.Length==0||n.IndexOfAny(Path.GetInvalidFileNameChars())>=0||!known.Add(n))throw new Exception("Перевір назви програм. Порожні та повторні рядки не допускаються.");
    int i=Array.IndexOf(Access.Names,Convert.ToString(row.Cells[1].Value));
    if(i<0)throw new Exception("Вибери профіль для кожного рядка.");
    rules.Add(new Rule(n,i));
   }
   var c=new Config{Rules=rules.ToArray(),Auto=auto.Checked,Restore=restore.Checked,Steam=steam.Checked,Delay=(int)delay.Value};
   using(var k=Registry.CurrentUser.CreateSubKey(Run)){
    if(start.Checked)k.SetValue("PresetPilot","\""+Application.ExecutablePath+"\" /tray");
    else if(k.GetValue("PresetPilot")!=null)k.DeleteValue("PresetPilot",false);
   }
   c.Save();app.cfg=c;app.Reset();Close();
  }catch(Exception e){MessageBox.Show(this,e.Message,"Auto Presets for Dolby Access");}
 }
 public Options(Pilot p){
   app=p;var c=p.cfg;Text="Auto Presets for Dolby Access";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);StartPosition=FormStartPosition.Manual;FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;
   Font=new Font("Segoe UI",10);BackColor=Color.FromArgb(245,247,250);ClientSize=new Size(760,664);
   Txt("Auto Presets for Dolby Access",24,13,450,42,19,true);
   Txt("v1.0.0",575,19,160,28,10,true).TextAlign=ContentAlignment.MiddleRight;
   status=Txt("",24,65,712,40,11,true);status.BackColor=Color.FromArgb(219,242,235);status.ForeColor=teal;
   auto=Box("Автоматично перемикати профілі",24,115,c.Auto);
   restore=Box("Повертати попередній профіль",394,115,c.Restore);
   steam=Box("Розпізнавати ігри Steam за папкою",24,148,c.Steam);
   using(var k=Registry.CurrentUser.OpenSubKey(Run))start=Box("Запускати утиліту разом із Windows",394,148,k!=null&&k.GetValue("PresetPilot")!=null);
   Txt("Правила програм",24,190,260,34,13,true);
   Txt("Затримка, с",540,190,116,34,10);
   delay=new NumericUpDown{Minimum=0,Maximum=60,Value=c.Delay,Location=new Point(658,195),Width=76};Controls.Add(delay);
   grid=new DataGridView{Location=new Point(24,233),Size=new Size(712,261),BackgroundColor=Color.White,BorderStyle=BorderStyle.None,GridColor=Color.FromArgb(226,231,237),RowHeadersVisible=false,AllowUserToAddRows=false,AllowUserToResizeRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,EnableHeadersVisualStyles=false,ColumnHeadersHeight=34,EditMode=DataGridViewEditMode.EditOnEnter};
   grid.RowTemplate.Height=32;
   grid.ColumnHeadersDefaultCellStyle.BackColor=ink;grid.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;
   grid.DefaultCellStyle.Padding=new Padding(5,0,0,0);grid.DefaultCellStyle.SelectionBackColor=Color.FromArgb(213,234,245);grid.DefaultCellStyle.SelectionForeColor=ink;
   grid.Columns.Add(new DataGridViewTextBoxColumn{HeaderText="Програма (.exe)",FillWeight=60,SortMode=DataGridViewColumnSortMode.NotSortable});
   grid.Columns.Add(new DataGridViewComboBoxColumn{HeaderText="Профіль",DataSource=(string[])Access.Names.Clone(),FillWeight=40,FlatStyle=FlatStyle.Flat});Controls.Add(grid);
   foreach(var r in c.Rules)Add(r.Exe,r.Profile);
   Btn("Додати .exe…",24,504,145,false,()=>{using(var f=new OpenFileDialog{Filter="Програми Windows|*.exe",Multiselect=true,RestoreDirectory=true})if(f.ShowDialog(this)==DialogResult.OK)foreach(var name in f.SafeFileNames){Add(Pilot.Normalize(name),0);grid.FirstDisplayedScrollingRowIndex=grid.Rows.Count-1;}});
   Btn("Новий рядок",179,504,138,false,()=>{Add("program",0);grid.CurrentCell=grid.Rows[grid.Rows.Count-1].Cells[0];grid.BeginEdit(true);});
   Btn("Прибрати правило",327,504,174,false,()=>{if(grid.CurrentRow!=null)grid.Rows.RemoveAt(grid.CurrentRow.Index);});
   Txt("Dolby Access відкриється на час перемикання й закриється автоматично.\nЯкщо ти відкрив вікно сам, воно залишиться відкритим.",24,548,710,54,10);
   Btn("Скасувати",444,611,120,false,()=>Close());
   Btn("Зберегти",574,611,162,true,Save);
 }
}
