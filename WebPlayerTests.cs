using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

namespace TouchDeck {
internal static class WebPlayerTests {
 static void Assert(bool value,string label){if(!value)throw new Exception("Webplayer: "+label);}
 static string Read(HttpWebResponse response){using(response)using(var reader=new StreamReader(response.GetResponseStream()))return reader.ReadToEnd();}
 static string Post(string token,string origin,WebPlayerReport report,int expected){
  var request=(HttpWebRequest)WebRequest.Create("http://127.0.0.1:"+WebPlayerBridge.Port+"/exchange");
  request.Proxy=null;request.ServicePoint.Expect100Continue=false;request.Method="POST";request.KeepAlive=false;request.ContentType="application/json";request.Headers["Origin"]=origin;request.Headers["X-TouchDeck-Player"]=token;request.Timeout=5000;
  byte[] bytes=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(report));request.ContentLength=bytes.Length;
  using(var output=request.GetRequestStream())output.Write(bytes,0,bytes.Length);
  try{var response=(HttpWebResponse)request.GetResponse();Assert((int)response.StatusCode==expected,"HTTP response");return Read(response);}
  catch(WebException error){using(var response=error.Response as HttpWebResponse){Assert(response!=null&&(int)response.StatusCode==expected,"HTTP reject: expected "+expected+", actual "+(response==null?error.Status.ToString():((int)response.StatusCode).ToString()));return "";}}
 }
 internal static void Run(string programDirectory){
  Assert(PlayerSelection.Parse("https://music.youtube.com/playlist?list=PLsynthetic").kind=="playlist","Playlist parse");
  Assert(PlayerSelection.Parse("https://www.youtube.com/watch?v=abcdefghijk&list=PLsynthetic").id=="PLsynthetic","Playlist precedence");
  Assert(PlayerSelection.Parse("https://youtu.be/abcdefghijk").kind=="video","Video parse");
  Assert(PlayerSelection.Parse("https://evil.example/playlist?list=PLsynthetic")==null&&PlayerSelection.Parse("https://youtube.com.evil.example/watch?v=abcdefghijk")==null&&PlayerSelection.Parse("https://www.youtube.com/watch?v=bad")==null,"reject untrusted input");
  var initial=new WebPlayerReport{source=new string('a',24),ready=true,visible=true,tracks=new List<string>{"abcdefghijk","lmnopqrstuv"},index=1,video="lmnopqrstuv",duration=90,position=12};
  var normalized=WebPlayerBridge.Normalize(initial);Assert(normalized!=null&&normalized.Index==1&&normalized.Tracks.Count==2,"metadata report");
  string origin="http://127.0.0.1:"+WebPlayerBridge.Port;
  using(var bridge=new WebPlayerBridge(Path.Combine(programDirectory,"YouTube-Player"))){
   string address=bridge.Start("https://www.youtube.com/playlist?list=PLsynthetic");string token=new Uri(address).Fragment.TrimStart('#');
   Assert(YouTubeBridge.ValidToken(token)&&address.StartsWith(origin+"/player#"),"local token");
   var get=(HttpWebRequest)WebRequest.Create(origin+"/player");get.Proxy=null;get.Timeout=5000;var page=(HttpWebResponse)get.GetResponse();
   Assert(page.Headers["Referrer-Policy"]=="strict-origin-when-cross-origin","referer policy");
   string html=Read(page);Assert(html.Contains("YouTube-Videoplayer")&&!html.Contains(token),"static player, no token in document");
   Post(new string('f',48),origin,initial,401);Post(token,"https://evil.example",initial,400);
   string hello=Post(token,origin,initial,200);Assert(hello.Contains("PLsynthetic")&&bridge.Snapshot().Ready,"authenticated exchange");
   Assert(!bridge.Send("select",0,"lmnopqrstuv")&&bridge.Send("select",1,"lmnopqrstuv"),"index guard");
   string command=Post(token,origin,initial,200);Assert(command.Contains("\"action\":\"select\"")&&command.Contains("lmnopqrstuv"),"selection command");
   initial.visible=false;Post(token,origin,initial,200);Assert(!bridge.Send("toggle"),"hidden player guard");
   string next=bridge.Start("https://youtu.be/abcdefghijk");Assert(next!=address,"token rotated");Post(token,origin,initial,401);
  }
 }
}
}
