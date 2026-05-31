using System.IO;
using System.Net;
using System.Net.Mail;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using MailSender.Models;

namespace MailSender.Services;

public class EmailService
{
    public async Task<(bool Success, string? Error)> TestConnectionAsync(EmailConfig config)
    {
        try
        {
            if (config.SmtpPort == 465)
            {
                return await TestWithImplicitSslAsync(config);
            }
            else
            {
                return await TestWithStartTlsAsync(config);
            }
        }
        catch (Exception ex)
        {
            return (false, GetFriendlyError(ex));
        }
    }

    public async Task<SendResult> SendAsync(EmailConfig config, List<string> attachments)
    {
        var result = new SendResult
        {
            Recipients = string.Join(", ", config.Recipients),
            Attachments = attachments.Select(Path.GetFileName).ToList()!
        };

        try
        {
            if (config.SmtpPort == 465)
            {
                await SendWithImplicitSslAsync(config, attachments);
            }
            else
            {
                await SendWithStartTlsAsync(config, attachments);
            }
            result.Success = true;
        }
        catch (Exception ex)
        {
            result.Success = false;
            result.ErrorMessage = GetFriendlyError(ex);
        }

        return result;
    }

    #region 隐式 SSL (端口 465) - 模拟 Python smtplib.SMTP_SSL

    private async Task<(bool Success, string? Error)> TestWithImplicitSslAsync(EmailConfig config)
    {
        var log = new StringBuilder();

        try
        {
            using var tcp = new TcpClient();
            await tcp.ConnectAsync(config.SmtpServer, config.SmtpPort);

            using var ssl = new SslStream(tcp.GetStream(), false,
                (sender, cert, chain, errors) => true);
            await ssl.AuthenticateAsClientAsync(config.SmtpServer);

            // 读取 220 欢迎
            var resp = await SmtpReadAsync(ssl);
            log.AppendLine($"[连接] {resp}");
            if (!resp.StartsWith("220"))
                return (false, log.ToString());

            // EHLO
            resp = await SmtpCommandAsync(ssl, "EHLO localhost");
            log.AppendLine($"[EHLO] {resp.Split('\n')[0]}");
            if (!resp.StartsWith("250"))
                return (false, log.ToString());

            // AUTH LOGIN
            resp = await SmtpCommandAsync(ssl, "AUTH LOGIN");
            log.AppendLine($"[AUTH] {resp}");
            if (!resp.StartsWith("334"))
                return (false, log.ToString());

            // 用户名 (Base64)
            resp = await SmtpCommandAsync(ssl, ToBase64(config.SenderEmail));
            log.AppendLine($"[用户] {resp}");
            if (!resp.StartsWith("334"))
                return (false, log.ToString());

            // 密码 (Base64)
            resp = await SmtpCommandAsync(ssl, ToBase64(config.SenderPassword));
            log.AppendLine($"[密码] {resp}");
            if (!resp.StartsWith("235"))
                return (false, log.ToString());

            // MAIL FROM
            resp = await SmtpCommandAsync(ssl, $"MAIL FROM:<{config.SenderEmail}>");
            log.AppendLine($"[发件] {resp}");
            if (!resp.StartsWith("250"))
                return (false, log.ToString());

            // QUIT
            await SmtpCommandAsync(ssl, "QUIT");
            return (true, null);
        }
        catch (Exception ex)
        {
            log.AppendLine($"[异常] {ex.Message}");
            return (false, log.ToString());
        }
    }

