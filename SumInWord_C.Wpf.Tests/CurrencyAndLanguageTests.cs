using SumInWord_C.Wpf.BusinessLogic;
using SumInWord_C.Wpf.Interfaces;
using SumInWord_C.Wpf.Services;
using SumInWord_C.Wpf.ViewModels;
using System.Globalization;

namespace SumInWord_C.Wpf.Tests
{
    [TestClass]
    public class CurrencyAndLanguageTests
    {
        private static string Words(string amount, Currency currency, ResultLanguage language) =>
            AmountConverter.ConvertAmountToWords(decimal.Parse(amount, CultureInfo.InvariantCulture), currency, language);

        [TestMethod]
        [DataRow("0", "Нуль євро 00 центів")]
        [DataRow("1", "Одне євро 00 центів")]
        [DataRow("2.02", "Два євро 02 центи")]
        [DataRow("5.05", "П'ять євро 05 центів")]
        [DataRow("11.11", "Одинадцять євро 11 центів")]
        [DataRow("21.01", "Двадцять одне євро 01 цент")]
        [DataRow("1000", "Одна тисяча євро 00 центів")]
        [DataRow("2002", "Дві тисячі два євро 00 центів")]
        [DataRow("1000001", "Один мільйон одне євро 00 центів")]
        public void Euro_Ukrainian(string amount, string expected) =>
            Assert.AreEqual(expected, Words(amount, Currency.Eur, ResultLanguage.Ukrainian));

        [TestMethod]
        [DataRow("0", "Zero euros 00 cents")]
        [DataRow("0.01", "Zero euros 01 cent")]
        [DataRow("1", "One euro 00 cents")]
        [DataRow("13.50", "Thirteen euros 50 cents")]
        [DataRow("21", "Twenty-one euros 00 cents")]
        [DataRow("40", "Forty euros 00 cents")]
        [DataRow("100", "One hundred euros 00 cents")]
        [DataRow("1234.56", "One thousand two hundred thirty-four euros 56 cents")]
        [DataRow("1000001", "One million one euros 00 cents")]
        [DataRow("9999999999999.99", "Nine trillion nine hundred ninety-nine billion nine hundred ninety-nine million nine hundred ninety-nine thousand nine hundred ninety-nine euros 99 cents")]
        [DataRow("10000000000000", "the number is too large")]
        public void Euro_English(string amount, string expected) =>
            Assert.AreEqual(expected, Words(amount, Currency.Eur, ResultLanguage.English));

        [TestMethod]
        [DataRow("1.01", "One hryvnia 01 kopiyka")]
        [DataRow("1000", "One thousand hryvnias 00 kopiykas")]
        public void Hryvnia_English(string amount, string expected) =>
            Assert.AreEqual(expected, Words(amount, Currency.Uah, ResultLanguage.English));

        [TestMethod]
        public void MoreThanTwoDecimals_RoundsWholeAmount()
        {
            Assert.AreEqual("Дві гривні 00 копійок", Words("1.999", Currency.Uah, ResultLanguage.Ukrainian));
            Assert.AreEqual("Two euros 00 cents", Words("1.999", Currency.Eur, ResultLanguage.English));
        }

        [TestMethod]
        [DataRow(Currency.Uah, ResultLanguage.Ukrainian, VatMode.WithVat,
            "Загальна вартість робіт (послуг) складає без ПДВ 1_000,00 грн. (N), ПДВ 20% 200,00 грн. (V), разом 1_200,00 грн. (T).")]
        [DataRow(Currency.Eur, ResultLanguage.Ukrainian, VatMode.WithoutVat,
            "Загальна вартість робіт (послуг) складає 1_000,00 євро (N), без ПДВ.")]
        [DataRow(Currency.Eur, ResultLanguage.English, VatMode.WithVat,
            "The total cost of works (services) is EUR 1,000.00 (N) excluding VAT, VAT 20% EUR 200.00 (V), total EUR 1,200.00 (T).")]
        [DataRow(Currency.Uah, ResultLanguage.English, VatMode.WithoutVat,
            "The total cost of works (services) is UAH 1,000.00 (N), without VAT.")]
        public void ResultText(Currency currency, ResultLanguage language, VatMode vatMode, string expected)
        {
            var culture = (CultureInfo)CultureInfo.GetCultureInfo("uk-UA").Clone();
            culture.NumberFormat.NumberGroupSeparator = "_";

            string actual = ResultTextBuilder.Build(new ConversionOptions(currency, language, vatMode),
                0.20m, culture, 1000m, 200m, 1200m, "N", "V", "T");

            Assert.AreEqual(expected, actual);
        }

