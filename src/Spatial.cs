// Copyright (C) 2026 Volodymyr Kikena
// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using Windows.Media.Audio;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

// The default render endpoint is shared by all applications.
internal sealed class Spatial {
    internal static readonly Guid Dolby = new Guid("1459ac38-3875-49bf-bb59-0fe80f4d395d");
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Devices {}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevices {
        void EnumAudioEndpoints(int flow,int mask,out IntPtr collection);
        void GetDefaultAudioEndpoint(int flow,int role,out IDevice device);
    }
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IDevice {
        void Activate(ref Guid id,int context,ref Fx.Variant options,out IntPtr result);
        void OpenPropertyStore(int mode,out IntPtr result);
        void GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }
    // Share one COM class across both paths. The CLR can reuse the same wrapper
    // for the endpoint enumerator even when callers request different types.
    internal static IDevice OpenDefault(out Guid endpoint){
        var list=(IDevices)new Devices(); IDevice device=null;
        try{
            list.GetDefaultAudioEndpoint(0,0,out device);
            string id; device.GetId(out id);
            if(!id.StartsWith("{0.0.0.00000000}.",StringComparison.Ordinal))throw new IOException();
            endpoint=new Guid(id.Substring(id.LastIndexOf('{')));
            var result=device;
            device=null;
            return result;
        }finally{
            if(device!=null)Marshal.ReleaseComObject(device);
            Marshal.ReleaseComObject(list);
        }
    }
    internal static Guid DefaultDevice(){
        Guid endpoint;
        var device=OpenDefault(out endpoint);
        Marshal.ReleaseComObject(device);
        return endpoint;
    }
    internal static string Name(Guid id){
        using(var root=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,RegistryView.Registry64))
        using(var key=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\"+id.ToString("B")+@"\Properties")){
            if(key==null)return T.Unknown;
            return key.GetValue("{b3f8fa53-0004-438e-9003-51a46e139bfc},6") as string ??
                   key.GetValue("{a45c254e-df1c-4efd-8020-67d146a850e0},14") as string ?? T.Unknown;
        }
    }
    internal static Guid Read(Guid id){
        // Read only. Reject unfamiliar Windows property layouts instead of guessing Off.
        using(var root=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,RegistryView.Registry64))
        using(var key=root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render\"+id.ToString("B")+@"\Properties")){
            var data=key==null?null:key.GetValue("{fd8a7b27-0b18-4025-ab1c-bdd6b32e1604},2") as byte[];
            if(data!=null&&data.Length>=9&&data[0]==65){
                if(data.Length==9&&data[8]==0)return Guid.Empty;
                if(data.Length>=28&&data[11]==90){
                    var bytes=new byte[16];Array.Copy(data,12,bytes,0,16);
                    var mode=new Guid(bytes);if(mode!=Guid.Empty)return mode;
                }
            }
            throw new IOException("Unknown spatial format");
        }
    }
    static void Set(Guid id,Guid format){
        // Use the original render endpoint even if Windows has switched outputs.
        string path=@"\\?\SWD#MMDEVAPI#{0.0.0.00000000}."+id.ToString("B")+"#{e6327cad-dcec-4949-ae8a-991e976a79d2}";
        var config=SpatialAudioDeviceConfiguration.GetForDeviceId(path);
        if(config==null)throw new IOException("Audio endpoint unavailable");
        // Windows represents Off as the zero GUID, not an empty string.
        string subtype=format.ToString("B").ToUpperInvariant();
        if(format!=Guid.Empty&&!config.IsSpatialAudioFormatSupported(subtype))
            throw new IOException("Unsupported spatial format");
        var op=config.SetDefaultSpatialAudioFormatAsync(subtype);
        try{
            for(int i=0;op.Status==Windows.Foundation.AsyncStatus.Started;i++){
                if(i>=200){op.Cancel();throw new TimeoutException("Spatial format change timed out");}
                Thread.Sleep(25);
            }
            var result=op.GetResults();
            if(result.Status!=SetDefaultSpatialAudioFormatStatus.Succeeded)
                throw new IOException("Windows spatial audio: "+result.Status);
        }finally{
            if(op.Status!=Windows.Foundation.AsyncStatus.Started)op.Close();
        }
        for(int i=0;i<15;i++){
            Thread.Sleep(100);
            if(Read(id)==format)return;
        }
        throw new IOException("Spatial format not applied");
    }
    readonly Func<Guid,Guid> read;
    readonly Action<Guid,Guid> set;
    internal Spatial():this(Read,Set){}
    internal Spatial(Func<Guid,Guid> get,Action<Guid,Guid> write){read=get;set=write;}
    Guid device,original,expected;
    int mode;
    internal Guid Device {get{return device;}}
    internal bool Active {get{return mode!=0;}}
    internal bool Needs(int next,Guid id){return mode!=next||(Active&&id!=device);}
    internal void Change(int next,Guid id){
        if(Active&&(next==0||id!=device)){
            // Respect external changes made while the game was running.
            if(original!=expected&&read(device)==expected)set(device,original);
            mode=0;
        }
        if(next==0)return;
        var current=read(id);
        if(!Active||current!=expected)original=current;
        var target=next==1?Dolby:Guid.Empty;
        if(current!=target)set(id,target);
        device=id;expected=target;mode=next;
    }
}
