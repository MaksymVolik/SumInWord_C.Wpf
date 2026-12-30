using System.Globalization;

namespace SumInWord_C.Wpf.BusinessLogic
{
    /// <summary>Складає підсумкове речення для поля "Результат".</summary>
    public static class ResultTextBuilder
    {
        private static readonly CultureInfo _english = CultureInfo.GetCultureInfo("en-US");

        /// <param name="culture">Формат чисел для українського тексту; англійський завжди має формат en-US.</param>
        public static string Build(
            ConversionOptions options, decimal vatRate, CultureInfo culture,
            decimal net, decimal vat, decimal total,
            string netWords, string vatWords, string totalWords)
        {
            string Money(decimal amount) => FormatMoney(amount, options, culture);
            string rate = $"{(vatRate * 100).ToString("0", CultureInfo.InvariantCulture)}%";

            return (options.Language, options.VatMode) switch
            {
                (ResultLanguage.English, VatMode.WithoutVat) =>
                    $"The total cost of works (services) is {Money(net)} ({netWords}), without VAT.",
                (ResultLanguage.English, _) =>
                    $"The total cost of works (services) is {Money(net)} ({netWords}) excluding VAT, " +
                    $"VAT {rate} {Money(vat)} ({vatWords}), total {Money(total)} ({totalWords}).",
                (_, VatMode.WithoutVat) =>
                    $"Загальна вартість робіт (послуг) складає {Money(net)} ({netWords}), без ПДВ.",
                _ =>
                    $"Загальна вартість робіт (послуг) складає без ПДВ {Money(net)} ({netWords}), " +
                    $"ПДВ {rate} {Money(vat)} ({vatWords}), разом {Money(total)} ({totalWords})."
            };
        }

        private static string FormatMoney(decimal amount, ConversionOptions options, CultureInfo culture)
        {
            bool isEuro = options.Currency == Currency.Eur;
            return options.Language == ResultLanguage.English
                ? $"{(isEuro ? "EUR" : "UAH")} {amount.ToString("#,##0.00", _english)}"
                : $"{amount.ToString("#,##0.00", culture)} {(isEuro ? "євро" : "грн.")}";
        }
    }
}
