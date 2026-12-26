using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;

namespace TouchDeck {
internal static class Release20Tests {
 static void Assert(bool value,string label){if(!value)throw new Exception("Release 2.0: "+label);}
 internal static void Run(string testDir){
  Assert(StartupService.Command(@"C:\Program Files\TouchDeck\TouchDeck-2.0.exe")=="\"C:\\Program Files\\TouchDeck\\TouchDeck-2.0.exe\" --autostart","quoted startup command");
  var prim=new Rectangle(0,0,1920,1080);var deck=new Rectangle(-1280,0,1280,400);var cursor=new Point(-500,100);
  Assert(Dashboard.ShouldAutoReturn(deck,prim,cursor,true,false),"second display cursor");
  Assert(!Dashboard.ShouldAutoReturn(prim,prim,new Point(400,200),true,false)&&!Dashboard.ShouldAutoReturn(deck,prim,cursor,true,true)&&!Dashboard.ShouldAutoReturn(deck,prim,cursor,false,false)&&!Dashboard.ShouldAutoReturn(deck,prim,new Point(400,200),true,false),"primary/suspended/disabled guards");
  Assert(Dashboard.PrimaryDestination(prim,prim,new Point(20,40))==new Point(20,40)&&Dashboard.PrimaryDestination(prim,prim,cursor)==new Point(960,540),"restore primary location");
  string folder=Path.Combine(testDir,"fake-apo-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
  string configPath=Path.Combine(folder,"config.txt"),filter=Path.Combine(folder,ApoEqualizer.FileName);
  byte[] original=new UTF8Encoding(true).GetPreamble().Concat(Encoding.UTF8.GetBytes("# Existing settings: Lautstärke\r\nPreamp: -2 dB\r\nInclude: existing.txt\r\n")).ToArray();File.WriteAllBytes(configPath,original);
  string guid="{12345678-9abc-4def-8123-456789abcdef}";
  Assert(ApoEqualizer.EndpointGuid("{0.0.0.00000000}."+guid)==guid&&ApoEqualizer.EndpointGuid("@master")==""&&ApoEqualizer.ValidGuid("Device: all")=="","device GUID validation");
  var eq=new EqualizerSettings{Folder=folder,Enabled=true,DeviceId=guid,DeviceName="Synthetic output"};
  eq.Gains[0]=6;eq.Gains[9]=-3;Assert(ApoEqualizer.EffectivePreamp(eq)==-7,"auto headroom");
  string backup=ApoEqualizer.RegisterFiles(folder,eq);
  Assert(File.Exists(backup)&&File.ReadAllBytes(backup).SequenceEqual(original),"backup exact bytes");
  byte[] after=File.ReadAllBytes(configPath);Assert(ApoEqualizer.IsLinked(folder)&&after.Take(3).SequenceEqual(original.Take(3))&&after.Skip(after.Length-(original.Length-3)).SequenceEqual(original.Skip(3)),"preserve original BOM and settings");
  Assert(!File.ReadAllText(filter).Contains("GraphicEQ:"),"initial bypass");
  ApoEqualizer.Apply(eq);string generated=File.ReadAllText(filter);
  Assert(generated.Contains("Device: "+guid)&&generated.Contains("Preamp: -7 dB")&&generated.Contains("GraphicEQ: 31 6; 63 0")&&generated.Contains("16000 -3")&&generated.EndsWith("Device: all\r\nChannel: all\r\n"),"scoped APO filter + reset");
  eq.Enabled=false;ApoEqualizer.Apply(eq);Assert(!File.ReadAllText(filter).Contains("GraphicEQ:")&&File.ReadAllBytes(configPath).SequenceEqual(after),"bypass preserves user config");
  Assert(ApoEqualizer.RegisterFiles(folder,eq)==""&&File.ReadAllBytes(configPath).SequenceEqual(after),"idempotent linking");
  File.WriteAllText(filter,"# Another user's file");bool refused=false;try{ApoEqualizer.Apply(eq);}catch(IOException){refused=true;}Assert(refused&&File.ReadAllText(filter)=="# Another user's file","do not overwrite unowned filter");
  var preferences=Config.Defaults();preferences.AutoReturnCursor=false;preferences.Equalizer=eq.Copy();preferences.Equalizer.Gains[2]=9;var loaded=preferences.Copy();
  Assert(!loaded.AutoReturnCursor&&loaded.Equalizer.Gains[2]==9&&loaded.Equalizer.Folder==folder,"configuration roundtrip");
  Directory.Delete(folder,true);
 }
}
}
