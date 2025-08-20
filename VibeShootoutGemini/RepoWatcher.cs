using System.Text;

namespace VibeShootoutGemini;

public class RepoWatcher : IDisposable
{
    private readonly FileSystemWatcher _watcher;
    private readonly string _repoPath;
    private readonly TimeSpan _debounce;
    private readonly Action _onChange;
    private System.Threading.Timer? _timer;

    public RepoWatcher(string repoPath, Action onChange, TimeSpan? debounce = null)
    {
        _repoPath = repoPath;
        _onChange = onChange;
        _debounce = debounce ?? TimeSpan.FromSeconds(2);
        _watcher = new FileSystemWatcher(repoPath)
        {
            IncludeSubdirectories = true,
            EnableRaisingEvents = true,
            NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName | NotifyFilters.Size
        };
        _watcher.Changed += OnFsEvent;
        _watcher.Created += OnFsEvent;
        _watcher.Deleted += OnFsEvent;
        _watcher.Renamed += OnFsEvent;
    }

    private void OnFsEvent(object sender, FileSystemEventArgs e)
    {
        _timer?.Dispose();
        _timer = new System.Threading.Timer(_ => _onChange(), null, _debounce, Timeout.InfiniteTimeSpan);
    }

    public void Dispose()
    {
        _watcher.Dispose();
        _timer?.Dispose();
    }
}
