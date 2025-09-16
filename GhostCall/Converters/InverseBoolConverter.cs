using System.Globalization;

namespace GhostCall.Converters
{
    /// <summary>
    /// A simple value converter that inverts a boolean value.
    /// True becomes False, and False becomes True.
    /// </summary>
    public class InverseBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool booleanValue)
            {
                return !booleanValue;
            }
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            // ConvertBack is not needed for one-way bindings
            throw new NotImplementedException();
        }
    }
}
