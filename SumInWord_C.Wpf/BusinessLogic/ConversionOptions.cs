namespace SumInWord_C.Wpf.BusinessLogic
{
    public enum Currency
    {
        Uah,
        Eur
    }

    /// <summary>Мова результату (написи у вікні завжди українською).</summary>
    public enum ResultLanguage
    {
        Ukrainian,
        English
    }

    public enum VatMode
    {
        WithVat,
        WithoutVat
    }

    /// <summary>Вибір користувача: валюта, мова результату та режим ПДВ.</summary>
    public record ConversionOptions(
        Currency Currency = Currency.Uah,
        ResultLanguage Language = ResultLanguage.Ukrainian,
        VatMode VatMode = VatMode.WithVat);
}
