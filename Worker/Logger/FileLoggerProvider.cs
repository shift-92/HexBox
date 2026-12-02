namespace Worker.Logger;

public class FileLoggerProvider : ILoggerProvider
{
    private readonly string _path;
    private readonly Thread _threadClear;
    private readonly CancellationTokenSource _cts = new();

    public FileLoggerProvider(string path)
    {
        _path = path;
        if (!Directory.Exists(_path)) Directory.CreateDirectory(_path);
        _threadClear = new Thread(Clear);
        _threadClear.Start();
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(_path);

    private void Clear()
    {
        while (!_cts.Token.IsCancellationRequested)
        {
            try
            {
                foreach (var fileName in Directory.GetFiles(_path))
                {
                    var file = new FileInfo(fileName);
                    if (file.LastWriteTimeUtc < DateTime.UtcNow.AddDays(-5)) File.Delete(fileName);
                }
            }
            catch (Exception) { }
            Delay(3600000, _cts.Token);
        }
    }

    private static void Delay(long milliseconds, CancellationToken ct)
    {
        var i = 0L;
        while (!ct.IsCancellationRequested)
        {
            Thread.Sleep(250);
            i += 250;
            if (i >= milliseconds) break;
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _threadClear.Join();
        GC.SuppressFinalize(this);
    }
}