// Copyright (C) 2026 Volodymyr Kikena
// SPDX-License-Identifier: GPL-3.0-only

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
 // Resolve the target on each launch, including after a display is unplugged.
 internal static Screen PreferredDisplay(Screen[] displays){
    return Array.Find(displays,s=>!s.Primary) ?? Array.Find(displays,s=>s.Primary);
 }
 internal static readonly string[] Keys={"game","movie","music","voice","custom1","custom2","custom3"};
 internal static string[] Names {get{return T.Profiles;}}
 const string Prefix="SoundProfileNavigation_";
 static A Get(A root,string id){return root.FindFirst(TreeScope.Descendants,new PropertyCondition(A.AutomationIdProperty,id));}
 static void Select(A a){((SelectionItemPattern)a.GetCurrentPattern(SelectionItemPattern.Pattern)).Select();}
 internal static int VisibleProfile(){
    try{var h=Window();return h==IntPtr.Zero?-1:Read(A.FromHandle(h));}catch{return -1;}
 }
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
 [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
 [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] static extern bool IsWindow(IntPtr h);
 internal static IntPtr Launch(){
   Screen target=PreferredDisplay(Screen.AllScreens);
   if(target==null)throw new Exception(T.NoDisplay);
   var pt=new System.Drawing.Point(target.Bounds.Left+20,target.Bounds.Top+20);
   ShellInfo si=new ShellInfo{size=Marshal.SizeOf(typeof(ShellInfo)),mask=0x200000|0x400|0x100,
     monitor=MonitorFromPoint(pt,1),verb="open",show=4,
     file=@"shell:AppsFolder\DolbyLaboratories.DolbyAccess_rz1tebttyb220!App"};
   if(si.monitor==IntPtr.Zero||!ShellExecuteEx(ref si))throw new Exception(T.LaunchFailed);
   for(int i=0;i<100;i++){
     Thread.Sleep(180);IntPtr h=Window();
     if(h!=IntPtr.Zero){Thread.Sleep(400);if(Window()==h)return h;}
   }
   throw new Exception(T.Timeout);
 }
 internal static int Set(int desired,Action<int> before,int expected=-1){
   IntPtr fg=GetForegroundWindow(),h=Window();
   bool own=h==IntPtr.Zero;
   if(own)h=Launch();
   bool wasMin=IsIconic(h);
   bool done=false;
   try{
   if(wasMin){ShowWindowAsync(h,4);Thread.Sleep(650);}
   A root=null;int current=-1;
   for(int n=0;n<50;n++){
     if(Window()!=h)throw new Exception(T.Changed);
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
   if(current<0)throw new Exception(T.NoProfiles);
   if(before!=null)before(current);
   if(desired<0||current==desired||(expected>=0&&current!=expected)){done=true;return current;}
   var a=Get(root,Prefix+Keys[desired]);
   if(a==null)throw new Exception(T.Unavailable);
   if(Window()!=h)throw new Exception(T.Changed);
   Select(a);
   // Dolby Access rebuilds the list on selection. Read fresh elements while
   // waiting for confirmation, without issuing a second selection.
   for(int n=0;n<25;n++){
     Thread.Sleep(120);
     if(Window()!=h)throw new Exception(T.Changed);
     try{
       if(Read(A.FromHandle(h))==desired){Thread.Sleep(550);done=true;return desired;}
     }catch(ElementNotAvailableException){}catch(InvalidOperationException){}
   }
   throw new Exception(T.Unconfirmed);
   }finally{
    if(Window()==h){
      if((own||wasMin)&&fg!=h&&GetForegroundWindow()==h&&IsWindow(fg))SetForegroundWindow(fg);
      if(own&&done){
        PostMessage(h,0x10,IntPtr.Zero,IntPtr.Zero);
        for(int i=0;i<20&&Window()==h;i++)Thread.Sleep(100);
        if(Window()==h)throw new Exception(T.LeftOpen);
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
