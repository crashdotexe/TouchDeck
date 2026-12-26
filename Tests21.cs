using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
namespace TouchDeck {
internal static class Tests21 {
 static void Check(bool yes,string what){if(!yes)throw new Exception("2.1: "+what);}
 internal static void Run(string dir){
  var c=Config.Empty21();Check(c.LayoutVersion==21&&c.Profiles.Count==1&&c.Profiles[0].Pages.Count==1&&c.Profiles[0].Pages[0].Buttons.Count==0&&c.MacroPresets.Count==0&&c.NativeTools.Sounds.Count==0&&!c.ExternalTriggersEnabled21&&!c.AutoReturnCursor&&!c.YouTubeEnabled,"empty tester");
  var p=Path.Combine(dir,"empty-test.xml");c.Save(p);Check(Config.Load(p).Profiles[0].Pages[0].Buttons.Count==0,"empty roundtrip");
  var testMissing=Config.Load(Path.Combine(dir,"not-existing-21.xml"));Check(!Config.TesterMode||testMissing.Profiles.Count==1&&testMissing.Profiles[0].Pages[0].Buttons.Count==0,"tester first start");
  Bundle21.Prepare();Check(File.Exists(Path.Combine(Bundle21.Root,"YouTube-Player","player.js")),"embedded player extraction");
  Check(ProfileFeatures21.Test(),"profile selection and global button roundtrip");
  var steps=new List<Step>{new Step{Action="SetVariable",Target="a",Value="OK"},new Step{Action="IfVariableEquals",Target="a",Value="OK"},new Step{Action="TextTemplate",Target="{var:a}"},new Step{Action="Else"},new Step{Action="Text",Target="Wrong"},new Step{Action="EndIf"}};
  var results=new List<string>();var presets=Automation21.SnapshotPresets(c.MacroPresets);
  Automation21.Execute(steps,presets,"notepad",q=>false,s=>results.Add(s.Target),CancellationToken.None);Check(results.SequenceEqual(new[]{"OK"}),"conditional template");
  Check(!Automation21.IsScheduledSafe(steps,presets),"unattended keyboard guard");Check(Automation21.IsScheduledSafe(new List<Step>{new Step{Action="MasterMute"}},presets),"safe schedule");
  bool refused=false;try{Automation21.Validate(new List<Step>{new Step{Action="Else"}},presets);}catch(FormatException){refused=true;}Check(refused,"invalid condition");
  uint mods,key;Check(Automation21.IsNativeHotkey("Ctrl+Alt+F9",out mods,out key)&&!Automation21.IsNativeHotkey("F9",out mods,out key),"hotkey syntax");
  var cd=new NativeCountdown21(5);cd.Toggle(100,5);Check(cd.Remaining(102)==3&&cd.Advance(106)&&cd.Finished,"countdown");
  var sw=new NativeStopwatch21();sw.Toggle(100);sw.Lap(103);sw.Toggle(104);Check(sw.Elapsed(110)==4&&sw.Laps[0]==3,"stopwatch");
  Check(NativeNetwork21.Rate(100,300,2)==100&&!NativeNetwork21.Rate(300,100,2).HasValue,"network counters");
  var wave=new NativeWave21{Samples=new byte[16000],Channels=1,Rate=8000,Bits=16,BlockAlign=2,DurationMs=1000};int duration;var bytes=wave.Build(100,600,50,out duration);Check(NativeWave21.Parse(bytes).DurationMs==500,"PCM WAV trim");
  File.WriteAllText(Path.Combine(dir,"tests-21.txt"),"2.1: empty configuration, embedded files, profiles, workflows, trigger safety, timers, network counters and WAV trim OK.");
 }
}
}
