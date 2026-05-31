namespace MailSender.Models;

public class Contact
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    public string DisplayText => $"{Name} <{Email}>";
}
