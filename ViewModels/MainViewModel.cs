using System.Collections.ObjectModel;
using System.Data;
using System.IO;
using System.Text.Json;
using System.Windows;
using Microsoft.Win32;
using MailSender.Models;
using MailSender.Services;
using MailSender.Dialogs;

namespace MailSender.ViewModels;

public class MainViewModel : ViewModelBase, IDisposable
{
    private readonly DataService _dataService = new();
    private readonly EmailService _emailService = new();
    private readonly FileWatcherService _fileWatcher = new();
    private readonly SchedulerService _scheduler = new();
    private readonly SshService _sshService = new();
    private readonly DatabaseService _dbService = new();
    private readonly LogService _logService = new();

    // 联系人
    private readonly List<Contact> _allContacts = new();
    private string _newContactName = string.Empty;
    private string _newContactEmail = string.Empty;
    private string _editContactId = string.Empty;

    // 邮件任务
    private TaskConfig? _currentTask;
    private string _newTaskName = string.Empty;

    // 当前邮件任务字段
    private string _smtpServer = "smtp.163.com";
    private int _smtpPort = 465;
    private string _senderEmail = string.Empty;
    private string _senderPassword = string.Empty;
    private bool _useSsl = true;
    private string _subject = string.Empty;
    private string _body = string.Empty;
    private string _watchDirectory = string.Empty;
    private string _fileFilter = string.Empty;
    private bool _moveToSentFolder = true;
    private ScheduleMode _scheduleMode = ScheduleMode.Manual;
    private TimeSpan _dailyTime = new(9, 0, 0);
    private int _intervalMinutes = 30;
    private DayOfWeek _weeklyDay = DayOfWeek.Monday;
    private MonthlyDay _monthlyDayType = MonthlyDay.First;

    // 文件生成定时
    private DayOfWeek _fileGenWeeklyDay = DayOfWeek.Monday;
    private MonthlyDay _fileGenMonthlyDayType = MonthlyDay.First;

    // 文件生成定时器
    private readonly Dictionary<string, System.Windows.Threading.DispatcherTimer> _fileGenTimers = new();

    // SSH 全局配置
    private string _sshHost = string.Empty;
    private int _sshPort = 22;
    private string _sshUsername = string.Empty;
    private string _sshPassword = string.Empty;
    private string _unlockPassword = "admin123";
    private bool _isSshConnected;
    private bool _isSshConnecting;
    private string _sshStatusText = "未连接";
    private string _newTunnelName = "新建隧道";
    private string _newTunnelRemoteHost = string.Empty;
    private int _newTunnelRemotePort = 3306;
    private int _newTunnelLocalPort = 13306;

    // 文件生成
    private DatabaseConfig? _currentDbConfig;
    private FileGenTask? _currentFileGenTask;
    private string _newDbName = "新建连接";
    private DatabaseType _newDbType = DatabaseType.MySQL;
    private string _newDbHost = "127.0.0.1";
    private int _newDbPort = 3306;
    private string _newDbDatabase = string.Empty;
    private string _newDbUsername = string.Empty;
    private string _newDbPassword = string.Empty;
    private FileGenTask? _selectedFileGenTask;
    private string _fileGenName = "新建任务";
    private string _fileGenSql = string.Empty;
    private OutputFormat _fileGenFormat = OutputFormat.CSV;
    private string _fileGenOutputDir = string.Empty;
    private string _fileGenFileName = "report";
    private ScheduleMode _fileGenScheduleMode = ScheduleMode.Manual;
    private TimeSpan _fileGenDailyTime = new(9, 0, 0);
    private int _fileGenIntervalMinutes = 60;

    // 状态
    private bool _isSending;
    private string _statusText = "就绪";
    private string _nextSendText = "--:--";
    private int _sentCount;
    private int _selectedTabIndex;
    private bool _showPassword;
    private bool _lastSendSuccess;
    private bool _isLoadingTask;

    // 全局锁定
    private bool _isGlobalLocked = true;
    private string _globalUnlockPassword = "admin123";

    // 日志筛选
    private DateTime? _logFilterStart;
    private DateTime? _logFilterEnd;
    private string _logDirectoryPath = string.Empty;

    public MainViewModel()
    {
        Contacts = new ObservableCollection<Contact>();
        ContactSelections = new ObservableCollection<ContactSelection>();
        Tasks = new ObservableCollection<TaskConfig>();
        Tunnels = new ObservableCollection<TunnelConfig>();
        LogEntries = new ObservableCollection<LogEntry>();
        _logService.OnEntryAdded = entry =>
        {
            Application.Current?.Dispatcher.Invoke(() =>
            {
                LogEntries.Insert(0, entry);
                while (LogEntries.Count > 1000) LogEntries.RemoveAt(LogEntries.Count - 1);
            });
        };
        Files = _fileWatcher.Files;
        DatabaseConfigs = new ObservableCollection<DatabaseConfig>();
        FileGenTasks = new ObservableCollection<FileGenTask>();

        // 邮件任务命令
        AddContactCommand = new RelayCommand(AddContact, CanAddContact);
        UpdateContactCommand = new RelayCommand(UpdateContact, CanUpdateContact);
        DeleteContactCommand = new RelayCommand<string>(DeleteContact);
        EditContactCommand = new RelayCommand<Contact>(StartEditContact);
        AddTaskCommand = new RelayCommand(AddTask, () => !string.IsNullOrWhiteSpace(NewTaskName));
        DeleteTaskCommand = new RelayCommand<TaskConfig>(DeleteTask);
        SelectTaskCommand = new RelayCommand<TaskConfig>(SelectTask);
        BrowseDirectoryCommand = new RelayCommand(BrowseDirectory);
        TestConnectionCommand = new AsyncRelayCommand(TestConnectionAsync);
        SendNowCommand = new AsyncRelayCommand(SendNowAsync, () => !IsSending);
        SaveTaskCommand = new RelayCommand(SaveCurrentTask);
        ToggleSchedulerCommand = new RelayCommand(ToggleScheduler);
        ClearLogCommand = new RelayCommand(() => _logService.Clear());
        TogglePasswordCommand = new RelayCommand(() => ShowPassword = !ShowPassword);
        SetScheduleModeCommand = new RelayCommand<string>(mode =>
        {
            if (Enum.TryParse<ScheduleMode>(mode, out var result))
                ScheduleMode = result;
        });
        ExportConfigCommand = new RelayCommand(ExportConfig);
        ImportConfigCommand = new RelayCommand(ImportConfig);
        StartAllSchedulersCommand = new RelayCommand(StartAllSchedulers);
        StopAllSchedulersCommand = new RelayCommand(StopAllSchedulers);

        // SSH 命令
        ToggleSshCommand = new AsyncRelayCommand(ToggleSshAsync);
        SaveSshConfigCommand = new RelayCommand(SaveSshConfig);
        AddTunnelCommand = new RelayCommand(AddTunnel);
        DeleteTunnelCommand = new RelayCommand<TunnelConfig>(DeleteTunnel);

        // 文件生成命令
        AddDbConfigCommand = new RelayCommand(AddDbConfig);
        DeleteDbConfigCommand = new RelayCommand<DatabaseConfig>(DeleteDbConfig);
        TestDbConnectionCommand = new AsyncRelayCommand(TestDbConnectionAsync);
        AddFileGenTaskCommand = new RelayCommand(AddFileGenTask);
        DeleteFileGenTaskCommand = new RelayCommand<FileGenTask>(DeleteFileGenTask);
        RunFileGenTaskCommand = new AsyncRelayCommand<FileGenTask>(RunFileGenTaskAsync);
        BrowseFileGenOutputDirCommand = new RelayCommand(BrowseFileGenOutputDir);
        SaveFileGenTaskCommand = new RelayCommand(SaveFileGenTask);
        ToggleFileGenScheduleCommand = new RelayCommand<FileGenTask>(ToggleFileGenSchedule);
        SelectFileGenTaskCommand = new RelayCommand<FileGenTask>(SelectFileGenTask);
        GlobalUnlockCommand = new RelayCommand(GlobalUnlock);
        GlobalLockCommand = new RelayCommand(() => IsGlobalLocked = true);
        ExportLogCommand = new RelayCommand(ExportLog);
        OpenLogDirCommand = new RelayCommand(OpenLogDirectory);
        ApplyLogFilterCommand = new RelayCommand(ApplyLogFilter);
        ClearLogFilterCommand = new RelayCommand(ClearLogFilter);
        SetLogPathCommand = new RelayCommand<string>(SetLogPath);

        _scheduler.OnTriggerSend += async () => await SendNowAsync();

        LoadAll();
        UpdateStatus();
    }

