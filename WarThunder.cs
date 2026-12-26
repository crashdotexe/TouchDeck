using System;
using System.Linq;
using System.Collections.Generic;

namespace TouchDeck {
internal static class WarThunder {
 public const string Process="aces";
 public const string ProfileName="War Thunder";
 public static bool IsProfile(Profile p){return p!=null&&String.Equals(p.Name,ProfileName,StringComparison.OrdinalIgnoreCase);}
 static Tile Key(string name,string icon,int i,string chord,string color){
  return Tile.Make(name,icon,i%6,i/6,"Key",chord,"",color);
 }
 static Page Build(string name,string[] labels,string[] icons,string[] keys,string color){
  var p=Page.GameMacros(Process);p.Name=name;p.Columns=6;
  for(int i=0;i<labels.Length;i++)p.Buttons.Add(Key(labels[i],icons[i],i,keys[i],color));
  return p;
 }
 public static Profile Create(){
  var p=new Profile{Name=ProfileName,Processes=Process,Icon=ProgramCatalog.AppIcon(ProfileName)};
  p.Pages.Add(Build("Boden",new[]{"Fernglas","Entfernung","Nachtsicht","Rauch","Artillerie","Squad-Ping","Visier +","Visier −","Visier Reset","Motor an/aus","Kommandant","Aufklären"},
   new[]{"BINO","RNG","NVD","SMK","ART","PING","DIST+","DIST−","RESET","ENG","CMD","SCOUT"},
   new[]{"B","Ctrl+Shift+F1","Ctrl+Shift+F2","Ctrl+Shift+F3","Ctrl+Shift+F4","Ctrl+Shift+F5","Ctrl+Shift+F6","Ctrl+Shift+F7","Ctrl+Shift+F8","Ctrl+Shift+F9","Ctrl+Shift+F10","Ctrl+Shift+F11"},"#365748"));
  p.Pages.Add(Build("Luft",new[]{"Radar an/aus","Radar Ziel","Radar Lock","Radar Modus","Radar Suche","Radar Skala","Radar / IRST","Nahkampfmodus","Flares / Chaff","Luftbremse","Klappen +","Klappen −","Fahrwerk","Flügelautomatik","Waffenwahl","Waffenwahl aus"},
   new[]{"RADAR","SEL","LOCK","MODE","SCAN","SCALE","IRST","ACM","CM","BRAKE","FLAP+","FLAP−","GEAR","WING","WPN","RESET"},
   new[]{"Alt+R","Alt+T","Alt+F","Ctrl+Shift+1","Ctrl+Shift+2","Ctrl+Shift+3","Ctrl+Shift+4","Ctrl+Shift+5","Ctrl+Shift+6","Ctrl+Shift+7","Ctrl+Shift+8","Ctrl+Shift+9","Ctrl+Shift+0","Ctrl+Shift+F12","Ctrl+Shift+PageUp","Ctrl+Shift+PageDown"},"#344b73"));
  var countermeasures=p.Pages[1].Buttons.First(btn=>btn.Label=="Flares / Chaff");countermeasures.Trigger="Repeat";
  return p;
 }
 public static void Migrate(Config cfg){
  // A custom War Thunder (or aces) profile takes precedence. Do not edit its bindings.
  var existing=cfg.Profiles.FirstOrDefault(p=>IsProfile(p)||(p.Processes??"").Split(new[]{',',';'},StringSplitOptions.RemoveEmptyEntries).Any(x=>ProgramCatalog.Matches(x,Process)));
  if(existing==null)cfg.Profiles.Add(Create());
 }
}
}
