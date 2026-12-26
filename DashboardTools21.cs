using System;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace TouchDeck {
internal sealed partial class Dashboard {
 int toolsTab21,soundOffset21;NativeCountdown21[] timers21;readonly NativeStopwatch21 stopwatch21=new NativeStopwatch21();
 readonly NativeNetwork21 network21=new NativeNetwork21();readonly NativeHardware21 system21=new NativeHardware21();readonly NativeSoundPlayer21 player21=new NativeSoundPlayer21();
 volatile NativeNetworkSnapshot21 net21=new NativeNetworkSnapshot21();volatile NativeHardwareSnapshot21 sys21=new NativeHardwareSnapshot21();volatile NativePingResult21 ping21;
 int sampling21,pingBusy21;DateTime nextTools21;
 void EnsureTimers21(){if(timers21==null)timers21=Config.NativeTools.Timers.Select(t=>new NativeCountdown21(t.Seconds)).ToArray();}
 void TickNativeTools21(DateTime now){
  double time=NativeTime21.Monotonic();EnsureTimers21();for(int i=0;i<timers21.Length;i++)if(timers21[i].Advance(time)){Status(Config.NativeTools.Timers[i].Name+Lang22.T(" abgelaufen"),true);System.Media.SystemSounds.Asterisk.Play();}
  player21.Advance(time);
  if(specialView=="NativeTools"&&now>=nextTools21&&Interlocked.CompareExchange(ref sampling21,1,0)==0){nextTools21=now.AddSeconds(1);Task.Run(()=>{try{net21=network21.Read();sys21=system21.Read();}finally{Interlocked.Exchange(ref sampling21,0);}});}
 }
 void DisposeNativeTools21(){player21.Dispose();}
 void ToolDialog21(Action work){bool top=TopMost;try{TopMost=false;work();}catch(Exception e){Status(e.Message,false);}finally{TopMost=top;}}
 string ToolPrompt21(string title,string text,string value){
  using(var f=new Form{Text=title,StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(460,160),Font=new Font("Segoe UI",10),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
   var info=new Label{Text=text,Bounds=new Rectangle(16,12,428,45)};var field=new TextBox{Text=value,Bounds=new Rectangle(16,61,428,30)};
   var ok=new Button{Text="OK",DialogResult=DialogResult.OK,Bounds=new Rectangle(232,108,100,35)};var no=new Button{Text=Lang22.T("Abbrechen"),DialogResult=DialogResult.Cancel,Bounds=new Rectangle(344,108,100,35)};
   f.Controls.AddRange(new Control[]{info,field,ok,no});f.AcceptButton=ok;f.CancelButton=no;return f.ShowDialog()==DialogResult.OK?field.Text:null;
  }
 }
 void EditTimer21(int i){ToolDialog21(()=>{var t=Config.NativeTools.Timers[i];var value=ToolPrompt21("Countdown",Lang22.T("Dauer in Sekunden (1 bis 86400)"),t.Seconds.ToString());if(value==null)return;int n;if(!Int32.TryParse(value,out n)||n<1||n>86400)throw new FormatException(Lang22.T("Ungueltige Dauer."));t.Seconds=n;timers21[i].Reset(n);Save();});}
 void StartPing21(){if(pingBusy21!=0)return;ToolDialog21(()=>{string h=ToolPrompt21("Ping",Lang22.T("Host/IP-Adresse eingeben. Sendet einen ICMP-Ping."),Config.NativeTools.PingTarget);if(h==null)return;h=h.Trim();if(h==""||!NativeNetwork21.ValidHost(h))throw new FormatException(Lang22.T("Ungueltiger Host."));Config.NativeTools.PingTarget=h;Save();ping21=null;Interlocked.Exchange(ref pingBusy21,1);Task.Run(()=>{try{ping21=NativePingResult21.Read(h);}finally{Interlocked.Exchange(ref pingBusy21,0);}});});}
 void ImportSound21(){ToolDialog21(()=>{if(Config.NativeTools.Sounds.Count>=40)throw new InvalidOperationException(Lang22.T("Maximal 40 Sounds."));using(var f=new OpenFileDialog{Title=Lang22.T("Lokale PCM-WAV importieren"),Filter="WAV (*.wav)|*.wav",CheckFileExists=true})if(f.ShowDialog()==DialogResult.OK){Config.NativeTools.Sounds.Add(NativeWave21.Import(f.FileName));Save();}});}
 void SoundSettings21(NativeSound21 sound){ToolDialog21(()=>{var value=ToolPrompt21(Lang22.T("Sound bearbeiten"),Lang22.T("Name | Start-ms | Ende-ms (0 = ganz) | Lautstaerke 0-100"),sound.Name+" | "+sound.StartMs+" | "+sound.EndMs+" | "+sound.Volume);if(value==null)return;var fields=value.Split('|');int a,b,v;if(fields.Length!=4||!Int32.TryParse(fields[1],out a)||!Int32.TryParse(fields[2],out b)||!Int32.TryParse(fields[3],out v)||a<0||b<0||(b!=0&&b<=a)||v<0||v>100)throw new FormatException(Lang22.T("Ungueltige Sound-Einstellungen."));sound.Name=NativeToolsSettings21.SafeName(fields[0],"Sound");sound.StartMs=a;sound.EndMs=b;sound.Volume=v;Config.NativeTools.Fix();Save();});}
 internal bool PreviewTools21(string dir){
  var old=ClientSize;string view=specialView;int tab=toolsTab21;bool ok=true;try{
   foreach(int width in new[]{1280,2560}){ClientSize=new Size(width,720);specialView="";using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(System.IO.Path.Combine(dir,"Tester-empty-"+width+".png"));}
    if(!hits.Any(h=>h.Id=="empty-editor")||hits.Any(h=>h.Bounds.Left<0||h.Bounds.Right>logicalWidth+.1f||h.Bounds.Bottom>720))ok=false;
    specialView="NativeTools";for(int i=0;i<4;i++){toolsTab21=i;using(var b=new Bitmap(width,720))using(var g=Graphics.FromImage(b)){OnPaint(new PaintEventArgs(g,new Rectangle(0,0,width,720)));b.Save(System.IO.Path.Combine(dir,"Tools-"+i+"-"+width+".png"));}if(hits.Any(h=>h.Bounds.Left<0||h.Bounds.Right>logicalWidth+.1f||h.Bounds.Bottom>720))ok=false;}
   }
  }finally{ClientSize=old;specialView=view;toolsTab21=tab;}return ok;
 }
 void DrawNativeTools21(Graphics g){
  EnsureTimers21();double time=NativeTime21.Monotonic();Txt(g,Lang22.T("Werkzeuge"),new RectangleF(mainLeft,14,mainW,58),34,Palette.Text,FontStyle.Bold);
  string[] names={Lang22.T("Timer / Stoppuhr"),Lang22.T("Netzwerk"),"System","Soundboard"};float tw=mainW/4;for(int i=0;i<4;i++){int n=i;Small(g,"tools-tab"+i,names[i],mainLeft+i*tw,88,tw-10,52,()=>toolsTab21=n,toolsTab21==i);}
  Action<string,string,float> line=(label,value,y)=>{Txt(g,label,new RectangleF(mainLeft+12,y,mainW*.48f,42),18,Palette.Muted,FontStyle.Bold);Txt(g,value,new RectangleF(mainLeft+mainW*.5f,y,mainW*.48f-12,42),18,Palette.Text,FontStyle.Bold);};
  if(toolsTab21==0){
   for(int i=0;i<3;i++){int n=i;float y=155+i*104;var t=timers21[i];var setting=Config.NativeTools.Timers[i];Txt(g,setting.Name,new RectangleF(mainLeft+8,y,mainW*.23f,46),20,Palette.Muted,FontStyle.Bold);Txt(g,NativeTime21.Clock(t.Remaining(time),false),new RectangleF(mainLeft+mainW*.23f,y,mainW*.29f,60),32,t.Finished?Palette.Good:Palette.Text,FontStyle.Bold);Small(g,"timer-start"+i,t.Running?"Pause":"Start",mainRight-318,y+5,100,48,()=>t.Toggle(NativeTime21.Monotonic(),setting.Seconds));Small(g,"timer-reset"+i,"Reset",mainRight-212,y+5,100,48,()=>t.Reset(setting.Seconds));Small(g,"timer-edit"+i,Lang22.T("Dauer"),mainRight-106,y+5,100,48,()=>EditTimer21(n));}
   Txt(g,Lang22.T("Stoppuhr"),new RectangleF(mainLeft+8,476,mainW*.23f,46),20,Palette.Muted,FontStyle.Bold);Txt(g,NativeTime21.Clock(stopwatch21.Elapsed(time),true),new RectangleF(mainLeft+mainW*.23f,476,mainW*.29f,60),28,Palette.Text,FontStyle.Bold);
   Small(g,"sw-start",stopwatch21.Running?"Pause":"Start",mainRight-318,481,100,48,()=>stopwatch21.Toggle(NativeTime21.Monotonic()));Small(g,"sw-lap",Lang22.T("Runde"),mainRight-212,481,100,48,()=>stopwatch21.Lap(NativeTime21.Monotonic()));Small(g,"sw-reset","Reset",mainRight-106,481,100,48,()=>stopwatch21.Reset());
   if(stopwatch21.Laps.Count>0)Txt(g,Lang22.T("Letzte Runden: ")+String.Join("   /   ",stopwatch21.Laps.Skip(Math.Max(0,stopwatch21.Laps.Count-4)).Select(v=>NativeTime21.Clock(v,true))),new RectangleF(mainLeft+8,550,mainW-16,65),16,Palette.Muted,FontStyle.Regular);
  }else if(toolsTab21==1){
   line("Adapter","Download / Upload (live)",155);int count=0;foreach(var n in net21.Adapters.Take(7)){line(n.Name,NativeNetwork21.RateText(n.Down)+" / "+NativeNetwork21.RateText(n.Up),200+count++*45);}
   if(count==0)line(Lang22.T("Keine aktiven Adapter"),net21.Error,210);
   Small(g,"ping",Lang22.T("Ping-Ziel / Test"),mainLeft+8,565,230,54,()=>StartPing21());
   Txt(g,pingBusy21!=0?Lang22.T("Ping laeuft..."):ping21==null?(Config.NativeTools.PingTarget==""?Lang22.T("Kein Ziel festgelegt"):Config.NativeTools.PingTarget):Config.NativeTools.PingTarget+": "+ping21.Text+(ping21.Ok?" "+ping21.Milliseconds+" ms":""),new RectangleF(mainLeft+252,565,mainW-260,54),18,Palette.Text,FontStyle.Bold);
  }else if(toolsTab21==2){
   line(Lang22.T("CPU-Auslastung"),Value(sys21.Cpu,"%"),160);line(Lang22.T("RAM frei / gesamt"),sys21.TotalRam.HasValue&&sys21.FreeRam.HasValue?NativeHardware21.Size(sys21.FreeRam.Value)+" / "+NativeHardware21.Size(sys21.TotalRam.Value):"-",210);line(Lang22.T("Systemlaufzeit"),sys21.Uptime.HasValue?NativeTime21.Clock(sys21.Uptime.Value,false):"-",260);
   int i=0;foreach(var drive in sys21.Drives.Take(6))line(drive.Name+" "+drive.Format,NativeHardware21.Size((ulong)drive.Free)+Lang22.T(" frei / ")+NativeHardware21.Size((ulong)drive.Total),315+i++*47);
  }else{
   var sounds=Config.NativeTools.Sounds;soundOffset21=Math.Max(0,Math.Min(Math.Max(0,sounds.Count-5),soundOffset21));
   Small(g,"sound-import",Lang22.T("+ WAV importieren"),mainLeft+8,154,220,48,()=>ImportSound21());Small(g,"sound-stop",Lang22.T("Stopp"),mainLeft+240,154,120,48,()=>player21.Stop());
   Small(g,"sound-prev","<",mainRight-110,154,48,48,()=>soundOffset21=Math.Max(0,soundOffset21-5));Small(g,"sound-next",">",mainRight-54,154,48,48,()=>soundOffset21=Math.Min(Math.Max(0,sounds.Count-5),soundOffset21+5));
   if(sounds.Count==0)Txt(g,Lang22.T("Noch keine Sounds. Lokale WAV-Dateien importieren."),new RectangleF(mainLeft,290,mainW,90),23,Palette.Muted,FontStyle.Bold,true);
   int i=0;foreach(var sound in sounds.Skip(soundOffset21).Take(5)){float y=226+i++*77;Txt(g,sound.Name,new RectangleF(mainLeft+8,y,mainW-335,62),20,Palette.Text,FontStyle.Bold);Small(g,"sound-play"+i,"Play",mainRight-318,y+3,100,52,()=>{try{player21.Play(sound);}catch(Exception e){Status(e.Message,false);}},player21.PlayingId==sound.AssetId);Small(g,"sound-edit"+i,Lang22.T("Bearbeiten"),mainRight-212,y+3,100,52,()=>SoundSettings21(sound));Small(g,"sound-remove"+i,Lang22.T("Entfernen"),mainRight-106,y+3,100,52,()=>{player21.Stop();sounds.Remove(sound);Save();});}
  }
 }
}
}
