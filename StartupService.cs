using System;
using Microsoft.Win32;

namespace TouchDeck {
internal static class StartupService {
 const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 internal static string Command(string exe){if(String.IsNullOrWhiteSpace(exe)||exe.IndexOf('"')>=0)throw new ArgumentException("Ungültiger Programmpfad.");return "\""+exe+"\" --autostart";}
 internal static bool IsRegistered(){try{using(var key=Registry.CurrentUser.OpenSubKey(RunKey))return key!=null&&!String.IsNullOrWhiteSpace(Convert.ToString(key.GetValue(Config.TesterMode?"TouchDeck-Tester":"TouchDeck","")));}catch{return false;}}
 internal static void Set(bool enabled,string exe){
  using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
   if(key==null)throw new InvalidOperationException(Lang22.T("Windows-Autostart nicht verfügbar."));
   if(enabled)key.SetValue(Config.TesterMode?"TouchDeck-Tester":"TouchDeck",Command(exe),RegistryValueKind.String);
   else key.DeleteValue(Config.TesterMode?"TouchDeck-Tester":"TouchDeck",false);
  }
 }
}
}
