namespace MailSender.Models;

/// <summary>
/// 单条隧道转发配置
/// </summary>
public class TunnelConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "新建隧道";
    public string RemoteHost { get; set; } = string.Empty;  // 内网服务器 IP
    public int RemotePort { get; set; } = 3306;             // 内网服务器端口
    public int LocalPort { get; set; } = 13306;             // 本地映射端口
    public bool IsEnabled { get; set; } = true;
}

/// <summary>
/// SSH 跳板机配置（全局）
/// </summary>
public class SshConfig
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 22;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public List<TunnelConfig> Tunnels { get; set; } = new();
    public string UnlockPassword { get; set; } = "admin123";
}

/// <summary>
/// 数据库类型
/// </summary>
public enum DatabaseType
{
    MySQL,
    Oracle,
    PostgreSQL,
    GoldenDB
}

/// <summary>
/// 数据库连接配置
/// </summary>
public class DatabaseConfig
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "新建连接";
    public DatabaseType DbType { get; set; } = DatabaseType.MySQL;
    public string Host { get; set; } = "127.0.0.1";
    public int Port { get; set; } = 3306;
    public string Database { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// 生成连接字符串
    /// </summary>
    public string GetConnectionString()
    {
        return DbType switch
        {
            DatabaseType.MySQL => $"Server={Host};Port={Port};Database={Database};Uid={Username};Pwd={Password};",
            DatabaseType.Oracle => $"Data Source=(DESCRIPTION=(ADDRESS=(PROTOCOL=TCP)(HOST={Host})(PORT={Port}))(CONNECT_DATA=(SERVICE_NAME={Database})));User Id={Username};Password={Password};",
            DatabaseType.PostgreSQL => $"Host={Host};Port={Port};Database={Database};Username={Username};Password={Password};",
            DatabaseType.GoldenDB => $"Server={Host};Port={Port};Database={Database};Uid={Username};Pwd={Password};",
            _ => throw new NotSupportedException($"不支持的数据库类型: {DbType}")
        };
    }
}

/// <summary>
/// 输出文件格式
/// </summary>
public enum OutputFormat
{
    CSV,
    XLSX,
    TXT
}

/// <summary>
/// 文件生成任务配置
/// </summary>
public class FileGenTask
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "新建任务";
    public bool IsEnabled { get; set; } = true;

    // 数据库连接
    public string DatabaseConfigId { get; set; } = string.Empty;

    // SQL 查询
    public string SqlText { get; set; } = string.Empty;

    // 输出配置
    public OutputFormat Format { get; set; } = OutputFormat.CSV;
    public string OutputDirectory { get; set; } = string.Empty;
    public string FileNamePattern { get; set; } = "{name}_{date}";

    // 定时配置
    public ScheduleMode ScheduleMode { get; set; } = ScheduleMode.Manual;
    public TimeSpan DailyTime { get; set; } = new(9, 0, 0);
    public int IntervalMinutes { get; set; } = 60;
    public DayOfWeek WeeklyDay { get; set; } = DayOfWeek.Monday;
    public MonthlyDay MonthlyDayType { get; set; } = MonthlyDay.First;

    // 状态
    public DateTime? LastRunTime { get; set; }
    public bool LastRunSuccess { get; set; }
    public string? LastError { get; set; }
}
