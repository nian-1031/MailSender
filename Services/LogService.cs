using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;

namespace MailSender.Services;

/// <summary>
/// 日志类型
/// </summary>
public enum LogType
{
    Info,
    Success,
    Warning,
    Error
}

/// <summary>
/// 日志条目
/// </summary>
public class LogEntry
{
    public DateTime Time { get; set; } = DateTime.Now;
    public LogType Type { get; set; }
    public string Module { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string? Detail { get; set; }

    public string TimeText => Time.ToString("yyyy-MM-dd HH:mm:ss");
    public string TypeText => Type switch
    {
        LogType.Success => "✅",
        LogType.Warning => "⚠️",
        LogType.Error => "❌",
        _ => "ℹ️"
    };
    public string TypeColor => Type switch
    {
        LogType.Success => "#4CAF50",
        LogType.Warning => "#FF9800",
        LogType.Error => "#FF5252",
        _ => "#A0A0B0"
    };
}

/// <summary>
/// 统一日志服务
/// </summary>
public class LogService
{
    private static string _logDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MailSenderPro", "Logs");

    private readonly object _lock = new();

    public List<LogEntry> Entries { get; } = new();
    public Action<LogEntry>? OnEntryAdded { get; set; }

    /// <summary>
    /// 获取或设置日志目录
    /// </summary>
    public string LogDirectory
    {
        get => _logDir;
        set
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                _logDir = value;
                Directory.CreateDirectory(_logDir);
            }
        }
    }

    /// <summary>
    /// 记录日志
    /// </summary>
    public void Log(LogType type, string module, string message, string? detail = null)
    {
        var entry = new LogEntry
        {
            Type = type,
            Module = module,
            Message = message,
            Detail = detail
        };

        lock (_lock)
        {
            // 写入文件
            WriteToFile(entry);

            // 添加到内存列表
            Entries.Insert(0, entry);
            while (Entries.Count > 1000)
                Entries.RemoveAt(Entries.Count - 1);

            // 通知 UI
            OnEntryAdded?.Invoke(entry);
        }
    }

    public void Info(string module, string message, string? detail = null)
        => Log(LogType.Info, module, message, detail);

    public void Success(string module, string message, string? detail = null)
        => Log(LogType.Success, module, message, detail);

    public void Warning(string module, string message, string? detail = null)
        => Log(LogType.Warning, module, message, detail);

    public void Error(string module, string message, string? detail = null)
        => Log(LogType.Error, module, message, detail);

    /// <summary>
    /// 写入日志文件
    /// </summary>
    private void WriteToFile(LogEntry entry)
    {
        try
        {
            Directory.CreateDirectory(_logDir);
            var fileName = $"{DateTime.Now:yyyyMMdd}.log";
            var filePath = Path.Combine(_logDir, fileName);

            var sb = new StringBuilder();
            sb.Append($"[{entry.TimeText}] ");
            sb.Append($"[{entry.TypeText}] ");
            sb.Append($"[{entry.Module}] ");
            sb.Append(entry.Message);
            if (!string.IsNullOrEmpty(entry.Detail))
                sb.Append($" | {entry.Detail}");
            sb.AppendLine();

            File.AppendAllText(filePath, sb.ToString());
        }
        catch { }
    }

    /// <summary>
    /// 清空内存日志
    /// </summary>
    public void Clear()
    {
        Entries.Clear();
    }

    /// <summary>
    /// 导出日志到文件
    /// </summary>
    public string? ExportToFile(string targetPath)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("MailSender Pro - 日志导出");
            sb.AppendLine($"导出时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine(new string('=', 60));
            sb.AppendLine();

            foreach (var entry in Enumerable.Reverse(Entries))
            {
                sb.AppendLine($"[{entry.TimeText}] [{entry.TypeText}] [{entry.Module}] {entry.Message}");
                if (!string.IsNullOrEmpty(entry.Detail))
                    sb.AppendLine($"    详情: {entry.Detail}");
            }

            File.WriteAllText(targetPath, sb.ToString(), Encoding.UTF8);
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    /// <summary>
    /// 获取日志文件目录
    /// </summary>
    public string GetLogDirectory()
    {
        Directory.CreateDirectory(_logDir);
        return _logDir;
    }

    /// <summary>
    /// 获取所有日志文件
    /// </summary>
    public List<string> GetLogFiles()
    {
        Directory.CreateDirectory(_logDir);
        return Directory.GetFiles(_logDir, "*.log")
            .OrderByDescending(f => f)
            .ToList();
    }

    /// <summary>
    /// 读取指定日志文件内容
    /// </summary>
    public string? ReadLogFile(string filePath)
    {
        try
        {
            return File.ReadAllText(filePath, Encoding.UTF8);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// 安全打开日志目录
    /// </summary>
    public bool OpenLogDirectory()
    {
        try
        {
            var dir = GetLogDirectory();
            if (Directory.Exists(dir))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = dir,
                    UseShellExecute = true
                });
                return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 按时间范围筛选日志
    /// </summary>
    public List<LogEntry> GetFilteredEntries(DateTime? startTime, DateTime? endTime)
    {
        return Entries.Where(e =>
        {
            if (startTime.HasValue && e.Time < startTime.Value) return false;
            if (endTime.HasValue && e.Time > endTime.Value) return false;
            return true;
        }).ToList();
    }
}