    #region Collections
    public ObservableCollection<Contact> Contacts { get; }
    public ObservableCollection<ContactSelection> ContactSelections { get; }
    public ObservableCollection<TaskConfig> Tasks { get; }
    public ObservableCollection<TunnelConfig> Tunnels { get; }
    public ObservableCollection<LogEntry> LogEntries { get; }
    public ObservableCollection<FileItem> Files { get; }
    public LogService Logger => _logService;
    public ObservableCollection<DatabaseConfig> DatabaseConfigs { get; }
    public ObservableCollection<FileGenTask> FileGenTasks { get; }
    #endregion

    #region 联系人属性
    public string NewContactName { get => _newContactName; set => SetProperty(ref _newContactName, value); }
    public string NewContactEmail { get => _newContactEmail; set => SetProperty(ref _newContactEmail, value); }
    public string EditContactId { get => _editContactId; set { if (SetProperty(ref _editContactId, value)) OnPropertyChanged(nameof(IsEditingContact)); } }
    public bool IsEditingContact => !string.IsNullOrEmpty(EditContactId);
    #endregion

    #region 邮件任务属性
    public string NewTaskName { get => _newTaskName; set => SetProperty(ref _newTaskName, value); }
    public TaskConfig? CurrentTask { get => _currentTask; set { if (SetProperty(ref _currentTask, value)) { OnPropertyChanged(nameof(HasCurrentTask)); OnPropertyChanged(nameof(CurrentTaskDisplayName)); if (value != null) LoadTaskToFields(); } } }
    public bool HasCurrentTask => CurrentTask != null;
    public string CurrentTaskDisplayName => CurrentTask?.Name ?? "未选择任务";
    public string SmtpServer { get => _smtpServer; set { if (SetProperty(ref _smtpServer, value)) SyncToTask(t => t.SmtpServer = value); } }
    public int SmtpPort { get => _smtpPort; set { if (SetProperty(ref _smtpPort, value)) SyncToTask(t => t.SmtpPort = value); } }
    public string SenderEmail { get => _senderEmail; set { if (SetProperty(ref _senderEmail, value)) SyncToTask(t => t.SenderEmail = value); } }
    public string SenderPassword { get => _senderPassword; set { if (SetProperty(ref _senderPassword, value)) SyncToTask(t => t.SenderPassword = value); } }
    public bool UseSsl { get => _useSsl; set { if (SetProperty(ref _useSsl, value)) SyncToTask(t => t.UseSsl = value); } }
    public string Subject { get => _subject; set { if (SetProperty(ref _subject, value)) SyncToTask(t => t.Subject = value); } }
    public string Body { get => _body; set { if (SetProperty(ref _body, value)) SyncToTask(t => t.Body = value); } }
    public string WatchDirectory { get => _watchDirectory; set { if (SetProperty(ref _watchDirectory, value)) { SyncToTask(t => t.WatchDirectory = value); StartWatching(); OnPropertyChanged(nameof(HasDirectory)); } } }
    public string FileFilter { get => _fileFilter; set { if (SetProperty(ref _fileFilter, value)) { SyncToTask(t => t.FileFilter = value); StartWatching(); } } }
    public bool MoveToSentFolder { get => _moveToSentFolder; set { if (SetProperty(ref _moveToSentFolder, value)) SyncToTask(t => t.MoveToSentFolder = value); } }
    public ScheduleMode ScheduleMode { get => _scheduleMode; set { if (SetProperty(ref _scheduleMode, value)) { SyncToTask(t => t.ScheduleMode = value); OnPropertyChanged(nameof(IsManualMode)); OnPropertyChanged(nameof(IsDailyMode)); OnPropertyChanged(nameof(IsIntervalMode)); OnPropertyChanged(nameof(IsWeeklyMode)); OnPropertyChanged(nameof(IsMonthlyMode)); } } }
    public TimeSpan DailyTime { get => _dailyTime; set { if (SetProperty(ref _dailyTime, value)) SyncToTask(t => t.DailyTime = value); } }
    public int IntervalMinutes { get => _intervalMinutes; set { if (SetProperty(ref _intervalMinutes, value)) SyncToTask(t => t.IntervalMinutes = value); } }
    public string DailyTimeText { get => DailyTime.ToString(@"hh\:mm"); set { if (TimeSpan.TryParse(value, out var time)) DailyTime = time; } }
    #endregion

    #region SSH 属性（全局）
    public string SshHost { get => _sshHost; set => SetProperty(ref _sshHost, value); }
    public int SshPort { get => _sshPort; set => SetProperty(ref _sshPort, value); }
    public string SshUsername { get => _sshUsername; set => SetProperty(ref _sshUsername, value); }
    public string SshPassword { get => _sshPassword; set => SetProperty(ref _sshPassword, value); }
    public string UnlockPassword { get => _unlockPassword; set => SetProperty(ref _unlockPassword, value); }
    public bool IsSshConnected { get => _isSshConnected; set { if (SetProperty(ref _isSshConnected, value)) { OnPropertyChanged(nameof(SshButtonText)); OnPropertyChanged(nameof(SshButtonColor)); } } }
    public bool IsSshConnecting { get => _isSshConnecting; set => SetProperty(ref _isSshConnecting, value); }
    public string SshStatusText { get => _sshStatusText; set => SetProperty(ref _sshStatusText, value); }
    public string NewTunnelName { get => _newTunnelName; set => SetProperty(ref _newTunnelName, value); }
    public string NewTunnelRemoteHost { get => _newTunnelRemoteHost; set => SetProperty(ref _newTunnelRemoteHost, value); }
    public int NewTunnelRemotePort { get => _newTunnelRemotePort; set => SetProperty(ref _newTunnelRemotePort, value); }
    public int NewTunnelLocalPort { get => _newTunnelLocalPort; set => SetProperty(ref _newTunnelLocalPort, value); }
    public string SshButtonText => IsSshConnected ? "断开连接" : "连接服务器";
    public string SshButtonColor => IsSshConnected ? "#FF5252" : "#4CAF50";
    #endregion

