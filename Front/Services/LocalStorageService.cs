using Microsoft.JSInterop;

namespace Front.Services;

public class LocalStorageService(IJSRuntime js)
{
    public async Task<string?> GetLocalStorage(string key)
    {
        try { return await js.InvokeAsync<string?>("getLocalStorage", key); }
        catch (JSException ex)
        {
            throw new InvalidOperationException($"Не удалось прочитать настройку «{key}» из хранилища браузера.", ex);
        }
    }

    public Task SetLocalStorage(string key, string value) => InvokeAsync("setLocalStorage", key, value);

    public Task RemoveLocalStorage(string key) => InvokeAsync("removeLocalStorage", key);

    public Task ChangeFavicon(string url) => InvokeAsync("changeFavicon", url);

    private async Task InvokeAsync(string identifier, params object?[] args)
    {
        try { await js.InvokeVoidAsync(identifier, args); }
        catch (JSDisconnectedException) { }
    }
}