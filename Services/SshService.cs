using Renci.SshNet;
using MailSender.Models;

namespace MailSender.Services;

/// <summary>
/// SSH 连接和隧道转发服务
/// </summary>
public class SshService : IDisposable
{
    private SshClient? _sshClient;
    private readonly List<ForwardedPortLocal> _forwardedPorts = new();
    private bool _isConnected;

    public bool IsConnected => _isConnected;
    public event Action<bool>? ConnectionStatusChanged;
    public event Action<string>? StatusMessage;

    /// <summary>
    /// 连接 SSH 服务器并建立所有隧道
    /// </summary>
    public async Task<(bool Success, string? Error)> ConnectAsync(SshConfig config)
    {
        try
        {
            StatusMessage?.Invoke($"正在连接 {config.Host}:{config.Port}...");
            Disconnect();

            // 先测试 TCP 连接
            StatusMessage?.Invoke("测试 TCP 连接...");
            using (var tcp = new System.Net.Sockets.TcpClient())
            {
                var connectTask = tcp.ConnectAsync(config.Host, config.Port);
                if (await Task.WhenAny(connectTask, Task.Delay(10000)) != connectTask)
                    return (false, $"TCP 连接超时（10秒）\n\n无法连接到 {config.Host}:{config.Port}\n请检查：\n• IP 和端口是否正确\n• 防火墙是否放行\n• 服务器是否在线");

                if (!tcp.Connected)
                    return (false, $"TCP 连接失败\n\n无法连接到 {config.Host}:{config.Port}");
            }

            StatusMessage?.Invoke("TCP 连接成功，正在进行 SSH 握手...");

            var authMethod = new PasswordAuthenticationMethod(config.Username, config.Password);
            var connectionInfo = new ConnectionInfo(config.Host, config.Port, config.Username, authMethod)
            {
                Timeout = TimeSpan.FromSeconds(30)
            };

            _sshClient = new SshClient(connectionInfo);
            _sshClient.KeepAliveInterval = TimeSpan.FromSeconds(30); // 每30秒发心跳包
            await Task.Run(() => _sshClient.Connect());

            if (!_sshClient.IsConnected)
                return (false, "SSH 握手失败");

            StatusMessage?.Invoke("SSH 已连接，正在建立隧道...");

            foreach (var tunnel in config.Tunnels.Where(t => t.IsEnabled))
            {
                if (string.IsNullOrWhiteSpace(tunnel.RemoteHost))
                {
                    StatusMessage?.Invoke($"跳过隧道「{tunnel.Name}」：远程地址为空");
                    continue;
                }

                try
                {
                    var port = new ForwardedPortLocal(
                        "127.0.0.1", (uint)tunnel.LocalPort,
                        tunnel.RemoteHost, (uint)tunnel.RemotePort);
                    _sshClient.AddForwardedPort(port);
                    port.Start();
                    _forwardedPorts.Add(port);
                    StatusMessage?.Invoke($"隧道已建立: 127.0.0.1:{tunnel.LocalPort} → {tunnel.RemoteHost}:{tunnel.RemotePort}");
                }
                catch (Exception ex)
                {
                    StatusMessage?.Invoke($"隧道「{tunnel.Name}」建立失败: {ex.Message}");
                }
            }

            _isConnected = true;
            ConnectionStatusChanged?.Invoke(true);
            StatusMessage?.Invoke($"已建立 {_forwardedPorts.Count} 条隧道");

            return (true, null);
        }
        catch (Exception ex)
        {
            Disconnect();
            var error = ex.Message;
            if (error.Contains("timeout") || error.Contains("establish within"))
                error = $"连接超时（30秒）\n\n可能原因：\n• 服务器地址或端口不正确\n• 防火墙阻止了连接\n• 服务器未开启 SSH 服务\n• 网络不通";
            else if (error.Contains("denied") || error.Contains("Authentication"))
                error = "认证失败：用户名或密码错误";
            else if (error.Contains("refused"))
                error = "连接被拒绝：服务器未监听该端口";
            return (false, error);
        }
    }

    public void Disconnect()
    {
        try
        {
            foreach (var port in _forwardedPorts) { port.Stop(); port.Dispose(); }
            _forwardedPorts.Clear();
            _sshClient?.Disconnect();
            _sshClient?.Dispose();
            _sshClient = null;
        }
        catch { }

        if (_isConnected)
        {
            _isConnected = false;
            ConnectionStatusChanged?.Invoke(false);
            StatusMessage?.Invoke("SSH 连接已断开");
        }
    }

    public void Dispose()
    {
        Disconnect();
    }
}
