using System;
using System.Linq;
using System.Collections.Generic;
namespace TouchDeck {
internal static class BeamProfile {
 public const string Process="BeamNG.drive.x64";
 public static bool IsProfile(Profile profile){return profile!=null&&(String.Equals(profile.Name,"BeamNG.drive",StringComparison.OrdinalIgnoreCase)||String.Equals(profile.Name,"BeamNG",StringComparison.OrdinalIgnoreCase)||(profile.Processes??"").Split(new[]{',',';'},StringSplitOptions.RemoveEmptyEntries).Any(x=>IsProcess(x)));}
 static bool IsProcess(string name){return new[]{"BeamNG.drive.x64","BeamNG.drive.arm64","BeamNG.drive.x64.vulkan"}.Any(p=>ProgramCatalog.Matches(name,p));}
 public static Profile Create(){var profile=new Profile{Name="BeamNG.drive",Processes=Process,Icon=ProgramCatalog.AppIcon("BeamNG.drive")};
  var page0=Page.GameMacros(Process);page0.Name="Fahrzeuge";page0.Columns=6;
  page0.Buttons.Add(Tile.Make("Reparieren","FIX",0,0,"Key","Insert","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Rückspulen","REW",1,0,"Hold","Insert","1500","#365c6c"));
  page0.Buttons.Add(Tile.Make("Fahrzeug Reset","RESET",2,0,"Key","R","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Alle Reset","ALL",3,0,"Key","Shift+R","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Position speichern","SAVE",4,0,"Key","Ctrl+Home","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Position laden","HOME",5,0,"Key","Home","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Auto auswählen","CAR",0,1,"Key","Ctrl+E","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Teile / Tuning","PARTS",1,1,"Key","Ctrl+W","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Nächstes Auto","NEXT",2,1,"Key","Tab","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Vorheriges Auto","PREV",3,1,"Key","Ctrl+Tab","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Ein-/Aussteigen","DOOR",4,1,"Key","F","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Radialmenü","MENU",5,1,"Key","E","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Verkehr AN/AUS","TRAFFIC",0,2,"Key","Ctrl+Shift+T","","#365c6c"));
  page0.Buttons.Add(Tile.Make("KI-Fahren AN/AUS","AI",1,2,"Key","Ctrl+Shift+I","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Karte","MAP",2,2,"Key","M","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Tageszeit","TIME",3,2,"Key","Ctrl+Shift+D","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Anhänger kuppeln","LINK",4,2,"Key","L","","#365c6c"));
  page0.Buttons.Add(Tile.Make("Interagieren","ACT",5,2,"Key","Shift+E","","#365c6c"));
  profile.Pages.Add(page0);
  var page1=Page.GameMacros(Process);page1.Name="Technik";page1.Columns=6;
  page1.Buttons.Add(Tile.Make("Motor / Zündung","ENG",0,0,"Key","V","","#405b49"));
  page1.Buttons.Add(Tile.Make("Getriebe-Modus","GEAR",1,0,"Key","Q","","#405b49"));
  page1.Buttons.Add(Tile.Make("ESP / Traktion","ESC",2,0,"Key","Ctrl+Q","","#405b49"));
  page1.Buttons.Add(Tile.Make("Allrad AN/AUS","4WD",3,0,"Key","Alt+S","","#405b49"));
  page1.Buttons.Add(Tile.Make("Differentialsperre","DIFF",4,0,"Key","Alt+D","","#405b49"));
  page1.Buttons.Add(Tile.Make("Untersetzung","LOW",5,0,"Key","Alt+A","","#405b49"));
  page1.Buttons.Add(Tile.Make("Nitro AN/AUS","N2O",0,1,"Key","B","","#405b49"));
  page1.Buttons.Add(Tile.Make("Feststellbremse","P",1,1,"Key","P","","#405b49"));
  page1.Buttons.Add(Tile.Make("Licht","LIGHT",2,1,"Key","N","","#405b49"));
  page1.Buttons.Add(Tile.Make("Nebellicht","FOG",3,1,"Key","Alt+N","","#405b49"));
  page1.Buttons.Add(Tile.Make("Blaulicht","BEACON",4,1,"Key","Shift+N","","#405b49"));
  page1.Buttons.Add(Tile.Make("Blaulicht-Modus","MODE",5,1,"Key","Alt+Shift+N","","#405b49"));
  page1.Buttons.Add(Tile.Make("Blinker links","L",0,2,"Key","Oemcomma","","#405b49"));
  page1.Buttons.Add(Tile.Make("Blinker rechts","R",1,2,"Key","OemPeriod","","#405b49"));
  page1.Buttons.Add(Tile.Make("Warnblinker","HAZ",2,2,"Key","OemQuestion","","#405b49"));
  page1.Buttons.Add(Tile.Make("Hupe","HORN",3,2,"Hold","H","600","#405b49"));
  page1.Buttons.Add(Tile.Make("Line-Lock","LOCK",4,2,"Key","Ctrl+Alt+Space","","#405b49"));
  page1.Buttons.Add(Tile.Make("Transbrake","TB",5,2,"Key","Ctrl+Alt+Shift+Space","","#405b49"));
  profile.Pages.Add(page1);
  var page2=Page.GameMacros(Process);page2.Name="Kamera & Zeit";page2.Columns=6;
  page2.Buttons.Add(Tile.Make("Pause / Weiter","II",0,0,"Key","J","","#514873"));
  page2.Buttons.Add(Tile.Make("Zeitlupe AN/AUS","SLOW",1,0,"Key","Alt+Down","","#514873"));
  page2.Buttons.Add(Tile.Make("Noch langsamer","−",2,0,"Key","Alt+Left","","#514873"));
  page2.Buttons.Add(Tile.Make("Schneller","+",3,0,"Key","Alt+Right","","#514873"));
  page2.Buttons.Add(Tile.Make("Freie Kamera","FREE",4,0,"Key","Shift+C","","#514873"));
  page2.Buttons.Add(Tile.Make("Kamera wechseln","CAM",5,0,"Key","C","","#514873"));
  page2.Buttons.Add(Tile.Make("Kamera 1","1",0,1,"Key","1","","#514873"));
  page2.Buttons.Add(Tile.Make("Kamera 2","2",1,1,"Key","2","","#514873"));
  page2.Buttons.Add(Tile.Make("Kamera 3","3",2,1,"Key","3","","#514873"));
  page2.Buttons.Add(Tile.Make("Kamera 4","4",3,1,"Key","4","","#514873"));
  page2.Buttons.Add(Tile.Make("Auto zur Kamera","F7",4,1,"Key","F7","","#514873"));
  page2.Buttons.Add(Tile.Make("Kamera zum Auto","F8",5,1,"Key","F8","","#514873"));
  page2.Buttons.Add(Tile.Make("UI AN/AUS","HUD",0,2,"Key","Alt+U","","#514873"));
  page2.Buttons.Add(Tile.Make("Screenshot","SHOT",1,2,"Key","Ctrl+P","","#514873"));
  page2.Buttons.Add(Tile.Make("Fotomodus","PHOTO",2,2,"Key","Ctrl+Alt+P","","#514873"));
  page2.Buttons.Add(Tile.Make("Replay Aufnahme","REC",3,2,"Key","F2","","#514873"));
  page2.Buttons.Add(Tile.Make("FPS Anzeige","FPS",4,2,"Key","Ctrl+F","","#514873"));
  page2.Buttons.Add(Tile.Make("Großer Screenshot","4K",5,2,"Key","Alt+P","","#514873"));
  profile.Pages.Add(page2);
  return profile;
 }
 public static void Migrate(Config cfg){
  var profile=cfg.Profiles.FirstOrDefault(IsProfile);
  if(profile==null){profile=Create();cfg.Profiles.Add(profile);}
  if(profile.Pages.Any(p=>p.Kind=="BeamTelemetry"))return;
  string title="Cockpit";int number=2;while(profile.Pages.Any(p=>String.Equals(p.Name,title,StringComparison.OrdinalIgnoreCase)))title="Cockpit "+number++;
  profile.Pages.Insert(0,new Page{Name=title,Kind="BeamTelemetry",Columns=6});
 }
}
}
