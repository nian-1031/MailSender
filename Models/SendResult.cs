using System.IO;

namespace MailSender.Models;

public class SendResult
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public bool Success { get; set; }
    public string Recipients { get; set; } = string.Empty;
    public List<string> Attachments { get; set; } = new();
    public string? ErrorMessage { get; set; }

    public string StatusText => Success ? "成功" : "失败";
    public string AttachmentText => Attachments.Count > 0 ? string.Join(", ", Attachments.Select(Path.GetFileName)) : "无附件";
}
