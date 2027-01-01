// Copyright (C) 2026 Volodymyr Kikena
// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.IO.Compression;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Collections.Generic;

internal static class Updates {
 internal const string Repo="Rowdy-23/Auto-Presets-for-Dolby-Access";
 internal const string Page="https://github.com/"+Repo+"/releases";
 internal static readonly Version Current=typeof(Pilot).Assembly.GetName().Version;
 public class Asset {public string name{get;set;} public string digest{get;set;}}
 public class Release {public string tag_name{get;set;} public bool draft{get;set;} public bool prerelease{get;set;} public Asset[] assets{get;set;}}
 internal class Offer {internal Version version;internal string hash,url;}
 internal static Offer Parse(string json,Version current){
    var r=new JavaScriptSerializer().Deserialize<Release>(json);
    if(r==null||r.draft||r.prerelease||string.IsNullOrEmpty(r.tag_name)||!r.tag_name.StartsWith("v"))throw new InvalidDataException();
    Version v;
    if(!Version.TryParse(r.tag_name.Substring(1),out v)||v.Build<0||v.Revision>=0||r.tag_name!="v"+v)throw new InvalidDataException();
    if(v<=current)return null;
    string filename="AtmosAutoSwitch-"+v+"-win64.zip";
    var a=r.assets.Single(x=>x.name==filename);
    if(a.digest==null||!System.Text.RegularExpressions.Regex.IsMatch(a.digest,@"\Asha256:[0-9a-fA-F]{64}\z"))throw new InvalidDataException();
    return new Offer{version=v,hash=a.digest.Substring(7),url=Page+"/download/v"+v+"/"+filename};
 }
 internal static byte[] Fetch(string url,int limit){
    ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
    for(int i=0;i<4;i++){
       var uri=new Uri(url);
       if(uri.Scheme!="https"||!(uri.Host=="api.github.com"||uri.Host=="github.com"||uri.Host=="release-assets.githubusercontent.com"))throw new InvalidDataException();
       var req=(HttpWebRequest)WebRequest.Create(uri);req.UserAgent="AtmosAutoSwitch/"+Current.ToString(3);
       req.AllowAutoRedirect=false;req.Timeout=15000;req.ReadWriteTimeout=20000;
       using(var res=(HttpWebResponse)req.GetResponse()){
          if((int)res.StatusCode>=300&&(int)res.StatusCode<400){url=res.Headers["Location"];continue;}
          if(res.StatusCode!=HttpStatusCode.OK||res.ContentLength>limit)throw new InvalidDataException();
          using(var input=res.GetResponseStream())using(var ms=new MemoryStream()){
            Copy(input,ms,limit);return ms.ToArray();
          }
       }
    }
    throw new InvalidDataException();
 }
 static void Copy(Stream input,Stream output,int limit){
   byte[] buffer=new byte[32768];int n;
   while((n=input.Read(buffer,0,buffer.Length))>0){limit-=n;if(limit<0)throw new InvalidDataException();output.Write(buffer,0,n);}
 }
 internal static Offer Latest(Version installed=null){
    return Parse(System.Text.Encoding.UTF8.GetString(Fetch("https://api.github.com/repos/"+Repo+"/releases/latest",1500000)),installed??Current);
 }
 internal static readonly string[] Files={"LICENSE","NOTICE.txt","spatial/readme.txt","spatial/svcl.chm","spatial/svcl.exe","AtmosAutoSwitch.exe"};
 internal static void Stage(Offer offer,string dir,byte[] bytes){
   using(var sha=SHA256.Create()){
     if(!string.Equals(BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-",""),offer.hash,StringComparison.OrdinalIgnoreCase))
       throw new InvalidDataException("ZIP checksum");
   }
   Directory.CreateDirectory(Path.Combine(dir,"spatial"));
   using(var zip=new ZipArchive(new MemoryStream(bytes),ZipArchiveMode.Read)){
     foreach(string name in Files){
       var entry=zip.Entries.Single(x=>x.FullName.Replace('\\','/')==name);
       using(var input=entry.Open())using(var output=new FileStream(Path.Combine(dir,name),FileMode.CreateNew))Copy(input,output,16000000);
     }
   }
   var info=FileVersionInfo.GetVersionInfo(Path.Combine(dir,"AtmosAutoSwitch.exe"));
   if(info.ProductName!="Atmos AutoSwitch"||info.FileVersion!=offer.version.ToString()+".0")throw new InvalidDataException("Version mismatch");
   using(var sha=SHA256.Create())using(var file=File.OpenRead(Path.Combine(dir,"spatial/svcl.exe")))
     if(BitConverter.ToString(sha.ComputeHash(file)).Replace("-","")!=Spatial.Hash)throw new InvalidDataException("SVCL checksum");
 }
 internal static string Download(Offer offer){
   string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".update-"+Guid.NewGuid().ToString("N"));
   Stage(offer,dir,Fetch(offer.url,16000000));return dir;
 }
 internal static void Install(string dir,string exe,Action start){
   string root=Path.GetDirectoryName(exe),backup=Path.Combine(dir,"previous");
   Directory.CreateDirectory(Path.Combine(backup,"spatial"));
   Directory.CreateDirectory(Path.Combine(root,"spatial"));
   if((File.GetAttributes(Path.Combine(root,"spatial"))&FileAttributes.ReparsePoint)!=0)throw new IOException();
   var undo=new Stack<Action>();
   try{
     foreach(string name in Files){
       string dest=name=="AtmosAutoSwitch.exe"?exe:Path.Combine(root,name);
       string old=Path.Combine(backup,name);
       if(File.Exists(dest)&&name!="AtmosAutoSwitch.exe"){
         // Leave existing support files untouched, especially in shared folders.
         if(name=="spatial/svcl.exe"&&!File.ReadAllBytes(dest).SequenceEqual(File.ReadAllBytes(Path.Combine(dir,name))))throw new IOException("SVCL mismatch");
         continue;
       }
       if(File.Exists(dest)){
         File.Move(dest,old);
         undo.Push(()=>File.Move(old,dest));
       }
       string staged=Path.Combine(dir,name);
       File.Move(staged,dest);
       undo.Push(()=>File.Move(dest,staged));
     }
     start();
   }catch{
     while(undo.Count!=0)undo.Pop()();
     throw;
   }
 }
}

partial class Pilot {
 bool checking,installing;
 DateTime nextCheck=DateTime.UtcNow.AddSeconds(20);
 internal string CheckLabel {get{return installing?T.Installing:checking?T.Checking:T.Updates;}}
 void DailyUpdate(){
   if(!dailyMenu.Checked||DateTime.UtcNow<nextCheck||checking||installing||busy)return;
   nextCheck=DateTime.UtcNow.AddHours(1);
   if(File.GetLastWriteTimeUtc(Local("update-check"))<DateTime.UtcNow.AddDays(-1))CheckUpdates(false);
 }
 void UpdateButtons(){if(options!=null)options.RefreshUpdate();RefreshMenu();}
 DialogResult Ask(string text,MessageBoxButtons buttons){
   return MessageBox.Show(options!=null&&options.Visible?options:null,text,"Atmos AutoSwitch",buttons,MessageBoxIcon.Information,
    buttons==MessageBoxButtons.YesNo?MessageBoxDefaultButton.Button2:MessageBoxDefaultButton.Button1);
 }
 internal async void CheckUpdates(bool interactive){
   if(checking||installing)return;
   checking=true;UpdateButtons();RefreshGuides();
   try{
     var offer=await Task.Run(()=>Updates.Latest());
     if(tray==null||!tray.Visible)return;
     try{File.WriteAllText(Local("update-check"),"1");}catch(IOException){}
     if(offer==null){if(interactive)Ask(T.Latest,MessageBoxButtons.OK);return;}
     if(!interactive&&!dailyMenu.Checked)return;
     if(!interactive&&matchedPid>0){
       tray.BalloonTipTitle="Atmos AutoSwitch v"+offer.version;tray.BalloonTipText=T.Updates;tray.BalloonTipIcon=ToolTipIcon.Info;tray.ShowBalloonTip(10000);
       return;
     }
     if(Ask("v"+Updates.Current.ToString(3)+" → v"+offer.version+"\n\n"+T.Upgrade,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
     interactive=true;installing=true;UpdateButtons();
     while(busy)await Task.Delay(150);
     var dir=await Task.Run(()=>Updates.Download(offer));
     await Task.Run(()=>spatial.Change(0,Guid.Empty));
     string exe=Application.ExecutablePath;
     Updates.Install(dir,exe,()=>{
        if(Process.Start(new ProcessStartInfo(exe,"/updated "+Process.GetCurrentProcess().Id){UseShellExecute=false})==null)throw new IOException();
     });
     timer.Stop();tray.Visible=false;tray.Dispose();ExitThread();
   }catch(Exception ex){
     Log("Update: "+ex.GetType().Name);
     if(interactive&&tray.Visible&&Ask(T.UpdateError+"\n\n"+Updates.Page+"/latest",MessageBoxButtons.YesNo)==DialogResult.Yes)
       try{Process.Start(Updates.Page+"/latest");}catch{}
   }finally{checking=installing=false;if(tray.Visible)UpdateButtons();}
 }
}
