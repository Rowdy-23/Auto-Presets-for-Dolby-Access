// Copyright (C) 2027 Volodymyr Kikena
// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

partial class Pilot {
 internal bool Scanning;
 internal async void ScanSteam(bool manualScan){
  if(Scanning)return;
  Scanning=true;
  if(options!=null)options.ScanState();
  string message=T.ScanFailed;
  try{
   var library=await Task.Run(()=>SteamLibrary.Scan());
   if(library.Libraries==0)return;
   var saved=cfg.Rules.Where(x=>!String.IsNullOrEmpty(x.SteamId)).Concat(cfg.SteamHistory)
    .GroupBy(x=>x.SteamId).Select(group=>group.First()).ToArray();
   var merged=library.Merge(cfg.Rules,saved,cfg.HiddenGames);
   cfg.SteamHistory=saved.Where(r=>!merged.Any(m=>m.SteamId==r.SteamId)).ToArray();
   cfg.Rules=merged;
   if(options!=null)options.ShowGames(library,saved);
   message=String.Format(T.FoundSteam,library.Found.Count,library.Libraries);
   if(!library.Complete)message+=Environment.NewLine+T.ScanFailed;
  }catch(Exception e){Log(e.Message);}
  finally{
   Scanning=false;
   if(options!=null){
    options.ScanState();
    if(manualScan)MessageBox.Show(options,message,"Atmos AutoSwitch",MessageBoxButtons.OK,MessageBoxIcon.Information);
   }
  }
 }
}
partial class Options {
 Button scanButton;
 HashSet<string> hiddenGames;
 internal void ScanState(){
  scanButton.Enabled=!app.Scanning;
  scanButton.Text=app.Scanning?T.Scanning:T.ScanSteam;
 }
 void RememberRemoved(DataGridViewRow row){
  string id=row.Tag as string;
  if(id!=null){hiddenGames.Add(id);row.Tag=null;}
 }
 internal void ShowGames(SteamLibrary library,Rule[] saved){
  grid.EndEdit();
  var existing=grid.Rows.Cast<DataGridViewRow>().Select(row=>new Rule(Pilot.Normalize(Convert.ToString(row.Cells[0].Value)),Convert.ToInt32(row.Cells[1].Value)){
   DisplayName=row.Cells[0].Tag as string,Atmos=Convert.ToInt32(row.Cells[2].Value),SteamId=row.Tag as string
  }).ToArray();
  int top=grid.FirstDisplayedScrollingRowIndex;
  var current=grid.CurrentRow;
  var selected=current==null?null:current.Cells[0].Value as string;
  var result=library.Merge(existing,saved,hiddenGames);
  grid.Rows.Clear();
  foreach(var r in result)Add(r.Exe,r.Profile,r.DisplayName,r.Atmos,r.SteamId);
  int index=Array.FindIndex(result,r=>r.Exe==selected);
  if(index>=0)grid.CurrentCell=grid.Rows[index].Cells[0];
  if(top>=0&&top<grid.Rows.Count)grid.FirstDisplayedScrollingRowIndex=top;
 }
}

