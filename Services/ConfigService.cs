using System.IO;
using System.Text.Json;
using MailSender.Models;

namespace MailSender.Services;

public class ConfigService
{
    private static readonly string ConfigDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MailSenderPro");

    private static readonly string ConfigPath = Path.Combine(ConfigDir, "config.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public EmailConfig Load()
    {
        try
        {
            if (!File.Exists(ConfigPath)) return new EmailConfig();
            var json = File.ReadAllText(ConfigPath);
            return JsonSerializer.Deserialize<EmailConfig>(json, JsonOptions) ?? new EmailConfig();
        }
        catch
        {
            return new EmailConfig();
        }
    }

    public void Save(EmailConfig config)
    {
        try
        {
            Directory.CreateDirectory(ConfigDir);
            var json = JsonSerializer.Serialize(config, JsonOptions);
            File.WriteAllText(ConfigPath, json);
        }
        catch
        {
            // 静默失败，不影响主功能
        }
    }
}