    #region 文件生成属性
    public DatabaseConfig? CurrentDbConfig { get => _currentDbConfig; set => SetProperty(ref _currentDbConfig, value); }
    public FileGenTask? CurrentFileGenTask { get => _currentFileGenTask; set => SetProperty(ref _currentFileGenTask, value); }
    public string NewDbName { get => _newDbName; set => SetProperty(ref _newDbName, value); }
    public DatabaseType NewDbType { get => _newDbType; set { if (SetProperty(ref _newDbType, value)) OnPropertyChanged(nameof(NewDbDefaultPort)); } }
    public string NewDbHost { get => _newDbHost; set => SetProperty(ref _newDbHost, value); }
    public int NewDbPort { get => _newDbPort; set => SetProperty(ref _newDbPort, value); }
    public string NewDbDatabase { get => _newDbDatabase; set => SetProperty(ref _newDbDatabase, value); }
    public string NewDbUsername { get => _newDbUsername; set => SetProperty(ref _newDbUsername, value); }
    public string NewDbPassword { get => _newDbPassword; set => SetProperty(ref _newDbPassword, value); }
    public int NewDbDefaultPort => NewDbType switch { DatabaseType.MySQL => 3306, DatabaseType.Oracle => 1521, DatabaseType.PostgreSQL => 5432, DatabaseType.GoldenDB => 3306, _ => 3306 };
    // 文件生成任务表单字段
    public FileGenTask? SelectedFileGenTask
    {
        get => _selectedFileGenTask;
        set
        {
            if (SetProperty(ref _selectedFileGenTask, value))
            {
                OnPropertyChanged(nameof(HasSelectedFileGenTask));
                if (value != null) LoadFileGenTaskToFields(value);
            }
        }
    }
    public bool HasSelectedFileGenTask => SelectedFileGenTask != null;
    public string FileGenName { get => _fileGenName; set => SetProperty(ref _fileGenName, value); }
    public string FileGenSql { get => _fileGenSql; set => SetProperty(ref _fileGenSql, value); }
    public OutputFormat FileGenFormat { get => _fileGenFormat; set => SetProperty(ref _fileGenFormat, value); }
    public string FileGenOutputDir { get => _fileGenOutputDir; set => SetProperty(ref _fileGenOutputDir, value); }
    public string FileGenFileName { get => _fileGenFileName; set => SetProperty(ref _fileGenFileName, value); }
    public ScheduleMode FileGenScheduleMode { get => _fileGenScheduleMode; set { if (SetProperty(ref _fileGenScheduleMode, value)) { OnPropertyChanged(nameof(IsFileGenManual)); OnPropertyChanged(nameof(IsFileGenDaily)); OnPropertyChanged(nameof(IsFileGenInterval)); OnPropertyChanged(nameof(IsFileGenWeekly)); OnPropertyChanged(nameof(IsFileGenMonthly)); } } }
    public TimeSpan FileGenDailyTime { get => _fileGenDailyTime; set => SetProperty(ref _fileGenDailyTime, value); }
    public int FileGenIntervalMinutes { get => _fileGenIntervalMinutes; set => SetProperty(ref _fileGenIntervalMinutes, value); }
    public DayOfWeek FileGenWeeklyDay { get => _fileGenWeeklyDay; set => SetProperty(ref _fileGenWeeklyDay, value); }
    public MonthlyDay FileGenMonthlyDayType { get => _fileGenMonthlyDayType; set => SetProperty(ref _fileGenMonthlyDayType, value); }
    public bool IsFileGenManual { get => FileGenScheduleMode == ScheduleMode.Manual; set { if (value) FileGenScheduleMode = ScheduleMode.Manual; } }
    public bool IsFileGenDaily { get => FileGenScheduleMode == ScheduleMode.Daily; set { if (value) FileGenScheduleMode = ScheduleMode.Daily; } }
    public bool IsFileGenInterval { get => FileGenScheduleMode == ScheduleMode.Interval; set { if (value) FileGenScheduleMode = ScheduleMode.Interval; } }
    public bool IsFileGenWeekly { get => FileGenScheduleMode == ScheduleMode.Weekly; set { if (value) FileGenScheduleMode = ScheduleMode.Weekly; } }
    public bool IsFileGenMonthly { get => FileGenScheduleMode == ScheduleMode.Monthly; set { if (value) FileGenScheduleMode = ScheduleMode.Monthly; } }
    public string FileGenDailyTimeText { get => FileGenDailyTime.ToString(@"hh\:mm"); set { if (TimeSpan.TryParse(value, out var t)) FileGenDailyTime = t; } }
    #endregion

    #region 全局锁定属性

    public bool IsGlobalLocked
    {
        get => _isGlobalLocked;
        set { if (SetProperty(ref _isGlobalLocked, value)) OnPropertyChanged(nameof(GlobalLockButtonText)); }
    }

    public string GlobalUnlockPassword
    {
        get => _globalUnlockPassword;
        set => SetProperty(ref _globalUnlockPassword, value);
    }

    public string GlobalLockButtonText => IsGlobalLocked ? "🔒 已锁定" : "🔓 点击锁定";

    #endregion

    #region 状态属性
    public bool IsSending { get => _isSending; set => SetProperty(ref _isSending, value); }
    public string StatusText { get => _statusText; set => SetProperty(ref _statusText, value); }
    public string NextSendText { get => _nextSendText; set => SetProperty(ref _nextSendText, value); }
    public int SentCount { get => _sentCount; set => SetProperty(ref _sentCount, value); }
    public int SelectedTabIndex { get => _selectedTabIndex; set => SetProperty(ref _selectedTabIndex, value); }
    public bool ShowPassword { get => _showPassword; set => SetProperty(ref _showPassword, value); }
    public bool LastSendSuccess { get => _lastSendSuccess; set { if (SetProperty(ref _lastSendSuccess, value)) OnPropertyChanged(nameof(StatusColor)); } }
    public bool IsSchedulerRunning => _scheduler.IsRunning;
    public bool IsManualMode => ScheduleMode == ScheduleMode.Manual;
    public bool IsDailyMode => ScheduleMode == ScheduleMode.Daily;
    public bool IsIntervalMode => ScheduleMode == ScheduleMode.Interval;
    public bool IsWeeklyMode => ScheduleMode == ScheduleMode.Weekly;
    public bool IsMonthlyMode => ScheduleMode == ScheduleMode.Monthly;

