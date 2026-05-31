using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;

namespace MailSender.Behaviors;

public static class SmoothScrollBehavior
{
    public static readonly DependencyProperty EnableProperty =
        DependencyProperty.RegisterAttached("Enable", typeof(bool), typeof(SmoothScrollBehavior),
            new PropertyMetadata(false, OnEnableChanged));

    public static bool GetEnable(DependencyObject obj) => (bool)obj.GetValue(EnableProperty);
    public static void SetEnable(DependencyObject obj, bool value) => obj.SetValue(EnableProperty, value);

    private static readonly DependencyProperty CurrentVerticalOffsetProperty =
        DependencyProperty.RegisterAttached("CurrentVerticalOffset", typeof(double), typeof(SmoothScrollBehavior),
            new PropertyMetadata(0.0, OnCurrentVerticalOffsetChanged));

    private static double GetTargetOffset(DependencyObject obj) => (double)obj.GetValue(CurrentVerticalOffsetProperty);
    private static void SetTargetOffset(DependencyObject obj, double value) => obj.SetValue(CurrentVerticalOffsetProperty, value);

    private static void OnEnableChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ScrollViewer scrollViewer)
        {
            if ((bool)e.NewValue)
            {
                scrollViewer.PreviewMouseWheel += ScrollViewer_PreviewMouseWheel;
                scrollViewer.Loaded += ScrollViewer_Loaded;
            }
            else
            {
                scrollViewer.PreviewMouseWheel -= ScrollViewer_PreviewMouseWheel;
                scrollViewer.Loaded -= ScrollViewer_Loaded;
            }
        }
    }

    private static void ScrollViewer_Loaded(object sender, RoutedEventArgs e)
    {
        if (sender is ScrollViewer scrollViewer)
        {
            scrollViewer.CanContentScroll = false;
        }
    }

    private static void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (sender is ScrollViewer scrollViewer)
        {
            e.Handled = true;

            double target = scrollViewer.VerticalOffset - e.Delta;
            target = Math.Max(0, Math.Min(target, scrollViewer.ScrollableHeight));

            var animation = new DoubleAnimation
            {
                To = target,
                Duration = TimeSpan.FromMilliseconds(350),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };

            scrollViewer.BeginAnimation(CurrentVerticalOffsetProperty, animation);
        }
    }

    private static void OnCurrentVerticalOffsetChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is ScrollViewer scrollViewer)
        {
            scrollViewer.ScrollToVerticalOffset((double)e.NewValue);
        }
    }
}
