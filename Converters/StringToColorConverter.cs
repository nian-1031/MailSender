using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace MailSender.Converters;

public class StringToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string colorStr && !string.IsNullOrEmpty(colorStr))
        {
            try
            {
                return (Color)ColorConverter.ConvertFromString(colorStr);
            }
            catch { }
        }
        return Colors.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Color color)
            return color.ToString();
        return "#A0A0B0";
    }
}
