using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SumInWord_C.Wpf.BusinessLogic;
using SumInWord_C.Wpf.Interfaces;
using SumInWord_C.Wpf.Services;
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;

namespace SumInWord_C.Wpf.ViewModels
{
    public enum ClearMode
    {
        FullClear,    // Очистити все (Виклик з кнопки UI)
        InputOnly     // Очистити лише поля введення та їх залежності (Виклик з OnSumXChanged)
    }
    public partial class SumViewModel(IClipboardService clipboardService, INumberParserService numberParserService, IAmountToWordsService amountToWordsService, IConversionSettingsService? conversionSettingsService = null) : ObservableObject, INotifyDataErrorInfo
    {
        private const decimal VatRate = 0.20m;

        private readonly CultureInfo _culture = CultureInfo.CurrentCulture;

        private readonly INumberParserService _numberParserService = numberParserService ?? throw new ArgumentNullException(nameof(numberParserService));
        private readonly IClipboardService _clipboardService = clipboardService ?? throw new ArgumentNullException(nameof(clipboardService));
        private readonly IAmountToWordsService _amountToWordsService = amountToWordsService ?? throw new ArgumentNullException(nameof(amountToWordsService));

        private readonly IConversionSettingsService? _conversionSettingsService = conversionSettingsService;

        // Валюта, мова результату та режим ПДВ
        private ConversionOptions _options = conversionSettingsService?.Load() ?? new ConversionOptions();

        // Суми, для яких зараз показано результат (null, якщо результату немає).
        // Потрібні, щоб після перемикання оновити саме показаний результат.
        private (decimal Net, decimal Vat, decimal Total)? _converted;

        // Числові поля для розрахунків
        private decimal _sum1;
        private decimal _sum2;
        private decimal _sum3;

        // Прапорець для блокування рекурсивного виклику
        private bool _isRecalculating = false;

        // Властивості, прив'язані до UI
        [ObservableProperty]
        private string _sum1Text = string.Empty;

        [ObservableProperty]
        private string _sum2Text = string.Empty;

        [ObservableProperty]
        private string _sum3Text = string.Empty;

        [ObservableProperty]
        private string resultText = string.Empty;

        [ObservableProperty]
        private string convertedText1 = string.Empty;

        [ObservableProperty]
        private string convertedText2 = string.Empty;

        [ObservableProperty]
        private string convertedText3 = string.Empty;
        
        public Currency Currency
        {
            get => _options.Currency;
            set => ChangeOptions(_options with { Currency = value });
        }

        public ResultLanguage Language
        {
            get => _options.Language;
            set => ChangeOptions(_options with { Language = value });
        }

        public VatMode VatMode
        {
            get => _options.VatMode;
            set => ChangeOptions(_options with { VatMode = value });
        }

        public bool IsVatVisible => VatMode == VatMode.WithVat;
        public string Sum1Placeholder => IsVatVisible ? "Сума без ПДВ" : "Сума";
        public string ConvertedText1Placeholder => IsVatVisible ? "Сума без ПДВ словами" : "Сума словами";

        private void ChangeOptions(ConversionOptions options)
        {
            if (options == _options) return;
            _options = options;

            OnPropertyChanged(nameof(Currency));
            OnPropertyChanged(nameof(Language));
            OnPropertyChanged(nameof(VatMode));
            OnPropertyChanged(nameof(IsVatVisible));
            OnPropertyChanged(nameof(Sum1Placeholder));
            OnPropertyChanged(nameof(ConvertedText1Placeholder));

            ShowResult();
            _conversionSettingsService?.Save(options);
        }

        private readonly Dictionary<string, List<string>> _errors = [];
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;
        public bool HasErrors => _errors.Count > 0;

        public IEnumerable GetErrors(string? propertyName)
        {
            if (string.IsNullOrEmpty(propertyName)) return Array.Empty<string>();
            return _errors.TryGetValue(propertyName, out var list) ? list : Array.Empty<string>();
        }

        // Для сумісності з XAML-дизайнером
        public SumViewModel() : this(new ClipboardService(), new NumberParserService(), new AmountToWordsService()) { }

