using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using MailSender.Models;

namespace MailSender.Services;

public class FileWatcherService : IDisposable
{
    private FileSystemWatcher? _watcher;
    private readonly ObservableCollection<FileItem> _files = new();
    private string _filter = string.Empty;

    public ObservableCollection<FileItem> Files => _files;

    public void StartWatching(string directory, string filter = "")
    {
        StopWatching();
        _filter = filter;

        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            return;

        _watcher = new FileSystemWatcher(directory)
        {
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
            Filter = "*.*",
            EnableRaisingEvents = true
        };

        _watcher.Created += OnFileChanged;
        _watcher.Deleted += OnFileChanged;
        _watcher.Renamed += OnFileChanged;
        _watcher.Changed += OnFileChanged;

        RefreshFiles(directory);
    }

    public void StopWatching()
    {
        if (_watcher != null)
        {
            _watcher.EnableRaisingEvents = false;
            _watcher.Created -= OnFileChanged;
            _watcher.Deleted -= OnFileChanged;
            _watcher.Renamed -= OnFileChanged;
            _watcher.Changed -= OnFileChanged;
            _watcher.Dispose();
            _watcher = null;
        }
        _files.Clear();
    }

    public void RefreshFiles(string directory)
    {
        _files.Clear();
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            return;

        var filterExtensions = ParseFilter(_filter);

        try
        {
            var dirInfo = new DirectoryInfo(directory);
            var files = dirInfo.GetFiles("*.*", SearchOption.TopDirectoryOnly);

            foreach (var file in files)
            {
                if (filterExtensions.Count > 0 &&
                    !filterExtensions.Contains(file.Extension.ToLowerInvariant()))
                    continue;

                _files.Add(new FileItem
                {
                    FileName = file.Name,
                    FullPath = file.FullName,
                    SizeBytes = file.Length,
                    LastModified = file.LastWriteTime
                });
            }
        }
        catch
        {
            // 目录访问失败，静默处理
        }
    }

    public List<string> GetFilteredFiles(string directory, string filter)
    {
        if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            return new List<string>();

        var filterExtensions = ParseFilter(filter);
        var result = new List<string>();

        try
        {
            var dirInfo = new DirectoryInfo(directory);
            foreach (var file in dirInfo.GetFiles("*.*", SearchOption.TopDirectoryOnly))
            {
                if (filterExtensions.Count > 0 &&
                    !filterExtensions.Contains(file.Extension.ToLowerInvariant()))
                    continue;
                result.Add(file.FullName);
            }
        }
        catch
        {
            // 目录访问失败
        }

        return result;
    }

    private HashSet<string> ParseFilter(string filter)
    {
        if (string.IsNullOrWhiteSpace(filter))
            return new HashSet<string>();

        return filter
            .Split(new[] { ',', ';', ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(f => f.Trim().StartsWith('.') ? f.Trim().ToLowerInvariant() : $".{f.Trim().ToLowerInvariant()}")
            .ToHashSet();
    }

    private void OnFileChanged(object sender, FileSystemEventArgs e)
    {
        // 在UI线程刷新需要通过事件通知
        Application.Current?.Dispatcher.Invoke(() =>
        {
            var dir = _watcher?.Path;
            if (!string.IsNullOrEmpty(dir))
                RefreshFiles(dir);
        });
    }

    public void Dispose()
    {
        StopWatching();
    }
}
