// Copyright (C) 2026 Volodymyr Kikena
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Diagnostics;
using System.Collections.Concurrent;

// Display strings are separate from the process names used for matching.
internal static class Titles {
    static readonly Dictionary<string,string> Known=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase){
        {"mpv","mpv Media Player"},{"vlc","VLC media player"},{"mpc-hc64","Media Player Classic – Home Cinema"},
        {"PotPlayerMini64","PotPlayer"},{"Spotify","Spotify"},{"AIMP","AIMP"},{"foobar2000","foobar2000"},
        {"TslGame","PUBG: BATTLEGROUNDS"},{"Cyberpunk2077","Cyberpunk 2077"},
        {"witcher3","The Witcher 3: Wild Hunt"},{"cs2","Counter-Strike 2"},
        {"Stalker2-Win64-Shipping","S.T.A.L.K.E.R. 2: Heart of Chornobyl"},
        {"ReadyOrNot-Win64-Shipping","Ready or Not"},{"VALORANT-Win64-Shipping","VALORANT"},
        {"helldivers2","HELLDIVERS 2"},{"ArmaReforgerSteam","Arma Reforger"}
    };
    static readonly ConcurrentDictionary<string,string> Cache=new ConcurrentDictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    static string Clean(string s){
        if(string.IsNullOrWhiteSpace(s)||s.Length>150||s.IndexOfAny(new[]{'\r','\n','\t','\\','/'})>=0)return null;
        return Pilot.Normalize(s.Trim());
    }
    static string Steam(string path){
        const string root=@"\steamapps\common\";
        int idx=path.IndexOf(root,StringComparison.OrdinalIgnoreCase);
        if(idx<0)return null;
        string folder=path.Substring(idx+root.Length).Split('\\')[0];
        string library=path.Substring(0,idx)+@"\steamapps";
        foreach(string f in Directory.EnumerateFiles(library,"appmanifest_*.acf")){
            try{
                if(new FileInfo(f).Length>1048576)continue;
                string text=File.ReadAllText(f);
                var dir=Regex.Match(text,"\"installdir\"\\s*\"([^\"]+)\"",RegexOptions.IgnoreCase);
                if(!folder.Equals(dir.Groups[1].Value,StringComparison.OrdinalIgnoreCase))continue;
                return Clean(Regex.Match(text,"\"name\"\\s*\"([^\"]+)\"",RegexOptions.IgnoreCase).Groups[1].Value);
            }catch(IOException){}catch(UnauthorizedAccessException){}
        }
        return null;
    }
    internal static string Resolve(string exe,string path){
        string title=null;
        if(!string.IsNullOrEmpty(path)){
            try{title=Steam(path);}catch{}
            if(title==null&&!Known.TryGetValue(exe,out title)){
                try{
                    var v=FileVersionInfo.GetVersionInfo(path);
                    foreach(var s in new[]{v.ProductName,v.FileDescription}){
                        var value=Clean(s);
                        if(value!=null&&!Regex.IsMatch(value,@"^(Unreal Engine.*|UE[45]|Unity Player|Microsoft® Windows® Operating System|Application|Game)$",RegexOptions.IgnoreCase)){
                            title=value;break;
                        }
                    }
                }catch{}
            }
        }
        if(!string.IsNullOrEmpty(title))Cache[exe]=title;
        return Name(exe,null);
    }
    internal static string Running(string exe,int id){
        string title;
        if(Cache.TryGetValue(exe,out title))return title;
        try{using(var p=Process.GetProcessById(id)){
             if(p.ProcessName.Equals(exe,StringComparison.OrdinalIgnoreCase))return Cache[exe]=Resolve(exe,p.MainModule.FileName);
        }}catch{}
        return Name(exe,null);
    }
    internal static string Saved(string exe,string saved){
        string label;
        return Cache.TryGetValue(exe,out label)?label:saved;
    }
    internal static string Name(string exe,string saved){
        string title;
        if(Cache.TryGetValue(exe,out title))return title;
        if(!string.IsNullOrWhiteSpace(saved))return saved;
        if(Known.TryGetValue(exe,out title))return title;
        string stem=Regex.Replace(exe,@"[-_]Win(32|64)[-_]Shipping$","",RegexOptions.IgnoreCase);
        return stem.Replace('_',' ');
    }
}