    private async Task SendWithImplicitSslAsync(EmailConfig config, List<string> attachments)
    {
        using var tcp = new TcpClient();
        await tcp.ConnectAsync(config.SmtpServer, config.SmtpPort);

        using var ssl = new SslStream(tcp.GetStream(), false,
            (sender, cert, chain, errors) => true);
        await ssl.AuthenticateAsClientAsync(config.SmtpServer);

        // 读取 220
        await SmtpReadAsync(ssl);

        // EHLO
        await SmtpCommandAsync(ssl, "EHLO localhost");

        // AUTH LOGIN
        await SmtpCommandAsync(ssl, "AUTH LOGIN");
        await SmtpCommandAsync(ssl, ToBase64(config.SenderEmail));
        await SmtpCommandAsync(ssl, ToBase64(config.SenderPassword));

        // MAIL FROM
        await SmtpCommandAsync(ssl, $"MAIL FROM:<{config.SenderEmail}>");

        // RCPT TO
        foreach (var recipient in config.Recipients)
        {
            await SmtpCommandAsync(ssl, $"RCPT TO:<{recipient}>");
        }

        // DATA
        await SmtpCommandAsync(ssl, "DATA");

        // 发送邮件内容
        var emailData = BuildEmailContent(config, attachments);
        await SmtpSendRawAsync(ssl, emailData);

        // 读取结果
        await SmtpReadAsync(ssl);

        // QUIT
        await SmtpCommandAsync(ssl, "QUIT");
    }

    #endregion

    #region STARTTLS (端口 587/25)

    private async Task<(bool Success, string? Error)> TestWithStartTlsAsync(EmailConfig config)
    {
        using var client = new SmtpClient(config.SmtpServer, config.SmtpPort)
        {
            Credentials = new NetworkCredential(config.SenderEmail, config.SenderPassword),
            EnableSsl = true,
            Timeout = 30000
        };

        var message = new MailMessage(config.SenderEmail, config.SenderEmail, "连接测试", "SMTP连接测试成功");
        await client.SendMailAsync(message);
        return (true, null);
    }

    private async Task SendWithStartTlsAsync(EmailConfig config, List<string> attachments)
    {
        using var message = new MailMessage();
        message.From = new MailAddress(config.SenderEmail);
        foreach (var recipient in config.Recipients)
            message.To.Add(recipient);
        message.Subject = config.Subject;
        message.Body = config.Body;

        foreach (var filePath in attachments)
        {
            if (File.Exists(filePath))
                message.Attachments.Add(new Attachment(filePath));
        }

        using var client = new SmtpClient(config.SmtpServer, config.SmtpPort)
        {
            Credentials = new NetworkCredential(config.SenderEmail, config.SenderPassword),
            EnableSsl = true,
            Timeout = 30000
        };

        await client.SendMailAsync(message);
    }

    #endregion

    #region SMTP 底层通信 (模拟 Python smtplib)

    /// <summary>
    /// 发送 SMTP 命令并读取响应
    /// </summary>
    private async Task<string> SmtpCommandAsync(SslStream ssl, string command)
    {
        var data = Encoding.ASCII.GetBytes(command + "\r\n");
        await ssl.WriteAsync(data);
        await ssl.FlushAsync();
        return await SmtpReadAsync(ssl);
    }

    /// <summary>
    /// 发送原始数据（不加 \r\n）
    /// </summary>
    private async Task SmtpSendRawAsync(SslStream ssl, string data)
    {
        var bytes = Encoding.ASCII.GetBytes(data);
        await ssl.WriteAsync(bytes);
        await ssl.FlushAsync();
    }

    /// <summary>
    /// 读取 SMTP 响应（支持多行）
    /// </summary>
    private async Task<string> SmtpReadAsync(SslStream ssl)
    {
        var sb = new StringBuilder();
        var buffer = new byte[1];
        var line = new StringBuilder();

        while (true)
        {
            int bytesRead = await ssl.ReadAsync(buffer, 0, 1);
            if (bytesRead == 0) break;

            char c = (char)buffer[0];
            line.Append(c);

            if (c == '\n')
            {
                var lineStr = line.ToString().TrimEnd('\r', '\n');
                sb.AppendLine(lineStr);

                // 响应格式: "250-xxx" 表示还有后续行，"250 xxx" 表示结束
                if (lineStr.Length >= 4 && lineStr[3] == ' ')
                    break;
                if (lineStr.Length == 3)
                    break;

                line.Clear();
            }
        }

        return sb.ToString().Trim();
    }

