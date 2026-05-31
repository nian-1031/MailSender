using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace MailSender.Converters;

/// <summary>
/// 统计 ObservableCollection&lt;ContactSelection&gt; 中 IsSelected=true 的数量
/// </summary>
public class SelectedCountConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is ICollection collection)
        {
            int count = 0;
            foreach (var item in collection)
            {
                var prop = item.GetType().GetProperty("IsSelected");
                if (prop != null && prop.GetValue(item) is bool selected && selected)
                    count++;
            }
            return count;
        }
        return 0;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
