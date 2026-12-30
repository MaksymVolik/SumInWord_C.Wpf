namespace SumInWord_C.Wpf.BusinessLogic
{
    /// <summary>
    /// Конвертує суму у текст англійською мовою, наприклад "One thousand euros 00 cents".
    /// </summary>
    public static class EnglishAmountConverter
    {
        private static readonly string[] _belowTwenty = [
            "zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten",
            "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen"
        ];
        private static readonly string[] _tens = [
            "", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"
        ];
        private static readonly string[] _scales = ["", " thousand", " million", " billion", " trillion"];

        public static string Convert(decimal amount, Currency currency)
        {
            amount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
            if (amount >= AmountConverter.MaxAmount) return "the number is too large";

            long integerPart = (long)Math.Truncate(amount);
            int cents = (int)((amount - integerPart) * 100);

            string words = IntegerToWords(integerPart);
            string unitName = currency == Currency.Eur
                ? (integerPart == 1 ? "euro" : "euros")
                : (integerPart == 1 ? "hryvnia" : "hryvnias");
            string centName = currency == Currency.Eur
                ? (cents == 1 ? "cent" : "cents")
                : (cents == 1 ? "kopiyka" : "kopiykas");

            return $"{char.ToUpperInvariant(words[0])}{words[1..]} {unitName} {cents:00} {centName}";
        }

        private static string IntegerToWords(long value)
        {
            if (value == 0) return _belowTwenty[0];

            var parts = new List<string>();
            for (int scale = 0; value > 0; scale++, value /= 1000)
            {
                int triplet = (int)(value % 1000);
                if (triplet > 0) parts.Insert(0, TripletToWords(triplet) + _scales[scale]);
            }
            return string.Join(" ", parts);
        }

        private static string TripletToWords(int value)
        {
            var parts = new List<string>();
            if (value >= 100) parts.Add($"{_belowTwenty[value / 100]} hundred");

            int rest = value % 100;
            if (rest >= 20)
            {
                parts.Add(rest % 10 == 0 ? _tens[rest / 10] : $"{_tens[rest / 10]}-{_belowTwenty[rest % 10]}");
            }
            else if (rest > 0)
            {
                parts.Add(_belowTwenty[rest]);
            }
            return string.Join(" ", parts);
        }
    }
}
