using System.Collections.ObjectModel;

namespace MailSender.Models;

public class EmailConfig
{
    // SMTP 发送者设置
    public string SmtpServer { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 465;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderPassword { get; set; } = string.Empty;
    public bool UseSsl { get; set; } = true;

    // 接收者
    public ObservableCollection<string> Recipients { get; set; } = new();

    // 邮件内容
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    // 定时任务设置
    public ScheduleMode ScheduleMode { get; set; } = ScheduleMode.Manual;
    public TimeSpan DailyTime { get; set; } = new(9, 0, 0);
    public int IntervalMinutes { get; set; } = 30;

    // 文件目录设置
    public string WatchDirectory { get; set; } = string.Empty;
    public string FileFilter { get; set; } = string.Empty; // ".pdf,.docx,.xlsx"

    // 发送后处理
    public bool MoveToSentFolder { get; set; } = true;
}

public enum ScheduleMode
{
    Manual,
    Daily,
    Interval,
    Weekly,
    Monthly
}

public enum MonthlyDay
{
    First = 1,
    Last = -1
}
