# MailSender Pro

专业的 Windows 邮件自动发送与文件生成工具，基于 C# WPF 开发。

## 功能概览

### 📧 邮件管理
- **多任务管理**：创建多个独立的邮件发送任务，每个任务可配置不同的收件人、文件、定时
- **联系人管理**：配置固定联系人（姓名+邮箱），支持单选和多选收件人
- **SMTP 配置**：支持 QQ邮箱、163邮箱、Gmail、Outlook 等主流邮箱
- **附件管理**：从指定目录自动选取文件，支持文件类型过滤（.pdf, .docx, .xlsx 等）
- **发送后处理**：自动移动已发送文件到「已发送」子目录

### 📊 文件生成
- **多数据库支持**：MySQL、Oracle、PostgreSQL、GoldenDB
- **SQL 查询**：自定义 SQL 语句，支持复杂查询
- **多格式导出**：CSV、XLSX、TXT
- **多任务配置**：每个任务独立的数据库连接、SQL、输出目录、文件名
- **定时执行**：每日、间隔、每周、每月定时自动执行

### 🌐 远程连接
- **SSH 隧道转发**：通过跳板机建立多条隧道，转发内网端口到本地
- **多隧道支持**：可配置多条隧道，每条独立的远程地址和本地端口
- **安全验证**：全局锁定屏幕，密码解锁后才能操作
- **心跳保活**：自动发送心跳包防止连接超时断开

### ⏰ 定时调度
- **手动执行**：手动点击发送
- **每日定时**：每天指定时间执行
- **间隔轮询**：每隔 N 分钟执行
- **每周定时**：每周指定星期几执行
- **每月定时**：每月 1 号或最后一天执行

### 📋 日志系统
- **实时日志**：邮件发送、文件生成、系统操作的完整日志
- **文件存储**：日志自动保存为本地文件，按日期命名
- **时间筛选**：支持按日期范围筛选日志
- **导出功能**：日志可导出为 TXT 文件
- **自定义路径**：可设置日志文件存储路径

### 🔒 安全功能
- **全局锁定**：启动时自动锁定，需密码解锁
- **密码隐藏**：所有密码字段默认显示掩码，点击小眼睛切换
- **配置持久化**：所有配置自动保存，重启后恢复

## 技术栈

- **框架**：.NET 8 + WPF (MVVM)
- **邮件**：System.Net.Mail + 自定义 SMTP (端口 465 隐式 SSL)
- **SSH**：SSH.NET
- **数据库**：MySql.Data、Oracle.ManagedDataAccess、Npgsql
- **Excel 导出**：ClosedXML
- **打包**：dotnet publish (单文件自包含)

## 项目结构

```
MailSender/
├── App.xaml / App.xaml.cs              # 应用入口
├── MainWindow.xaml / MainWindow.xaml.cs # 主窗口 UI 和事件处理
├── Models/
│   ├── Contact.cs                      # 联系人模型
│   ├── ContactSelection.cs             # 带选中状态的联系人
│   ├── EmailConfig.cs                  # 邮箱配置模型
│   ├── FileItem.cs                     # 文件列表项
│   ├── SshConfig.cs                    # SSH/数据库/文件生成模型
│   └── SendResult.cs                   # 发送结果
├── ViewModels/
│   ├── MainViewModel.cs                # 主 ViewModel（核心业务逻辑）
│   ├── ViewModelBase.cs                # INotifyPropertyChanged 基类
│   ├── RelayCommand.cs                 # ICommand 实现
│   ├── RelayCommandT.cs                # 泛型 ICommand
│   ├── AsyncRelayCommand.cs            # 异步命令
│   └── AsyncRelayCommandT.cs           # 泛型异步命令
├── Services/
│   ├── ConfigService.cs                # 配置持久化
│   ├── DataService.cs                  # 统一数据服务
│   ├── DatabaseService.cs              # 数据库查询和导出
│   ├── EmailService.cs                 # SMTP 邮件发送
│   ├── FileWatcherService.cs           # 文件目录监控
│   ├── LogService.cs                   # 日志服务
│   ├── SchedulerService.cs             # 定时调度
│   └── SshService.cs                   # SSH 连接和隧道
├── Converters/
│   ├── BooleanToVisibilityConverter.cs
│   ├── InverseBooleanConverter.cs
│   ├── StatusToColorConverter.cs
│   └── StringToColorConverter.cs
├── Dialogs/
│   ├── CustomDialog.xaml/.cs           # 自定义暗色弹窗
│   ├── DialogHelper.cs                 # 弹窗帮助类
│   └── PasswordDialog.xaml/.cs         # 密码验证弹窗
├── Behaviors/
│   └── SmoothScrollBehavior.cs         # 平滑滚动行为
└── Resources/
    └── Styles.xaml                     # 全局暗色主题样式
```

## 构建与运行

### 环境要求
- .NET 8 SDK
- Windows 10/11

### 开发运行
```bash
cd MailSender
dotnet run
```

### 发布为独立 exe
```bash
dotnet publish -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -c Release
```

输出文件：`bin/Release/net8.0-windows/win-x64/publish/MailSender.exe`

## 使用说明

### 1. 启动应用
- 双击 `MailSender.exe` 启动
- 默认密码 `admin123` 解锁

### 2. 配置邮箱
- 进入「邮箱配置」页面
- 填写 SMTP 服务器、端口、账号、授权码
- 点击「测试连接」验证

### 3. 管理联系人
- 进入「联系人」页面添加联系人
- 进入「收件人」页面选择收件人

### 4. 配置任务
- 左侧任务列表创建新任务
- 配置监控目录、文件过滤、定时模式
- 点击「保存任务配置」

### 5. 文件生成
- 进入「文件生成」页面
- 添加数据库连接（MySQL/Oracle/PostgreSQL/GoldenDB）
- 编写 SQL 查询
- 选择输出格式和目录
- 创建任务并保存

### 6. 远程连接
- 进入「远程连接」页面
- 配置跳板机信息
- 添加隧道转发规则
- 点击连接按钮

## 配置文件位置

```
%AppData%/MailSenderPro/
├── contacts.json      # 联系人
├── tasks.json         # 邮件任务
├── ssh.json           # SSH 配置
├── databases.json     # 数据库连接
├── filegen.json       # 文件生成任务
└── Logs/
    └── 20260531.log   # 日志文件
```

## 许可证

MIT License