internal sealed class SteamLibrary {
 static StringComparer eq=StringComparer.OrdinalIgnoreCase;
 static readonly string[] samples={"TslGame","Cyberpunk2077","witcher3","cs2","Stalker2-Win64-Shipping","ReadyOrNot-Win64-Shipping","VALORANT-Win64-Shipping","helldivers2","ArmaReforgerSteam"};
 // Older builds seeded these nine rows as one block. Keep edits and manually added rows.
 internal static void Migrate(Config c){
  if(c.Rules==null)return;
  int first=Array.FindIndex(c.Rules,r=>eq.Equals(r.Exe,samples[0]));
  if(first<0||!c.Rules.Skip(first).Take(samples.Length).Select(x=>x.Exe).SequenceEqual(samples,eq))return;
  c.Rules=c.Rules.Where((r,i)=>i<first||i>=first+samples.Length||r.Atmos!=0||r.Profile!=0||!String.IsNullOrEmpty(r.DisplayName)||r.SteamId!=null).ToArray();
 }
 internal List<Rule> Found=new List<Rule>();
 internal bool Complete=true;
 internal int Libraries;
 static string Read(string file){
  if(new FileInfo(file).Length>2097152)throw new IOException();
  return File.ReadAllText(file);
 }
 static string Field(string s,string key){
  return Regex.Match(s,"\""+key+"\"\\s*\"([^\"\\r\\n]*)\"",RegexOptions.IgnoreCase).Groups[1].Value;
 }
 internal static SteamLibrary Scan(){
  string root=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
  if(string.IsNullOrEmpty(root))root=Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam","InstallPath",null) as string;
  return Scan(root??Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam"));
 }
 static bool Local(string path){
  return Regex.IsMatch(path,@"^[A-Za-z]:[\\/]")&&new DriveInfo(path.Substring(0,1)).DriveType!=DriveType.Network;
 }
 internal static SteamLibrary Scan(string root){
  var scan=new SteamLibrary();var roots=new HashSet<string>(eq);
  if(!Local(root)){scan.Complete=false;return scan;}
  roots.Add(Path.GetFullPath(root).TrimEnd('\\'));
  var index=Path.Combine(root,"steamapps","libraryfolders.vdf");
  if(File.Exists(index)){
   foreach(Match m in Regex.Matches(Read(index),@"""(?:path|\d+)""\s*""([A-Za-z]:[\\/][^""\r\n]*)""",RegexOptions.IgnoreCase)){
    string p=m.Groups[1].Value.Replace(@"\\",@"\");
    if(Local(p))roots.Add(Path.GetFullPath(p).TrimEnd('\\'));
   }
  }
  foreach(var library in roots){
   try{
    string apps=Path.Combine(library,"steamapps");
    var files=Directory.GetFiles(apps,"appmanifest_*.acf");scan.Libraries++;
    foreach(var f in files){
     try{scan.Game(apps,f);}catch(IOException){scan.Complete=false;}catch(UnauthorizedAccessException){scan.Complete=false;}
    }
   }catch(IOException){scan.Complete=false;}catch(UnauthorizedAccessException){scan.Complete=false;}
  }
  scan.Found=scan.Found.OrderBy(x=>x.DisplayName,eq).ToList();return scan;
 }
 static readonly HashSet<string> tools=new HashSet<string>{"228980","2375780","431960","629520","993090","250820","1070560","1826330","1391110"};
 static string Stem(string name){return Regex.Replace(name.ToLowerInvariant(),@"[^\p{L}\p{N}]","");}
 void Game(string apps,string file){
  string s=Read(file),id=Field(s,"appid"),dir=Field(s,"installdir"),name=Field(s,"name");int flags;
  if(!Regex.IsMatch(id,@"^\d+$")||!eq.Equals(Path.GetFileName(file),"appmanifest_"+id+".acf")||tools.Contains(id)||
     !int.TryParse(Field(s,"StateFlags"),out flags)||(flags&4)==0||String.IsNullOrWhiteSpace(dir)||dir=="."||dir==".."||
     dir.IndexOfAny(Path.GetInvalidFileNameChars())>=0||String.IsNullOrWhiteSpace(name)||Found.Any(g=>g.SteamId==id))return;
  string folder=Path.Combine(apps,"common",dir);
  if(!Directory.Exists(folder))return;
  string exe=FindExe(folder,id,Stem(dir),Stem(name));
  if(exe==null||Found.Any(g=>eq.Equals(g.Exe,exe)))return;
  Found.Add(new Rule(exe,0){SteamId=id,DisplayName=name});
 }
 static string FindExe(string root,string id,string folder,string title){
  // This game ships the main binary in a folder normally used for prerequisites.
  if(id=="22120"&&File.Exists(Path.Combine(root,"redist","Penumbra.exe")))return "Penumbra";
  var queue=new Queue<string>();queue.Enqueue(root);
  string best=null;int score=-1;long size=0;
  string known=id=="578080"?"TslGame":id=="2531310"?"tlou-ii":id=="730"?"cs2":id=="305620"?"tld":null;
  for(int n=0;n<1200&&queue.Count>0;n++){
   string d=queue.Dequeue();
   if((File.GetAttributes(d)&FileAttributes.ReparsePoint)!=0)continue;
   foreach(string file in Directory.EnumerateFiles(d,"*.exe")){
    string exe=Path.GetFileNameWithoutExtension(file);
    if(eq.Equals(exe,known))return exe;
    if(!eq.Equals(Path.GetExtension(file),".exe")||Regex.IsMatch(exe,@"(?i)crash|redist|setup|unins|installer|launcher|anti.?cheat|beservice|dotnet-|oalinst|webhelper|diagnostic|reporter|bootstrap|benchmark|updater|dedicated|server$|^vc_|^dxweb"))continue;
    var fi=new FileInfo(file);if((fi.Attributes&FileAttributes.ReparsePoint)!=0||fi.Length==0)continue;
    string stem=Stem(exe);if(stem.Length<2)continue;
    int rank=Regex.IsMatch(exe,@"(?i)-win(?:64|32)-shipping$")?120:
     stem==folder||stem==title?100:folder.StartsWith(stem)||title.StartsWith(stem)?80:d==root?50:20;
    if(rank>score||(rank==score&&fi.Length>size)){best=exe;score=rank;size=fi.Length;}
   }
   if(d.Substring(root.Length).Count(c=>c=='\\')>=7)continue;
   foreach(string sub in Directory.EnumerateDirectories(d)){
    if(queue.Count<1200&&!Regex.IsMatch(Path.GetFileName(sub),@"(?i)^(engine|_?commonredist|_?redist|directx|support|extras|movies|thirdparty|easyanticheat|battleye|prerequisites|dotnet|content|_install)$"))queue.Enqueue(sub);
   }
  }
  return best;
 }
 internal Rule[] Merge(Rule[] current,IEnumerable<Rule> saved,IEnumerable<string> ignored){
  var remove=new HashSet<string>(ignored);
  var result=current.Where(x=>String.IsNullOrEmpty(x.SteamId)||!Complete||Found.Any(f=>x.SteamId==f.SteamId)).ToList();
  var used=new HashSet<string>(result.Select(x=>x.Exe),eq);
  foreach(var game in Found){
   if(remove.Contains(game.SteamId))continue;
   var old=result.FirstOrDefault(x=>x.SteamId==game.SteamId);
   if(old!=null){
    if(!eq.Equals(old.Exe,game.Exe)&&used.Add(game.Exe)){used.Remove(old.Exe);old.Exe=game.Exe;}
    old.DisplayName=game.DisplayName;continue;
   }
   if(!used.Add(game.Exe))continue;
   var stored=saved.FirstOrDefault(x=>x.SteamId==game.SteamId);
   result.Add(new Rule(game.Exe,stored==null?0:stored.Profile){SteamId=game.SteamId,DisplayName=game.DisplayName,Atmos=stored==null?0:stored.Atmos});
  }
  return result.ToArray();
 }
}
