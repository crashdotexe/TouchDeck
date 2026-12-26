using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace TouchDeck {
// DTOs: data only. No shell, browser JavaScript or arbitrary URLs from the connector.
public sealed class YouTubeTrack {
 public string Key{get;set;} public string Title{get;set;} public string Artist{get;set;} public bool Current{get;set;}
}
public sealed class YouTubeReport {
 public string Source{get;set;} public string Site{get;set;} public string Title{get;set;} public string Artist{get;set;}
 public bool Playing{get;set;} public bool Visible{get;set;} public List<YouTubeTrack> Tracks{get;set;}
 public string Feedback{get;set;} public string Ack{get;set;}
}
public sealed class YouTubeCommand {
 public string Id{get;set;} public string Action{get;set;} public string Key{get;set;}
}
internal sealed class YouTubeSession {
 public string Source="",Site="",Title="",Artist="",Feedback="";
 public bool Playing,Visible;public DateTime Seen;public List<YouTubeTrack> Tracks=new List<YouTubeTrack>();
}
internal sealed class YouTubeBridge:IDisposable {
 public const int Port=47671;
 readonly object sync=new object();
 TcpListener listener;bool enabled,disposed;string pairedToken="",error="";
 readonly Dictionary<string,YouTubeSession> sessions=new Dictionary<string,YouTubeSession>();
 readonly Dictionary<string,YouTubeCommand> pending=new Dictionary<string,YouTubeCommand>();
 readonly Dictionary<string,DateTime> sent=new Dictionary<string,DateTime>();
 public static string NewToken(){byte[] b=new byte[24];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(b);return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();}
 public static bool ValidToken(string token){return token!=null&&token.Length==48&&token.All(c=>Uri.IsHexDigit(c));}
 public static bool ValidPageUrl(string value){
  Uri u;return Uri.TryCreate(value,UriKind.Absolute,out u)&&u.Scheme=="https"&&u.IsDefaultPort&&String.IsNullOrEmpty(u.UserInfo)&&
   (u.Host.Equals("www.youtube.com",StringComparison.OrdinalIgnoreCase)||u.Host.Equals("youtube.com",StringComparison.OrdinalIgnoreCase)||u.Host.Equals("music.youtube.com",StringComparison.OrdinalIgnoreCase)||u.Host.Equals("youtu.be",StringComparison.OrdinalIgnoreCase));
 }
 static bool EqualToken(string expected,string supplied){
  if(expected==null||supplied==null||expected.Length!=supplied.Length)return false;
  int diff=0;for(int i=0;i<expected.Length;i++)diff|=expected[i]^supplied[i];return diff==0;
 }
 static string Clean(string value,int max){if(String.IsNullOrEmpty(value))return "";string s=new string(value.Where(c=>!Char.IsControl(c)).Take(max).ToArray());return s.Trim();}
 static bool ShortKey(string text){return !String.IsNullOrEmpty(text)&&text.Length<=100&&text.All(c=>Char.IsLetterOrDigit(c)||c=='-'||c=='_'||c==':');}
 public string State{get{lock(sync){if(!enabled)return Lang22.T("Deaktiviert");if(error!="")return error;return sessions.Values.Any(x=>(DateTime.UtcNow-x.Seen).TotalSeconds<20)?Lang22.T("Browser verbunden"):Lang22.T("Warte auf Browser-Connector");}}}
 public void Configure(bool activate,string token){
  lock(sync){
   if(disposed)return;if(enabled==activate&&pairedToken==token)return;
   StopLocked();enabled=activate;pairedToken=token??"";error="";
   if(!activate)return;if(!ValidToken(token)){error=Lang22.T("Kopplungscode ungültig");return;}
   try{
    var server=new TcpListener(IPAddress.Loopback,Port);server.Start();listener=server;
    var thread=new Thread(()=>Loop(server,token));thread.IsBackground=true;thread.Name="TouchDeck YouTube loopback";thread.Start();
   }catch(Exception e){error="Port "+Port+Lang22.T(" nicht verfügbar: ")+Clean(e.Message,110);if(listener!=null)listener.Stop();listener=null;}
  }
 }
 void StopLocked(){if(listener!=null){try{listener.Stop();}catch{}listener=null;}sessions.Clear();pending.Clear();sent.Clear();}
 public void Dispose(){lock(sync){disposed=true;enabled=false;StopLocked();}}
 public List<YouTubeSession> Sessions(){
  lock(sync){Prune();return sessions.Values.OrderByDescending(x=>x.Playing).ThenByDescending(x=>x.Visible).ThenByDescending(x=>x.Seen).ToList();}
 }
 void Prune(){
  var expired=sessions.Values.Where(x=>(DateTime.UtcNow-x.Seen).TotalSeconds>=20).Select(x=>x.Source).ToList();
  foreach(string key in expired){sessions.Remove(key);pending.Remove(key);sent.Remove(key);}
  foreach(string key in sent.Where(x=>(DateTime.UtcNow-x.Value).TotalSeconds>8).Select(x=>x.Key).ToList()){pending.Remove(key);sent.Remove(key);}
 }
 public bool Queue(string source,string action,string key){
  lock(sync){
   Prune();YouTubeSession session;
   if(!enabled||!sessions.TryGetValue(source,out session)||pending.ContainsKey(source))return false;
   if(action!="toggle"&&action!="next"&&action!="previous"&&action!="select")return false;
   if(action=="select"&&!session.Tracks.Any(x=>x.Key==key))return false;
   pending[source]=new YouTubeCommand{Id=Guid.NewGuid().ToString("N"),Action=action,Key=action=="select"?key:""};sent[source]=DateTime.UtcNow;return true;
  }
 }
 internal static YouTubeSession Normalize(YouTubeReport r){
  if(r==null||!ShortKey(r.Source)||(r.Site!="YouTube"&&r.Site!="YouTube Music"))return null;
  var s=new YouTubeSession{Source=r.Source,Site=r.Site,Title=Clean(r.Title,180),Artist=Clean(r.Artist,140),Playing=r.Playing,Visible=r.Visible,Seen=DateTime.UtcNow,Feedback=Clean(r.Feedback,180)};
  var seen=new HashSet<string>();
  if(r.Tracks!=null)foreach(var t in r.Tracks.Take(100)){
   if(t==null||!ShortKey(t.Key)||!seen.Add(t.Key))continue;string title=Clean(t.Title,180);if(title=="")continue;
   s.Tracks.Add(new YouTubeTrack{Key=t.Key,Title=title,Artist=Clean(t.Artist,140),Current=t.Current});
  }
  return s;
 }
 void Loop(TcpListener server,string token){
  while(true){
   TcpClient peer;
   try{peer=server.AcceptTcpClient();}catch{return;}
   using(peer){try{peer.ReceiveTimeout=2200;peer.SendTimeout=2200;Handle(peer,server,token);}catch{}}
  }
 }
 static string ReadHeader(Stream stream){
  var b=new List<byte>();int x;while(b.Count<12288&&(x=stream.ReadByte())>=0){b.Add((byte)x);int n=b.Count;if(n>=4&&b[n-4]==13&&b[n-3]==10&&b[n-2]==13&&b[n-1]==10)return Encoding.ASCII.GetString(b.ToArray());}
  throw new IOException("HTTP header invalid");
 }
 static void Reply(Stream stream,int status,string body){
  byte[] bytes=Encoding.UTF8.GetBytes(body);string h="HTTP/1.1 "+status+" "+(status==200?"OK":status==401?"Unauthorized":"Bad Request")+"\r\nContent-Type: application/json; charset=utf-8\r\nCache-Control: no-store\r\nConnection: close\r\nContent-Length: "+bytes.Length.ToString(CultureInfo.InvariantCulture)+"\r\n\r\n";
  byte[] header=Encoding.ASCII.GetBytes(h);stream.Write(header,0,header.Length);stream.Write(bytes,0,bytes.Length);
 }
 void Handle(TcpClient peer,TcpListener server,string token){
  var stream=peer.GetStream();string[] lines=ReadHeader(stream).Split(new[]{"\r\n"},StringSplitOptions.None);
  if(lines.Length<2||lines[0]!="POST /exchange HTTP/1.1"){Reply(stream,400,"{}");return;}
  var headers=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  foreach(string line in lines.Skip(1)){int colon=line.IndexOf(':');if(colon>0){string name=line.Substring(0,colon).Trim();if(headers.ContainsKey(name)){Reply(stream,400,"{}");return;}headers.Add(name,line.Substring(colon+1).Trim());}}
  string supplied,host,contentLength,contentType;
  if(!headers.TryGetValue("X-TouchDeck-Token",out supplied)||!EqualToken(token,supplied)){Reply(stream,401,"{}");return;}
  if(!headers.TryGetValue("Host",out host)||host!="127.0.0.1:"+Port||headers.ContainsKey("Transfer-Encoding")||!headers.TryGetValue("Content-Type",out contentType)||!contentType.StartsWith("application/json",StringComparison.OrdinalIgnoreCase)){Reply(stream,400,"{}");return;}
  int length;if(!headers.TryGetValue("Content-Length",out contentLength)||!Int32.TryParse(contentLength,out length)||length<2||length>131072){Reply(stream,400,"{}");return;}
  byte[] bytes=new byte[length];int pos=0;while(pos<length){int n=stream.Read(bytes,pos,length-pos);if(n<=0)throw new IOException("Body missing");pos+=n;}
  var json=new JavaScriptSerializer{MaxJsonLength=131072,RecursionLimit=12};YouTubeReport report;YouTubeSession session;
  try{report=json.Deserialize<YouTubeReport>(Encoding.UTF8.GetString(bytes));session=Normalize(report);}catch{Reply(stream,400,"{}");return;}
  if(session==null){Reply(stream,400,"{}");return;}
  YouTubeCommand command=null;
  lock(sync){
   if(listener!=server||disposed){return;}Prune();
   if(sessions.Count>=24&&!sessions.ContainsKey(session.Source)){Reply(stream,400,"{}");return;}
   sessions[session.Source]=session;
   if(pending.TryGetValue(session.Source,out command)){pending.Remove(session.Source);sent.Remove(session.Source);if(report.Ack==command.Id)command=null;}
  }
  Reply(stream,200,json.Serialize(new {Command=command}));
 }
}
}
