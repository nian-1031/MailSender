using System.Collections.ObjectModel;

namespace MailSender.Models;

/// <summary>
/// 任务配置 - 每个任务独立的发送配置
/// </summary>
public class TaskConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "新建任务";

    // SMTP 配置（共用，但每个任务可覆盖）
    public string SmtpServer { get; set; } = "smtp.163.com";
    public int SmtpPort { get; set; } = 465;
    public string SenderEmail { get; set; } = string.Empty;
    public string SenderPassword { get; set; } = string.Empty;
    public bool UseSsl { get; set; } = true;

    // 收件人（联系人ID列表）
    public List<string> SelectedContactIds { get; set; } = new();

    // 邮件内容
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;

    // 文件配置
    public string WatchDirectory { get; set; } = string.Empty;
    public string FileFilter { get; set; } = string.Empty;
    public bool MoveToSentFolder { get; set; } = true;

    // 定时配置
    public ScheduleMode ScheduleMode { get; set; } = ScheduleMode.Manual;
    public TimeSpan DailyTime { get; set; } = new(9, 0, 0);
    public int IntervalMinutes { get; set; } = 30;
    public DayOfWeek WeeklyDay { get; set; } = DayOfWeek.Monday;
    public MonthlyDay MonthlyDayType { get; set; } = MonthlyDay.First;

    // 状态
    public DateTime? LastRunTime { get; set; }
    public bool LastRunSuccess { get; set; }
}
