using SumInWord_C.Wpf.BusinessLogic;

namespace SumInWord_C.Wpf.Interfaces
{
    /// <summary>Зберігає вибір валюти, мови та ПДВ між запусками.</summary>
    public interface IConversionSettingsService
    {
        ConversionOptions Load();
        void Save(ConversionOptions options);
    }
}
