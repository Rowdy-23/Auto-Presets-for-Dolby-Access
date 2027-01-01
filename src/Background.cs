// Copyright (C) 2026 Volodymyr Kikena
// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Security.Cryptography;

// Local snapshots only. Never infer the device settings from another endpoint.
static class BackgroundProfiles {
 static string PathFor(Guid id){return Path.Combine(Config.Folder,"profiles-v1",id.ToString("N")+".bin");}
 static void RequireDevice(Guid id){
  if(id==Guid.Empty||Spatial.DefaultDevice()!=id)throw new IOException(T.ChangedOutput);
 }
 static void Check(byte[] b,int i){
  int offset=0;
  for(int j=0;j<3;j++){
   int n=BitConverter.ToInt32(b,offset);
   if(n<1||n>4096||(j==2&&n!=5))throw new InvalidDataException(T.NeedSetup);
   offset+=n+4;
  }
  if(offset!=b.Length||Fx.Profile(b)!=i+1)throw new InvalidDataException(T.NeedSetup);
 }
 static void Save(Guid id,byte[][] data){
  string path=PathFor(id),tmp=path+".new";
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  using(var ms=new MemoryStream())
  using(var w=new BinaryWriter(ms))
  using(var hash=SHA256.Create()){
   w.Write(id.ToByteArray());
   for(int i=0;i<7;i++){Check(data[i],i);w.Write(data[i].Length);w.Write(data[i]);}
   w.Write(hash.ComputeHash(ms.ToArray()));File.WriteAllBytes(tmp,ms.ToArray());
  }
  if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
 }
 static byte[][] Load(Guid id){
  string path=PathFor(id);var info=new FileInfo(path);
  if(!info.Exists||info.Length<80||info.Length>65536)throw new IOException(T.NeedSetup);
  byte[] raw=File.ReadAllBytes(path);
  using(var r=new BinaryReader(new MemoryStream(raw)))
  using(var hash=SHA256.Create()){
   if(!hash.ComputeHash(raw,0,raw.Length-32).SequenceEqual(raw.Skip(raw.Length-32))||new Guid(r.ReadBytes(16))!=id)throw new IOException(T.NeedSetup);
   var data=new byte[7][];
   for(int i=0;i<7;i++){
    int n=r.ReadInt32();if(n<17||n>8210)throw new IOException(T.NeedSetup);
    data[i]=r.ReadBytes(n);Check(data[i],i);
   }
   if(r.BaseStream.Position!=raw.Length-32)throw new IOException(T.NeedSetup);
   return data;
  }
 }
 internal static int Read(){
  try{using(var f=new Fx()){
   int i=Fx.Profile(f.Read())-1;return i>=0&&i<7?i:-1;
  }}catch{return -1;}
 }
 internal static bool Ready(){
  try{using(var f=new Fx()){var current=f.Read();return Load(f.device).Any(p=>p.SequenceEqual(current));}}catch{return false;}
 }
 internal static int Set(Guid id,int goal,Action<int> before,int expected){
  RequireDevice(id);
  if(Access.Window()!=IntPtr.Zero)throw new IOException(T.CloseAccess);
  var data=Load(id);var now=Fx.Snapshot(id);int current=Fx.Profile(now)-1;
  if(current<0||current>=7)throw new IOException(T.NeedSetup);
  if(expected>=0&&current!=expected)return current;
  if(!now.SequenceEqual(data[current]))throw new IOException(T.NeedSetup);
  if(before!=null)before(current);
  if(current==goal)return current;
  RequireDevice(id);
  if(Access.Window()!=IntPtr.Zero)throw new IOException(T.CloseAccess);
  Fx.Apply(id,now,data[goal]);return goal;
 }
 internal static int Calibrate(){
  if(Access.Window()!=IntPtr.Zero)throw new IOException(T.CloseAccess);
  Guid id=Spatial.DefaultDevice();
  if(Spatial.Read(id)!=Spatial.Dolby)throw new IOException("Dolby Atmos • "+T.AtmosModes[1]);
  var original=Fx.Snapshot(id);int start=Fx.Profile(original)-1;
  if(start<0||start>6)throw new IOException(T.NeedSetup);
  var data=new byte[7][];data[start]=original;
  IntPtr h=Access.Launch();
  try{
   Access.Set(-1,null);
   for(int i=0;i<7;i++){
    if(i==start)continue;
    RequireDevice(id);if(Access.Window()!=h)throw new IOException(T.Changed);
    Access.Set(i,null);Thread.Sleep(450);
    data[i]=Fx.Snapshot(id);Check(data[i],i);
    if(!data[i].SequenceEqual(Fx.Snapshot(id)))throw new IOException(T.NeedSetup);
   }
  }finally{
   RequireDevice(id);
   if(Access.Window()==h&&Access.VisibleProfile()!=start)Access.Set(start,null);
   var now=Fx.Snapshot(id);
   if(!now.SequenceEqual(original))Fx.Apply(id,now,original);
   if(Access.Window()==h){
    Access.PostMessage(h,16,IntPtr.Zero,IntPtr.Zero);
    for(int i=0;i<30&&Access.Window()==h;i++)Thread.Sleep(100);
    if(Access.Window()==h)throw new IOException(T.LeftOpen);
   }
  }
  RequireDevice(id);
  if(!Fx.Snapshot(id).SequenceEqual(original))throw new IOException(T.NeedSetup);
  Save(id,data);return start;
 }
}
partial class Pilot {
 internal bool CanSetup {get{return !busy&&!installing&&previous<0&&!spatial.Active;}}
 internal async Task<bool> SetupProfiles(Form owner){
  if(!CanSetup){MessageBox.Show(owner,T.WaitIdle,"Atmos AutoSwitch");return false;}
  busy=true;
  try{
   if(MessageBox.Show(owner,T.SetupInfo,"Atmos AutoSwitch",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return false;
   owner.Enabled=false;Status(T.Calibrating);
   int actual=await Task.Run(()=>BackgroundProfiles.Calibrate());
   ConfirmProfile(actual);Reset();Status(T.Idle);return true;
  }catch(Exception e){Status(T.Error+e.Message);MessageBox.Show(owner,e.Message,"Atmos AutoSwitch");return false;}
  finally{busy=false;if(!owner.IsDisposed){owner.Enabled=true;owner.Activate();}}
 }
}