    /// <summary>
    /// 字符串转 Base64
    /// </summary>
    private string ToBase64(string input)
    {
        return Convert.ToBase64String(Encoding.ASCII.GetBytes(input));
    }

    #endregion

    #region 邮件内容构建

    private string BuildEmailContent(EmailConfig config, List<string> attachments)
    {
        var sb = new StringBuilder();
        var boundary = $"_=_Part_{DateTime.Now.Ticks}_=_";

        // RFC 822 头
        sb.Append($"From: {config.SenderEmail}\r\n");
        sb.Append($"To: {string.Join(", ", config.Recipients)}\r\n");
        sb.Append($"Subject: {EncodeSubject(config.Subject)}\r\n");
        sb.Append($"Date: {DateTime.Now:R}\r\n");
        sb.Append("MIME-Version: 1.0\r\n");

        if (attachments.Count > 0)
        {
            sb.Append($"Content-Type: multipart/mixed; boundary=\"{boundary}\"\r\n");
            sb.Append("\r\n");

            // 正文部分
            sb.Append($"--{boundary}\r\n");
            sb.Append("Content-Type: text/plain; charset=UTF-8\r\n");
            sb.Append("Content-Transfer-Encoding: base64\r\n");
            sb.Append("\r\n");
            sb.Append(WrapBase64(Convert.ToBase64String(Encoding.UTF8.GetBytes(config.Body))));
            sb.Append("\r\n");

            // 附件
            foreach (var filePath in attachments)
            {
                if (!File.Exists(filePath)) continue;

                var fileName = Path.GetFileName(filePath);
                var fileBytes = File.ReadAllBytes(filePath);
                var encodedName = Convert.ToBase64String(Encoding.UTF8.GetBytes(fileName));

                sb.Append($"--{boundary}\r\n");
                sb.Append($"Content-Type: application/octet-stream; name=\"=?UTF-8?B?{encodedName}?=\"\r\n");
                sb.Append("Content-Transfer-Encoding: base64\r\n");
                sb.Append($"Content-Disposition: attachment; filename=\"=?UTF-8?B?{encodedName}?=\"\r\n");
                sb.Append("\r\n");
                sb.Append(WrapBase64(Convert.ToBase64String(fileBytes)));
                sb.Append("\r\n");
            }

            sb.Append($"--{boundary}--\r\n");
        }
        else
        {
            sb.Append("Content-Type: text/plain; charset=UTF-8\r\n");
            sb.Append("Content-Transfer-Encoding: base64\r\n");
            sb.Append("\r\n");
            sb.Append(WrapBase64(Convert.ToBase64String(Encoding.UTF8.GetBytes(config.Body))));
            sb.Append("\r\n");
        }

        // 邮件结束标记
        sb.Append(".\r\n");

        return sb.ToString();
    }

    private string EncodeSubject(string subject)
    {
        if (string.IsNullOrEmpty(subject)) return "";
        // 如果全是 ASCII，直接返回
        if (subject.All(c => c < 128)) return subject;
        // 否则用 RFC 2047 Base64 编码
        var b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(subject));
        return $"=?UTF-8?B?{b64}?=";
    }

    private string WrapBase64(string base64)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < base64.Length; i += 76)
        {
            var len = Math.Min(76, base64.Length - i);
            sb.Append(base64, i, len);
            sb.Append("\r\n");
        }
        return sb.ToString();
    }

    #endregion

    #region 错误处理

    private string GetFriendlyError(Exception ex)
    {
        var msg = ex.Message;

        if (msg.Contains("535"))
            return "认证失败：请检查邮箱账号和授权码是否正确";
        if (msg.Contains("553"))
            return "发件人地址被拒绝：请检查邮箱账号格式";
        if (msg.Contains("530"))
            return "需要 SSL/TLS 加密连接";
        if (msg.Contains("Connection refused") || msg.Contains("无法连接"))
            return "无法连接到 SMTP 服务器，请检查服务器地址和端口";
        if (msg.Contains("timeout") || msg.Contains("超时"))
            return "连接超时，请检查网络或服务器设置";

        return msg;
    }

    #endregion
}
