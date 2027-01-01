// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.IO;
using System.Threading;
using System.Diagnostics;

sealed class Fx:IDisposable {
 [ComImport,Guid("302ae7f9-d7e0-43e4-971b-1f8293613d2a"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Effects {void Skip();void User(int mode,out Store store);}
 [ComImport,Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Store {void Count(out uint count);void At(uint n,out Key key);void Get(ref Key key,out Variant value);void Set(ref Key key,ref Variant value);void Commit();}
 [StructLayout(LayoutKind.Explicit,Size=24)]internal struct Variant {
  [FieldOffset(0)]public ushort type;[FieldOffset(8)]public IntPtr ptr;[FieldOffset(8)]public int size;[FieldOffset(16)]public IntPtr bytes;
 }
 [DllImport("ole32.dll")]static extern int PropVariantClear(ref Variant v);
 [StructLayout(LayoutKind.Sequential,Pack=4)]struct Key {
  public Guid id;public int pid;
  public Key(string g,int p){id=new Guid(g);pid=p;}
 }
 const string Audio="1b4dab55-b1fb-4d8c-8317-f2d4a96efbb8";
 static Key[] keys={new Key(Audio,2),new Key(Audio,5),new Key("e36464a1-2f4b-440b-a776-8b32b26a7f01",1)};

 Store store;
 internal readonly Guid device;
 public Fx(bool write=false){
  if(IntPtr.Size!=8)throw new Exception("x64 required");
  Spatial.IDevice d=null;Effects fx=null;IntPtr obj=IntPtr.Zero;
  Variant v=new Variant{type=72,ptr=Marshal.AllocCoTaskMem(16)};
  try{
   d=Spatial.OpenDefault(out device);
   Marshal.Copy(new Guid("45da5c30-2837-4ac4-b1e2-50acc3865974").ToByteArray(),0,v.ptr,16);
   Guid iid=typeof(Effects).GUID;d.Activate(ref iid,1,ref v,out obj);
   fx=(Effects)Marshal.GetObjectForIUnknown(obj);fx.User(write?2:0,out store);
  }finally{
   PropVariantClear(ref v);
   if(fx!=null)Marshal.ReleaseComObject(fx);if(obj!=IntPtr.Zero)Marshal.Release(obj);
   if(d!=null)Marshal.ReleaseComObject(d);
  }
 }
 public void Dispose(){if(store!=null)Marshal.ReleaseComObject(store);store=null;}
 internal byte[] Read(){
  using(var s=new MemoryStream()){
   for(int i=0;i<3;i++){
    Variant v;store.Get(ref keys[i],out v);
    try{
     if(v.type!=65||v.size<1||v.size>4096||(i==2&&v.size!=5)||v.bytes==IntPtr.Zero)throw new IOException("Unsupported Dolby layout "+i+" "+v.type+" "+v.size);
     s.Write(BitConverter.GetBytes(v.size),0,4);var b=new byte[v.size];Marshal.Copy(v.bytes,b,0,b.Length);s.Write(b,0,b.Length);
    }finally{PropVariantClear(ref v);}
   }return s.ToArray();
  }
 }
 internal static int Profile(byte[] data){return BitConverter.ToInt32(data,data.Length-4);}
 internal static void Check(bool ok,string why){if(!ok)throw new IOException(why);}
 internal static byte[] Snapshot(Guid expected){
  using(var f=new Fx()){Check(f.device==expected,"Output changed");return f.Read();}
 }
 void Write(byte[] data){
  int check=0;
  for(int i=0;i<3;i++){int n=BitConverter.ToInt32(data,check);Check(n>0&&n<=4096&&(i!=2||n==5),"Invalid size");check+=4+n;}
  Check(check==data.Length,"Invalid total");
  int offset=0;
  for(int i=0;i<3;i++){
   int len=BitConverter.ToInt32(data,offset);offset+=4;Variant v=new Variant{type=65,size=len,bytes=Marshal.AllocCoTaskMem(len)};
   try{Marshal.Copy(data,offset,v.bytes,v.size);store.Set(ref keys[i],ref v);offset+=v.size;}finally{PropVariantClear(ref v);}
  }
  store.Commit();
 }
 internal static void Apply(Guid id,byte[] from,byte[] to){
  using(var f=new Fx(true)){
   Check(f.device==id&&f.Read().SequenceEqual(from),"Device or configuration changed");
   try{
    f.Write(to);Thread.Sleep(500);
    Check(Snapshot(id).SequenceEqual(to),"Verification failed");
   }catch{f.Write(from);throw;}
  }
 }
}
