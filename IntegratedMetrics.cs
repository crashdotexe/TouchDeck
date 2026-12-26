using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
namespace TouchDeck {
internal static class CsvMetrics {
 internal static List<string> Split(string line,char delimiter){
  var result=new List<string>();var value=new StringBuilder();bool quoted=false;
  for(int i=0;i<line.Length;i++){char c=line[i];if(c=='"'){if(quoted&&i+1<line.Length&&line[i+1]=='"'){value.Append('"');i++;}else quoted=!quoted;}else if(c==delimiter&&!quoted){result.Add(value.ToString().Trim());value.Clear();}else value.Append(c);}
  result.Add(value.ToString().Trim());return result;
 }
 internal static string Normal(string text){var s=new StringBuilder();foreach(char c in (text??"").ToLowerInvariant().Normalize(NormalizationForm.FormD)){if(Char.IsLetterOrDigit(c))s.Append(c);}return s.ToString();}
 internal static bool Number(string text,out double v){text=(text??"").Trim().TrimEnd('%').Trim();if(text.EndsWith("°C",StringComparison.OrdinalIgnoreCase))text=text.Substring(0,text.Length-2).Trim();if(text.EndsWith(" fps",StringComparison.OrdinalIgnoreCase))text=text.Substring(0,text.Length-4).Trim();if(Double.TryParse(text,NumberStyles.Float,CultureInfo.InvariantCulture,out v)||Double.TryParse(text,NumberStyles.Float,CultureInfo.GetCultureInfo("de-DE"),out v)){return !Double.IsNaN(v)&&!Double.IsInfinity(v);}return false;}
 internal static int Find(List<string> header,Func<string,bool> match){for(int i=0;i<header.Count;i++)if(match(Normal(header[i])))return i;return -1;}
 internal static double? Value(List<string> row,int idx,Func<double,bool> test){double n;if(idx>=0&&idx<row.Count&&Number(row[idx],out n)&&test(n))return n;return null;}
}
internal static class AmdMetricsLog{
 internal sealed class Header{public char Delimiter;public int Cpu=-1,GpuTemp=-1,GpuLoad=-1,Fps=-1,Count;}
 internal static Header HeaderFromLine(string line){
  Header best=null;int score=0;foreach(char delimiter in new[]{',',';','\t'}){var h=CsvMetrics.Split(line,delimiter);if(h.Count<2)continue;
   var c=new Header{Delimiter=delimiter,Count=h.Count};
   c.Cpu=CsvMetrics.Find(h,n=>(n.Contains("cpu")||n.Contains("processor")||n.Contains("prozessor"))&&(n.Contains("temp")||n.Contains("tctltdie"))&&!n.Contains("hotspot"));
   c.GpuTemp=CsvMetrics.Find(h,n=>n.Contains("gpu")&&n.Contains("temp")&&!n.Contains("junction")&&!n.Contains("hotspot")&&!n.Contains("memory")&&!n.Contains("speicher"));
   c.GpuLoad=CsvMetrics.Find(h,n=>n.Contains("gpu")&&(n.Contains("utilization")||n.Contains("auslastung")||n.Contains("usage")||n.Contains("load"))&&!n.Contains("memory")&&!n.Contains("speicher"));
   c.Fps=CsvMetrics.Find(h,n=>(n=="fps"||n=="framerate"||n=="frameratefps"||n=="bildrate"||n=="bildratefps"||n.StartsWith("averagefps")||n.StartsWith("durchschnittlichefps")||n.StartsWith("fpsfps"))&&!n.Contains("99")&&!n.Contains("frametime"));
   int count=(c.Cpu>=0?1:0)+(c.GpuTemp>=0?1:0)+(c.GpuLoad>=0?1:0)+(c.Fps>=0?1:0);if(count>score){score=count;best=c;}}
  return best;
 }
 internal static SensorSnapshot ParseRow(Header h,string line){var s=new SensorSnapshot();if(h==null)return s;var row=CsvMetrics.Split(line,h.Delimiter);if(row.Count<h.Count)return s;
  s.CpuTemp=CsvMetrics.Value(row,h.Cpu,SensorProvider.Temp);s.GpuTemp=CsvMetrics.Value(row,h.GpuTemp,SensorProvider.Temp);s.GpuLoad=CsvMetrics.Value(row,h.GpuLoad,SensorProvider.Load);s.Fps=CsvMetrics.Value(row,h.Fps,n=>n>0&&n<=10000);
  if(s.CpuTemp.HasValue)s.CpuSource=Lang22.T("AMD-Metrikprotokoll");if(s.GpuTemp.HasValue||s.GpuLoad.HasValue)s.GpuSource=Lang22.T("AMD-Metrikprotokoll");if(s.Fps.HasValue){s.FpsSource=Lang22.T("AMD-Metriklog");s.FpsProcess=Lang22.T("nicht prozessbezogen");}
  return s;
 }
 static bool HasData(SensorSnapshot s){return s.CpuTemp.HasValue||s.GpuTemp.HasValue||s.GpuLoad.HasValue||s.Fps.HasValue;}
 static SensorSnapshot FileRead(string path){
  if(String.IsNullOrEmpty(path)||!File.Exists(path))return new SensorSnapshot();var fi=new FileInfo(path);
  if(DateTime.UtcNow-fi.LastWriteTimeUtc>TimeSpan.FromSeconds(15)||fi.LastWriteTimeUtc>DateTime.UtcNow.AddMinutes(2))return new SensorSnapshot();
  try{
   using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
    Header h=null;Encoding encoding;
    using(var reader=new StreamReader(stream,Encoding.UTF8,true,4096,true)){
      for(int i=0;i<20&&!reader.EndOfStream;i++){h=HeaderFromLine(reader.ReadLine());if(h!=null)break;}encoding=reader.CurrentEncoding;
    }
    if(h==null)return new SensorSnapshot();
    long start=Math.Max(0,stream.Length-65536);
    if((encoding.CodePage==1200||encoding.CodePage==1201)&&start%2!=0)start--;
    stream.Position=start;
    using(var reader=new StreamReader(stream,encoding,start==0,4096,true)){
     if(start>0)reader.ReadLine();var last=new Queue<string>();while(!reader.EndOfStream){string line=reader.ReadLine();if(String.IsNullOrWhiteSpace(line))continue;last.Enqueue(line);if(last.Count>12)last.Dequeue();}
     foreach(string line in last.Reverse()){var s=ParseRow(h,line);if(HasData(s))return s;}
    }
   }
  }catch{}
  return new SensorSnapshot();
 }
 internal static SensorSnapshot Read(string selected){
  if(!String.IsNullOrWhiteSpace(selected))return FileRead(selected);
  try{string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AMD","CN");if(!Directory.Exists(folder))return new SensorSnapshot();
   foreach(var f in new DirectoryInfo(folder).EnumerateFiles("*.csv",SearchOption.TopDirectoryOnly).Where(f=>DateTime.UtcNow-f.LastWriteTimeUtc<TimeSpan.FromSeconds(15)).OrderByDescending(f=>f.LastWriteTimeUtc).Take(5)){var s=FileRead(f.FullName);if(HasData(s))return s;}
  }catch{}
  return new SensorSnapshot();
 }
}
internal sealed class FrameSample{
 public uint Pid;public double? Fps;public string Source="",Process="",Error="";public DateTime Timestamp=DateTime.UtcNow;
}
internal sealed class PresentMonSource{
 readonly object gate=new object();FrameSample latest=new FrameSample();bool busy;DateTime next=DateTime.MinValue,permissionDeniedUntil=DateTime.MinValue;uint lastPid;
 internal static string InstalledPath(){
  var pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
  var paths=new[]{Path.Combine(pf,"AMD","CNext","CNext","PresentMon-x64.exe"),Path.Combine(pf,"Intel","PresentMon","PresentMon-x64.exe"),Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PresentMon-x64.exe")};
  foreach(var p in paths)if(File.Exists(p))return p;return null;
 }
 internal FrameSample Request(uint pid,string process){
  if(pid==0)return new FrameSample{Error=Lang22.T("Kein aktiver Prozess")};
  string path=InstalledPath();
  if(String.IsNullOrEmpty(path))return new FrameSample{Error=Lang22.T("PresentMon nicht gefunden")};
  lock(gate){
   var now=DateTime.UtcNow;
   if(now<permissionDeniedUntil)return new FrameSample{Pid=pid,Error=Lang22.T("ETW-Zugriff verweigert")};if(lastPid!=pid){lastPid=pid;next=DateTime.MinValue;}
   if(!busy&&now>=next){busy=true;next=now.AddSeconds(3);Task.Run(()=>{
    FrameSample r;
    try{r=Capture(path,pid,process);}catch(Exception e){r=new FrameSample{Pid=pid,Error=e.Message};}
    lock(gate){latest=r;busy=false;if(!r.Fps.HasValue){next=DateTime.UtcNow.AddSeconds(r.Error.Contains("ETW")?30:8);if(r.Error.Contains(Lang22.T("ETW-Zugriff")))permissionDeniedUntil=DateTime.UtcNow.AddSeconds(60);}}
   });}
   if(latest.Pid==pid&&now-latest.Timestamp<TimeSpan.FromSeconds(latest.Fps.HasValue?12:35))return latest;
   return new FrameSample{Pid=pid,Error=busy?Lang22.T("PresentMon erfasst…"):Lang22.T("PresentMon wartet")};
  }
 }
 internal static FrameSample Capture(string path,uint pid,string process){
  var sample=new FrameSample{Pid=pid,Process=process};
  string session="TouchDeck_"+Guid.NewGuid().ToString("N");var info=new ProcessStartInfo(path,"--process_id "+pid.ToString(CultureInfo.InvariantCulture)+" --output_stdout --no_console_stats --v1_metrics --exclude_dropped --no_track_input --no_track_gpu --timed 3 --terminate_after_timed --session_name "+session){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(path)};
  // A short, uniquely named ETW session. No elevation request, no keyboard telemetry, no log file.
  using(var p=new Process{StartInfo=info}){
   if(!p.Start()){sample.Error=Lang22.T("PresentMon konnte nicht gestartet werden");return sample;}
   var output=p.StandardOutput.ReadToEndAsync();var error=p.StandardError.ReadToEndAsync();
   if(!p.WaitForExit(7500)){try{p.Kill();p.WaitForExit(500);}catch{}sample.Error=Lang22.T("PresentMon Zeitlimit");return sample;}
   if(!Task.WaitAll(new Task[]{output,error},1000)){sample.Error=Lang22.T("PresentMon Ausgabe-Zeitlimit");return sample;}
   if(p.ExitCode!=0){string err=error.Result;sample.Error=(p.ExitCode==6||err.IndexOf("access denied",StringComparison.OrdinalIgnoreCase)>=0)?Lang22.T("ETW-Zugriff verweigert"):(Lang22.T("PresentMon Fehler ")+p.ExitCode);return sample;}
   return Parse(output.Result,pid,process);
  }
 }
 sealed class Frames{public int PresentCount,DisplayCount;public double PresentTotal,DisplayTotal;}
 internal static FrameSample Parse(string csv,uint pid,string process){
  var sample=new FrameSample{Pid=pid,Process=process,Error=Lang22.T("Keine Frames des aktiven Prozesses")};
  using(var reader=new StringReader(csv??"")){
   string line;List<string> header=null;int pidColumn=-1,chainColumn=-1,presColumn=-1,dispColumn=-1,droppedColumn=-1;var groups=new Dictionary<string,Frames>(StringComparer.OrdinalIgnoreCase);
   while((line=reader.ReadLine())!=null){if(String.IsNullOrWhiteSpace(line))continue;var cells=CsvMetrics.Split(line,',');
    if(header==null){pidColumn=CsvMetrics.Find(cells,n=>n=="processid");presColumn=CsvMetrics.Find(cells,n=>n=="msbetweenpresents");dispColumn=CsvMetrics.Find(cells,n=>n=="msbetweendisplaychange");chainColumn=CsvMetrics.Find(cells,n=>n=="swapchainaddress");droppedColumn=CsvMetrics.Find(cells,n=>n=="dropped");if(pidColumn>=0&&(presColumn>=0||dispColumn>=0))header=cells;continue;}
    if(pidColumn>=cells.Count)continue;uint rowPid;if(!UInt32.TryParse(cells[pidColumn],out rowPid)||rowPid!=pid)continue;
    if(droppedColumn>=0&&droppedColumn<cells.Count&&(cells[droppedColumn]=="1"||cells[droppedColumn].Equals("true",StringComparison.OrdinalIgnoreCase)))continue;
    string chain=chainColumn>=0&&chainColumn<cells.Count?cells[chainColumn]:"default";Frames f;if(!groups.TryGetValue(chain,out f)){f=new Frames();groups[chain]=f;}
    double? p=CsvMetrics.Value(cells,presColumn,v=>v>0&&v<=10000);double? d=CsvMetrics.Value(cells,dispColumn,v=>v>0&&v<=10000);if(p.HasValue){f.PresentTotal+=p.Value;f.PresentCount++;}if(d.HasValue){f.DisplayTotal+=d.Value;f.DisplayCount++;}
   }
   var display=groups.Values.Where(g=>g.DisplayCount>=3).OrderByDescending(g=>g.DisplayCount).FirstOrDefault();var present=groups.Values.Where(g=>g.PresentCount>=3).OrderByDescending(g=>g.PresentCount).FirstOrDefault();
   if(display!=null){sample.Fps=1000.0*display.DisplayCount/display.DisplayTotal;sample.Source="PresentMon · Display";}
   else if(present!=null){sample.Fps=1000.0*present.PresentCount/present.PresentTotal;sample.Source="PresentMon · Present";}
   if(sample.Fps.HasValue&&sample.Fps.Value>0&&sample.Fps.Value<=10000)sample.Error="";else sample.Fps=null;
  }
  sample.Timestamp=DateTime.UtcNow;return sample;
 }
}
}

