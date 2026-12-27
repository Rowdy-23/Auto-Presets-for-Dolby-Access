using System;
using System.Diagnostics;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using A=System.Windows.Automation.AutomationElement;
class Access {
 [StructLayout(LayoutKind.Sequential)]struct Placement{public int length,flags,show,minX,minY,maxX,maxY,left,top,right,bottom;}
 [DllImport("user32.dll")]static extern bool GetWindowPlacement(IntPtr h,ref Placement place);
 internal static bool Secondary(IntPtr h){
    Placement w=new Placement();w.length=Marshal.SizeOf(w);
    if(!GetWindowPlacement(h,ref w))return false;
    foreach(var s in Screen.AllScreens)if(!s.Primary && s.Bounds.Contains(new System.Drawing.Point((w.left+w.right)/2,(w.top+w.bottom)/2))
       && !Screen.PrimaryScreen.Bounds.IntersectsWith(System.Drawing.Rectangle.FromLTRB(w.left+9,w.top+9,w.right-9,w.bottom-9)))return true;
    return false;
 }
 internal static readonly string[] Keys={"game","movie","music","voice","custom1","custom2","custom3"};
 internal static readonly string[] Names={"Ігри","Кіно","Музика","Голос","Власний 1","Власний 2","Власний 3"};
 const string Prefix="SoundProfileNavigation_";
 static A Get(A root,string id){return root.FindFirst(TreeScope.Descendants,new PropertyCondition(A.AutomationIdProperty,id));}
 static void Select(A a){((SelectionItemPattern)a.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();}
 static int Read(A root){
   foreach(A item in root.FindAll(TreeScope.Descendants,new PropertyCondition(A.ControlTypeProperty,ControlType.ListItem))){
     string id=item.Current.AutomationId;
     for(int i=0;i<Keys.Length;i++)if(id==Prefix+Keys[i]+"_enabled")return i;
   }return -1;
 }
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct ShellInfo {
    public int size,mask; public IntPtr owner;
    public string verb,file,parameters,dir; public int show;
    public IntPtr instance,idList,cls,key; public int hotkey; public IntPtr monitor,process;
 }
 [DllImport("shell32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 static extern bool ShellExecuteEx(ref ShellInfo info);
 [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(System.Drawing.Point pt,uint flags);
 [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
 static IntPtr Launch(){
   Screen target=Array.Find(Screen.AllScreens,s=>!s.Primary);
   if(target==null)throw new Exception("Потрібен додатковий монітор.");
   var pt=new System.Drawing.Point(target.Bounds.Left+20,target.Bounds.Top+20);
   ShellInfo si=new ShellInfo{size=Marshal.SizeOf(typeof(ShellInfo)),mask=0x200000|0x400|0x100,
     monitor=MonitorFromPoint(pt,0),verb="open",show=4,
     file=@"shell:AppsFolder\DolbyLaboratories.DolbyAccess_rz1tebttyb220!App"};
   if(si.monitor==IntPtr.Zero||!ShellExecuteEx(ref si))throw new Exception("Не вдалося запустити Dolby Access.");
   for(int i=0;i<100;i++){
     Thread.Sleep(180);IntPtr h=Window();
     if(h!=IntPtr.Zero){Thread.Sleep(400);if(Window()==h)return h;}
   }
   throw new Exception("Dolby Access не відкрився вчасно.");
 }
 internal static int Set(int desired,Action<int> before){
   IntPtr fg=GetForegroundWindow(),h=Window();
   bool own=h==IntPtr.Zero;
   if(own)h=Launch();
   if(!Secondary(h))throw new Exception("Перемісти Dolby Access на додатковий монітор.");
   bool wasMin=IsIconic(h);
   bool done=false;
   try{
   if(wasMin){ShowWindowAsync(h,4);Thread.Sleep(650);}
   if(!Secondary(h))throw new Exception("Dolby Access поза додатковим екраном.");
   A root=null;int current=-1;
   for(int n=0;n<50;n++){
     if(!Secondary(h)||Window()!=h)throw new Exception("Вікно Dolby Access змінилося.");
     try{
       root=A.FromHandle(h);current=Read(root);
       if(current>=0)break;
       if(n%5==0){
         var tab=Get(root,"NavigationPanel_settingsTabLabel");
         if(tab!=null&&tab.Current.IsEnabled)Select(tab);
       }
     }catch(ElementNotAvailableException){}catch(InvalidOperationException){}
     Thread.Sleep(240);
   }
   if(current<0)throw new Exception("Dolby Access не показав профілі. Перевір вкладку налаштувань.");
   if(before!=null)before(current);
   if(desired<0||current==desired){done=true;return current;}
   var a=Get(root,Prefix+Keys[desired]);
   if(a==null)throw new Exception("Профіль недоступний у Dolby Access.");
   if(!Secondary(h))throw new Exception("Dolby Access поза додатковим екраном.");
   Select(a);
   for(int n=0;n<15;n++){Thread.Sleep(120);if(Read(root)==desired){Thread.Sleep(550);done=true;return desired;}}
   throw new Exception("Dolby Access не підтвердив перемикання.");
   }finally{
    if(Secondary(h)&&Window()==h){
      if((own||wasMin)&&fg!=h&&GetForegroundWindow()==h&&IsWindow(fg))SetForegroundWindow(fg);
      if(own&&done){
        PostMessage(h,0x10,IntPtr.Zero,IntPtr.Zero);
        for(int i=0;i<20&&Window()==h;i++)Thread.Sleep(100);
        if(Window()==h)throw new Exception("Windows залишила Dolby Access відкритим.");
      }else if(wasMin){ShowWindowAsync(h,7);Thread.Sleep(220);}
    }
   }
 }
 [DllImport("user32.dll")] static extern bool ShowWindowAsync(IntPtr h,int state);
 internal delegate bool Visit(IntPtr h,IntPtr p);
 [DllImport("user32.dll")] internal static extern bool EnumWindows(Visit v,IntPtr p);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h,out int id);
 [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
 internal static string Title(IntPtr h){var s=new StringBuilder(128);GetWindowText(h,s,128);return s.ToString();}
 internal static IntPtr Window(){
   IntPtr found=IntPtr.Zero;
   EnumWindows(delegate(IntPtr h,IntPtr p){
     if(Title(h)!="Dolby Access"||!IsWindowVisible(h))return true;
     try{int id;GetWindowThreadProcessId(h,out id);var name=Process.GetProcessById(id).ProcessName;
     if(name=="ApplicationFrameHost"){found=h;return false;}}catch{}
     return true;
   },IntPtr.Zero);return found;
 }
}
