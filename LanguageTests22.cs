using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Xml;

namespace TouchDeck {
internal static class LanguageTests22 {
 static void Check(bool result,string what){if(!result)throw new Exception("Language 2.2: "+what);}
 static bool HasText(Control node,string value){
  if(node.Text==value)return true;
  foreach(Control child in node.Controls)if(HasText(child,value))return true;
  return false;
 }
 internal static void Run(string dir){
  Check(Lang22.Resolve("system","de-DE")=="de","German system");
  Check(Lang22.Resolve("system","de-AT")=="de","Austrian German");
  Check(Lang22.Resolve("system","en-GB")=="en","English system");
  Check(Lang22.Resolve("system","fr-FR")=="en","unsupported system fallback");
  Check(Lang22.Resolve("en","de-DE")=="en"&&Lang22.Resolve("de","en-US")=="de","manual override");
  Check(Lang22.Resolve("invalid","de-DE")=="de","invalid preference fallback");
  string path=Path.Combine(dir,"language-config.xml");
  var c=Config.Empty21();c.Language="en";c.Profiles[0].Name="Mein Profil";
  var tile=Tile.Make("Mein eigener Button","",0,0,"Text","Hallo Welt","","#39496f");c.Profiles[0].Pages[0].Buttons.Add(tile);c.Save(path);
  var loaded=Config.Load(path);var savedTile=loaded.Profiles[0].Pages[0].Buttons[0];
  Check(loaded.Language=="en"&&loaded.Profiles[0].Name=="Mein Profil"&&savedTile.Label==tile.Label&&savedTile.Steps[0].Action=="Text"&&savedTile.Steps[0].Target=="Hallo Welt","language and profile data persisted");
  var xml=new XmlDocument();xml.Load(path);var node=xml.DocumentElement.SelectSingleNode("Language");node.ParentNode.RemoveChild(node);xml.Save(path);
  Check(Config.Load(path).Language=="system","legacy config defaults to system");
  try{
   foreach(string lang in new[]{"de","en"}){
    Lang22.Select(lang);Check(Lang22.T("Einstellungen")== (lang=="de"?"Einstellungen":"Settings"),"translation");
    Check(Lang22.T("individuell benannter Button")=="individuell benannter Button","unknown text unchanged");
    Bundle21.Prepare();string page=File.ReadAllText(Path.Combine(Bundle21.Root,"YouTube-Player","index.html"));
    Check(page.Contains("lang=\""+lang+"\""),"embedded web language");
    string help=File.ReadAllText(Path.Combine(Bundle21.Root,"HILFE.txt"));
    Check(help.Contains(lang=="de"?"Sprache":"LANGUAGE"),"embedded help language");
    var config=Config.Empty21();config.Language=lang;
    using(var deck=new Dashboard(config)){
     Check(deck.PreviewLanguage22(dir),"settings layout "+lang);
     using(var editor=new Editor(deck,config.Copy()))Check(HasText(editor,lang=="de"?"Übernehmen":"Apply"),"editor language "+lang);
    }
   }
  }finally{Lang22.Select("de");Bundle21.Prepare();}
  File.WriteAllText(Path.Combine(dir,"tests-language22.txt"),"PASS: system selection, fallback, override, old/new config, user data, English/German settings and editor, embedded help and browser player.");
 }
}
}