    public DayOfWeek WeeklyDay { get => _weeklyDay; set { if (SetProperty(ref _weeklyDay, value)) SyncToTask(t => t.WeeklyDay = value); } }
    public MonthlyDay MonthlyDayType { get => _monthlyDayType; set { if (SetProperty(ref _monthlyDayType, value)) SyncToTask(t => t.MonthlyDayType = value); } }
    public bool HasDirectory => !string.IsNullOrWhiteSpace(WatchDirectory) && Directory.Exists(WatchDirectory);
    public string StatusColor => LastSendSuccess ? "#4CAF50" : IsSchedulerRunning ? "#6C63FF" : "#A0A0B0";
    #endregion

    #region Commands
    public RelayCommand AddContactCommand { get; }
    public RelayCommand UpdateContactCommand { get; }
    public RelayCommand<string> DeleteContactCommand { get; }
    public RelayCommand<Contact> EditContactCommand { get; }
    public RelayCommand AddTaskCommand { get; }
    public RelayCommand<TaskConfig> DeleteTaskCommand { get; }
    public RelayCommand<TaskConfig> SelectTaskCommand { get; }
    public RelayCommand BrowseDirectoryCommand { get; }
    public AsyncRelayCommand TestConnectionCommand { get; }
    public AsyncRelayCommand SendNowCommand { get; }
    public RelayCommand SaveTaskCommand { get; }
    public RelayCommand ToggleSchedulerCommand { get; }
    public RelayCommand ClearLogCommand { get; }
    public RelayCommand TogglePasswordCommand { get; }
    public RelayCommand<string> SetScheduleModeCommand { get; }
    public RelayCommand ExportConfigCommand { get; }
    public RelayCommand ImportConfigCommand { get; }
    public RelayCommand StartAllSchedulersCommand { get; }
    public RelayCommand StopAllSchedulersCommand { get; }
    public RelayCommand GlobalUnlockCommand { get; }
    public RelayCommand GlobalLockCommand { get; }
    public RelayCommand ExportLogCommand { get; }
    public RelayCommand OpenLogDirCommand { get; }
    public RelayCommand ApplyLogFilterCommand { get; }
    public RelayCommand ClearLogFilterCommand { get; }
    public RelayCommand<string> SetLogPathCommand { get; }
    public AsyncRelayCommand ToggleSshCommand { get; }
    public RelayCommand SaveSshConfigCommand { get; }
    public RelayCommand AddTunnelCommand { get; }
    public RelayCommand<TunnelConfig> DeleteTunnelCommand { get; }
    public RelayCommand AddDbConfigCommand { get; }
    public RelayCommand<DatabaseConfig> DeleteDbConfigCommand { get; }
    public AsyncRelayCommand TestDbConnectionCommand { get; }
    public RelayCommand AddFileGenTaskCommand { get; }
    public RelayCommand<FileGenTask> DeleteFileGenTaskCommand { get; }
    public AsyncRelayCommand<FileGenTask> RunFileGenTaskCommand { get; }
    public RelayCommand BrowseFileGenOutputDirCommand { get; }
    public RelayCommand SaveFileGenTaskCommand { get; }
    public RelayCommand<FileGenTask> ToggleFileGenScheduleCommand { get; }
    public RelayCommand<FileGenTask> SelectFileGenTaskCommand { get; }
    #endregion

    #region 核心方法

    private void SyncToTask(Action<TaskConfig> update)
    {
        if (_isLoadingTask || CurrentTask == null) return;
        update(CurrentTask);
        SaveTasks();
    }

    private void SyncAllToTask()
    {
        var task = CurrentTask;
        if (task == null) return;
        task.SmtpServer = SmtpServer;
        task.SmtpPort = SmtpPort;
        task.SenderEmail = SenderEmail;
        task.SenderPassword = SenderPassword;
        task.UseSsl = UseSsl;
        task.Subject = Subject;
        task.Body = Body;
        task.WatchDirectory = WatchDirectory;
        task.FileFilter = FileFilter;
        task.MoveToSentFolder = MoveToSentFolder;
        task.ScheduleMode = ScheduleMode;
        task.DailyTime = DailyTime;
        task.IntervalMinutes = IntervalMinutes;
        task.WeeklyDay = WeeklyDay;
        task.MonthlyDayType = MonthlyDayType;
        task.SelectedContactIds = ContactSelections.Where(cs => cs.IsSelected).Select(cs => cs.Contact.Id).ToList();
        SaveTasks();
    }

    private void LoadAll()
    {
        _allContacts.AddRange(_dataService.LoadContacts());
        RefreshContacts();

        foreach (var t in _dataService.LoadTasks()) Tasks.Add(t);
        if (Tasks.Count > 0) CurrentTask = Tasks[0];

        // 加载 SSH 全局配置
        var ssh = _dataService.LoadSshConfig();
        SshHost = ssh.Host;
        SshPort = ssh.Port;
        SshUsername = ssh.Username;
        SshPassword = ssh.Password;
        UnlockPassword = ssh.UnlockPassword;
        foreach (var t in ssh.Tunnels) Tunnels.Add(t);

        // 加载数据库配置
        foreach (var db in _dataService.LoadDatabaseConfigs()) DatabaseConfigs.Add(db);

        // 加载文件生成任务并恢复定时器
        foreach (var fg in _dataService.LoadFileGenTasks())
        {
            FileGenTasks.Add(fg);
            SetupFileGenTimer(fg);
        }
    }

    private void SaveTasks() => _dataService.SaveTasks(Tasks.ToList());
    private void SaveContacts() => _dataService.SaveContacts(_allContacts);

    private EmailConfig BuildEmailConfig() => new()
    {
        SmtpServer = SmtpServer, SmtpPort = SmtpPort,
        SenderEmail = SenderEmail, SenderPassword = SenderPassword,
        UseSsl = UseSsl, Subject = Subject, Body = Body
    };

    private void StartWatching()
    {
        if (!string.IsNullOrWhiteSpace(WatchDirectory) && Directory.Exists(WatchDirectory))
            _fileWatcher.StartWatching(WatchDirectory, FileFilter);
        else
            _fileWatcher.StopWatching();
        OnPropertyChanged(nameof(HasDirectory));
    }

    #endregion

