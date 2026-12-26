using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;

namespace TouchDeck {
public partial class Config {
 public List<MacroPreset21> MacroPresets=new List<MacroPreset21>();
 public bool ExternalTriggersEnabled21=false;
}
public partial class Tile {
 public string GlobalHotkey21="",Schedule21="";
}
public sealed class MacroPreset21 {public string Name="";public List<Step> Steps=new List<Step>();}

// Small, deliberately bounded native workflow interpreter. No scripts, loops,
// unattended keyboard entry, arbitrary code execution or network dependency.
internal static class Automation21 {
 internal const int MaxSteps=256,MaxDepth=8,MaxVariables=32;
 internal static readonly string[] LogicActions={"IfProcessRunning","IfVariableEquals","Else","EndIf","SetVariable","TextTemplate","RunPreset"};
 static readonly HashSet<string> ScheduledActions=new HashSet<string>(new[]{"IfProcessRunning","IfVariableEquals","Else","EndIf","SetVariable","RunPreset","Wait","MediaToggle","MediaNext","MediaPrevious","MasterVolume","MasterSet","MasterMute","MicMute","MicVolume","AppVolume","AppSet","AppMute"},StringComparer.Ordinal);
 static readonly HashSet<string> PrimitiveActions=new HashSet<string>(new[]{"MediaToggle","MediaNext","MediaPrevious","MasterVolume","MasterSet","MasterMute","MicMute","MicVolume","AppVolume","AppSet","AppMute","Key","Hold","Wait","Text","LaunchApp","AppKey","Launch","TextTemplate"},StringComparer.Ordinal);
 static readonly Regex VariableName=new Regex(@"^[A-Za-z_][A-Za-z0-9_]{0,31}$",RegexOptions.CultureInvariant);
 static readonly Regex Placeholders=new Regex(@"\{([^{}]{1,48})\}",RegexOptions.CultureInvariant);
 internal static void Fix(Config c){
  if(c.MacroPresets==null)c.MacroPresets=new List<MacroPreset21>();
  c.MacroPresets.RemoveAll(p=>p==null||String.IsNullOrWhiteSpace(p.Name));
  foreach(var p in c.MacroPresets){p.Name=p.Name.Trim();if(p.Steps==null)p.Steps=new List<Step>();}
  foreach(var profile in c.Profiles)foreach(var page in profile.Pages)foreach(var tile in page.Buttons){tile.GlobalHotkey21=tile.GlobalHotkey21??"";tile.Schedule21=tile.Schedule21??"";}
 }
 internal static List<Step> CopySteps(IEnumerable<Step> steps){return steps==null?new List<Step>():steps.Select(s=>s==null?null:new Step{Action=s.Action,Target=s.Target,Value=s.Value}).ToList();}
 internal static Dictionary<string,List<Step>> SnapshotPresets(IEnumerable<MacroPreset21> presets){
  var snapshot=new Dictionary<string,List<Step>>(StringComparer.OrdinalIgnoreCase);
  foreach(var preset in presets??Enumerable.Empty<MacroPreset21>()){
   if(preset==null||String.IsNullOrWhiteSpace(preset.Name))continue;
   if(snapshot.ContainsKey(preset.Name.Trim()))throw new InvalidOperationException(Lang22.T("Doppelter Makroname: ")+preset.Name);
   snapshot.Add(preset.Name.Trim(),CopySteps(preset.Steps));
  }
  return snapshot;
 }
 internal static bool IsSchedule(string value,out TimeSpan time){return TimeSpan.TryParseExact(value??"",@"hh\:mm",CultureInfo.InvariantCulture,out time)&&time.TotalHours<24;}
 internal static bool IsScheduledSafe(List<Step> steps,Dictionary<string,List<Step>> presets){try{Validate(steps,presets,true);return true;}catch{return false;}}
 internal static void Validate(List<Step> steps,Dictionary<string,List<Step>> presets,bool scheduled=false){int count=0;CheckSteps(steps,presets,scheduled,new HashSet<string>(StringComparer.OrdinalIgnoreCase),0,ref count);}
 static void CheckSteps(List<Step> steps,Dictionary<string,List<Step>> presets,bool scheduled,HashSet<string> callStack,int depth,ref int count){
  if(steps==null||steps.Count==0)throw new FormatException(Lang22.T("Makro besitzt keine Aktionen."));
  if(depth>MaxDepth)throw new FormatException(Lang22.T("Makro-Verschachtelung zu tief (maximal 8)."));
  var blocks=new Stack<bool>();
  foreach(var s in steps){
   if(++count>MaxSteps)throw new FormatException(Lang22.T("Makro zu umfangreich (maximal 256 Aktionen inkl. Presets)."));
   if(s==null||String.IsNullOrWhiteSpace(s.Action))throw new FormatException(Lang22.T("Leere Aktion"));
   if(scheduled&&!ScheduledActions.Contains(s.Action))throw new FormatException(Lang22.T("Zeitplan: Aktion nicht zulässig: ")+s.Action);
   switch(s.Action){
    case "IfProcessRunning":if(String.IsNullOrWhiteSpace(s.Target))throw new FormatException(Lang22.T("IfProcessRunning: Prozessname fehlt."));goto case "OpenBlock";
    case "IfVariableEquals":if(!ValidVariableName(s.Target))throw new FormatException(Lang22.T("IfVariableEquals: Ungültiger Variablenname."));goto case "OpenBlock";
    case "OpenBlock":blocks.Push(false);if(blocks.Count>MaxDepth)throw new FormatException(Lang22.T("Zu viele verschachtelte Bedingungen."));break;
    case "Else":if(blocks.Count==0||blocks.Pop())throw new FormatException(Lang22.T("Else ohne If oder doppeltes Else."));blocks.Push(true);break;
    case "EndIf":if(blocks.Count==0)throw new FormatException(Lang22.T("EndIf ohne If."));blocks.Pop();break;
    case "SetVariable":if(!ValidVariableName(s.Target))throw new FormatException(Lang22.T("SetVariable: Name aus 1–32 Buchstaben/Ziffern/_."));break;
    case "RunPreset":
     var name=(s.Target??"").Trim();List<Step> reference;
     if(!presets.TryGetValue(name,out reference))throw new FormatException(Lang22.T("Makro-Preset fehlt: ")+name);
     if(!callStack.Add(name))throw new FormatException(Lang22.T("Zirkulärer Preset-Aufruf: ")+name);
     CheckSteps(reference,presets,scheduled,callStack,depth+1,ref count);callStack.Remove(name);break;
    default:if(!PrimitiveActions.Contains(s.Action))throw new FormatException(Lang22.T("Aktion nur einzeln verwendbar oder unbekannt: ")+s.Action);break;
   }
  }
  if(blocks.Count!=0)throw new FormatException(Lang22.T("EndIf fehlt."));
 }
 static bool ValidVariableName(string name){return VariableName.IsMatch(name??"");}
 internal static string Expand(string text,IDictionary<string,string> vars,string process,DateTime now){
  var result=Placeholders.Replace(text??"",m=>{
   var key=m.Groups[1].Value;
   switch(key.ToLowerInvariant()){
    case "date":return now.ToString("dd.MM.yyyy",CultureInfo.InvariantCulture);
    case "time":return now.ToString("HH:mm",CultureInfo.InvariantCulture);
    case "process":return process??"";
   }
   if(key.StartsWith("var:",StringComparison.OrdinalIgnoreCase)){string value;if(!vars.TryGetValue(key.Substring(4),out value))throw new FormatException(Lang22.T("Variable nicht definiert: ")+key.Substring(4));return value;}
   return m.Value; // Preserve ordinary braces, e.g. typed code snippets.
  });
  if(result.Length>2000)throw new FormatException(Lang22.T("Text/Variable zu lang (maximal 2000 Zeichen)."));return result;
 }
 internal static bool ProcessRunning(string value){
  string name=(value??"").Trim();if(name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))name=name.Substring(0,name.Length-4);
  if(name.Length==0||name.IndexOfAny(new[]{'/', '\\', ':'})>=0)return false;
  try{var found=Process.GetProcessesByName(name);try{return found.Length>0;}finally{foreach(var p in found)p.Dispose();}}catch{return false;}
 }
 internal static void Execute(List<Step> steps,Dictionary<string,List<Step>> presets,string process,Func<string,bool> processCheck,Action<Step> primitive,CancellationToken cancel,bool scheduled=false){
  Validate(steps,presets,scheduled);
  var vars=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  Interpret(steps,presets,process,processCheck,primitive,cancel,vars);
 }
 sealed class Branch {public bool Parent,Condition,Active;}
 static void Interpret(List<Step> steps,Dictionary<string,List<Step>> presets,string process,Func<string,bool> processCheck,Action<Step> primitive,CancellationToken cancel,Dictionary<string,string> vars){
  var blocks=new Stack<Branch>();
  foreach(var s in steps){
   cancel.ThrowIfCancellationRequested();bool active=blocks.Count==0||blocks.Peek().Active;
   if(s.Action=="IfProcessRunning"||s.Action=="IfVariableEquals"){
    bool condition=false;
    if(active){if(s.Action=="IfProcessRunning")condition=processCheck(s.Target);else{string current;condition=vars.TryGetValue(s.Target,out current)&&String.Equals(current,Expand(s.Value,vars,process,DateTime.Now),StringComparison.Ordinal);}}
    blocks.Push(new Branch{Parent=active,Condition=condition,Active=active&&condition});continue;
   }
   if(s.Action=="Else"){var branch=blocks.Peek();branch.Active=branch.Parent&&!branch.Condition;continue;}
   if(s.Action=="EndIf"){blocks.Pop();continue;}
   if(!active)continue;
   if(s.Action=="SetVariable"){
    if(!vars.ContainsKey(s.Target)&&vars.Count>=MaxVariables)throw new FormatException(Lang22.T("Zu viele Variablen."));
    vars[s.Target]=Expand(s.Value,vars,process,DateTime.Now);continue;
   }
   if(s.Action=="RunPreset"){Interpret(presets[s.Target.Trim()],presets,process,processCheck,primitive,cancel,vars);continue;}
   if(s.Action=="TextTemplate"){primitive(new Step{Action="Text",Target=Expand(s.Target,vars,process,DateTime.Now)});continue;}
   primitive(s);
  }
  cancel.ThrowIfCancellationRequested();
 }
 internal static bool IsNativeHotkey(string text,out uint modifiers,out uint key){
  modifiers=0;key=0;
  try{
   var keys=Input.Parse(text);foreach(var vk in keys){switch(vk){case 0x11:case 0xa2:case 0xa3:modifiers|=2;break;case 0x10:case 0xa0:case 0xa1:modifiers|=4;break;case 0x12:case 0xa4:case 0xa5:modifiers|=1;break;case 0x5b:case 0x5c:modifiers|=8;break;default:if(key!=0)return false;key=vk;break;}}
  }catch{return false;}
  return key>0&&(modifiers&(1|2|8))!=0;
 }
}
}
