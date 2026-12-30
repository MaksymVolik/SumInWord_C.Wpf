using SumInWord_C.Wpf.BusinessLogic;
using SumInWord_C.Wpf.Interfaces;
using SumInWord_C.Wpf.Properties;

namespace SumInWord_C.Wpf.Services
{
    public class ConversionSettingsService : IConversionSettingsService
    {
        public ConversionOptions Load()
        {
            var settings = Settings.Default;
            return new ConversionOptions(
                Parse(settings.SelectedCurrency, Currency.Uah),
                Parse(settings.SelectedLanguage, ResultLanguage.Ukrainian),
                Parse(settings.SelectedVatMode, VatMode.WithVat));
        }

        public void Save(ConversionOptions options)
        {
            var settings = Settings.Default;
            settings.SelectedCurrency = options.Currency.ToString();
            settings.SelectedLanguage = options.Language.ToString();
            settings.SelectedVatMode = options.VatMode.ToString();
            settings.Save();
        }

        // Невідоме значення у файлі налаштувань замінюємо стандартним
        private static T Parse<T>(string? value, T fallback) where T : struct, Enum =>
            Enum.TryParse<T>(value, out var parsed) && Enum.IsDefined(parsed) ? parsed : fallback;
    }
}
