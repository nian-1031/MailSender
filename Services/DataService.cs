using System.IO;
using System.Text.Json;
using MailSender.Models;

namespace MailSender.Services;

/// <summary>
/// 统一数据持久化服务
/// </summary>
public class DataService
{
    private static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MailSenderPro");

    private static readonly string ContactsFile = Path.Combine(DataDir, "contacts.json");
    private static readonly string TasksFile = Path.Combine(DataDir, "tasks.json");
    private static readonly string SshFile = Path.Combine(DataDir, "ssh.json");
    private static readonly string DbConfigsFile = Path.Combine(DataDir, "databases.json");
    private static readonly string FileGenTasksFile = Path.Combine(DataDir, "filegen.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    // 联系人
    public List<Contact> LoadContacts() => LoadFromFile<List<Contact>>(ContactsFile) ?? new();
    public void SaveContacts(List<Contact> contacts) => SaveToFile(ContactsFile, contacts);

    // 邮件任务
    public List<TaskConfig> LoadTasks() => LoadFromFile<List<TaskConfig>>(TasksFile) ?? new();
    public void SaveTasks(List<TaskConfig> tasks) => SaveToFile(TasksFile, tasks);

    // SSH 全局配置
    public SshConfig LoadSshConfig() => LoadFromFile<SshConfig>(SshFile) ?? new();
    public void SaveSshConfig(SshConfig config) => SaveToFile(SshFile, config);

    // 数据库连接配置
    public List<DatabaseConfig> LoadDatabaseConfigs() => LoadFromFile<List<DatabaseConfig>>(DbConfigsFile) ?? new();
    public void SaveDatabaseConfigs(List<DatabaseConfig> configs) => SaveToFile(DbConfigsFile, configs);

    // 文件生成任务
    public List<FileGenTask> LoadFileGenTasks() => LoadFromFile<List<FileGenTask>>(FileGenTasksFile) ?? new();
    public void SaveFileGenTasks(List<FileGenTask> tasks) => SaveToFile(FileGenTasksFile, tasks);

    // 通用方法
    private T? LoadFromFile<T>(string path)
    {
        try
        {
            if (!File.Exists(path)) return default;
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch { return default; }
    }

    private void SaveToFile<T>(string path, T data)
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            var json = JsonSerializer.Serialize(data, JsonOptions);
            File.WriteAllText(path, json);
        }
        catch { }
    }
}
