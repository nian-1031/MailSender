using System.Windows;
using System.Windows.Input;

namespace MailSender.Dialogs;

public partial class CustomDialog : Window
{
    public MessageBoxResult Result { get; private set; } = MessageBoxResult.None;

    private CustomDialog()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 显示信息弹窗
    /// </summary>
    public static void ShowInfo(string message, string title = "提示", Window? owner = null)
    {
        var dialog = new CustomDialog
        {
            Title = title,
            Owner = owner ?? Application.Current.MainWindow
        };
        dialog.iconText.Text = "💡";
        dialog.titleText.Text = title;
        dialog.messageText.Text = message;
        dialog.btnCancel.Visibility = Visibility.Collapsed;
        dialog.btnOk.Visibility = Visibility.Visible;
        dialog.btnYes.Visibility = Visibility.Collapsed;
        dialog.btnNo.Visibility = Visibility.Collapsed;
        dialog.ShowDialog();
    }

    /// <summary>
    /// 显示成功弹窗
    /// </summary>
    public static void ShowSuccess(string message, string title = "成功", Window? owner = null)
    {
        var dialog = new CustomDialog
        {
            Title = title,
            Owner = owner ?? Application.Current.MainWindow
        };
        dialog.iconText.Text = "✅";
        dialog.titleText.Text = title;
        dialog.messageText.Text = message;
        dialog.btnCancel.Visibility = Visibility.Collapsed;
        dialog.btnOk.Visibility = Visibility.Visible;
        dialog.btnYes.Visibility = Visibility.Collapsed;
        dialog.btnNo.Visibility = Visibility.Collapsed;
        dialog.ShowDialog();
    }

    /// <summary>
    /// 显示错误弹窗
    /// </summary>
    public static void ShowError(string message, string title = "错误", Window? owner = null)
    {
        var dialog = new CustomDialog
        {
            Title = title,
            Owner = owner ?? Application.Current.MainWindow
        };
        dialog.iconText.Text = "❌";
        dialog.titleText.Text = title;
        dialog.messageText.Text = message;
        dialog.btnCancel.Visibility = Visibility.Collapsed;
        dialog.btnOk.Visibility = Visibility.Visible;
        dialog.btnYes.Visibility = Visibility.Collapsed;
        dialog.btnNo.Visibility = Visibility.Collapsed;
        dialog.ShowDialog();
    }

    /// <summary>
    /// 显示警告弹窗
    /// </summary>
    public static void ShowWarning(string message, string title = "警告", Window? owner = null)
    {
        var dialog = new CustomDialog
        {
            Title = title,
            Owner = owner ?? Application.Current.MainWindow
        };
        dialog.iconText.Text = "⚠️";
        dialog.titleText.Text = title;
        dialog.messageText.Text = message;
        dialog.btnCancel.Visibility = Visibility.Collapsed;
        dialog.btnOk.Visibility = Visibility.Visible;
        dialog.btnYes.Visibility = Visibility.Collapsed;
        dialog.btnNo.Visibility = Visibility.Collapsed;
        dialog.ShowDialog();
    }

    /// <summary>
    /// 显示确认弹窗（是/否）
    /// </summary>
    public static MessageBoxResult ShowConfirm(string message, string title = "确认", Window? owner = null)
    {
        var dialog = new CustomDialog
        {
            Title = title,
            Owner = owner ?? Application.Current.MainWindow
        };
        dialog.iconText.Text = "❓";
        dialog.titleText.Text = title;
        dialog.messageText.Text = message;
        dialog.btnCancel.Visibility = Visibility.Collapsed;
        dialog.btnOk.Visibility = Visibility.Collapsed;
        dialog.btnYes.Visibility = Visibility.Visible;
        dialog.btnNo.Visibility = Visibility.Visible;
        dialog.ShowDialog();
        return dialog.Result;
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        DragMove();
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.OK;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.Cancel;
        Close();
    }

    private void Yes_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.Yes;
        Close();
    }

    private void No_Click(object sender, RoutedEventArgs e)
    {
        Result = MessageBoxResult.No;
        Close();
    }
}
