using System;
using System.IO;
using System.Reflection;
namespace TouchDeck {
internal static class Bundle21 {
 static string root;
 internal static string Root {get{return root??System.Windows.Forms.Application.StartupPath;}}
 static string ResourcePath22(string path){if(Lang22.German)return path;if(path.StartsWith("YouTube-Player/"))return path.Replace("YouTube-Player/","YouTube-Player-en/");if(path.StartsWith("YouTube-Connector/"))return path.Replace("YouTube-Connector/","YouTube-Connector-en/");if(path=="HILFE.txt")return "HELP.en.txt";if(path=="CHANGELOG.txt")return "CHANGELOG.en.txt";if(path=="README.txt")return "README.en.txt";return path;} internal static void Prepare(){
  root=Path.Combine(Path.GetDirectoryName(Config.FilePath),"Bundled-2.2");
  string[] paths={"YouTube-Player/index.html","YouTube-Player/player.css","YouTube-Player/player.js","YouTube-Connector/background.js","YouTube-Connector/content.js","YouTube-Connector/manifest.json","YouTube-Connector/popup.html","YouTube-Connector/popup.js","HILFE.txt","CHANGELOG.txt","README.txt"};
  var asm=Assembly.GetExecutingAssembly();foreach(var path in paths){string target=Path.Combine(root,path.Replace('/',Path.DirectorySeparatorChar));Directory.CreateDirectory(Path.GetDirectoryName(target));using(var stream=asm.GetManifestResourceStream("TouchDeck.Bundle."+ResourcePath22(path))){
   if(stream==null)throw new IOException(Lang22.T("Fehlende Ressource: ")+path);
   using(var mem=new MemoryStream()){stream.CopyTo(mem);var data=mem.ToArray();bool same=false;if(File.Exists(target)){try{var old=File.ReadAllBytes(target);same=System.Linq.Enumerable.SequenceEqual(old,data);}catch{}}if(!same)File.WriteAllBytes(target,data);}
  }}
 }
}
}
