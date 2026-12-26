using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
namespace TouchDeck {
internal sealed class SensorSnapshot {
 public double? CpuTemp,GpuTemp,GpuLoad,Fps;public uint FpsPid;public string CpuSource="",GpuSource="",GpuName="",FpsSource="",FpsProcess="";
 public DateTime Captured=DateTime.UtcNow;
}
internal sealed class SensorProvider {
 readonly PresentMonSource presentMon=new PresentMonSource();uint lastRtssPid,lastRtssEnd;DateTime lastRtssChanging=DateTime.MinValue;
 public SensorSnapshot Read(uint pid,string process,string amdLog=""){
  var s=new SensorSnapshot();
  try{var hw=HardwareShared.Read();Merge(s,hw);}catch{}
  if(!s.CpuTemp.HasValue||!s.GpuTemp.HasValue||!s.GpuLoad.HasValue)try{var w=MonitorWmi.Read();Merge(s,w);}catch{}
  if(!s.CpuTemp.HasValue||!s.GpuTemp.HasValue||!s.GpuLoad.HasValue){try{var g=VendorGpu.Read();Merge(s,g);}catch{}}
  if(!s.GpuLoad.HasValue)try{double? usage=PdhGpu.Read();if(!usage.HasValue)usage=MonitorWmi.GpuUsage();if(usage.HasValue){s.GpuLoad=usage;s.GpuSource=String.IsNullOrEmpty(s.GpuSource)?"Windows GPU-Engine":s.GpuSource+" / GPU-Engine";}}catch{}
  var log=AmdMetricsLog.Read(amdLog);Merge(s,log);var pm=presentMon.Request(pid,process);if(pm.Fps.HasValue){s.Fps=pm.Fps;s.FpsPid=pid;s.FpsProcess=process;s.FpsSource=pm.Source;}else{s.FpsSource=pm.Error;}
  if(!s.Fps.HasValue)try {uint end;double? fps=Rtss.Read(pid,out end);if(fps.HasValue){if(lastRtssPid!=pid||lastRtssEnd!=end){lastRtssPid=pid;lastRtssEnd=end;lastRtssChanging=DateTime.UtcNow;}if(DateTime.UtcNow-lastRtssChanging<TimeSpan.FromSeconds(5)){s.Fps=fps;s.FpsPid=pid;s.FpsSource="RTSS · aktueller Prozess";s.FpsProcess=process;}}}catch{}
  if(!s.Fps.HasValue&&log.Fps.HasValue){s.Fps=log.Fps;s.FpsPid=0;s.FpsSource=log.FpsSource;s.FpsProcess=log.FpsProcess;}
  return s;
 }
 static void Merge(SensorSnapshot s,SensorSnapshot next){
  if(next==null)return;
  if(!s.CpuTemp.HasValue&&next.CpuTemp.HasValue){s.CpuTemp=next.CpuTemp;s.CpuSource=next.CpuSource;}
  bool got=false;
  if(!s.GpuTemp.HasValue&&next.GpuTemp.HasValue){s.GpuTemp=next.GpuTemp;got=true;}
  if(!s.GpuLoad.HasValue&&next.GpuLoad.HasValue){s.GpuLoad=next.GpuLoad;got=true;}
  if(got){if(String.IsNullOrEmpty(s.GpuName))s.GpuName=next.GpuName;if(String.IsNullOrEmpty(s.GpuSource))s.GpuSource=next.GpuSource;else if(!s.GpuSource.Contains(next.GpuSource))s.GpuSource+=" / "+next.GpuSource;}
 }
 internal static bool Temp(double d){return !Double.IsNaN(d)&&!Double.IsInfinity(d)&&d>0&&d<=150;}
 internal static bool Load(double d){return !Double.IsNaN(d)&&!Double.IsInfinity(d)&&d>=0&&d<=100;}
}
internal sealed class Reading {public string Group="",Name="",Type="";public double Value;}
internal static class Readings {
 internal static SensorSnapshot Select(IEnumerable<Reading> readings,string source){
  var arr=readings.ToList();var s=new SensorSnapshot();
  int score=0;foreach(var r in arr){string name=r.Name.ToLowerInvariant();string group=r.Group.ToLowerInvariant();if(r.Type!="Temperature"||!SensorProvider.Temp(r.Value)||!group.Contains("cpu"))continue;int rank=name.Contains("tctl/tdie")?100:name.Contains("cpu package")?95:name.Contains("cpu die")||name.Contains("die (average)")?90:name.Contains("core max")?75:name.Contains("core average")?65:name=="cpu core"?55:0;if(rank>score){score=rank;s.CpuTemp=r.Value;s.CpuSource=source+" · "+r.Name;}}
  var gpuGroups=arr.Where(r=>r.Group.ToLowerInvariant().Contains("gpu")||r.Group.ToLowerInvariant().Contains("radeon")||r.Group.ToLowerInvariant().Contains("geforce")).GroupBy(r=>r.Group).ToList();
  int best=-1;foreach(var group in gpuGroups){double? temperature=null,usage=null;int tempScore=0,loadScore=0;foreach(var r in group){string name=r.Name.ToLowerInvariant();int tr=name=="gpu temperature"?100:name=="gpu core"||name=="gpu core temperature"?95:name.Contains("gpu edge")||name.Contains("gpu temperature (edge)")?100:0;int lr=name=="gpu core load"||name=="gpu core"||name=="gpu utilization"?100:name=="gpu d3d usage"||name=="gpu 3d"?90:name=="gpu load"?95:0;if(r.Type=="Temperature"&&SensorProvider.Temp(r.Value)&&tr>tempScore){tempScore=tr;temperature=r.Value;}if(r.Type=="Load"&&SensorProvider.Load(r.Value)&&lr>loadScore){loadScore=lr;usage=r.Value;}}
   if(!temperature.HasValue&&!usage.HasValue)continue;int rank=(temperature.HasValue?10:0)+(usage.HasValue?20+(int)Math.Round(usage.Value):0);if(rank>best){best=rank;s.GpuTemp=temperature;s.GpuLoad=usage;s.GpuName=group.Key;s.GpuSource=source;}}
  
  return s;
 }
}
internal static class SharedBytes{
 internal static byte[] Read(string name){using(var map=MemoryMappedFile.OpenExisting(name,MemoryMappedFileRights.Read))using(var v=map.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read)){if(v.Capacity<32||v.Capacity>32*1024*1024)return null;var b=new byte[(int)v.Capacity];v.ReadArray(0,b,0,b.Length);return b;}}
 internal static uint U(byte[] b,int offset){return BitConverter.ToUInt32(b,offset);}
 internal static string Name(byte[] b,int off,int len){int count=0;while(count<len&&b[off+count]!=0)count++;return Encoding.Default.GetString(b,off,count).Trim();}
 internal static bool Section(byte[] b,uint off,uint size,uint count,int min){return size>=min&&size<=32768&&count<=100000&&off>=32&&(ulong)off+(ulong)size*count<=(ulong)b.Length;}
}
internal static class HardwareShared{
 internal static SensorSnapshot Read(){byte[] b=SharedBytes.Read("Global\\HWiNFO_SENS_SM2");return Parse(b);}
 internal static SensorSnapshot Parse(byte[] b){
  if(b==null||b.Length<44)return new SensorSnapshot();uint sig=SharedBytes.U(b,0);if(sig!=0x53695748&&sig!=0x48576953)return new SensorSnapshot();uint ver=SharedBytes.U(b,4);if(ver<1||ver>2)return new SensorSnapshot();
  uint so=0,ss=0,sn=0,ro=0,rs=0,rn=0;bool valid=false;
  foreach(int pollOff in new[]{12,16}){
   if(b.Length<pollOff+32)continue;int n=pollOff+8;so=SharedBytes.U(b,n);ss=SharedBytes.U(b,n+4);sn=SharedBytes.U(b,n+8);ro=SharedBytes.U(b,n+12);rs=SharedBytes.U(b,n+16);rn=SharedBytes.U(b,n+20);
   if(SharedBytes.Section(b,so,ss,sn,264)&&SharedBytes.Section(b,ro,rs,rn,316)){long last=BitConverter.ToInt64(b,pollOff);long now=(long)(DateTime.UtcNow-new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc)).TotalSeconds;if(last>1000000000&&now-last>45)return new SensorSnapshot();valid=true;break;}
  }
  if(!valid)return new SensorSnapshot();
  var names=new string[sn];for(int i=0;i<sn;i++)names[i]=SharedBytes.Name(b,(int)(so+i*ss)+8,128);
  var readings=new List<Reading>();for(int i=0;i<rn;i++){int p=(int)(ro+i*rs);uint idx=SharedBytes.U(b,p+4);if(idx>=sn)continue;string unit=SharedBytes.Name(b,p+268,16);string type=unit.EndsWith("C",StringComparison.OrdinalIgnoreCase)?"Temperature":unit=="%"?"Load":"";if(type=="")continue;double value=BitConverter.ToDouble(b,p+284);readings.Add(new Reading{Group=names[idx],Name=SharedBytes.Name(b,p+12,128),Type=type,Value=value});}
  return Readings.Select(readings,"HWiNFO");
 }
}
internal static class MonitorWmi{
 internal static SensorSnapshot Read(){foreach(string ns in new[]{@"root\LibreHardwareMonitor",@"root\OpenHardwareMonitor"})try{
    var readings=new List<Reading>();var hardware=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    using(var q=new ManagementObjectSearcher(ns,"SELECT Identifier,Name,HardwareType FROM Hardware"))using(var results=q.Get()){foreach(ManagementObject m in results){using(m){string id=Convert.ToString(m["Identifier"]);hardware[id]=Convert.ToString(m["HardwareType"])+" "+Convert.ToString(m["Name"]);}}}
    using(var q=new ManagementObjectSearcher(ns,"SELECT Parent,Name,SensorType,Value FROM Sensor"))using(var results=q.Get()){foreach(ManagementObject m in results){using(m){string type=Convert.ToString(m["SensorType"]);if(type!="Temperature"&&type!="Load")continue;string parent=Convert.ToString(m["Parent"]);string group;if(!hardware.TryGetValue(parent,out group))group=parent;object v=m["Value"];if(v==null)continue;readings.Add(new Reading{Group=group,Name=Convert.ToString(m["Name"]),Type=type,Value=Convert.ToDouble(v)});}}}
    var s=Readings.Select(readings,ns.EndsWith("LibreHardwareMonitor")?"LibreHardwareMonitor":"OpenHardwareMonitor");if(s.CpuTemp.HasValue||s.GpuTemp.HasValue||s.GpuLoad.HasValue)return s;
  }catch{}return new SensorSnapshot();}
 internal static double? GpuUsage(){try{
   var totals=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
   using(var q=new ManagementObjectSearcher(@"root\CIMV2","SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine"))using(var r=q.Get()){foreach(ManagementObject item in r){using(item){string n=Convert.ToString(item["Name"]);if(n.IndexOf("engtype_3D",StringComparison.OrdinalIgnoreCase)<0&&n.IndexOf("engtype_Compute",StringComparison.OrdinalIgnoreCase)<0)continue;int j=n.IndexOf("luid_",StringComparison.OrdinalIgnoreCase);if(j<0)continue;string engine=n.Substring(j);double old=0;totals.TryGetValue(engine,out old);totals[engine]=old+Convert.ToDouble(item["UtilizationPercentage"]);}}}
   return totals.Count==0?(double?)null:Math.Min(100,totals.Values.Max());
  }catch{return null;}}
}
internal static class Rtss{
 internal static double? Read(uint pid,out uint end){end=0;if(pid==0)return null;try{return Parse(SharedBytes.Read("RTSSSharedMemoryV2"),pid,out end);}catch{return null;}}
 internal static double? Parse(byte[] b,uint pid,out uint end){
   end=0;if(b==null||b.Length<36||pid==0)return null;if(SharedBytes.U(b,0)!=0x52545353||SharedBytes.U(b,4)<0x00020000||SharedBytes.U(b,4)>=0x00030000)return null;
   uint sz=SharedBytes.U(b,8),arr=SharedBytes.U(b,12),n=SharedBytes.U(b,16);if(!SharedBytes.Section(b,arr,sz,n,284))return null;
   for(int i=0;i<n;i++){int p=(int)(arr+sz*i);if(SharedBytes.U(b,p)!=pid)continue;uint start=SharedBytes.U(b,p+268),stop=SharedBytes.U(b,p+272),frames=SharedBytes.U(b,p+276);uint dt=unchecked(stop-start);if(start==0||dt==0||dt>20000||frames==0)return null;double fps=1000.0*frames/dt;if(fps<0.1||fps>10000)return null;end=stop;return fps;}
   return null;
 }
}
internal static class PdhGpu {
 [StructLayout(LayoutKind.Sequential)]struct Number {public uint Status; public double Value;}
 [StructLayout(LayoutKind.Sequential)]struct Item {public IntPtr Name;public Number Number;}
 [DllImport("pdh.dll",CharSet=CharSet.Unicode)]static extern uint PdhOpenQueryW(string source,UIntPtr data,out IntPtr query);
 [DllImport("pdh.dll",CharSet=CharSet.Unicode)]static extern uint PdhAddEnglishCounterW(IntPtr query,string path,UIntPtr data,out IntPtr counter);
 [DllImport("pdh.dll")]static extern uint PdhCollectQueryData(IntPtr query);
 [DllImport("pdh.dll",CharSet=CharSet.Unicode)]static extern uint PdhGetFormattedCounterArrayW(IntPtr counter,uint format,ref uint bytes,out uint count,IntPtr buffer);
 [DllImport("pdh.dll")]static extern uint PdhCloseQuery(IntPtr query);
 internal static double? Read(){
  IntPtr query=IntPtr.Zero,buf=IntPtr.Zero;
  try {
   if(PdhOpenQueryW(null,UIntPtr.Zero,out query)!=0)return null;IntPtr counter;
   if(PdhAddEnglishCounterW(query,@"\GPU Engine(*)\Utilization Percentage",UIntPtr.Zero,out counter)!=0)return null;
   if(PdhCollectQueryData(query)!=0)return null;Thread.Sleep(400);if(PdhCollectQueryData(query)!=0)return null;
   uint bytes=0,count;uint status=PdhGetFormattedCounterArrayW(counter,0x00000200,ref bytes,out count,IntPtr.Zero);
   if(status!=0x800007D2||bytes==0||bytes>16*1024*1024)return null;buf=Marshal.AllocHGlobal((int)bytes);
   if(PdhGetFormattedCounterArrayW(counter,0x00000200,ref bytes,out count,buf)!=0)return null;
   int size=Marshal.SizeOf(typeof(Item));if((ulong)count*(ulong)size>bytes)return null;
   var totals=new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);
   for(uint i=0;i<count;i++){var item=(Item)Marshal.PtrToStructure(IntPtr.Add(buf,(int)i*size),typeof(Item));if(item.Number.Status>1||Double.IsNaN(item.Number.Value)||Double.IsInfinity(item.Number.Value)||item.Number.Value<0||item.Name==IntPtr.Zero)continue;string n=Marshal.PtrToStringUni(item.Name);if(n==null||(n.IndexOf("engtype_3D",StringComparison.OrdinalIgnoreCase)<0&&n.IndexOf("engtype_Compute",StringComparison.OrdinalIgnoreCase)<0))continue;int j=n.IndexOf("luid_",StringComparison.OrdinalIgnoreCase);if(j<0)continue;string k=n.Substring(j);double old=0;totals.TryGetValue(k,out old);totals[k]=old+item.Number.Value;}
   return totals.Count==0?(double?)null:Math.Min(100,totals.Values.Max());
  }catch{return null;}finally{if(buf!=IntPtr.Zero)Marshal.FreeHGlobal(buf);if(query!=IntPtr.Zero)PdhCloseQuery(query);}
 }
}
internal static class VendorGpu{
 internal static SensorSnapshot Read(){var a=Nvidia();var b=Amd();SensorSnapshot chosen=(a.GpuLoad.HasValue&&(!b.GpuLoad.HasValue||a.GpuLoad.Value>=b.GpuLoad.Value))?a:(b.GpuTemp.HasValue||b.GpuLoad.HasValue)?b:a;if(b.CpuTemp.HasValue){chosen.CpuTemp=b.CpuTemp;chosen.CpuSource=b.CpuSource;}return chosen;}
 [StructLayout(LayoutKind.Sequential)]struct Utilization{public uint gpu,memory;}
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)]static extern int nvmlInit_v2();
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)]static extern int nvmlShutdown();
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)]static extern int nvmlDeviceGetCount_v2(out uint count);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)]static extern int nvmlDeviceGetHandleByIndex_v2(uint i,out IntPtr dev);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)]static extern int nvmlDeviceGetTemperature(IntPtr dev,uint type,out uint temp);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl)]static extern int nvmlDeviceGetUtilizationRates(IntPtr dev,out Utilization util);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("nvml.dll",CallingConvention=CallingConvention.Cdecl,CharSet=CharSet.Ansi)]static extern int nvmlDeviceGetName(IntPtr dev,StringBuilder name,uint length);
 static SensorSnapshot Nvidia(){var result=new SensorSnapshot();bool init=false;try{if(nvmlInit_v2()!=0)return result;init=true;uint n;if(nvmlDeviceGetCount_v2(out n)!=0)return result;double best=-1;for(uint i=0;i<Math.Min(16,n);i++){IntPtr d;if(nvmlDeviceGetHandleByIndex_v2(i,out d)!=0)continue;double? temp=null,load=null;uint t;Utilization u;if(nvmlDeviceGetTemperature(d,0,out t)==0&&SensorProvider.Temp(t))temp=t;if(nvmlDeviceGetUtilizationRates(d,out u)==0&&SensorProvider.Load(u.gpu))load=u.gpu;if(!temp.HasValue&&!load.HasValue)continue;double rank=(load??0)+(temp.HasValue?101:0);if(rank<=best)continue;best=rank;var name=new StringBuilder(128);nvmlDeviceGetName(d,name,128);result.GpuName=name.ToString();result.GpuTemp=temp;result.GpuLoad=load;result.GpuSource="NVIDIA NVML";}}catch{}finally{if(init)try{nvmlShutdown();}catch{}}return result;}
 [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate IntPtr Alloc(int bytes);
 static readonly Alloc Allocate=bytes=>Marshal.AllocHGlobal(bytes);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("atiadlxx.dll",CallingConvention=CallingConvention.Cdecl)]static extern int ADL2_Main_Control_Create(Alloc callback,int enumConnected,out IntPtr context);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("atiadlxx.dll",CallingConvention=CallingConvention.Cdecl)]static extern int ADL2_Main_Control_Destroy(IntPtr context);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("atiadlxx.dll",CallingConvention=CallingConvention.Cdecl)]static extern int ADL2_Adapter_NumberOfAdapters_Get(IntPtr context,out int count);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("atiadlxx.dll",CallingConvention=CallingConvention.Cdecl)]static extern int ADL2_Adapter_AdapterInfo_Get(IntPtr context,IntPtr data,int size);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("atiadlxx.dll",CallingConvention=CallingConvention.Cdecl)]static extern int ADL2_New_QueryPMLogData_Get(IntPtr context,int adapter,IntPtr data);
 [DefaultDllImportSearchPaths(DllImportSearchPath.System32)][DllImport("atiadlxx.dll",CallingConvention=CallingConvention.Cdecl)]static extern int ADL2_Overdrive5_Temperature_Get(IntPtr context,int adapter,int thermal,ref AdlTemperature temp);
 [StructLayout(LayoutKind.Sequential)]struct AdlTemperature{public int size,temperature;}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Ansi)]struct AdapterInfo{
  public int Size,Index;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string UDID;
  public int Bus,Device,Function,Vendor;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Name;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Display;
  public int Present,Exist;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string DriverPath;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string DriverPathExt;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=256)]public string Pnp;
  public int OsDisplayIndex;
 }
 static void Zero(IntPtr p,int size){Marshal.Copy(new byte[size],0,p,size);}
 static double? Sensor(IntPtr p,int index,bool temp){int off=4+index*8;if(Marshal.ReadInt32(p,off)==0)return null;int v=Marshal.ReadInt32(p,off+4);return (temp?SensorProvider.Temp(v):SensorProvider.Load(v))?(double?)v:null;}
 static SensorSnapshot Amd(){var result=new SensorSnapshot();IntPtr ctx=IntPtr.Zero,buf=IntPtr.Zero,log=IntPtr.Zero;try{if(ADL2_Main_Control_Create(Allocate,1,out ctx)!=0||ctx==IntPtr.Zero)return result;int n;if(ADL2_Adapter_NumberOfAdapters_Get(ctx,out n)!=0||n<=0||n>64)return result;int entry=Marshal.SizeOf(typeof(AdapterInfo));buf=Marshal.AllocHGlobal(entry*n);Zero(buf,entry*n);for(int i=0;i<n;i++)Marshal.WriteInt32(buf,i*entry,entry);if(ADL2_Adapter_AdapterInfo_Get(ctx,buf,entry*n)!=0)return result;int logSize=4+256*8;log=Marshal.AllocHGlobal(logSize);double best=-1;for(int i=0;i<n;i++){var a=(AdapterInfo)Marshal.PtrToStructure(IntPtr.Add(buf,i*entry),typeof(AdapterInfo));if(a.Bus<0||a.Index<0)continue;double? temp=null,usage=null;try{Zero(log,logSize);Marshal.WriteInt32(log,logSize);if(ADL2_New_QueryPMLogData_Get(ctx,a.Index,log)==0){temp=Sensor(log,8,true);usage=Sensor(log,19,false);double? cpu=Sensor(log,32,true);if(cpu.HasValue){result.CpuTemp=cpu;result.CpuSource="AMD ADL CPU-Temperatur";}}}catch{}
    if(!temp.HasValue)try{var t=new AdlTemperature{size=8};if(ADL2_Overdrive5_Temperature_Get(ctx,a.Index,0,ref t)==0&&SensorProvider.Temp(t.temperature/1000d))temp=t.temperature/1000d;}catch{}
    if(!temp.HasValue&&!usage.HasValue)continue;double rank=(usage??0)+(temp.HasValue?101:0);if(rank<=best)continue;best=rank;result.GpuTemp=temp;result.GpuLoad=usage;result.GpuName=a.Name;result.GpuSource="AMD ADL";}
 }catch{}finally{if(log!=IntPtr.Zero)Marshal.FreeHGlobal(log);if(buf!=IntPtr.Zero)Marshal.FreeHGlobal(buf);if(ctx!=IntPtr.Zero)try{ADL2_Main_Control_Destroy(ctx);}catch{}}return result;}
}
}





