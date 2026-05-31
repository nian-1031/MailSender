using System.Windows;

namespace MailSender.Dialogs;

/// <summary>
/// 统一弹窗管理，替换所有 MessageBox 调用
/// </summary>
public static class DialogHelper
{
    private static Window? GetOwner()
    {
        return Application.Current.MainWindow;
    }

    public static void Info(string message, string title = "提示")
    {
        CustomDialog.ShowInfo(message, title, GetOwner());
    }

    public static void Success(string message, string title = "成功")
    {
        CustomDialog.ShowSuccess(message, title, GetOwner());
    }

    public static void Error(string message, string title = "错误")
    {
        CustomDialog.ShowError(message, title, GetOwner());
    }

    public static void Warning(string message, string title = "警告")
    {
        CustomDialog.ShowWarning(message, title, GetOwner());
    }

    public static bool Confirm(string message, string title = "确认")
    {
        return CustomDialog.ShowConfirm(message, title, GetOwner()) == MessageBoxResult.Yes;
    }
}
