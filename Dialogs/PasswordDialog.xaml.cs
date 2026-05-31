using System.Windows;
using System.Windows.Input;

namespace MailSender.Dialogs;

public partial class PasswordDialog : Window
{
    public bool IsVerified { get; private set; }
    private readonly string _correctPassword;

    public PasswordDialog(string correctPassword, string title = "安全验证")
    {
        InitializeComponent();
        _correctPassword = correctPassword;
        Title = title;
        passwordBox.Focus();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        DragMove();
    }

    private void Verify_Click(object sender, RoutedEventArgs e)
    {
        if (passwordBox.Text == _correctPassword)
        {
            IsVerified = true;
            Close();
        }
        else
        {
            errorText.Text = "密码错误，请重新输入";
            errorText.Visibility = Visibility.Visible;
            passwordBox.SelectAll();
            passwordBox.Focus();
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        IsVerified = false;
        Close();
    }

    /// <summary>
    /// 显示密码验证弹窗
    /// </summary>
    public static bool Verify(string correctPassword, string title = "安全验证")
    {
        var dialog = new PasswordDialog(correctPassword, title)
        {
            Owner = Application.Current.MainWindow
        };
        dialog.ShowDialog();
        return dialog.IsVerified;
    }
}
