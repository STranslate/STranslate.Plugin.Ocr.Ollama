using STranslate.Plugin.ModelSelection;
using SdkModelPicker = STranslate.Plugin.ModelSelection.ModelPicker;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace STranslate.Plugin.Ocr.Ollama.ViewModel;

public partial class SettingsViewModel : ObservableObject, IDisposable
{
    private IDisposable? _modelPicker;
    public IDisposable ModelPicker => _modelPicker ??= SdkModelPicker.ForSettings(
        this, _context, ModelCatalogs.Ollama, () => new(_settings.Url, _settings.ApiKey, requireVision: true),
        _settings.Model, _settings.Models, id =>
        {
            _settings.Model = id;
            _context.SaveSettingStorage<Settings>();
        });

    private readonly IPluginContext _context;
    private readonly Settings _settings;
    private bool _isUpdating = false;
    public Main Main { get; }

    public SettingsViewModel(IPluginContext context, Settings settings, Main main)
    {
        _context = context;
        _settings = settings;
        Main = main;

        Url = _settings.Url;
        ApiKey = _settings.ApiKey;
        Model = _settings.Model;
        settings.Models ??= [];
        Models = [.. settings.Models];
        Temperature = _settings.Temperature;
        Think = _settings.Think;

        PropertyChanged += OnPropertyChanged;
        Models.CollectionChanged += OnModelsCollectionChanged;
    }

    private void OnModelsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action is NotifyCollectionChangedAction.Add or
                       NotifyCollectionChangedAction.Remove or
                       NotifyCollectionChangedAction.Replace)
        {
            _settings.Models = [.. Models];
            _context.SaveSettingStorage<Settings>();
        }
    }

    private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(ApiKey):
                _settings.ApiKey = ApiKey;
                break;
            case nameof(Url):
                _settings.Url = Url;
                break;
            case nameof(Model):
                _settings.Model = Model ?? string.Empty;
                break;
            case nameof(Temperature):
                _settings.Temperature = Math.Round(Temperature, 1);
                break;
            case nameof(Think):
                _settings.Think = Think;
                break;
            default:
                return;
        }
        _context.SaveSettingStorage<Settings>();
    }

    [ObservableProperty] public partial string ValidateResult { get; set; } = string.Empty;
    [ObservableProperty] public partial string Url { get; set; }
    [ObservableProperty] public partial string ApiKey { get; set; }
    [ObservableProperty] public partial string? Model { get; set; }
    [ObservableProperty] public partial ObservableCollection<string> Models { get; set; }
    [ObservableProperty] public partial double Temperature { get; set; }
    [ObservableProperty] public partial bool Think { get; set; }

    [RelayCommand]
    private void AddModel(string model)
    {
        if (_isUpdating || string.IsNullOrWhiteSpace(model) || Models.Contains(model))
            return;

        using var _ = new UpdateGuard(this);

        Models.Add(model);
        Model = model;
    }

    [RelayCommand]
    private void DeleteModel(string model)
    {
        if (_isUpdating || !Models.Contains(model))
            return;

        using var _ = new UpdateGuard(this);

        if (Model == model)
            Model = Models.Count > 1 ? Models.First(m => m != model) : string.Empty;

        Models.Remove(model);
    }

    [RelayCommand]
    private void EditPrompt()
    {
        var dialog = _context.GetPromptEditWindow(Main.Prompts);

        if (dialog.ShowDialog() == true)
        {
            _settings.Prompts = [.. Main.Prompts.Select(p => p.Clone())];
            _context.SaveSettingStorage<Settings>();
            Main.SelectedPrompt = Main.Prompts.FirstOrDefault(p => p.IsEnabled);
        }
    }

    [RelayCommand]
    public async Task ValidateAsync()
    {
        try
        {
            var url = UrlHelper.BuildFinalUrl(_settings.Url, "/api/chat", UrlPathMatchRule.Strict);

            var model = _settings.Model.Trim();
            model = string.IsNullOrEmpty(model) ? "gemma3" : model;

            var temperature = Math.Clamp(_settings.Temperature, 0, 2);

            var content = new
            {
                model,
                messages = new object[]
                {
                    new
                    {
                        role = "user",
                        content = "Please return OK",
                        images = new[]
                        {
                            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8Xw8AAusB9YzWxZQAAAAASUVORK5CYII="
                        }
                    }
                },
                stream = false,
                think = _settings.Think,
                options = new
                {
                    temperature
                }
            };

            var option = new Options();
            if (!string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                option.Headers = new Dictionary<string, string>
                {
                    { "Authorization", "Bearer " + _settings.ApiKey }
                };
            }

            await _context.HttpService.PostAsync(url, content, option);
            ValidateResult = _context.GetTranslation("ValidationSuccess");
        }
        catch (Exception ex)
        {
            ValidateResult = _context.GetTranslation("ValidationFailure");
            _context.Logger.LogError(ex, _context.GetTranslation("ValidationFailure"));
        }
    }

    public void Dispose()
    {
        _modelPicker?.Dispose();
        PropertyChanged -= OnPropertyChanged;
        Models.CollectionChanged -= OnModelsCollectionChanged;
    }

    private readonly struct UpdateGuard : IDisposable
    {
        private readonly SettingsViewModel _viewModel;

        public UpdateGuard(SettingsViewModel viewModel)
        {
            _viewModel = viewModel;
            _viewModel._isUpdating = true;
        }

        public void Dispose() => _viewModel._isUpdating = false;
    }
}
