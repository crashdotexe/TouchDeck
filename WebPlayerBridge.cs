using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TouchDeck {
public sealed class PlayerSelection {
 public string kind{get;set;} public string id{get;set;}
 internal static bool SafeId(string value,int min,int max){return !String.IsNullOrEmpty(value)&&value.Length>=min&&value.Length<=max&&value.All(ch=>(ch>='a'&&ch<='z')||(ch>='A'&&ch<='Z')||(ch>='0'&&ch<='9')||ch=='-'||ch=='_');}
 internal static bool VideoId(string value){return SafeId(value,11,11);}
 internal static PlayerSelection Parse(string text){
  if(String.IsNullOrWhiteSpace(text)||!YouTubeBridge.ValidPageUrl(text.Trim()))return null;
  try{
   var uri=new Uri(text.Trim());var parts=new Dictionary<string,string>(StringComparer.Ordinal);
   foreach(string item in uri.Query.TrimStart('?').Split('&')){int split=item.IndexOf('=');if(split<0)continue;string key=Uri.UnescapeDataString(item.Substring(0,split));string value=Uri.UnescapeDataString(item.Substring(split+1));if(!parts.ContainsKey(key))parts.Add(key,value);}
   string list,vid;
   if(parts.TryGetValue("list",out list)&&SafeId(list,2,100))return new PlayerSelection{kind="playlist",id=list};
   if(parts.TryGetValue("v",out vid)&&VideoId(vid))return new PlayerSelection{kind="video",id=vid};
   var segments=uri.AbsolutePath.Trim('/').Split('/');
   if(uri.Host.Equals("youtu.be",StringComparison.OrdinalIgnoreCase)&&segments.Length==1&&VideoId(segments[0]))return new PlayerSelection{kind="video",id=segments[0]};
   if(segments.Length==2&&new[]{"shorts","live","embed"}.Contains(segments[0])&&VideoId(segments[1]))return new PlayerSelection{kind="video",id=segments[1]};
  }catch{}
  return null;
 }
}
public sealed class WebPlayerReport {
 public string source{get;set;}public bool ready{get;set;}public bool visible{get;set;}public bool playing{get;set;}
 public List<string> tracks{get;set;}public int index{get;set;}public string video{get;set;}
 public double position{get;set;}public double duration{get;set;}public bool shuffle{get;set;}public bool loop{get;set;}
 public string feedback{get;set;}public string ack{get;set;}
}
public sealed class WebPlayerCommand {
 public string id{get;set;}public string action{get;set;}public int index{get;set;}public string video{get;set;}
}
internal sealed class WebPlayerState {
 public bool Ready,Visible,Playing,Shuffle,Loop;public string Source="",Video="",Feedback="";public DateTime Seen;
 public List<string> Tracks=new List<string>();public int Index=-1;public double Position,Duration;
}
internal sealed class TrackInfo {public string Title="",Artist="";}
internal sealed class WebPlayerBridge:IDisposable {
 public const int Port=47672;
 static readonly string Origin="http://127.0.0.1:"+Port;
 readonly object gate=new object();readonly string directory;
 TcpListener listener;bool disposed;string token="",error="";PlayerSelection selection;WebPlayerState state;
 WebPlayerCommand pending;DateTime queued;readonly Dictionary<string,TrackInfo> titles=new Dictionary<string,TrackInfo>(StringComparer.Ordinal);
 readonly HashSet<string> requested=new HashSet<string>(StringComparer.Ordinal);readonly Queue<string> titleQueue=new Queue<string>();bool titleWorker;
 public WebPlayerBridge(string dir){directory=dir;}
 public string Start(string url){
  PlayerSelection picked=PlayerSelection.Parse(url);if(picked==null)throw new FormatException(Lang22.T("Einen YouTube-Playlist- oder Videolink eintragen."));
  lock(gate){
   if(disposed)throw new ObjectDisposedException("WebPlayerBridge");
   foreach(string name in new[]{"index.html","player.js","player.css"})if(!File.Exists(Path.Combine(directory,name)))throw new IOException(Lang22.T("Webplayer-Datei fehlt: ")+name);
   if(listener==null){
    TcpListener server=null;
    try{server=new TcpListener(IPAddress.Loopback,Port);server.ExclusiveAddressUse=true;server.Start();listener=server;var worker=new Thread(()=>Listen(server));worker.IsBackground=true;worker.Name="TouchDeck Webplayer";worker.Start();}
    catch(Exception ex){if(server!=null)try{server.Stop();}catch{}listener=null;error=Lang22.T("Player-Port nicht verfügbar: ")+ex.Message;throw new IOException(error);}
   }
   token=YouTubeBridge.NewToken();selection=picked;state=null;pending=null;error="";
   return Origin+"/player#"+token;
  }
 }
 public void Stop(){lock(gate){StopLocked();}}
 void StopLocked(){if(listener!=null){try{listener.Stop();}catch{}listener=null;}token="";selection=null;state=null;pending=null;error="";while(titleQueue.Count>0)requested.Remove(titleQueue.Dequeue());}
 public void Dispose(){lock(gate){disposed=true;StopLocked();titleQueue.Clear();}}
 public bool Started{get{lock(gate){return listener!=null&&selection!=null;}}}
 public string Status{get{lock(gate){if(error!="")return error;if(listener==null)return Lang22.T("Player nicht geöffnet");if(state==null||(DateTime.UtcNow-state.Seen).TotalSeconds>8)return Lang22.T("Warte auf das Browserfenster");return state.Ready?(state.Visible?(state.Playing?Lang22.T("Wiedergabe"):Lang22.T("Bereit / pausiert")):Lang22.T("Player ausgeblendet")):Lang22.T("YouTube-Player lädt …");}}}
 public WebPlayerState Snapshot(){lock(gate){return state!=null&&(DateTime.UtcNow-state.Seen).TotalSeconds<=8?state:null;}}
 internal static WebPlayerState Normalize(WebPlayerReport report){
  if(report==null||!PlayerSelection.SafeId(report.source,24,24))return null;
  var value=new WebPlayerState{Source=report.source,Ready=report.ready,Visible=report.visible,Playing=report.playing,Shuffle=report.shuffle,Loop=report.loop,Video=PlayerSelection.VideoId(report.video)?report.video:"",Feedback=Clean(report.feedback,200),Seen=DateTime.UtcNow};
  if(report.tracks!=null)foreach(string item in report.tracks.Take(500))value.Tracks.Add(PlayerSelection.VideoId(item)?item:"");
  value.Index=report.index>=0&&report.index<value.Tracks.Count?report.index:-1;
  value.Duration=Seconds(report.duration);value.Position=Seconds(report.position);if(value.Duration>0)value.Position=Math.Min(value.Position,value.Duration);
  return value;
 }
 static double Seconds(double value){return Double.IsNaN(value)||Double.IsInfinity(value)?0:Math.Max(0,Math.Min(864000,value));}
 static string Clean(string value,int max){return String.IsNullOrEmpty(value)?"":new string(value.Where(ch=>!Char.IsControl(ch)).Take(max).ToArray()).Trim();}
 public bool Send(string action,int index=-1,string video=""){
  lock(gate){
   if(state==null||!state.Ready||(DateTime.UtcNow-state.Seen).TotalSeconds>8)return false;
   if(pending!=null&&(DateTime.UtcNow-queued).TotalSeconds<5)return false;
   if(!new[]{"toggle","previous","next","select","shuffle","loop","pause"}.Contains(action))return false;
   if(!state.Visible&&action!="pause")return false;
   if(action=="select"&&(index<0||index>=state.Tracks.Count||state.Tracks[index]!=video||!PlayerSelection.VideoId(video)))return false;
   pending=new WebPlayerCommand{id=Guid.NewGuid().ToString("N"),action=action,index=index,video=action=="select"?video:""};queued=DateTime.UtcNow;return true;
  }
 }
 // The library supplies playback through the official visible iframe. Lookups
 // below retrieve only public title/author metadata, never media streams.
 public TrackInfo Info(string video){
  if(!PlayerSelection.VideoId(video))return null;
  lock(gate){
   TrackInfo known;if(titles.TryGetValue(video,out known))return known;
   if(disposed||requested.Count>=600||requested.Contains(video))return null;
   requested.Add(video);titleQueue.Enqueue(video);
   if(!titleWorker){titleWorker=true;ThreadPool.QueueUserWorkItem(LoadTitles);}
   return null;
  }
 }
 void LoadTitles(object unused){
  while(true){
   string video;
   lock(gate){if(disposed||titleQueue.Count==0){titleWorker=false;return;}video=titleQueue.Dequeue();}
   TrackInfo result=null;
   try{
    string url="https://www.youtube.com/oembed?format=json&url="+Uri.EscapeDataString("https://www.youtube.com/watch?v="+video);
    ServicePointManager.SecurityProtocol|=(SecurityProtocolType)3072;
    var request=(HttpWebRequest)WebRequest.Create(url);request.AllowAutoRedirect=false;request.Timeout=3500;request.ReadWriteTimeout=3500;request.Accept="application/json";request.UserAgent="TouchDeck/1.9 (YouTube metadata)";
    using(var response=(HttpWebResponse)request.GetResponse())using(var stream=response.GetResponseStream())using(var buffer=new MemoryStream()){
     if(response.StatusCode!=HttpStatusCode.OK)throw new IOException("Metadata");
     byte[] chunk=new byte[4096];int read;while((read=stream.Read(chunk,0,chunk.Length))>0){if(buffer.Length+read>32768)throw new IOException("Metadata size");buffer.Write(chunk,0,read);}
     var serializer=new JavaScriptSerializer{MaxJsonLength=32768,RecursionLimit=10};
     var obj=serializer.DeserializeObject(Encoding.UTF8.GetString(buffer.ToArray())) as Dictionary<string,object>;object title,author;
     if(obj!=null&&obj.TryGetValue("title",out title)){obj.TryGetValue("author_name",out author);result=new TrackInfo{Title=Clean(Convert.ToString(title),180),Artist=Clean(Convert.ToString(author),140)};}
    }
   }catch{}
   lock(gate){if(result!=null&&!String.IsNullOrEmpty(result.Title))titles[video]=result;}
   Thread.Sleep(150);
  }
 }
 static bool Equal(string a,string b){if(a==null||b==null||a.Length!=b.Length)return false;int diff=0;for(int i=0;i<a.Length;i++)diff|=a[i]^b[i];return diff==0;}
 void Listen(TcpListener server){
  while(true){
   TcpClient peer;
   try{peer=server.AcceptTcpClient();}catch{return;}
   using(peer){try{peer.ReceiveTimeout=2200;peer.SendTimeout=2200;Handle(peer,server);}catch{}}
  }
 }
 static string Header(Stream stream){
  var bytes=new List<byte>();int next;
  while(bytes.Count<16384&&(next=stream.ReadByte())>=0){bytes.Add((byte)next);int n=bytes.Count;if(n>=4&&bytes[n-4]==13&&bytes[n-3]==10&&bytes[n-2]==13&&bytes[n-1]==10)return Encoding.ASCII.GetString(bytes.ToArray());}
  throw new IOException("HTTP header");
 }
 static void Reply(Stream stream,int code,string type,byte[] body){
  string reason=code==200?"OK":code==401?"Unauthorized":code==409?"Conflict":code==404?"Not Found":"Bad Request";
  string headers="HTTP/1.1 "+code+" "+reason+"\r\nContent-Type: "+type+"\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nReferrer-Policy: strict-origin-when-cross-origin\r\nContent-Security-Policy: default-src 'self'; script-src 'self' https://www.youtube.com https://s.ytimg.com; style-src 'self'; frame-src https://www.youtube.com https://www.youtube-nocookie.com; connect-src 'self'; img-src 'self' data:; object-src 'none'; base-uri 'none'; frame-ancestors 'none'\r\nConnection: close\r\nContent-Length: "+body.Length.ToString(CultureInfo.InvariantCulture)+"\r\n\r\n";
  byte[] head=Encoding.ASCII.GetBytes(headers);stream.Write(head,0,head.Length);stream.Write(body,0,body.Length);
 }
 static void Json(Stream stream,int code,string value){Reply(stream,code,"application/json; charset=utf-8",Encoding.UTF8.GetBytes(value));}
 void Handle(TcpClient peer,TcpListener server){
  var stream=peer.GetStream();string[] lines=Header(stream).Split(new[]{"\r\n"},StringSplitOptions.None);
  var headers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(string line in lines.Skip(1)){int colon=line.IndexOf(':');if(colon>0){string name=line.Substring(0,colon).Trim();if(headers.ContainsKey(name)){Json(stream,400,"{}");return;}headers.Add(name,line.Substring(colon+1).Trim());}}
  string host;if(!headers.TryGetValue("Host",out host)||host!="127.0.0.1:"+Port||headers.ContainsKey("Transfer-Encoding")){Json(stream,400,"{}");return;}
  if(lines[0]=="GET /player HTTP/1.1"||lines[0]=="GET /player.js HTTP/1.1"||lines[0]=="GET /player.css HTTP/1.1"){
   string file=lines[0]=="GET /player HTTP/1.1"?"index.html":lines[0]=="GET /player.js HTTP/1.1"?"player.js":"player.css";
   string mime=file=="index.html"?"text/html":file=="player.js"?"application/javascript":"text/css";
   Reply(stream,200,mime+"; charset=utf-8",File.ReadAllBytes(Path.Combine(directory,file)));return;
  }
  if(lines[0]!="POST /exchange HTTP/1.1"){Json(stream,404,"{}");return;}
  string origin,supplied,lengthText,kind;int length;
  if(!headers.TryGetValue("Content-Length",out lengthText)||!Int32.TryParse(lengthText,out length)||length<2||length>65536){Json(stream,400,"{}");return;}
  // Drain only the bounded request before replying; prevents TCP reset on rejected tokens.
  byte[] data=new byte[length];int pos=0;while(pos<length){int count=stream.Read(data,pos,length-pos);if(count<=0)throw new IOException("Body");pos+=count;}
  if(!headers.TryGetValue("Origin",out origin)||origin!=Origin||!headers.TryGetValue("X-TouchDeck-Player",out supplied)||!headers.TryGetValue("Content-Type",out kind)||!kind.StartsWith("application/json",StringComparison.OrdinalIgnoreCase)){Json(stream,400,"{}");return;}
  lock(gate){if(listener!=server||selection==null||!Equal(token,supplied)){Json(stream,401,"{}");return;}}
  var serializer=new JavaScriptSerializer{MaxJsonLength=65536,RecursionLimit=10};
  WebPlayerReport report;WebPlayerState normalized;
  try{report=serializer.Deserialize<WebPlayerReport>(Encoding.UTF8.GetString(data));normalized=Normalize(report);}catch{Json(stream,400,"{}");return;}
  if(normalized==null){Json(stream,400,"{}");return;}
  WebPlayerCommand command=null;PlayerSelection current;
  lock(gate){
   if(listener!=server||selection==null||!Equal(token,supplied)){Json(stream,401,"{}");return;}
   if(state!=null&&state.Source!=normalized.Source&&(DateTime.UtcNow-state.Seen).TotalSeconds<=8){Json(stream,409,"{}");return;}
   state=normalized;current=selection;
   if(pending!=null){if((DateTime.UtcNow-queued).TotalSeconds<=5&&report.ack!=pending.id)command=pending;pending=null;}
  }
  Json(stream,200,serializer.Serialize(new {selection=current,command=command}));
 }
}
}
