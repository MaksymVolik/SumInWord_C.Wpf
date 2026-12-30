using SumInWord_C.Wpf.BusinessLogic;
using SumInWord_C.Wpf.Interfaces;

namespace SumInWord_C.Wpf.Services
{
    public class AmountToWordsService : IAmountToWordsService
    {
        public string ConvertAmountToWords(decimal amount, Currency currency, ResultLanguage language)
        {
            return AmountConverter.ConvertAmountToWords(amount, currency, language);
        }
    }
}
