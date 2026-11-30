using System.Globalization;

namespace LoanCalculatorMaui.Converters
{
    /// <summary>
    /// Maps a signed number to a theme colour: positive colour when it is zero or above, negative
    /// colour when below, and the default foreground when there is no number (null).
    /// </summary>
    /// <remarks>
    /// A converter rather than a DataTrigger because a trigger Setter carrying a DynamicResource left
    /// a hero figure rendering pale on pale. Keys are resolved at conversion time, so they follow the
    /// current theme; an unresolvable key falls back to the default foreground.
    /// </remarks>
    public class SignToThemeColorConverter : IValueConverter
    {
        public string PositiveKey { get; set; } = "LoanAppPositiveValueColor";
        public string NegativeKey { get; set; } = "LoanAppNegativeValueColor";

        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            var key = value switch
            {
                null => "LoanAppDefaultForegroundColor",
                double d => d < 0 ? NegativeKey : PositiveKey,
                _ => "LoanAppDefaultForegroundColor",
            };
            return Lookup(key) ?? Lookup("LoanAppDefaultForegroundColor") ?? Colors.Grey;
        }

        private static Color? Lookup(string key)
        {
            var resources = Application.Current?.Resources;
            return resources is not null && resources.TryGetValue(key, out var found) && found is Color c ? c : null;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
