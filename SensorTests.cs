using System;
using System.IO;
using System.Text;
namespace TouchDeck {
internal static class SensorTests{
 static void U(byte[] b,int at,uint n){Array.Copy(BitConverter.GetBytes(n),0,b,at,4);}
 static void D(byte[] b,int at,double n){Array.Copy(BitConverter.GetBytes(n),0,b,at,8);}
 static void Str(byte[] b,int at,string text){byte[] s=Encoding.ASCII.GetBytes(text);Array.Copy(s,0,b,at,s.Length);}
 static void Sensor(byte[] b,int at,int index,string name,string unit,double val){U(b,at+4,(uint)index);Str(b,at+12,name);Str(b,at+268,unit);D(b,at+284,val);}
 public static string Run(string testDirectory){
  byte[] hw=new byte[2048];U(hw,0,0x53695748);U(hw,4,1);U(hw,20,64);U(hw,24,264);U(hw,28,2);U(hw,32,592);U(hw,36,316);U(hw,40,3);
  Str(hw,64+8,"CPU [#0]: AMD Ryzen");Str(hw,64+264+8,"GPU [#0]: AMD Radeon");
  Sensor(hw,592,0,"CPU (Tctl/Tdie)","C",61.5);Sensor(hw,592+316,1,"GPU Temperature","C",64.5);Sensor(hw,592+632,1,"GPU Core Load","%",84);
  var s=HardwareShared.Parse(hw);if(s.CpuTemp!=61.5||s.GpuTemp!=64.5||s.GpuLoad!=84)throw new Exception("Sensor parser failed");
  U(hw,0,0);if(HardwareShared.Parse(hw).CpuTemp.HasValue)throw new Exception("Invalid HWiNFO mapping accepted");
  byte[] rt=new byte[400];U(rt,0,0x52545353);U(rt,4,0x00020000);U(rt,8,284);U(rt,12,64);U(rt,16,1);U(rt,64,1234);U(rt,64+268,1000);U(rt,64+272,2000);U(rt,64+276,144);uint end;
  if(Rtss.Parse(rt,1234,out end)!=144||end!=2000||Rtss.Parse(rt,5678,out end).HasValue)throw new Exception("RTSS parser failed");
  var logHeader=AmdMetricsLog.HeaderFromLine("Zeit;CPU-Temperatur (C);GPU-Auslastung (%);GPU-Temperatur (C);FPS");
  var amd=AmdMetricsLog.ParseRow(logHeader,"12:00:01;63,5;52,5;55,5;123,4");
  if(amd.CpuTemp!=63.5||amd.GpuTemp!=55.5||amd.GpuLoad!=52.5||amd.Fps!=123.4)throw new Exception("AMD log CSV parser failed");
  string log=Path.Combine(testDirectory,"synthetic-amd-metrics.csv");File.WriteAllText(log,"Zeit;CPU-Temperatur (C);GPU-Auslastung (%);GPU-Temperatur (C);FPS\r\n12:00:00;61,5;52,5;54,5;122,4\r\n12:00:01;63,5;53,5;55,5;123,4\r\n",Encoding.UTF8);if(AmdMetricsLog.Read(log).CpuTemp!=63.5)throw new Exception("AMD log latest row failed");File.SetLastWriteTimeUtc(log,DateTime.UtcNow.AddMinutes(-2));if(AmdMetricsLog.Read(log).CpuTemp.HasValue)throw new Exception("Stale AMD log was accepted");
  string csv="Application,ProcessID,SwapChainAddress,MsBetweenPresents,MsBetweenDisplayChange,Dropped\n"+"game.exe,1234,0x1,8.0,10.0,0\n"+"game.exe,1234,0x1,8.0,10.0,0\n"+"game.exe,1234,0x1,8.0,10.0,0\n"+"game.exe,1234,0x1,8.0,10.0,1\n"+"other.exe,5678,0x2,1.0,1.0,0\n";
  var pm=PresentMonSource.Parse(csv,1234,"game");if(pm.Fps!=100||!pm.Source.Contains("Display")||PresentMonSource.Parse(csv,9999,"other").Fps.HasValue)throw new Exception("PresentMon CSV parser failed");
  var live=new SensorProvider().Read(0,"");return "HWiNFO synthetic readings parser OK\r\nRTSS synthetic active-PID parser OK\r\nAMD CSV parser (German decimal + delimiter) OK\r\nPresentMon CSV active process / dropped frame parser OK\r\nPresentMon installed: "+(PresentMonSource.InstalledPath()!=null?"yes":"no")+"\r\nLive CPU temp: "+(live.CpuTemp.HasValue?live.CpuTemp.Value.ToString("0.0")+" C ("+live.CpuSource+")":"nicht verfügbar")+"\r\nLive GPU temp: "+(live.GpuTemp.HasValue?live.GpuTemp.Value.ToString("0.0")+" C":"nicht verfügbar")+"\r\nLive GPU load: "+(live.GpuLoad.HasValue?live.GpuLoad.Value.ToString("0.0")+" %":"nicht verfügbar")+"\r\nGPU source: "+live.GpuSource;
 }
}
}


