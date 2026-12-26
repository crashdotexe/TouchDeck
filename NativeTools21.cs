using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Media;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;

namespace TouchDeck {
public partial class Config {
 public NativeToolsSettings21 NativeTools = new NativeToolsSettings21();
}

public class NativeToolsSettings21 {
 public string PingTarget = "";
 public List<NativeTimerSettings21> Timers = new List<NativeTimerSettings21>();
 public List<NativeSound21> Sounds = new List<NativeSound21>();
 internal void Fix() {
  PingTarget=(PingTarget??"").Trim();
  if(!NativeNetwork21.ValidHost(PingTarget))PingTarget="";
  if(Timers==null)Timers=new List<NativeTimerSettings21>();
  while(Timers.Count<3)Timers.Add(new NativeTimerSettings21{Name="Timer "+(Timers.Count+1),Seconds=Timers.Count==0?60:Timers.Count==1?300:900});
  if(Timers.Count>3)Timers.RemoveRange(3,Timers.Count-3);
  for(int i=0;i<3;i++) {
   if(Timers[i]==null)Timers[i]=new NativeTimerSettings21{Name="Timer "+(i+1)};
   Timers[i].Name=SafeName(Timers[i].Name,"Timer "+(i+1));
   Timers[i].Seconds=Math.Max(1,Math.Min(86400,Timers[i].Seconds));
  }
  if(Sounds==null)Sounds=new List<NativeSound21>();
  Sounds.RemoveAll(s=>s==null||!NativeWave21.ValidAssetId(s.AssetId));
  if(Sounds.Count>40)Sounds.RemoveRange(40,Sounds.Count-40);
  foreach(var s in Sounds){
   s.Name=SafeName(s.Name,"Sound");s.StartMs=Math.Max(0,Math.Min(180000,s.StartMs));s.EndMs=Math.Max(0,Math.Min(180000,s.EndMs));s.Volume=Math.Max(0,Math.Min(100,s.Volume));
  }
 }
 internal static string SafeName(string value,string fallback){
  string s=new string((value??"").Where(c=>!Char.IsControl(c)).ToArray()).Trim();
  if(s.Length==0)return fallback;
  return s.Length<=80?s:s.Substring(0,80);
 }
}
public class NativeTimerSettings21 {public string Name="Timer";public int Seconds=60;}
public class NativeSound21 {public string Name="Sound",AssetId="";public int StartMs=0,EndMs=0,Volume=100;}

// Monotonic time avoids false expiry due to clock adjustments.
internal sealed class NativeCountdown21 {
 double remaining, deadline;
 internal bool Running {get;private set;}
 internal bool Finished {get;private set;}
 internal NativeCountdown21(int seconds){Reset(seconds);}
 internal double Remaining(double now){return Math.Max(0,Running?deadline-now:remaining);}
 internal void Reset(int seconds){remaining=Math.Max(1,Math.Min(86400,seconds));deadline=0;Running=false;Finished=false;}
 internal void Toggle(double now,int seconds){
  if(Running){remaining=Remaining(now);Running=false;return;}
  if(remaining<=0||Finished)Reset(seconds);
  deadline=now+remaining;Running=true;Finished=false;
 }
 internal bool Advance(double now){
  if(!Running||now<deadline)return false;
  remaining=0;Running=false;Finished=true;return true;
 }
}
internal sealed class NativeStopwatch21 {
 double elapsed,start;
 internal bool Running{get;private set;}
 internal readonly List<double> Laps=new List<double>();
 internal double Elapsed(double now){return Math.Max(0,elapsed+(Running?Math.Max(0,now-start):0));}
 internal void Toggle(double now){if(Running){elapsed=Elapsed(now);Running=false;}else{start=now;Running=true;}}
 internal void Reset(){Running=false;elapsed=start=0;Laps.Clear();}
 internal void Lap(double now){if(Running||elapsed>0){Laps.Add(Elapsed(now));if(Laps.Count>20)Laps.RemoveAt(0);}}
}
internal static class NativeTime21 {
 internal static double Monotonic(){return Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;}
 internal static string Clock(double seconds,bool fraction){
  seconds=Math.Max(0,Math.Min(seconds,99999999));
  long whole=fraction?(long)Math.Floor(seconds):(long)Math.Ceiling(seconds);
  string result=String.Format(CultureInfo.InvariantCulture,"{0:00}:{1:00}:{2:00}",whole/3600,(whole/60)%60,whole%60);
  return fraction?result+"."+((int)(seconds*100)%100).ToString("00",CultureInfo.InvariantCulture):result;
 }
}

internal sealed class NativeAdapter21 {
 internal string Id="",Name="",Type="";
 internal long Speed;
 internal double? Down,Up;
}
internal sealed class NativeNetworkSnapshot21 {
 internal readonly List<NativeAdapter21> Adapters=new List<NativeAdapter21>();
 internal string Error="";
 internal DateTime Captured=DateTime.UtcNow;
}
internal sealed class NativeNetwork21 {
 sealed class Last {internal long Read,Written;internal double At;}
 Dictionary<string,Last> previous=new Dictionary<string,Last>(StringComparer.Ordinal);
 internal static double? Rate(long oldValue,long current,double seconds){
  if(seconds<.25||seconds>8||oldValue<0||current<oldValue)return null;
  return (current-oldValue)/seconds;
 }
 internal static bool ValidHost(string host){
  if(String.IsNullOrEmpty(host))return true;
  if(host.Length>253||host!=host.Trim()||host.Any(c=>Char.IsControl(c)||Char.IsWhiteSpace(c))||host.Contains("/")||host.Contains("\\")||host.Contains("%"))return false;
  IPAddress parsed;
  if(IPAddress.TryParse(host,out parsed))return true;
  return host.All(c=>(c>='a'&&c<='z')||(c>='A'&&c<='Z')||(c>='0'&&c<='9')||c=='.'||c=='-')&&Uri.CheckHostName(host)==UriHostNameType.Dns;
 }
 internal NativeNetworkSnapshot21 Read() {
  var snapshot=new NativeNetworkSnapshot21();
  var next=new Dictionary<string,Last>(StringComparer.Ordinal);
  double stamp=NativeTime21.Monotonic();
  try{
   foreach(var nic in NetworkInterface.GetAllNetworkInterfaces())try{
    if(nic.OperationalStatus!=OperationalStatus.Up||nic.NetworkInterfaceType==NetworkInterfaceType.Loopback||nic.NetworkInterfaceType==NetworkInterfaceType.Tunnel)continue;
    var counts=nic.GetIPv4Statistics();
    var current=new Last{Read=counts.BytesReceived,Written=counts.BytesSent,At=stamp};
    var item=new NativeAdapter21{Id=nic.Id,Name=nic.Name,Type=nic.NetworkInterfaceType.ToString(),Speed=nic.Speed};
    Last old;
    if(previous.TryGetValue(item.Id,out old)){item.Down=Rate(old.Read,current.Read,stamp-old.At);item.Up=Rate(old.Written,current.Written,stamp-old.At);}
    next[item.Id]=current;
    snapshot.Adapters.Add(item);
   }catch{}
   snapshot.Adapters.Sort((a,b)=>StringComparer.CurrentCultureIgnoreCase.Compare(a.Name,b.Name));
  }catch(Exception ex){snapshot.Error=ex.Message;}
  previous=next;
  return snapshot;
 }
 internal static string RateText(double? bytes){
  if(!bytes.HasValue)return "—";
  double n=Math.Max(0,bytes.Value)*8/1000000.0;
  return n>=1?n.ToString("0.0",CultureInfo.CurrentCulture)+" Mbit/s":(n*1000).ToString("0",CultureInfo.CurrentCulture)+" kbit/s";
 }
}
internal sealed class NativePingResult21{
 internal bool Ok;internal long Milliseconds;
 internal string Text="";
 internal static NativePingResult21 Read(string host){
  if(String.IsNullOrEmpty(host)||!NativeNetwork21.ValidHost(host))return new NativePingResult21{Text=Lang22.T("Ungültiges Ziel")};
  try{using(var ping=new Ping()){
   var reply=ping.Send(host,1250);
   if(reply==null)return new NativePingResult21{Text=Lang22.T("Keine Antwort")};
   return reply.Status==IPStatus.Success
    ? new NativePingResult21{Ok=true,Milliseconds=reply.RoundtripTime,Text=Lang22.T("Antwort")}
    : new NativePingResult21{Text=reply.Status==IPStatus.TimedOut?Lang22.T("Zeitüberschreitung"):Lang22.T("Keine ICMP-Antwort (")+reply.Status+")"};
  }}catch(Exception ex){return new NativePingResult21{Text=ex is PingException?Lang22.T("Ping nicht verfügbar / Ziel nicht erreichbar"):ex.Message};}
 }
}
internal sealed class NativeDrive21 {internal string Name="",Format="";internal long Total,Free;}
internal sealed class NativeHardwareSnapshot21 {
 internal DateTime Captured=DateTime.UtcNow;
 internal ulong? TotalRam,FreeRam,Uptime;
 internal double? Cpu;
 internal readonly List<NativeDrive21> Drives=new List<NativeDrive21>();
 internal string Error="";
}
internal sealed class NativeHardware21 {
 [StructLayout(LayoutKind.Sequential)]struct FileTime {public uint Low,High;public ulong Value {get{return ((ulong)High<<32)|Low;}}}
 [StructLayout(LayoutKind.Sequential)]struct MemoryInfo {public uint Length,Load;public ulong Total,Available,TotalPage,AvailablePage,TotalVirtual,AvailableVirtual,AvailableExtended;}
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out FileTime idle,out FileTime kernel,out FileTime user);
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref MemoryInfo memory);
 [DllImport("kernel32.dll")]static extern ulong GetTickCount64();
 ulong previousTotal,previousIdle;
 double previousAt;
 internal NativeHardwareSnapshot21 Read(){
  var state=new NativeHardwareSnapshot21();
  double now=NativeTime21.Monotonic();
  try{FileTime idle,kernel,user;if(GetSystemTimes(out idle,out kernel,out user)){
   ulong total=kernel.Value+user.Value,iv=idle.Value;
   if(previousTotal>0&&total>previousTotal&&iv>=previousIdle&&now-previousAt<=8&&now-previousAt>.25){
    double dt=total-previousTotal,di=iv-previousIdle;state.Cpu=100.0*Math.Max(0,Math.Min(1,1-di/dt));
   }
   previousTotal=total;previousIdle=iv;previousAt=now;
  }}catch{}
  try{var mem=new MemoryInfo{Length=(uint)Marshal.SizeOf(typeof(MemoryInfo))};if(GlobalMemoryStatusEx(ref mem)&&mem.Total>0){state.TotalRam=mem.Total;state.FreeRam=Math.Min(mem.Total,mem.Available);}}catch{}
  try{state.Uptime=GetTickCount64()/1000;}catch{}
  try{foreach(var d in DriveInfo.GetDrives())try{
   if(d.DriveType!=DriveType.Fixed&&d.DriveType!=DriveType.Ram)continue;
   if(!d.IsReady||d.TotalSize<=0)continue;
   state.Drives.Add(new NativeDrive21{Name=d.Name,Format=d.DriveFormat,Total=d.TotalSize,Free=Math.Max(0,Math.Min(d.TotalSize,d.TotalFreeSpace))});
  }catch{}}catch(Exception ex){state.Error=ex.Message;}
  return state;
 }
 internal static string Size(ulong bytes){
  double gb=bytes/1073741824.0;
  return gb>=1024?(gb/1024).ToString("0.00",CultureInfo.CurrentCulture)+" TiB":gb.ToString("0.0",CultureInfo.CurrentCulture)+" GiB";
 }
}

