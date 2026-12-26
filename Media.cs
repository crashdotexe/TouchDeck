using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Windows.Foundation;
using Windows.Media.Control;
namespace TouchDeck {
internal sealed class MediaState {public string Source="",Title="",Artist="",Error="";public bool Playing;public List<string> Sources=new List<string>();}
internal static class Media {
 static T Get<T>(IAsyncOperation<T> operation) {var until=DateTime.UtcNow.AddMilliseconds(1200);while(operation.Status==AsyncStatus.Started && DateTime.UtcNow<until)Thread.Sleep(10);if(operation.Status!=AsyncStatus.Completed)throw new InvalidOperationException(Lang22.T("Medien-Schnittstelle derzeit nicht verfügbar."));return operation.GetResults();}
 static GlobalSystemMediaTransportControlsSession Choose(GlobalSystemMediaTransportControlsSessionManager m,string target){if(!String.IsNullOrEmpty(target)){foreach(var s in m.GetSessions())if(s.SourceAppUserModelId==target)return s;return null;}return m.GetCurrentSession();}
 public static MediaState Read(string target){var r=new MediaState();try{var m=Get(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());foreach(var s in m.GetSessions()){string id=s.SourceAppUserModelId;if(!r.Sources.Contains(id))r.Sources.Add(id);}var session=Choose(m,target);if(session==null)return r;r.Source=session.SourceAppUserModelId;var info=session.GetPlaybackInfo();r.Playing=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;var p=Get(session.TryGetMediaPropertiesAsync());r.Title=p.Title;r.Artist=p.Artist;}catch(Exception e){r.Error=e.Message;}return r;}
 public static string Execute(string action,string target){ushort key=action=="MediaNext"?(ushort)0xB0:action=="MediaPrevious"?(ushort)0xB1:(ushort)0xB3;try{var m=Get(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());var s=Choose(m,target);if(s==null)throw new InvalidOperationException(Lang22.T("Keine Mediensitzung gefunden."));bool ok=action=="MediaNext"?Get(s.TrySkipNextAsync()):action=="MediaPrevious"?Get(s.TrySkipPreviousAsync()):Get(s.TryTogglePlayPauseAsync());if(ok)return Lang22.T("Medienbefehl gesendet");if(!String.IsNullOrEmpty(target))throw new InvalidOperationException(Lang22.T("Diese Quelle unterstützt die Aktion nicht."));}catch{if(!String.IsNullOrEmpty(target))throw new InvalidOperationException(Lang22.T("Gewählte Medienquelle derzeit nicht verfügbar."));}Input.MediaKey(key);return Lang22.T("Globale Medientaste gesendet");}
}
}