        partial void OnSum1TextChanged(string value)
        {
            if (HandleEmptyInput(value)) return;

            if (_isRecalculating) return;
            _isRecalculating = true;
            try
            {
                _errors.Remove(nameof(Sum1Text));
                if (_numberParserService.TryParse(value, out decimal parsedSum, out string? error))
                {
                    _sum1 = parsedSum;
                    _sum2 = Math.Round(_sum1 * VatRate, 2);
                    _sum3 = _sum1 + _sum2;

                    string formattedValue = _sum1.ToString("N2", _culture);
                    if (value != formattedValue)
                    {
                        Sum1Text = formattedValue;
                    }

                    Sum2Text = _sum2.ToString("N2", _culture);
                    Sum3Text = _sum3.ToString("N2", _culture);
                }
                else
                {
                    _errors[nameof(Sum1Text)] = [error ?? "Некоректний числовий формат."];
                }
                ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Sum1Text)));
            }
            finally
            {
                _isRecalculating = false;
            }
        }

        partial void OnSum2TextChanged(string value)
        {
            if (HandleEmptyInput(value)) return;

            if (_isRecalculating) return;
            _isRecalculating = true;
            try
            {
                _errors.Remove(nameof(Sum2Text));
                if (_numberParserService.TryParse(value, out decimal parsedSum, out string? error))
                {
                    _sum2 = parsedSum;
                    _sum3 = _sum1 + _sum2;

                    string formattedValue = parsedSum.ToString("N2", _culture);
                    if (Sum2Text != formattedValue)
                    {
                        Sum2Text = formattedValue;
                    }

                    Sum3Text = _sum3.ToString("N2", _culture);
                }
                else
                {
                    _errors[nameof(Sum2Text)] = [error ?? "Некоректний числовий формат."];
                }
                ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Sum2Text)));
            }
            finally
            {
                _isRecalculating = false;
            }
        }

        partial void OnSum3TextChanged(string value)
        {
            if (HandleEmptyInput(value)) return;

            if (_isRecalculating) return;
            _isRecalculating = true;
            try
            {
                _errors.Remove(nameof(Sum3Text));
                if (_numberParserService.TryParse(value, out decimal parsedSum, out string? error))
                {
                    _sum3 = parsedSum;
                    _sum1 = Math.Round(_sum3 / (1 + VatRate), 2);
                    _sum2 = _sum3 - _sum1;

                    string formattedValue = parsedSum.ToString("N2", _culture);
                    if (Sum3Text != formattedValue)
                    {
                        Sum3Text = formattedValue;
                    }

                    Sum1Text = _sum1.ToString("N2", _culture);
                    Sum2Text = _sum2.ToString("N2", _culture);
                }
                else
                {
                    _errors[nameof(Sum3Text)] = [error ?? "Некоректний числовий формат."];
                }
                ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Sum3Text)));
            }
            finally
            {
                _isRecalculating = false;
            }
        }

        [RelayCommand]
        private void Convert()
        {
            // Без ПДВ поля 2 і 3 приховані, тому їхні помилки не враховуємо
            if (IsVatVisible ? HasErrors : _errors.ContainsKey(nameof(Sum1Text))) return;

            _converted = (_sum1, _sum2, _sum3);
            ShowResult();
        }

        // Показує результат для вже сконвертованих сум з поточними валютою, мовою та ПДВ
        private void ShowResult()
        {
            if (_converted is not { } sums) return;

            string ToWords(decimal amount) =>
                _amountToWordsService.ConvertAmountToWords(amount, Currency, Language);

            ConvertedText1 = ToWords(sums.Net);
            ConvertedText2 = IsVatVisible ? ToWords(sums.Vat) : string.Empty;
            ConvertedText3 = IsVatVisible ? ToWords(sums.Total) : string.Empty;

            ResultText = ResultTextBuilder.Build(_options, VatRate, CultureInfo.CurrentCulture,
                sums.Net, sums.Vat, sums.Total, ConvertedText1, ConvertedText2, ConvertedText3);
        }

        [RelayCommand]
        private void Clear(ClearMode mode = ClearMode.FullClear)
        {
            Sum1Text = Sum2Text = Sum3Text = string.Empty;
            _sum1 = _sum2 = _sum3 = 0m;
            if (mode == ClearMode.FullClear)
            {
                ResultText = ConvertedText1 = ConvertedText2 = ConvertedText3 = string.Empty;
                _converted = null;
            }
            _errors.Clear();
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(string.Empty));
        }

        [RelayCommand]
        private void CopyText(string? textToCopy)
        {
            if (string.IsNullOrEmpty(textToCopy))
                return;
            
            try
            {
                _clipboardService.SetText(textToCopy);
                // Якщо дійшли сюди - копіювання успішне (сервіс сам перевірив)
            }
            catch (Exception ex)
            {
                // Якщо винятоккинуто - копіювання дійсно не вдалося
                LogClipboardError(ex, textToCopy);

                string userMessage = "Не вдалося скопіювати у буфер обміну.\n\n" +
                                   "Можливі причини:\n" +
                                   "• Інша програма блокує буфер обміну\n" +
                                   "• Менеджер буфера обміну (Ditto, ClipX)\n" +
                                   "• Віддалений робочий стіл (RDP)\n" +
                                   "• Антивірус з моніторингом буфера\n\n" +
                                   "Спробуйте:\n" +
                                   "1. Закрити програми, що працюють з буфером\n" +
                                   "2. Перезапустити процес rdpclip.exe (якщо RDP)\n" +
                                   "3. Скопіювати вручну (Ctrl+C)";

                MessageBox.Show(userMessage, "Помилка буфера обміну", 
                              MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LogClipboardError(Exception ex, string textToCopy)
        {
            try
            {
                string appDirectory = AppDomain.CurrentDomain.BaseDirectory;
                string logFilePath = Path.Combine(appDirectory, "clipboard_errors.log");

                var logEntry = new System.Text.StringBuilder();
                logEntry.AppendLine($"==========================================");
                logEntry.AppendLine($"Дата та час: {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
                logEntry.AppendLine($"Тип помилки: {ex.GetType().FullName}");
                logEntry.AppendLine($"Повідомлення: {ex.Message}");
                logEntry.AppendLine($"StackTrace: {ex.StackTrace}");
                
                // Детальна інформація про ExternalException
                if (ex is System.Runtime.InteropServices.ExternalException externalEx)
                {
                    logEntry.AppendLine($"HRESULT код: 0x{externalEx.ErrorCode:X8}");
                }
                
                if (ex.InnerException != null)
                {
                    logEntry.AppendLine($"Внутрішній виняток: {ex.InnerException.GetType().FullName}");
                    logEntry.AppendLine($"Повідомлення: {ex.InnerException.Message}");
                    
                    if (ex.InnerException is System.Runtime.InteropServices.ExternalException innerExternalEx)
                    {
                        logEntry.AppendLine($"Внутрішній HRESULT код: 0x{innerExternalEx.ErrorCode:X8}");
                    }
                }

                // Системна інформація
                logEntry.AppendLine($"ОС: {Environment.OSVersion}");
                logEntry.AppendLine($"Версія .NET: {Environment.Version}");
                logEntry.AppendLine($"Ім'я комп'ютера: {Environment.MachineName}");
                logEntry.AppendLine($"Ім'я користувача: {Environment.UserName}");
                logEntry.AppendLine($"64-бітна ОС: {Environment.Is64BitOperatingSystem}");
                logEntry.AppendLine($"64-бітний процес: {Environment.Is64BitProcess}");
                logEntry.AppendLine($"Інтерактивний режим: {Environment.UserInteractive}");
                
                // Перевірка доступу до буфера обміну
                try
                {
                    var clipboardOwner = Clipboard.GetDataObject();
                    logEntry.AppendLine($"Буфер обміну доступний: Так");
                    logEntry.AppendLine($"Формати в буфері: {string.Join(", ", clipboardOwner?.GetFormats() ?? Array.Empty<string>())}");
                    
                    if (Clipboard.ContainsText())
                    {
                        string currentClipboard = Clipboard.GetText();
                        logEntry.AppendLine($"Поточний текст у буфері (перші 100 символів): {(currentClipboard.Length > 100 ? currentClipboard.Substring(0, 100) : currentClipboard)}");
                        logEntry.AppendLine($"Текст співпадає з очікуваним: {currentClipboard == textToCopy}");
                    }
                }
                catch (Exception clipEx)
                {
                    logEntry.AppendLine($"Буфер обміну доступний: Ні ({clipEx.Message})");
                }
                
                logEntry.AppendLine($"Довжина тексту для копіювання: {textToCopy?.Length ?? 0} символів");
                logEntry.AppendLine($"Перші 100 символів: {(textToCopy?.Length > 100 ? textToCopy.Substring(0, 100) : textToCopy)}");
                
                logEntry.AppendLine($"==========================================");
                logEntry.AppendLine();

                File.AppendAllText(logFilePath, logEntry.ToString());
            }
            catch
            {
                // Ігноруємо помилки логування
            }
        }

        private bool HandleEmptyInput(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                if (_isRecalculating) return true;
                _isRecalculating = true;
                try
                {
                    Clear(ClearMode.InputOnly);
                }
                finally
                {
                    _isRecalculating = false;
                }
                return true;
            }
            return false;
        }
    }
}