using SumInWord_C.Wpf.BusinessLogic;

namespace SumInWord_C.Wpf.Interfaces
{
    public interface IAmountToWordsService
    {
        string ConvertAmountToWords(decimal amount, Currency currency, ResultLanguage language);
    }
}
