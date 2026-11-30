using Microsoft.JSInterop;
using Newtonsoft.Json;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

namespace Billow.Services;

/// <summary>Keeps the Supabase session in localStorage so users stay signed in (and refresh works) across reloads.</summary>
public class BrowserSessionHandler(IJSRuntime js) : IGotrueSessionPersistence<Session>
{
    const string Key = "billow.session";
    IJSInProcessRuntime Js => (IJSInProcessRuntime)js;

    public void SaveSession(Session session) => Js.InvokeVoid("localStorage.setItem", Key, JsonConvert.SerializeObject(session));
    public void DestroySession() => Js.InvokeVoid("localStorage.removeItem", Key);
    public Session? LoadSession()
    {
        var json = Js.Invoke<string?>("localStorage.getItem", Key);
        return string.IsNullOrEmpty(json) ? null : JsonConvert.DeserializeObject<Session>(json);
    }
}
