using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Caching.Memory;

namespace Front.Services;

public sealed class LoginReturnUrlStore : IDisposable
{
    public const string PropertyKey = "HexBox.LoginReturnKey";

    private readonly MemoryCache _urls = new(new MemoryCacheOptions { SizeLimit = 8 * 1024 * 1024 });
    private readonly Lock _lock = new();

    public Guid Save(string localUrl)
    {
        var key = Guid.NewGuid();
        if (localUrl.StartsWith('/') && RedirectHttpResult.IsLocalUrl(localUrl))
        {
            _urls.Set(key, localUrl, new MemoryCacheEntryOptions()
                .SetAbsoluteExpiration(TimeSpan.FromMinutes(15))
                .SetSize(128L + 2L * localUrl.Length));
        }
        return key;
    }

    public string Take(Guid key)
    {
        lock (_lock)
        {
            var url = _urls.Get<string>(key);
            _urls.Remove(key);
            return url ?? "/";
        }
    }

    public void Dispose() => _urls.Dispose();
}
