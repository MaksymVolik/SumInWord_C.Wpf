using System.Globalization;
using System.Windows.Data;

namespace SumInWord_C.Wpf.Converters
{
    /// <summary>Прив'язує RadioButton.IsChecked до значення enum, заданого в ConverterParameter.</summary>
    public class EnumToBooleanConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            Equals(value, parameter);

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is true ? parameter : Binding.DoNothing;
    }
}
