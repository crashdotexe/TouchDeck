using System;
using System.IO;
using System.Linq;
using System.Text;
namespace TouchDeck{
internal static class SelfTest{
static void Assert(bool value,string label){if(!value)throw new Exception(label);}
public static int Run(string dir){try{
 Directory.CreateDirectory(dir);LanguageTests22.Run(dir);Tests21.Run(dir);using(var blank=new Dashboard(Config.Empty21()))Assert(blank.PreviewTools21(dir),"2.1 Tester-UI");var c=Config.Defaults();string config=Path.Combine(dir,"test-config.xml");c.Save(config);var loaded=Config.Load(config);
 var legacy=loaded.Copy();legacy.LayoutVersion=0;legacy.Profiles[0].Pages.RemoveAt(4);legacy.Profiles[0].Pages[0].Buttons[0].Label="Eigener Button";legacy.Fix();legacy.Fix();
 Assert(legacy.Profiles[0].Pages.Count==5&&legacy.Profiles[0].Pages[0].Buttons[0].Label=="Eigener Button","Migration 1.0 fehlgeschlagen");
 Assert(loaded.Profiles.Count==3&&loaded.Profiles[0].Pages.Count==5,"Profil-Roundtrip fehlgeschlagen");
 Assert(loaded.Profiles[0].Pages.Last().Columns==10&&ProgramCatalog.Matches("chrome","Chrome.exe")&&!ProgramCatalog.Matches("cs2","chrome"),"Programmprofil fehlgeschlagen");
 var v13=loaded.Copy();v13.LayoutVersion=13;var pg=v13.Profiles[0].Pages.Last();var discordTile=pg.Buttons.First(b=>b.Label=="Discord");discordTile.Icon="DC";
 pg.Buttons.Add(Tile.Make("Firefox","FX",7,0,"LaunchApp","Firefox","","#684c3c"));
 pg.Buttons.Add(Tile.Make("Edge","ED",8,0,"LaunchApp","Edge","","#28526b"));
 pg.Buttons.Add(Tile.Make("Spotify","SP",9,0,"LaunchApp","Spotify","","#285e48"));
 pg.Buttons.First(b=>b.Label=="Steam").Icon=@"C:\MeinIcon.png";
 v13.Profiles[0].Pages[0].Buttons[0].Label="Eigener Button";v13.Fix();v13.Fix();
 Assert(v13.LayoutVersion==21&&pg.Buttons.All(b=>b.Label!="Edge"&&b.Label!="Firefox"&&b.Label!="Spotify"),"Entfernen alter Programme fehlgeschlagen");
 Assert(discordTile.Icon==ProgramCatalog.AppIcon("Discord")&&pg.Buttons.First(b=>b.Label=="Steam").Icon==@"C:\MeinIcon.png"&&v13.Profiles[0].Pages[0].Buttons[0].Label=="Eigener Button","Icon-Migration verändert eigene Inhalte");
 Assert(ProgramCatalog.Presets().Where(b=>b.Steps[0].Action=="LaunchApp").All(b=>b.Icon.StartsWith("@app:")&&b.Label!="Spotify"&&b.Label!="Edge"&&b.Label!="Firefox"),"Programm-Katalog enthält falsche Startvorlagen");
 var game=new Profile{Name="QA Spiel",Processes="cs2",Icon="test.exe"};game.Pages.Add(Page.GameMacros(@"C:\Games\cs2.exe"));v13.Profiles.Add(game);
 var gameCopy=v13.Copy().Profiles.Last();
 Assert(gameCopy.Pages[0].IsGamePage&&gameCopy.Pages[0].GameProcess=="cs2"&&gameCopy.Icon=="test.exe","Spielprofil XML-Roundtrip fehlgeschlagen");
 var wt=loaded.Profiles.Single(WarThunder.IsProfile);
 Assert(wt.Pages.Count==2&&wt.Pages.All(wtPage=>wtPage.IsGamePage&&wtPage.GameProcess=="aces")&&wt.Pages.Sum(wtPage=>wtPage.Buttons.Count)==28,"War Thunder Vorlagen fehlen");
 foreach(var page in wt.Pages)foreach(var tile in page.Buttons){Assert(tile.Steps.Count==1&&tile.Steps[0].Action=="Key","War Thunder nur einzelne Hotkeys");Input.Parse(tile.Steps[0].Target);}
 var v14=loaded.Copy();v14.LayoutVersion=14;v14.Profiles.RemoveAll(WarThunder.IsProfile);v14.Profiles[0].Icon="my-cover";v14.Profiles[0].Pages[0].Buttons[0].Label="Eigener Button";v14.Fix();v14.Fix();
 Assert(v14.LayoutVersion==21&&v14.Profiles.Count==3&&v14.Profiles[0].Icon=="my-cover"&&v14.Profiles[0].Pages[0].Buttons[0].Label=="Eigener Button","1.5 Migration/Nutzerdaten");
 var ownWT=v14.Profiles.Single(WarThunder.IsProfile);ownWT.Pages[0].Buttons[0].Label="Mein Fernglas";v14.LayoutVersion=14;v14.Fix();
 Assert(v14.Profiles.Count==3&&ownWT.Pages[0].Buttons[0].Label=="Mein Fernglas","War Thunder Profil überschrieben");
 v14.WallpaperPath=@"C:\Wallpaper.gif";v14.WallpaperFit="Contain";v14.WallpaperDim=35;v14.UpdateManifestUrl="https://example.invalid/updates.txt";v14.AutoUpdateCheck=true;v14.UpdateCheckHours=6;
 var r15=v14.Copy();Assert(r15.WallpaperPath==v14.WallpaperPath&&r15.WallpaperFit=="Contain"&&r15.WallpaperDim==35&&r15.AutoUpdateCheck&&r15.UpdateManifestUrl==v14.UpdateManifestUrl&&r15.UpdateCheckHours==6,"Design/Update XML-Roundtrip");
 var info=UpdateService.Parse("version=2.3\nurl=https://example.invalid/TouchDeck.zip");Assert(info.Newer&&info.Version==new Version(2,3,0,0),"Update-Manifest");
 Assert(!UpdateService.Parse("version=1.5\nurl=https://example.invalid/TouchDeck.zip").Newer,"Version ohne Patch falsch verglichen");
 Uri u;Assert(!UpdateService.ValidUrl("http://example.invalid",out u)&&!UpdateService.ValidUrl("file:///C:/test.exe",out u)&&!UpdateService.ValidUrl("https://user:pass@example.invalid",out u),"Update URL-Prüfung");
 string fixture=Path.Combine(dir,"animated-test.gif");File.WriteAllBytes(fixture,Convert.FromBase64String("R0lGODlhEAAKAIEAAP8AAAAAAAAAAAAAACH/C05FVFNDQVBFMi4wAwEAAAAh+QQACgAAACwAAAAAEAAKAAAIFwABCBxIsKDBgwgTKlzIsKHDhxAjHgwIACH5BAEKAAEALAAAAAAQAAoAgQAA/wAAAAAAAAAAAAgXAAEIHEiwoMGDCBMqXMiwocOHECMeDAgAOw=="));
 using(var wall=new Wallpaper()){wall.Set(fixture);Assert(wall.Active&&wall.Animated,"GIF Animation nicht erkannt");using(var bitmap=new System.Drawing.Bitmap(320,180))using(var g=System.Drawing.Graphics.FromImage(bitmap)){wall.Draw(g,new System.Drawing.RectangleF(0,0,320,180),"Cover",30);bitmap.Save(Path.Combine(dir,"wallpaper-preview.png"));}wall.Set("");Assert(!wall.Active,"Wallpaper entfernen");}
 var testDeck=new System.Drawing.Rectangle(1920,0,800,400);
 var savedCursor=new System.Drawing.Point(450,320);var touchContact=new System.Drawing.Point(2120,120);
 Assert(Dashboard.ShouldRestoreTouchCursor(testDeck,savedCursor,touchContact,touchContact),"Touch-Mausposition nicht wiederhergestellt");
 Assert(!Dashboard.ShouldRestoreTouchCursor(testDeck,savedCursor,new System.Drawing.Point(470,330),touchContact),"Desktop-Mausbewegung darf nicht überschrieben werden");
 Assert(!Dashboard.ShouldRestoreTouchCursor(testDeck,savedCursor,new System.Drawing.Point(2600,300),touchContact),"Maus auf Deck fern vom Touchpunkt darf nicht überschrieben werden");
 Assert(!Dashboard.ShouldRestoreTouchCursor(testDeck,touchContact,touchContact,touchContact),"Kein Sprung ohne gespeicherte Desktopposition");
 var v16=loaded.Copy();v16.LayoutVersion=16;v16.Profiles[0].Pages[0].Buttons[0].Label="Mein 1.6 Button";v16.Fix();v16.Fix();
 Assert(v16.LayoutVersion==21&&v16.Profiles.Count==3&&v16.Profiles[0].Pages[0].Buttons[0].Label=="Mein 1.6 Button","1.7 Migration");
 v16.TransparentButtons=true;v16.ButtonTransparency=100;v16.ClockStyle="Analog";v16.ClockColor="#ABCDEF";v16.ClockSeconds=false;v16.ClockSize=80;v16.RestoreCursorAfterTouch=false;
 var prefs=v16.Copy();Assert(prefs.TransparentButtons&&prefs.ButtonTransparency==100&&prefs.ClockStyle=="Analog"&&prefs.ClockColor=="#ABCDEF"&&!prefs.ClockSeconds&&prefs.ClockSize==80&&!prefs.RestoreCursorAfterTouch,"1.7 Einstellungen XML-Roundtrip");
 Assert(Dashboard.TransparentColor(System.Drawing.Color.Red,true,100).A==0&&Dashboard.TransparentColor(System.Drawing.Color.Red,false,100).A==255&&Dashboard.TransparentColor(System.Drawing.Color.Red,true,50).A==128,"Transparenz nur im Hintergrund");
 Assert(ClockDesign.Time(new DateTime(2026,1,1,19,4,8),prefs)=="19:04","Uhr Format");prefs.Clock24Hour=false;Assert(ClockDesign.Time(new DateTime(2026,1,1,19,4,8),prefs)=="07:04 PM","12-Stunden Uhr");
 Assert(YouTubeBridge.ValidToken(YouTubeBridge.NewToken())&&!YouTubeBridge.ValidToken("short")&&YouTubeBridge.ValidPageUrl("https://music.youtube.com/playlist?list=PL123")&&!YouTubeBridge.ValidPageUrl("https://youtube.com.evil.example/")&&!YouTubeBridge.ValidPageUrl("http://www.youtube.com/"),"YouTube-Validierung");
 var ytReport=new YouTubeReport{Source="client:12",Site="YouTube",Title="Demo",Tracks=new System.Collections.Generic.List<YouTubeTrack>{new YouTubeTrack{Key="a-1",Title="Beispieltitel"},new YouTubeTrack{Key="a-1",Title="Doppelt"},new YouTubeTrack{Key="invalid key",Title="Ungültig"}}};
 var ytNormalized=YouTubeBridge.Normalize(ytReport);Assert(ytNormalized!=null&&ytNormalized.Tracks.Count==1&&ytNormalized.Title=="Demo","YouTube Snapshot");
 var beamProfile=loaded.Profiles.Single(BeamProfile.IsProfile);
 Assert(beamProfile.Pages.Count==4&&beamProfile.Pages[0].Kind=="BeamTelemetry"&&beamProfile.Pages.Skip(1).Sum(bp=>bp.Buttons.Count)==54,"BeamNG Profil");
 foreach(var bp in beamProfile.Pages.Skip(1))foreach(var btn in bp.Buttons)Input.Parse(btn.Steps[0].Target);
 var oldBeam=loaded.Copy();oldBeam.LayoutVersion=15;var keptBeam=oldBeam.Profiles.Single(BeamProfile.IsProfile);keptBeam.Pages.RemoveAt(0);keptBeam.Pages[0].Buttons[0].Label="Mein Auto";oldBeam.Fix();oldBeam.Fix();
 Assert(keptBeam.Pages.Count==4&&keptBeam.Pages[0].Kind=="BeamTelemetry"&&keptBeam.Pages[1].Buttons[0].Label=="Mein Auto","BeamNG-Migration");
 byte[] gaugePacket=new byte[92];Encoding.ASCII.GetBytes("beam").CopyTo(gaugePacket,4);gaugePacket[10]=5;
 BitConverter.GetBytes(30f).CopyTo(gaugePacket,12);BitConverter.GetBytes(3500f).CopyTo(gaugePacket,16);BitConverter.GetBytes(.5f).CopyTo(gaugePacket,28);BitConverter.GetBytes(.8f).CopyTo(gaugePacket,48);
 var packetTime=DateTime.UtcNow;var parsedGauge=BeamPackets.Gauge(gaugePacket,packetTime);
 Assert(parsedGauge!=null&&Math.Abs(parsedGauge.Speed-108)<.1&&parsedGauge.GearLabel=="4"&&Math.Abs(parsedGauge.Throttle-.8)<.01,"OutGauge dekodieren");
 gaugePacket[4]=0;Assert(BeamPackets.Gauge(gaugePacket,packetTime)==null&&BeamPackets.Gauge(new byte[10],packetTime)==null,"OutGauge Paketvalidierung");
 byte[] motionPacket=new byte[88];Encoding.ASCII.GetBytes("BNG1").CopyTo(motionPacket,0);BitConverter.GetBytes(124f).CopyTo(motionPacket,4);BitConverter.GetBytes(-88f).CopyTo(motionPacket,8);BitConverter.GetBytes(20f).CopyTo(motionPacket,16);
 var parsedMotion=BeamPackets.Motion(motionPacket,packetTime);Assert(parsedMotion!=null&&parsedMotion.X==124&&parsedMotion.Y==-88&&parsedMotion.Vx==20,"MotionSim dekodieren");
 using(var beamCheck=new BeamTelemetry()){beamCheck.AcceptMotion(parsedMotion);beamCheck.AcceptMotion(new BeamMotion{Time=packetTime.AddMilliseconds(100),X=130,Y=-88});Assert(beamCheck.Route.Count==2,"Fahrspur");beamCheck.AcceptMotion(new BeamMotion{Time=packetTime.AddMilliseconds(200),X=500,Y=800});Assert(beamCheck.Route.Count==1,"Sprung unterbricht Fahrspur");}
 var version18=prefs.Copy();version18.LayoutVersion=17;var testProfile=version18.Profiles[0];var rootPage=testProfile.Pages[0];var testChild=new Page{Name="Testordner",ParentId=rootPage.Id};var styleTile=Tile.Make("Testtile","X",0,0,"Key","F9","","#442266");styleTile.Trigger="Repeat";styleTile.RepeatMs=123;styleTile.Transparency=100;styleTile.TextColor="#FFFF00";styleTile.BorderWidth=0;testChild.Buttons.Add(styleTile);testProfile.Pages.Add(testChild);
 version18.DesignPresets.Add(DesignPreset.Capture("Testdesign",version18));version18.Fix();
 var saved18=version18.Copy();var folderPage=saved18.Profiles[0].Pages.Last();var savedTile=folderPage.Buttons[0];
 Assert(saved18.LayoutVersion==21&&folderPage.ParentId==rootPage.Id&&Features18.PagePath(saved18.Profiles[0],folderPage).EndsWith(" / Testordner"),"1.8 Folder-Migration/Roundtrip");
 Assert(savedTile.Trigger=="Repeat"&&savedTile.RepeatMs==123&&Features18.IsSingleKey(savedTile)&&Features18.Layer(saved18,savedTile,System.Drawing.Color.Red).A==0&&savedTile.TextColor=="#FFFF00"&&savedTile.BorderWidth==0,"1.8 Tile-Geste/Design");
 saved18.TransparentButtons=false;saved18.DesignPresets[0].Apply(saved18);Assert(saved18.TransparentButtons&&saved18.ButtonTransparency==100,"1.8 Design-Preset");
 var packagePath=Path.Combine(dir,"profile-roundtrip.tdprofile");testProfile.Icon=fixture;Features18.ExportProfile(testProfile,packagePath);var importedProfile=Features18.ImportProfile(packagePath);
 Assert(importedProfile.Pages.Last().ParentId==rootPage.Id&&importedProfile.Pages.Last().Buttons[0].RepeatMs==123&&File.Exists(importedProfile.Icon),"1.8 Profilpaket mit Bild");
 try{File.Delete(importedProfile.Icon);}catch{}
 var version19=loaded.Copy();version19.LayoutVersion=18;version19.YouTubeMode="unknown";version19.YouTubePlaylistUrl="https://music.youtube.com/playlist?list=PLsynthetic";version19.Fix();
 Assert(version19.LayoutVersion==21&&version19.YouTubeMode=="WebPlayer"&&version19.YouTubePlaylistUrl.EndsWith("PLsynthetic"),"1.9 Webplayer migration");
 version19.YouTubeMode="Windows";Assert(version19.Copy().YouTubeMode=="Windows","1.9 Webplayer mode roundtrip");
 WebPlayerTests.Run(AppDomain.CurrentDomain.BaseDirectory);
 Assert(Input.CheckScanEncoding(),"1.9.1 Scan-Code Encoding / Key-Up / INPUT struct");
 Assert(Dashboard.RepeatPulseMs(90,150)==90&&Dashboard.RepeatPulseMs(90,80)==55&&Dashboard.RepeatPulseMs(35,150)==35,"1.9.1 Repeat pulse scheduling");
 var gamePrefs=loaded.Copy();gamePrefs.GameScanCodes=false;gamePrefs.GameTapMs=160;gamePrefs.Fix();var storedGamePrefs=gamePrefs.Copy();
 Assert(!storedGamePrefs.GameScanCodes&&storedGamePrefs.GameTapMs==160,"1.9.1 Game input settings roundtrip");
 Release20Tests.Run(dir);
 Assert(Dashboard.CheckGameGuard(),"Spiel-Fokusprüfung fehlgeschlagen");
 foreach(var t in ProgramCatalog.Presets())foreach(var step in t.Steps){if(step.Action=="Key")Input.Parse(step.Target);if(step.Action=="AppKey")Input.Parse(step.Value);}
 Assert(Input.Parse("Ctrl+Shift+M").Length==3&&Input.Parse("F9")[0]==120,"Tastenparser fehlgeschlagen");
 loaded.AutoReturnCursor=false;using(var d=new Dashboard(loaded)){
  Assert(d.NativeTest(dir),"NOACTIVATE-Test fehlgeschlagen");
  using(var e=new Editor(d,loaded.Copy())){
   e.Preview(Path.Combine(dir,"editor-preview.png"));
   Assert(e.CheckEdits(),"Editor-Makrotest fehlgeschlagen");Assert(e.CheckShortcutRecording(),"Tastenaufnahme-Test fehlgeschlagen");Assert(e.CheckProgramEdits(),"Programm-Editor fehlgeschlagen");
   Assert(e.CheckV14(),"Direkter EXE-Import oder Spiel-Makroseite fehlgeschlagen");Assert(e.CheckCover(),"Profil-Cover im Editor fehlgeschlagen");
  }
 }
 var sensorTest=SensorTests.Run(dir);var a=Audio.Snapshot("");var m=Media.Read("");
 File.WriteAllText(Path.Combine(dir,"test-results.txt"),
 "Config roundtrip + legacy migration OK\r\n1.4 program removal and icon migration OK\r\n1.5 migration, War Thunder, design and update configuration OK\r\nGIF image test and settings layout OK\r\nTouch cursor restore guards OK\r\nBeamNG migration, UDP packet decoding and routes OK\r\n1.7 settings, clock formats, transparency, connector validation OK\r\n1.8 folder, tile style, repeat settings, presets and single profile package OK\r\n1.9 YouTube Webplayer localhost, authentication, report, selection and migration OK\r\n1.9.1 game input scancode encoding, extended key-up, timing and settings OK\r\n2.0 startup command, cursor guards, EQ config backup, device scope, bypass and settings OK\r\nGame profile and process guard OK\r\nWide layout and app presets OK\r\nDirect EXE import + game macro editor OK\r\n12-column editor and app shortcut capture OK\r\nKey syntax OK\r\nEditor macro edit OK\r\nShortcut capture Ctrl+Shift+L, F9, modifier-only, Hold and ToggleKey OK\r\nNative mouse + pointer noactivate OK\r\nAudio master: "+(a.Master==null?"nicht verfügbar":a.Master.Name)+"\r\nMikro: "+(a.Mic==null?"nicht verfügbar":a.Mic.Name)+"\r\nAudio sessions: "+a.Apps.Count+"\r\nAudio error: "+a.Error+"\r\nMedia: "+(m.Title==""?"keine aktive Quelle":m.Title)+"\r\nMedia error: "+m.Error+"\r\n"+sensorTest,Encoding.UTF8);return 0;
 }catch(Exception e){File.WriteAllText(Path.Combine(dir,"test-results.txt"),e.ToString());return 1;}}
}
}
