using System.ComponentModel;

namespace MailSender.Models;

/// <summary>
/// 带选中状态的联系人，用于收件人选择器
/// </summary>
public class ContactSelection : INotifyPropertyChanged
{
    private bool _isSelected;

    public Contact Contact { get; set; } = new();
    public string Name => Contact.Name;
    public string Email => Contact.Email;
    public string DisplayText => Contact.DisplayText;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected != value)
            {
                _isSelected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsSelected)));
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
