using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TouchDeck {
internal sealed partial class Dashboard {
 readonly WebPlayerBridge webplayer=new WebPlayerBridge(Path.Combine(Bundle21.Root,"YouTube-Player"));
 int webOffset;
 static string YouTubeModeLabel(string mode){return mode=="Connector"?"Browser-Connector":mode=="Windows"?Lang22.T("Windows-Medien"):"Webplayer";}
 void CycleYouTubeMode(){
  string mode=Config.YouTubeMode;Config.YouTubeMode=mode=="WebPlayer"?"Windows":mode=="Windows"?"Connector":"WebPlayer";
  if(Config.YouTubeMode!="WebPlayer")webplayer.Stop();
  webOffset=0;ytOffset=0;EnsureYouTube();Save();Invalidate();
 }
 void OpenWebPlayer(){
  if(PlayerSelection.Parse(Config.YouTubePlaylistUrl)==null){EditPlaylist();if(PlayerSelection.Parse(Config.YouTubePlaylistUrl)==null){Status(Lang22.T("Bitte einen YouTube-Playlist- oder Videolink eintragen."),false);return;}}
  try{string address=webplayer.Start(Config.YouTubePlaylistUrl);webOffset=0;System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(address){UseShellExecute=true});Status(Lang22.T("Player geöffnet – einmal im Browser Wiedergabe starten."),true);}
  catch(Exception ex){webplayer.Stop();Status(ex.Message,false);}
 }
 void SendWeb(string action,int index=-1,string video=""){
  if(webplayer.Send(action,index,video))Status(Lang22.T("Player-Befehl gesendet"),true);
  else Status(Lang22.T("Player bereit und sichtbar? Ggf. im Browser starten."),false);
 }
 static string PlayTime(double seconds){int value=(int)Math.Max(0,Math.Min(864000,seconds));return value>=3600?(value/3600)+":"+((value/60)%60).ToString("00")+":"+(value%60).ToString("00"):(value/60)+":"+(value%60).ToString("00");}
 void DrawYouTubeSettings(Graphics g,float a,float b,float w,float pad,float bw){
  if(Config.YouTubeMode=="Connector"){
   DrawConnectorSettings(g,a,b,w,pad,bw);
   Small(g,"yt-switch-mode",Lang22.T("Modus wechseln: Connector"),a+pad,585,bw,44,CycleYouTubeMode);
   return;
  }
  SettingCard(g,a,166,w,478,Lang22.T("YouTube-Modus"));SettingCard(g,b,166,w,478,Lang22.T("Einrichtung"));
  Small(g,"yt-switch-mode",Lang22.T("Modus: ")+YouTubeModeLabel(Config.YouTubeMode)+"  ›",a+pad,224,bw,52,CycleYouTubeMode);
  if(Config.YouTubeMode=="WebPlayer"){
   SettingsLabel(g,Lang22.T("Kein Add-on. Kein Kopplungscode."),a+pad,284,bw,34);
   Small(g,"yt-edit-link",Lang22.T("Playlist / Video-Link einstellen"),a+pad,331,bw,52,EditPlaylist);
   Small(g,"yt-start-player",Lang22.T("Webplayer öffnen"),a+pad,394,bw,52,OpenWebPlayer,true);
   Small(g,"yt-stop-player",Lang22.T("Webplayer trennen"),a+pad,459,bw,48,()=>{webplayer.Stop();Status(Lang22.T("Webplayer getrennt"),true);});
   SettingsLabel(g,webplayer.Status,a+pad,524,bw,74);
   SettingsLabel(g,Lang22.T("1. Playlist-Link aus YouTube kopieren."),b+pad,224,bw,42);
   SettingsLabel(g,Lang22.T("2. Link links einfügen und speichern."),b+pad,276,bw,42);
   SettingsLabel(g,Lang22.T("3. Webplayer öffnen und ▶ drücken."),b+pad,328,bw,42);
   SettingsLabel(g,Lang22.T("4. Fenster sichtbar lassen; Deck steuert."),b+pad,380,bw,42);
   SettingsLabel(g,Lang22.T("Private / gesperrte Videos ggf. nicht verfügbar."),b+pad,432,bw,54);
   Small(g,"yt-normal",Lang22.T("Normales YouTube öffnen"),b+pad,505,bw,52,OpenPlaylist);
   SettingsLabel(g,Lang22.T("Für Hintergrundmusik: Windows-Medien wählen."),b+pad,571,bw,52);
  }else{
   SettingsLabel(g,Lang22.T("Steuert die vorhandene Mediensitzung."),a+pad,284,bw,50);
   Small(g,"yt-media-source",Lang22.T("Quelle: ")+(String.IsNullOrWhiteSpace(Config.MediaTarget)?Lang22.T("Automatisch"):ShortSource(Config.MediaTarget)),a+pad,350,bw,52,CycleMedia);
   Small(g,"yt-normal",Lang22.T("YouTube im Browser öffnen"),a+pad,415,bw,52,OpenPlaylist);
   Small(g,"yt-edit-link",Lang22.T("Playlist-Link einstellen"),a+pad,480,bw,52,EditPlaylist);
   SettingsLabel(g,Lang22.T("Kein Connector, keine Kopplung. Playlist ganz normal im Browser starten."),b+pad,224,bw,65);
   SettingsLabel(g,Lang22.T("Play/Pause, Weiter, Zurück sowie aktueller Titel – je nach Browser."),b+pad,301,bw,75);
   SettingsLabel(g,Lang22.T("Die Windows-Medienschnittstelle liefert keine vollständige Warteschlange."),b+pad,393,bw,75);
  }
 }
 void DrawYouTube(Graphics g){
  if(Config.YouTubeMode=="Connector"){DrawConnectorYouTube(g);return;}
  Txt(g,"YouTube",new RectangleF(mainLeft,12,mainW-330,55),34,Palette.Text,FontStyle.Bold);
  Small(g,"yt-mode",YouTubeModeLabel(Config.YouTubeMode),mainRight-322,25,158,50,CycleYouTubeMode);
  Small(g,"yt-config",Lang22.T("Einstellungen"),mainRight-150,25,150,50,()=>{SetSettings(true);settingsTab=3;});
  if(Config.YouTubeMode=="Windows"){DrawWindowsMedia(g);return;}
  DrawWebPlayer(g);
 }
 void DrawWindowsMedia(Graphics g){
  float left=mainLeft+18,width=mainW-36;
  Panel(g,new RectangleF(mainLeft,108,mainW,538),ButtonLayer(Palette.Panel),ButtonLayer(Palette.Border),14);
  Txt(g,Lang22.T("Windows-Medien"),new RectangleF(left,126,width,46),25,Palette.Text,FontStyle.Bold,true);
  Txt(g,media.Playing?Lang22.T("Wiedergabe"):Lang22.T("Pausiert / keine aktive Sitzung"),new RectangleF(left,177,width,36),17,Palette.Muted,FontStyle.Regular,true);
  Txt(g,String.IsNullOrWhiteSpace(media.Title)?Lang22.T("Starte Musik im Browser"):media.Title,new RectangleF(left,230,width,68),32,Palette.Text,FontStyle.Bold,true);
  Txt(g,media.Artist,new RectangleF(left,304,width,36),20,Palette.Muted,FontStyle.Regular,true);
  float unit=Math.Min(160,(width-24)/3),center=mainLeft+mainW/2;
  Small(g,"media-prev","◀",center-1.5f*unit-10,357,unit,68,()=>MediaFallback("MediaPrevious"));
  Small(g,"media-toggle",media.Playing?"Ⅱ":"▶",center-.5f*unit,357,unit,68,()=>MediaFallback("MediaToggle"));
  Small(g,"media-next","▶▶",center+.5f*unit+10,357,unit,68,()=>MediaFallback("MediaNext"));
  Small(g,"media-source",Lang22.T("Quelle: ")+(String.IsNullOrWhiteSpace(Config.MediaTarget)?Lang22.T("Automatisch"):ShortSource(Config.MediaTarget)),left,448,width,52,CycleMedia);
  Small(g,"media-open",Lang22.T("Playlist im Browser öffnen"),left,514,width,52,OpenPlaylist);
  SettingsLabel(g,Lang22.T("Warteschlange bleibt im normalen Browser."),left,582,width,40);
 }
 void DrawWebPlayer(Graphics g){
  var snapshot=webplayer.Snapshot();
  float lw=Math.Max(300,mainW*.39f),dx=mainLeft+lw+14,dw=mainW-lw-14,left=mainLeft+18,width=lw-36;
  Panel(g,new RectangleF(mainLeft,108,lw,538),ButtonLayer(Palette.Panel),ButtonLayer(Palette.Border),14);
  Panel(g,new RectangleF(dx,108,dw,538),ButtonLayer(Palette.Panel),ButtonLayer(Palette.Border),14);
  Txt(g,"Webplayer",new RectangleF(left,124,width,42),24,Palette.Text,FontStyle.Bold);
  Txt(g,webplayer.Status,new RectangleF(left,169,width,34),16,snapshot!=null&&snapshot.Visible?Palette.Good:Palette.Muted);
  TrackInfo playingInfo=snapshot==null?null:webplayer.Info(snapshot.Video);
  string title=playingInfo!=null?playingInfo.Title:snapshot!=null&&!String.IsNullOrEmpty(snapshot.Video)?Lang22.T("Titel ")+Math.Max(1,snapshot.Index+1):Lang22.T("Noch kein Titel");
  Txt(g,title,new RectangleF(left,215,width,52),23,Palette.Text,FontStyle.Bold);
  Txt(g,playingInfo==null?"":playingInfo.Artist,new RectangleF(left,269,width,29),16,Palette.Muted);
  var bar=new RectangleF(left,310,width,8);using(var brush=new SolidBrush(Palette.Panel2))g.FillRectangle(brush,bar);
  if(snapshot!=null&&snapshot.Duration>0)using(var brush=new SolidBrush(Palette.Accent))g.FillRectangle(brush,bar.X,bar.Y,(float)(bar.Width*Math.Min(1,snapshot.Position/snapshot.Duration)),bar.Height);
  Txt(g,snapshot==null?"0:00":PlayTime(snapshot.Position),new RectangleF(left,325,width/2,23),14,Palette.Muted);
  Txt(g,snapshot==null?"":PlayTime(snapshot.Duration),new RectangleF(left+width/2,325,width/2,23),14,Palette.Muted,FontStyle.Regular,true);
  float unit=(width-16)/3;Small(g,"web-prev","◀",left,353,unit,58,()=>SendWeb("previous"));Small(g,"web-toggle",snapshot!=null&&snapshot.Playing?"Ⅱ":"▶",left+unit+8,353,unit,58,()=>SendWeb("toggle"));Small(g,"web-next","▶▶",left+unit*2+16,353,unit,58,()=>SendWeb("next"));
  Small(g,"web-shuffle",Lang22.T("Zufall"),left,424,(width-8)/2,43,()=>SendWeb("shuffle"),snapshot!=null&&snapshot.Shuffle);
  Small(g,"web-loop",Lang22.T("Wiederholen"),left+(width+8)/2,424,(width-8)/2,43,()=>SendWeb("loop"),snapshot!=null&&snapshot.Loop);
  Small(g,"web-link",Lang22.T("Playlist-Link einstellen"),left,481,width,47,EditPlaylist);
  Small(g,"web-open",Lang22.T("Webplayer öffnen"),left,538,width,48,OpenWebPlayer,true);
  string feedback=snapshot==null?Lang22.T("Sichtbares Browserfenster erforderlich."):snapshot.Feedback;
  SettingsLabel(g,feedback,left,596,width,42);
  Txt(g,"Playlist",new RectangleF(dx+18,124,dw-36,42),24,Palette.Text,FontStyle.Bold);
  if(snapshot==null||snapshot.Tracks.Count==0){
   Txt(g,snapshot==null?Lang22.T("Kein Player verbunden"):Lang22.T("Noch keine Titel erkannt"),new RectangleF(dx+18,241,dw-36,46),23,Palette.Text,FontStyle.Bold,true);
   Txt(g,Lang22.T("Link einstellen, Webplayer öffnen."),new RectangleF(dx+18,293,dw-36,38),17,Palette.Muted,FontStyle.Regular,true);
   Txt(g,Lang22.T("Einmal direkt im Browser auf ▶ drücken."),new RectangleF(dx+18,332,dw-36,38),17,Palette.Muted,FontStyle.Regular,true);
   Small(g,"web-normal",Lang22.T("Normales YouTube öffnen"),dx+18,470,dw-36,54,OpenPlaylist);
   return;
  }
  int count=snapshot.Tracks.Count,max=Math.Max(0,count-6);webOffset=Math.Max(0,Math.Min(max,webOffset));
  for(int row=0;row<Math.Min(6,count-webOffset);row++){
   int idx=webOffset+row;string video=snapshot.Tracks[idx];TrackInfo item=webplayer.Info(video);bool current=idx==snapshot.Index;
   var rect=new RectangleF(dx+16,175+row*67,dw-32,59);
   ButtonPanel(g,rect,current?Palette.Parse("#36365c"):Palette.Panel2,current?Palette.Accent:Palette.Border,10);
   Txt(g,current?"▶":(idx+1).ToString(),new RectangleF(rect.X+8,rect.Y+5,37,49),16,current?Palette.Good:Palette.Muted,FontStyle.Bold,true);
   Txt(g,item==null?Lang22.T("Titel ")+(idx+1):item.Title,new RectangleF(rect.X+50,rect.Y+4,rect.Width-60,27),19,Palette.Text,FontStyle.Bold);
   Txt(g,item==null?Lang22.T("Metadaten ggf. nicht verfügbar"):item.Artist,new RectangleF(rect.X+50,rect.Y+33,rect.Width-60,23),14,Palette.Muted);
   HitBox("web-song-"+idx,rect,point=>SendWeb("select",idx,video));
  }
  Small(g,"web-up","↑",dx+16,589,68,44,()=>{webOffset=Math.Max(0,webOffset-6);});Small(g,"web-down","↓",dx+92,589,68,44,()=>{webOffset=Math.Min(max,webOffset+6);});
  Txt(g,(webOffset+1)+"–"+Math.Min(count,webOffset+6)+" / "+count,new RectangleF(dx+170,589,dw-186,44),16,Palette.Muted);
 }
}
}