    #region 联系人操作
    private bool CanAddContact() => !string.IsNullOrWhiteSpace(NewContactName) && !string.IsNullOrWhiteSpace(NewContactEmail);
    private void AddContact()
    {
        var contact = new Contact { Name = NewContactName.Trim(), Email = NewContactEmail.Trim() };
        _allContacts.Add(contact); Contacts.Add(contact);
        NewContactName = string.Empty; NewContactEmail = string.Empty;
        RefreshContactSelections(); SaveContacts();
    }
    private void StartEditContact(Contact? c) { if (c == null) return; EditContactId = c.Id; NewContactName = c.Name; NewContactEmail = c.Email; }
    private bool CanUpdateContact() => IsEditingContact && !string.IsNullOrWhiteSpace(NewContactName) && !string.IsNullOrWhiteSpace(NewContactEmail);
    private void UpdateContact()
    {
        var c = _allContacts.FirstOrDefault(x => x.Id == EditContactId); if (c == null) return;
        c.Name = NewContactName.Trim(); c.Email = NewContactEmail.Trim();
        EditContactId = string.Empty; NewContactName = string.Empty; NewContactEmail = string.Empty;
        RefreshContacts(); RefreshContactSelections(); SaveContacts();
    }
    private void DeleteContact(string? id) { if (string.IsNullOrEmpty(id)) return; var c = _allContacts.FirstOrDefault(x => x.Id == id); if (c == null) return; _allContacts.Remove(c); RefreshContacts(); RefreshContactSelections(); SaveContacts(); }
    private void RefreshContacts() { Contacts.Clear(); foreach (var c in _allContacts) Contacts.Add(c); }
    private void RefreshContactSelections()
    {
        var ids = CurrentTask?.SelectedContactIds ?? new List<string>();
        ContactSelections.Clear();
        foreach (var c in _allContacts)
        {
            var cs = new ContactSelection { Contact = c, IsSelected = ids.Contains(c.Id) };
            cs.PropertyChanged += (s, e) => { if (e.PropertyName == nameof(ContactSelection.IsSelected) && CurrentTask != null) { CurrentTask.SelectedContactIds = ContactSelections.Where(x => x.IsSelected).Select(x => x.Contact.Id).ToList(); SaveTasks(); } };
            ContactSelections.Add(cs);
        }
    }
    #endregion

    #region 邮件任务操作
    private void AddTask()
    {
        var task = new TaskConfig { Name = NewTaskName.Trim() };
        Tasks.Add(task); CurrentTask = task; NewTaskName = string.Empty; SaveTasks();
        StatusText = $"任务「{task.Name}」已创建";
    }
    private void DeleteTask(TaskConfig? t) { if (t == null) return; Tasks.Remove(t); if (CurrentTask == t) CurrentTask = Tasks.FirstOrDefault(); SaveTasks(); }
    private void SelectTask(TaskConfig? t) { if (t == null || t == CurrentTask) return; CurrentTask = t; StatusText = $"已切换到任务「{t.Name}」"; }
    private void LoadTaskToFields()
    {
        var task = CurrentTask; if (task == null) return;
        _isLoadingTask = true;
        SmtpServer = task.SmtpServer; SmtpPort = task.SmtpPort; SenderEmail = task.SenderEmail; SenderPassword = task.SenderPassword;
        UseSsl = task.UseSsl; Subject = task.Subject; Body = task.Body; WatchDirectory = task.WatchDirectory;
        FileFilter = task.FileFilter; MoveToSentFolder = task.MoveToSentFolder; ScheduleMode = task.ScheduleMode;
        DailyTime = task.DailyTime; IntervalMinutes = task.IntervalMinutes;
        WeeklyDay = task.WeeklyDay; MonthlyDayType = task.MonthlyDayType;
        _isLoadingTask = false;
        RefreshContactSelections(); StartWatching();
    }
    private void SaveCurrentTask()
    {
        SyncAllToTask(); var task = CurrentTask; if (task == null) return;
        StatusText = $"[{DateTime.Now:HH:mm:ss}] 任务「{task.Name}」已保存";
        OnPropertyChanged(nameof(CurrentTask));
        DialogHelper.Success($"任务「{task.Name}」配置已保存！", "保存成功");
    }
    private void RefreshTaskList() { var c = CurrentTask; var l = Tasks.ToList(); Tasks.Clear(); foreach (var t in l) Tasks.Add(t); CurrentTask = c; }
    #endregion