// Bounded, native PCM-WAV playback. No codec packs, remote files or virtual audio device.
internal sealed class NativeWave21 {
 internal const int MaxBytes=32*1024*1024,MaxMs=180000;
 internal byte[] Samples;
 internal int Channels,Rate,Bits,BlockAlign,DurationMs;
 internal static bool ValidAssetId(string id){Guid g;return !String.IsNullOrEmpty(id)&&Guid.TryParseExact(id,"N",out g);}
 internal static bool LocalFile(string path){
  if(String.IsNullOrEmpty(path)||path.StartsWith("\\\\",StringComparison.Ordinal)||!Path.IsPathRooted(path))return false;
  try{string root=Path.GetPathRoot(Path.GetFullPath(path));var d=new DriveInfo(root);return d.DriveType==DriveType.Fixed||d.DriveType==DriveType.Removable||d.DriveType==DriveType.Ram;}catch{return false;}
 }
 internal static string AssetPath(string id){
  if(!ValidAssetId(id))throw new IOException(Lang22.T("Ungültige Sound-ID."));
  string path=Path.Combine(Path.GetDirectoryName(Config.FilePath),"Sounds21",id+".wav");
  if(!LocalFile(path))throw new IOException(Lang22.T("Sound-Verzeichnis nicht lokal."));
  return path;
 }
 internal static NativeWave21 FromFile(string path){
  if(!LocalFile(path)||!String.Equals(Path.GetExtension(path),".wav",StringComparison.OrdinalIgnoreCase))throw new IOException(Lang22.T("Bitte eine lokale WAV-Datei auswählen."));
  using(var fs=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
   if(fs.Length<44||fs.Length>MaxBytes)throw new IOException(Lang22.T("WAV-Datei: maximal 32 MiB."));
   var data=new byte[(int)fs.Length];int read=0;while(read<data.Length){int n=fs.Read(data,read,data.Length-read);if(n==0)throw new EndOfStreamException();read+=n;}
   return Parse(data);
  }
 }
 internal static NativeWave21 Parse(byte[] data){
  if(data==null||data.Length<44||data.Length>MaxBytes)throw new IOException(Lang22.T("WAV-Datei: maximal 32 MiB."));
  int end;
  try {
   if(Four(data,0)!="RIFF"||Four(data,8)!="WAVE")throw new IOException(Lang22.T("Keine PCM-WAV-Datei."));
   uint claimed=BitConverter.ToUInt32(data,4);
   if(claimed<36||claimed>data.Length-8)throw new IOException(Lang22.T("Ungültiger WAV-Header."));
   end=8+(int)claimed;
   int ch=0,rate=0,bits=0,align=0,offset=-1,length=0;bool gotFormat=false;
   for(int at=12;at+8<=end;){
    string tag=Four(data,at);uint n=BitConverter.ToUInt32(data,at+4);int pos=at+8;
    if(n>end-pos)throw new IOException(Lang22.T("Ungültiger WAV-Block."));
    if(tag=="fmt "&&!gotFormat){
     if(n<16||BitConverter.ToUInt16(data,pos)!=1)throw new IOException(Lang22.T("Nur unkomprimiertes PCM-WAV wird unterstützt."));
     ch=BitConverter.ToUInt16(data,pos+2);rate=(int)BitConverter.ToUInt32(data,pos+4);align=BitConverter.ToUInt16(data,pos+12);bits=BitConverter.ToUInt16(data,pos+14);
     if(ch<1||ch>2||rate<8000||rate>96000||(bits!=8&&bits!=16)||align!=ch*(bits/8)||BitConverter.ToUInt32(data,pos+8)!=(uint)(rate*align))throw new IOException(Lang22.T("Erlaubt: PCM, Mono/Stereo, 8/16 Bit, 8–96 kHz."));
     gotFormat=true;
    }else if(tag=="data"&&offset<0){offset=pos;length=(int)n;}
    long next=pos+(long)n+(n&1);
    if(next>end)throw new IOException(Lang22.T("Ungültige WAV-Blockgrenze."));
    at=(int)next;
   }
   if(!gotFormat||offset<0||length<align||length%align!=0)throw new IOException(Lang22.T("WAV-Audiodaten fehlen oder sind ungültig."));
   long ms=(long)Math.Ceiling((length/(double)align)*1000/rate);
   if(ms<=0||ms>MaxMs)throw new IOException(Lang22.T("Soundboard: maximal 3 Minuten pro Datei."));
   var samples=new byte[length];Buffer.BlockCopy(data,offset,samples,0,length);
   return new NativeWave21{Samples=samples,Channels=ch,Rate=rate,Bits=bits,BlockAlign=align,DurationMs=(int)ms};
  }catch(ArgumentException){throw new IOException(Lang22.T("Ungültiger WAV-Header."));}
 }
 static string Four(byte[] a,int i){return Encoding.ASCII.GetString(a,i,4);}
 // The end value 0 denotes the end of the source. Align range to complete PCM frames.
 internal byte[] Build(int startMs,int endMs,int volume,out int duration){
  int frames=Samples.Length/BlockAlign;
  long start=Math.Max(0,Math.Min(frames,(long)Math.Max(0,startMs)*Rate/1000));
  long end=endMs==0?frames:Math.Max(0,Math.Min(frames,((long)Math.Max(0,endMs)*Rate+999)/1000));
  if(end<=start)throw new IOException(Lang22.T("Der Ausschnitt ist leer. Start muss vor Ende liegen."));
  int count=(int)((end-start)*BlockAlign);
  var clip=new byte[count];Buffer.BlockCopy(Samples,(int)(start*BlockAlign),clip,0,count);
  double scale=Math.Max(0,Math.Min(100,volume))/100.0;
  if(scale!=1){
   if(Bits==8)for(int i=0;i<clip.Length;i++)clip[i]=(byte)(128+(int)Math.Round((clip[i]-128)*scale));
   else for(int i=0;i+1<clip.Length;i+=2){int sample=(short)(clip[i]|(clip[i+1]<<8));int v=(int)Math.Round(sample*scale);clip[i]=(byte)(v&255);clip[i+1]=(byte)((v>>8)&255);}
  }
  duration=(int)Math.Ceiling((end-start)*1000.0/Rate);
  using(var mem=new MemoryStream())using(var w=new BinaryWriter(mem,Encoding.ASCII)){
   w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count+(count&1));w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((ushort)1);w.Write((ushort)Channels);w.Write(Rate);w.Write(Rate*BlockAlign);w.Write((ushort)BlockAlign);w.Write((ushort)Bits);
   w.Write(Encoding.ASCII.GetBytes("data"));w.Write(count);w.Write(clip);if((count&1)!=0)w.Write((byte)0);w.Flush();return mem.ToArray();
  }
 }
 internal static NativeSound21 Import(string path){
  var parsed=FromFile(path);int duration;var bytes=parsed.Build(0,0,100,out duration);
  if(bytes.Length>MaxBytes)throw new IOException(Lang22.T("WAV-Datei zu groß."));
  string id=Guid.NewGuid().ToString("N");string asset=AssetPath(id);
  Directory.CreateDirectory(Path.GetDirectoryName(asset));using(var stream=new FileStream(asset,FileMode.CreateNew,FileAccess.Write,FileShare.None)){stream.Write(bytes,0,bytes.Length);}
  return new NativeSound21{AssetId=id,Name=NativeToolsSettings21.SafeName(Path.GetFileNameWithoutExtension(path),"Sound"),StartMs=0,EndMs=0,Volume=100};
 }
}
internal sealed class NativeSoundPlayer21:IDisposable {
 SoundPlayer player;MemoryStream data;
 internal string PlayingId="";
 internal double EndsAt;
 internal bool Playing(double now){return PlayingId.Length>0&&now<EndsAt;}
 internal void Play(NativeSound21 sound){
  Stop();
  int duration;var wave=NativeWave21.FromFile(NativeWave21.AssetPath(sound.AssetId));var clip=wave.Build(sound.StartMs,sound.EndMs,sound.Volume,out duration);
  try{data=new MemoryStream(clip,false);player=new SoundPlayer(data);player.LoadTimeout=3000;player.Load();player.Play();PlayingId=sound.AssetId;EndsAt=NativeTime21.Monotonic()+duration/1000.0;}catch{Stop();throw;}
 }
 internal void Advance(double now){if(PlayingId!=""&&now>=EndsAt)Stop();}
 internal void Stop(){if(player!=null){try{player.Stop();}catch{}player.Dispose();player=null;}if(data!=null){data.Dispose();data=null;}PlayingId="";EndsAt=0;}
 public void Dispose(){Stop();}
}
}
