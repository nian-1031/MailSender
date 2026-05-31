using System.Windows.Threading;
using MailSender.Models;

namespace MailSender.Services;

public class SchedulerService : IDisposable
{
    private DispatcherTimer? _timer;
    private DateTime _nextRunTime;
    private ScheduleMode _currentMode;

    public event Action? OnTriggerSend;
    public DateTime NextRunTime => _nextRunTime;
    public bool IsRunning => _timer?.IsEnabled ?? false;

    public void Start(TaskConfig task)
    {
        Stop();
        _currentMode = task.ScheduleMode;

        if (task.ScheduleMode == ScheduleMode.Manual)
            return;

        switch (task.ScheduleMode)
        {
            case ScheduleMode.Daily:
                SetupDailyTimer(task.DailyTime);
                break;
            case ScheduleMode.Interval:
                SetupIntervalTimer(task.IntervalMinutes);
                break;
            case ScheduleMode.Weekly:
                SetupWeeklyTimer(task.WeeklyDay, task.DailyTime);
                break;
            case ScheduleMode.Monthly:
                SetupMonthlyTimer(task.MonthlyDayType, task.DailyTime);
                break;
        }
    }

    public void Stop()
    {
        if (_timer != null)
        {
            _timer.IsEnabled = false;
            _timer.Tick -= OnTimerTick;
            _timer = null;
        }
    }

    private void SetupDailyTimer(TimeSpan dailyTime)
    {
        var now = DateTime.Now;
        var target = now.Date + dailyTime;
        if (target <= now) target = target.AddDays(1);
        _nextRunTime = target;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _timer.Tick += (s, e) =>
        {
            if (DateTime.Now >= _nextRunTime)
            {
                OnTriggerSend?.Invoke();
                _nextRunTime = _nextRunTime.AddDays(1);
            }
        };
        _timer.IsEnabled = true;
    }

    private void SetupIntervalTimer(int intervalMinutes)
    {
        if (intervalMinutes <= 0) return;
        _nextRunTime = DateTime.Now.AddMinutes(intervalMinutes);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(intervalMinutes) };
        _timer.Tick += (s, e) =>
        {
            _nextRunTime = DateTime.Now.AddMinutes(intervalMinutes);
            OnTriggerSend?.Invoke();
        };
        _timer.IsEnabled = true;
    }

    private void SetupWeeklyTimer(DayOfWeek dayOfWeek, TimeSpan time)
    {
        var now = DateTime.Now;
        var target = now.Date + time;

        // 找到下一个目标星期几
        while (target.DayOfWeek != dayOfWeek || target <= now)
            target = target.AddDays(1);

        _nextRunTime = target;

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _timer.Tick += (s, e) =>
        {
            if (DateTime.Now >= _nextRunTime)
            {
                OnTriggerSend?.Invoke();
                // 计算下一周的同一天
                _nextRunTime = _nextRunTime.AddDays(7);
            }
        };
        _timer.IsEnabled = true;
    }

    private void SetupMonthlyTimer(MonthlyDay monthlyDay, TimeSpan time)
    {
        _nextRunTime = CalculateNextMonthlyRun(monthlyDay, time);

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _timer.Tick += (s, e) =>
        {
            if (DateTime.Now >= _nextRunTime)
            {
                OnTriggerSend?.Invoke();
                _nextRunTime = CalculateNextMonthlyRun(monthlyDay, time);
            }
        };
        _timer.IsEnabled = true;
    }

    private DateTime CalculateNextMonthlyRun(MonthlyDay monthlyDay, TimeSpan time)
    {
        var now = DateTime.Now;
        DateTime target;

        if (monthlyDay == MonthlyDay.First)
        {
            // 本月1号
            target = new DateTime(now.Year, now.Month, 1) + time;
            if (target <= now)
                target = target.AddMonths(1);
        }
        else
        {
            // 本月最后一天
            var lastDay = DateTime.DaysInMonth(now.Year, now.Month);
            target = new DateTime(now.Year, now.Month, lastDay) + time;
            if (target <= now)
            {
                var nextMonth = now.AddMonths(1);
                lastDay = DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month);
                target = new DateTime(nextMonth.Year, nextMonth.Month, lastDay) + time;
            }
        }

        return target;
    }

    private void OnTimerTick(object? sender, EventArgs e)
    {
        OnTriggerSend?.Invoke();
    }

    public void Dispose()
    {
        Stop();
    }
}