        private class FakeClipboard : IClipboardService
        {
            public void SetText(string text) { }
        }

        private class FakeSettings(ConversionOptions options) : IConversionSettingsService
        {
            public ConversionOptions Options { get; private set; } = options;
            public ConversionOptions Load() => Options;
            public void Save(ConversionOptions options) => Options = options;
        }

        private static SumViewModel CreateViewModel(FakeSettings? settings = null) =>
            new(new FakeClipboard(), new NumberParserService(), new AmountToWordsService(), settings);

        [TestMethod]
        public void SwitchingAfterConversion_UpdatesShownResult()
        {
            var vm = CreateViewModel();
            vm.Sum1Text = "1000";
            vm.ConvertCommand.Execute(null);
            Assert.AreEqual("Одна тисяча гривень 00 копійок", vm.ConvertedText1);

            vm.Currency = Currency.Eur;
            vm.Language = ResultLanguage.English;

            Assert.AreEqual("One thousand two hundred euros 00 cents", vm.ConvertedText3);
            Assert.Contains("EUR 1,200.00", vm.ResultText);
        }

        [TestMethod]
        public void SwitchingBeforeConversion_DoesNotCreateResult()
        {
            var vm = CreateViewModel();
            vm.Sum1Text = "1000";
            vm.Currency = Currency.Eur;
            Assert.AreEqual(string.Empty, vm.ResultText);
        }

        [TestMethod]
        public void SwitchingAfterInputErased_KeepsConvertedAmount()
        {
            var vm = CreateViewModel();
            vm.Sum1Text = "1000";
            vm.ConvertCommand.Execute(null);
            vm.Sum1Text = "";
            vm.Currency = Currency.Eur;
            Assert.AreEqual("Одна тисяча євро 00 центів", vm.ConvertedText1);

            vm.ClearCommand.Execute(ClearMode.FullClear);
            vm.Currency = Currency.Uah;
            Assert.AreEqual(string.Empty, vm.ResultText);
        }

        [TestMethod]
        public void WithoutVat_UsesOnlyNetAmount_AndRestoresVatWhenSwitchedBack()
        {
            var vm = CreateViewModel();
            vm.Sum1Text = "1000";
            vm.VatMode = VatMode.WithoutVat;
            vm.ConvertCommand.Execute(null);

            Assert.IsFalse(vm.IsVatVisible);
            Assert.AreEqual(string.Empty, vm.ConvertedText2);
            Assert.AreEqual(string.Empty, vm.ConvertedText3);
            Assert.DoesNotContain("20%", vm.ResultText);

            vm.VatMode = VatMode.WithVat;
            Assert.IsTrue(vm.IsVatVisible);
            Assert.AreEqual("Двісті гривень 00 копійок", vm.ConvertedText2);
        }

        [TestMethod]
        public void WithoutVat_ErrorInHiddenField_DoesNotBlockConversion()
        {
            var vm = CreateViewModel();
            vm.Sum1Text = "1000";
            vm.Sum2Text = "abc";
            vm.VatMode = VatMode.WithoutVat;
            vm.ConvertCommand.Execute(null);
            Assert.AreEqual("Одна тисяча гривень 00 копійок", vm.ConvertedText1);
        }

        [TestMethod]
        public void Options_AreLoadedAndSaved()
        {
            var settings = new FakeSettings(new ConversionOptions(Currency.Eur, ResultLanguage.English, VatMode.WithoutVat));
            var vm = CreateViewModel(settings);
            Assert.AreEqual(Currency.Eur, vm.Currency);
            Assert.AreEqual(ResultLanguage.English, vm.Language);
            Assert.AreEqual(VatMode.WithoutVat, vm.VatMode);

            vm.Currency = Currency.Uah;
            Assert.AreEqual(new ConversionOptions(Currency.Uah, ResultLanguage.English, VatMode.WithoutVat), settings.Options);
        }
    }
}
