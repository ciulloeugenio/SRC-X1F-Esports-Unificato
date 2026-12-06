using System.Globalization;
using System.Windows.Data;

namespace PedalCalibrator3Axis.Services;

public sealed class LocalizedTextConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => L.T(values[0]?.ToString() ?? "");
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
