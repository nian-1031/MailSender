using System.Windows;
using System.Windows.Input;
using MailSender.ViewModels;

namespace MailSender;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Closing += MainWindow_Closing;
        StateChanged += MainWindow_StateChanged;
    }

    private void MainWindow_StateChanged(object? sender, EventArgs e)
    {
        if (WindowState == WindowState.Maximized)
        {
            MainBorder.Margin = new Thickness(0);
            MainBorder.CornerRadius = new CornerRadius(0);
        }
        else
        {
            MainBorder.Margin = new Thickness(5);
            MainBorder.CornerRadius = new CornerRadius(10);
        }
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
            ToggleMaximize();
        else
            try { DragMove(); } catch { }
    }

    private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeButton_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void ToggleMaximize()
    {
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        // 锁定时只能最小化，不能关闭
        if (DataContext is MainViewModel vm && vm.IsGlobalLocked)
            WindowState = WindowState.Minimized;
        else
            Close();
    }

    private void LockMinimize_Click(object sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void DeleteTask_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement btn && btn.Tag is Models.TaskConfig task)
        {
            if (Dialogs.DialogHelper.Confirm($"确定要删除任务「{task.Name}」吗？\n\n此操作不可撤销。", "确认删除"))
            {
                if (DataContext is MainViewModel vm)
                    vm.DeleteTaskCommand.Execute(task);
            }
        }
    }

    private void PwdTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        if (maskText != null && pwdTextBox != null)
            maskText.Text = new string('●', pwdTextBox.Text.Length);
        if (sshPwdMask != null && sshPwdBox != null)
            sshPwdMask.Text = new string('●', sshPwdBox.Text.Length);
        if (dbPwdMask != null && dbPwdBox != null)
            dbPwdMask.Text = new string('●', dbPwdBox.Text.Length);
    }

    private void MaskLayer_Click(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.ShowPassword = true;
            pwdTextBox.Focus();
            pwdTextBox.CaretIndex = pwdTextBox.Text.Length;
        }
    }

    private void SshPwdMask_Click(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.ShowPassword = true;
            sshPwdBox.Focus();
            sshPwdBox.CaretIndex = sshPwdBox.Text.Length;
        }
    }

    private void DbPwdMask_Click(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.ShowPassword = true;
            dbPwdBox.Focus();
            dbPwdBox.CaretIndex = dbPwdBox.Text.Length;
        }
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
            viewModel.Dispose();
    }
}