    #region 邮件发送操作
    private void BrowseDirectory() { var d = new OpenFolderDialog { Title = "选择监控目录" }; if (d.ShowDialog() == true) WatchDirectory = d.FolderName; }
    private async Task TestConnectionAsync()
    {
        StatusText = "正在测试连接...";
        var (s, e) = await _emailService.TestConnectionAsync(BuildEmailConfig());
        StatusText = s ? "连接测试成功！" : $"连接失败: {e}";
        if (s) DialogHelper.Success("SMTP连接测试成功！", "测试成功"); else DialogHelper.Error($"连接失败：\n{e}", "测试失败");
    }
    private async Task SendNowAsync()
    {
        if (IsSending) return;
        if (CurrentTask == null) { StatusText = "请先选择任务"; return; }
        SyncAllToTask();
        var dir = WatchDirectory;
        if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir)) { StatusText = "请先设置监控目录"; return; }
        var contacts = ContactSelections.Where(cs => cs.IsSelected).ToList();
        if (contacts.Count == 0) { StatusText = "请至少选择一个收件人"; return; }
        if (string.IsNullOrWhiteSpace(SenderEmail)) { StatusText = "请配置发送者邮箱"; return; }
        var files = _fileWatcher.GetFilteredFiles(dir, FileFilter);
        if (files.Count == 0) { StatusText = $"[{DateTime.Now:HH:mm}] 目录无匹配文件，跳过"; return; }
        IsSending = true; StatusText = "正在发送...";
        _logService.Info("邮件", $"开始发送: {contacts.Count}个收件人, {files.Count}个附件");
        try
        {
            var config = BuildEmailConfig();
            config.Recipients = new ObservableCollection<string>(contacts.Select(cs => cs.Email));
            var result = await _emailService.SendAsync(config, files);
            if (result.Success)
            {
                SentCount++; LastSendSuccess = true;
                StatusText = $"[{DateTime.Now:HH:mm}] 发送成功 - {files.Count}附件 → {contacts.Count}人";
                OnPropertyChanged(nameof(StatusColor));
                _logService.Success("邮件", $"发送成功: {files.Count}个附件 → {contacts.Count}人",
                    $"收件人: {string.Join(", ", contacts.Select(c => c.Email))}");
                if (MoveToSentFolder) MoveFilesToSent(dir, files);
                CurrentTask.LastRunTime = DateTime.Now; CurrentTask.LastRunSuccess = true;
                SaveTasks(); RefreshTaskList();
            }
            else
            {
                LastSendSuccess = false;
                StatusText = $"[{DateTime.Now:HH:mm}] 发送失败: {result.ErrorMessage}";
                OnPropertyChanged(nameof(StatusColor));
                _logService.Error("邮件", $"发送失败: {result.ErrorMessage}");
            }
        }
        catch (Exception ex)
        {
            LastSendSuccess = false;
            StatusText = $"发送异常: {ex.Message}";
            OnPropertyChanged(nameof(StatusColor));
            _logService.Error("邮件", $"发送异常: {ex.Message}");
        }
        finally { IsSending = false; }
    }
    private void ToggleScheduler()
    {
        if (_scheduler.IsRunning) { _scheduler.Stop(); StatusText = "定时任务已停止"; }
        else
        {
            if (ScheduleMode == ScheduleMode.Manual) { DialogHelper.Info("请先选择调度模式"); return; }
            _scheduler.Start(CurrentTask!);
            StatusText = $"定时已启动 - 下次: {_scheduler.NextRunTime:HH:mm:ss}";
        }
        OnPropertyChanged(nameof(IsSchedulerRunning)); OnPropertyChanged(nameof(StatusColor)); UpdateNextSendTime();
    }
    private void StartAllSchedulers()
    {
        SyncAllToTask();
        var scheduled = Tasks.Where(t => t.ScheduleMode != ScheduleMode.Manual).ToList();
        if (scheduled.Count == 0) { DialogHelper.Info("没有配置定时的邮件任务"); return; }
        if (CurrentTask != null && CurrentTask.ScheduleMode != ScheduleMode.Manual)
            _scheduler.Start(CurrentTask);
        OnPropertyChanged(nameof(IsSchedulerRunning)); OnPropertyChanged(nameof(StatusColor)); UpdateNextSendTime();
        StatusText = $"已启动 {scheduled.Count} 个定时任务";
        DialogHelper.Success($"已启动 {scheduled.Count} 个定时任务", "启动成功");
    }
    private void StopAllSchedulers() { _scheduler.Stop(); OnPropertyChanged(nameof(IsSchedulerRunning)); OnPropertyChanged(nameof(StatusColor)); NextSendText = "--:--"; StatusText = "所有定时已停止"; DialogHelper.Success("所有定时任务已停止", "停止成功"); }
    private void MoveFilesToSent(string src, List<string> files)
    {
        try { var d = Path.Combine(src, "已发送"); Directory.CreateDirectory(d); foreach (var f in files) { try { var n = Path.GetFileName(f); var p = Path.Combine(d, n); if (File.Exists(p)) { var name = Path.GetFileNameWithoutExtension(n); var ext = Path.GetExtension(n); p = Path.Combine(d, $"{name}_{DateTime.Now:yyyyMMddHHmmss}{ext}"); } File.Move(f, p); } catch { } } } catch { }
    }
    private void UpdateStatus() { StatusText = _scheduler.IsRunning ? $"定时运行中 - {_scheduler.NextRunTime:HH:mm:ss}" : "就绪"; }
    private void UpdateNextSendTime() { NextSendText = _scheduler.IsRunning ? _scheduler.NextRunTime.ToString("HH:mm:ss") : "--:--"; }
    #endregion

    #region 配置导出/导入
    private void ExportConfig()
    {
        SyncAllToTask();
        var d = new SaveFileDialog { Title = "导出配置", Filter = "JSON|*.json", FileName = $"MailSender_{DateTime.Now:yyyyMMdd}.json" };
        if (d.ShowDialog() == true)
        {
            var data = new { contacts = _allContacts, tasks = Tasks.ToList(), ssh = new { Host = SshHost, Port = SshPort, Username = SshUsername, Password = SshPassword, UnlockPassword, Tunnels = Tunnels.ToList() }, databases = DatabaseConfigs.ToList(), fileGen = FileGenTasks.ToList() };
            File.WriteAllText(d.FileName, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
            StatusText = $"配置已导出"; DialogHelper.Success($"配置已导出到：\n{d.FileName}", "导出成功");
        }
    }
    private void ImportConfig()
    {
        var d = new OpenFileDialog { Title = "导入配置", Filter = "JSON|*.json" };
        if (d.ShowDialog() == true)
        {
            try
            {
                var json = File.ReadAllText(d.FileName);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (root.TryGetProperty("contacts", out var c)) { var list = JsonSerializer.Deserialize<List<Contact>>(c.GetRawText()); if (list != null) { _allContacts.Clear(); _allContacts.AddRange(list); RefreshContacts(); SaveContacts(); } }
                if (root.TryGetProperty("tasks", out var t)) { var list = JsonSerializer.Deserialize<List<TaskConfig>>(t.GetRawText()); if (list != null) { Tasks.Clear(); foreach (var x in list) Tasks.Add(x); SaveTasks(); CurrentTask = Tasks.FirstOrDefault(); } }
                DialogHelper.Success("配置导入成功！", "导入成功");
            }
            catch (Exception ex) { DialogHelper.Error($"导入失败：{ex.Message}", "错误"); }
        }
    }
    #endregion

    #region 全局锁定
    private string _globalPasswordInput = string.Empty;
    public string GlobalPasswordInput
    {
        get => _globalPasswordInput;
        set => SetProperty(ref _globalPasswordInput, value);
    }

    public string LogDirectoryPath
    {
        get => _logDirectoryPath;
        set => SetProperty(ref _logDirectoryPath, value);
    }

    public DateTime? LogFilterStart { get => _logFilterStart; set => SetProperty(ref _logFilterStart, value); }
    public DateTime? LogFilterEnd { get => _logFilterEnd; set => SetProperty(ref _logFilterEnd, value); }

    private void GlobalUnlock()
    {
        if (GlobalPasswordInput == GlobalUnlockPassword)
        {
            IsGlobalLocked = false;
            GlobalPasswordInput = string.Empty;
            _logService.Info("系统", "用户解锁成功");
        }
        else
        {
            _logService.Warning("系统", "解锁密码错误");
            MessageBox.Show("密码错误", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ExportLog()
    {
        var dialog = new SaveFileDialog
        {
            Title = "导出日志",
            Filter = "文本文件|*.txt|所有文件|*.*",
            FileName = $"MailSender_Log_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };
        if (dialog.ShowDialog() == true)
        {
            var error = _logService.ExportToFile(dialog.FileName);
            if (error == null)
                DialogHelper.Success($"日志已导出到：\n{dialog.FileName}", "导出成功");
            else
                DialogHelper.Error($"导出失败：{error}", "失败");
        }
    }

    private void OpenLogDirectory()
    {
        if (!_logService.OpenLogDirectory())
            DialogHelper.Error("日志目录不存在或无法打开", "错误");
    }

    private void ApplyLogFilter()
    {
        DateTime? start = LogFilterStart?.Date;
        DateTime? end = LogFilterEnd?.Date.AddDays(1).AddSeconds(-1);

        var filtered = _logService.GetFilteredEntries(start, end);
        LogEntries.Clear();
        foreach (var entry in filtered)
            LogEntries.Add(entry);

        var startText = start?.ToString("yyyy-MM-dd") ?? "不限";
        var endText = end?.ToString("yyyy-MM-dd") ?? "不限";
        StatusText = $"日志筛选: {startText} 至 {endText}，共 {filtered.Count} 条";
    }

    private void ClearLogFilter()
    {
        // 只重置时间选择，不清空日志
        LogFilterStart = null;
        LogFilterEnd = null;

        // 恢复显示全部日志
        LogEntries.Clear();
        foreach (var entry in _logService.Entries)
            LogEntries.Add(entry);

        StatusText = "已重置时间筛选";
    }

    private void SetLogPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        _logService.LogDirectory = path;
        LogDirectoryPath = path;
        _logService.Info("系统", $"日志路径已更改: {path}");
        DialogHelper.Success($"日志存储路径已更改：\n{path}", "设置成功");
    }
    #endregion

    #region SSH 操作
    private void AddTunnel()
    {
        var t = new TunnelConfig { Name = NewTunnelName, RemoteHost = NewTunnelRemoteHost, RemotePort = NewTunnelRemotePort, LocalPort = NewTunnelLocalPort };
        Tunnels.Add(t); SaveSshConfigToFile();
        NewTunnelName = "新建隧道"; NewTunnelRemoteHost = string.Empty; NewTunnelRemotePort = 3306; NewTunnelLocalPort = Tunnels.Count + 13306;
    }
    private void DeleteTunnel(TunnelConfig? t) { if (t == null) return; Tunnels.Remove(t); SaveSshConfigToFile(); }
    private async Task ToggleSshAsync()
    {
        if (IsSshConnected) { _sshService.Disconnect(); IsSshConnected = false; SshStatusText = "已断开"; StatusText = "SSH 已断开"; return; }
        if (string.IsNullOrWhiteSpace(SshHost) || string.IsNullOrWhiteSpace(SshUsername)) { DialogHelper.Warning("请先配置 SSH 服务器"); return; }
        IsSshConnecting = true; SshStatusText = "连接中...";
        var config = new SshConfig { Host = SshHost, Port = SshPort, Username = SshUsername, Password = SshPassword, Tunnels = Tunnels.ToList() };
        var (s, e) = await _sshService.ConnectAsync(config);
        if (s)
        {
            IsSshConnected = true;
            SshStatusText = $"已连接 ({Tunnels.Count}条隧道)";
            StatusText = $"SSH 已连接到 {SshHost}";
            DialogHelper.Success($"SSH 连接成功！\n\n跳板机: {SshHost}:{SshPort}\n隧道: {Tunnels.Count} 条", "连接成功");
        }
        else { IsSshConnected = false; SshStatusText = "连接失败"; StatusText = $"SSH 失败: {e}"; DialogHelper.Error($"SSH 连接失败：\n{e}", "失败"); }
        IsSshConnecting = false;
    }
    private void SaveSshConfig() { SaveSshConfigToFile(); DialogHelper.Success("SSH 配置已保存！", "保存成功"); }
    private void SaveSshConfigToFile() { _dataService.SaveSshConfig(new SshConfig { Host = SshHost, Port = SshPort, Username = SshUsername, Password = SshPassword, UnlockPassword = UnlockPassword, Tunnels = Tunnels.ToList() }); }
    #endregion

    #region 文件生成操作
    private void AddDbConfig()
    {
        var db = new DatabaseConfig { Name = NewDbName, DbType = NewDbType, Host = NewDbHost, Port = NewDbPort, Database = NewDbDatabase, Username = NewDbUsername, Password = NewDbPassword };
        DatabaseConfigs.Add(db); SaveDbConfigs();
        NewDbName = "新建连接"; NewDbHost = "127.0.0.1"; NewDbDatabase = string.Empty; NewDbUsername = string.Empty; NewDbPassword = string.Empty;
    }
    private void DeleteDbConfig(DatabaseConfig? db) { if (db == null) return; DatabaseConfigs.Remove(db); SaveDbConfigs(); }
    private void SaveDbConfigs() => _dataService.SaveDatabaseConfigs(DatabaseConfigs.ToList());
    private async Task TestDbConnectionAsync()
    {
        if (CurrentDbConfig == null) { DialogHelper.Warning("请先选择数据库连接"); return; }
        StatusText = "正在测试数据库连接...";
        var (s, e) = await _dbService.TestConnectionAsync(CurrentDbConfig);
        StatusText = s ? "数据库连接成功！" : $"连接失败: {e}";
        if (s) DialogHelper.Success($"数据库连接成功！\n\n{CurrentDbConfig.Name} ({CurrentDbConfig.DbType})", "成功");
        else DialogHelper.Error($"连接失败：\n{e}", "失败");
    }
    /// <summary>
    /// 创建新的文件生成任务
    /// </summary>
    private void AddFileGenTask()
    {
        if (string.IsNullOrWhiteSpace(FileGenName)) { DialogHelper.Warning("请填写任务名称"); return; }
        if (CurrentDbConfig == null) { DialogHelper.Warning("请先选择数据库连接"); return; }

        var task = new FileGenTask
        {
            Name = FileGenName,
            DatabaseConfigId = CurrentDbConfig.Id,
            SqlText = FileGenSql,
            Format = FileGenFormat,
            OutputDirectory = FileGenOutputDir,
            FileNamePattern = FileGenFileName,
            ScheduleMode = FileGenScheduleMode,
            DailyTime = FileGenDailyTime,
            IntervalMinutes = FileGenIntervalMinutes
        };
        FileGenTasks.Add(task);
        SaveFileGenTasks();
        SetupFileGenTimer(task);
        SelectedFileGenTask = task;
        DialogHelper.Success($"任务「{task.Name}」已创建！", "创建成功");
    }

    /// <summary>
    /// 删除文件生成任务
    /// </summary>
    private void DeleteFileGenTask(FileGenTask? t)
    {
        if (t == null) return;
        RemoveFileGenTimer(t.Id);
        FileGenTasks.Remove(t);
        if (SelectedFileGenTask == t) SelectedFileGenTask = FileGenTasks.FirstOrDefault();
        SaveFileGenTasks();
    }

    /// <summary>
    /// 选中文件生成任务，加载到表单
    /// </summary>
    private void SelectFileGenTask(FileGenTask? task)
    {
        if (task == null) return;
        // 先保存当前任务
        SaveCurrentFileGenTask();
        SelectedFileGenTask = task;
    }

    /// <summary>
    /// 加载任务数据到表单字段
    /// </summary>
    private void LoadFileGenTaskToFields(FileGenTask task)
    {
        FileGenName = task.Name;
        FileGenSql = task.SqlText;
        FileGenFormat = task.Format;
        FileGenOutputDir = task.OutputDirectory;
        FileGenFileName = task.FileNamePattern;
        FileGenScheduleMode = task.ScheduleMode;
        FileGenDailyTime = task.DailyTime;
        FileGenIntervalMinutes = task.IntervalMinutes;
        FileGenWeeklyDay = task.WeeklyDay;
        FileGenMonthlyDayType = task.MonthlyDayType;

        // 选中对应的数据库连接
        var db = DatabaseConfigs.FirstOrDefault(d => d.Id == task.DatabaseConfigId);
        if (db != null) CurrentDbConfig = db;
    }

    /// <summary>
    /// 保存当前表单数据到选中的任务
    /// </summary>
    private void SaveCurrentFileGenTask()
    {
        var task = SelectedFileGenTask;
        if (task == null) return;

        task.Name = FileGenName;
        task.DatabaseConfigId = CurrentDbConfig?.Id ?? string.Empty;
        task.SqlText = FileGenSql;
        task.Format = FileGenFormat;
        task.OutputDirectory = FileGenOutputDir;
        task.FileNamePattern = FileGenFileName;
        task.ScheduleMode = FileGenScheduleMode;
        task.DailyTime = FileGenDailyTime;
        task.IntervalMinutes = FileGenIntervalMinutes;
        task.WeeklyDay = FileGenWeeklyDay;
        task.MonthlyDayType = FileGenMonthlyDayType;

        SaveFileGenTasks();
        SetupFileGenTimer(task);
    }

    /// <summary>
    /// 保存任务按钮
    /// </summary>
    private void SaveFileGenTask()
    {
        if (SelectedFileGenTask == null)
        {
            // 如果没有选中任务，创建一个新的
            AddFileGenTask();
            return;
        }
        SaveCurrentFileGenTask();
        StatusText = $"[{DateTime.Now:HH:mm:ss}] 任务「{SelectedFileGenTask.Name}」已保存";
        DialogHelper.Success($"任务「{SelectedFileGenTask.Name}」已保存！", "保存成功");
    }

    private void SaveFileGenTasks() => _dataService.SaveFileGenTasks(FileGenTasks.ToList());

    private void BrowseFileGenOutputDir() { var d = new OpenFolderDialog { Title = "选择输出目录" }; if (d.ShowDialog() == true) FileGenOutputDir = d.FolderName; }

    /// <summary>
    /// 切换文件生成任务的定时状态
    /// </summary>
    private void ToggleFileGenSchedule(FileGenTask? task)
    {
        if (task == null) return;

        if (task.ScheduleMode == ScheduleMode.Manual)
        {
            DialogHelper.Info("请先在下方设置定时模式（每日/间隔）", "提示");
            return;
        }

        if (_fileGenTimers.ContainsKey(task.Id))
        {
            RemoveFileGenTimer(task.Id);
            StatusText = $"[{DateTime.Now:HH:mm}] 任务「{task.Name}」定时已停止";
        }
        else
        {
            SetupFileGenTimer(task);
            StatusText = $"[{DateTime.Now:HH:mm}] 任务「{task.Name}」定时已启动";
        }
    }

    /// <summary>
    /// 设置文件生成定时器
    /// </summary>
    private void SetupFileGenTimer(FileGenTask task)
    {
        RemoveFileGenTimer(task.Id);
        if (task.ScheduleMode == ScheduleMode.Manual) return;

        var timer = new System.Windows.Threading.DispatcherTimer();

        if (task.ScheduleMode == ScheduleMode.Daily)
        {
            // 每日定时：每30秒检查一次是否到了时间
            timer.Interval = TimeSpan.FromSeconds(30);
            var nextRun = DateTime.Now.Date + task.DailyTime;
            if (nextRun <= DateTime.Now) nextRun = nextRun.AddDays(1);

            timer.Tick += async (s, e) =>
            {
                if (DateTime.Now >= nextRun)
                {
                    await RunFileGenTaskAsync(task);
                    nextRun = nextRun.AddDays(1);
                }
            };
        }
        else if (task.ScheduleMode == ScheduleMode.Interval)
        {
            if (task.IntervalMinutes <= 0) return;
            timer.Interval = TimeSpan.FromMinutes(task.IntervalMinutes);
            timer.Tick += async (s, e) => await RunFileGenTaskAsync(task);
        }

        timer.IsEnabled = true;
        _fileGenTimers[task.Id] = timer;
    }

    private void RemoveFileGenTimer(string taskId)
    {
        if (_fileGenTimers.TryGetValue(taskId, out var timer))
        {
            timer.IsEnabled = false;
            timer.Stop();
            _fileGenTimers.Remove(taskId);
        }
    }

    /// <summary>
    /// 执行文件生成任务（带超时和异常处理）
    /// </summary>
    private async Task RunFileGenTaskAsync(FileGenTask? task)
    {
        // 如果没有传入任务，用当前选中的任务或表单数据
        if (task == null)
        {
            // 先保存当前表单到选中任务
            SaveCurrentFileGenTask();
            task = SelectedFileGenTask;
        }

        if (task == null)
        {
            if (CurrentDbConfig == null) { DialogHelper.Warning("请先选择数据库连接"); return; }
            if (string.IsNullOrWhiteSpace(FileGenSql)) { DialogHelper.Warning("请填写 SQL 查询语句"); return; }
            if (string.IsNullOrWhiteSpace(FileGenOutputDir)) { DialogHelper.Warning("请设置输出目录"); return; }

            task = new FileGenTask
            {
                Name = FileGenName,
                DatabaseConfigId = CurrentDbConfig.Id,
                SqlText = FileGenSql,
                Format = FileGenFormat,
                OutputDirectory = FileGenOutputDir,
                FileNamePattern = FileGenFileName
            };
        }

        var db = DatabaseConfigs.FirstOrDefault(d => d.Id == task.DatabaseConfigId);
        if (db == null)
        {
            task.LastError = "未找到数据库连接配置";
            DialogHelper.Error("未找到对应的数据库连接配置"); return;
        }
        if (string.IsNullOrWhiteSpace(task.SqlText)) { DialogHelper.Warning("请配置 SQL 查询语句"); return; }
        if (string.IsNullOrWhiteSpace(task.OutputDirectory)) { DialogHelper.Warning("请配置输出目录"); return; }

        StatusText = $"[{DateTime.Now:HH:mm}] 正在执行: {task.Name}...";
        _logService.Info("文件生成", $"开始执行: {task.Name}", $"数据库: {db.Name}, SQL: {task.SqlText[..Math.Min(50, task.SqlText.Length)]}...");

        try
        {
            var (s, e, filePath) = await _dbService.ExportToFileAsync(db, task);

            if (s)
            {
                var fileInfo = new FileInfo(filePath!);
                task.LastRunTime = DateTime.Now;
                task.LastRunSuccess = true;
                task.LastError = null;
                StatusText = $"[{DateTime.Now:HH:mm}] 导出成功: {fileInfo.Name} ({fileInfo.Length / 1024.0:F1}KB)";
                SaveFileGenTasks();
                _logService.Success("文件生成", $"导出成功: {fileInfo.Name} ({fileInfo.Length / 1024.0:F1}KB)", $"路径: {filePath}");
            }
            else
            {
                task.LastRunTime = DateTime.Now;
                task.LastRunSuccess = false;
                task.LastError = e;
                StatusText = $"[{DateTime.Now:HH:mm}] 导出失败: {e}";
                SaveFileGenTasks();
                _logService.Error("文件生成", $"导出失败: {e}", $"任务: {task.Name}");

                if (!_fileGenTimers.ContainsKey(task.Id))
                    DialogHelper.Error($"导出失败：\n{e}", "失败");
            }
        }
        catch (Exception ex)
        {
            task.LastRunTime = DateTime.Now;
            task.LastRunSuccess = false;
            task.LastError = ex.Message;
            SaveFileGenTasks();
            StatusText = $"[{DateTime.Now:HH:mm}] 异常: {ex.Message}";

            if (!_fileGenTimers.ContainsKey(task.Id))
                DialogHelper.Error($"执行异常：\n{ex.Message}", "异常");
        }
    }
    #endregion

    public void Dispose()
    {
        SyncAllToTask(); SaveContacts(); SaveSshConfigToFile(); SaveDbConfigs(); SaveFileGenTasks();
        foreach (var timer in _fileGenTimers.Values) { timer.IsEnabled = false; timer.Stop(); }
        _fileGenTimers.Clear();
        _sshService.Dispose(); _fileWatcher.Dispose(); _scheduler.Dispose();
    }
}
