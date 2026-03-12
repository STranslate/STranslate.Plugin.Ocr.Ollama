using CommunityToolkit.Mvvm.ComponentModel;
using STranslate.Plugin.Ocr.Ollama.View;
using STranslate.Plugin.Ocr.Ollama.ViewModel;
using System.Collections.ObjectModel;
using System.Text.Json.Nodes;
using System.Windows.Controls;

namespace STranslate.Plugin.Ocr.Ollama;

public class Main : ObservableObject, IOcrPlugin, ILlm
{
    private Control? _settingUi;
    private SettingsViewModel? _viewModel;
    private Settings Settings { get; set; } = null!;
    private IPluginContext Context { get; set; } = null!;

    public IEnumerable<LangEnum> SupportedLanguages => Enum.GetValues<LangEnum>();

    public ObservableCollection<Prompt> Prompts { get; set; } = [];

    public Prompt? SelectedPrompt
    {
        get => Prompts.FirstOrDefault(p => p.IsEnabled);
        set => SelectPrompt(value);
    }

    public void SelectPrompt(Prompt? prompt)
    {
        if (prompt == null) return;

        foreach (var p in Prompts)
        {
            p.IsEnabled = p == prompt;
        }

        OnPropertyChanged(nameof(SelectedPrompt));

        Settings.Prompts = [.. Prompts.Select(p => p.Clone())];
        Context.SaveSettingStorage<Settings>();
    }

    public Control GetSettingUI()
    {
        _viewModel ??= new SettingsViewModel(Context, Settings, this);
        _settingUi ??= new SettingsView { DataContext = _viewModel };
        return _settingUi;
    }

    public void Init(IPluginContext context)
    {
        Context = context;
        Settings = context.LoadSettingStorage<Settings>();
        Settings.Prompts.ForEach(Prompts.Add);
    }

    public void Dispose() => _viewModel?.Dispose();

    public string? GetLanguage(LangEnum langEnum) => null;

    public async Task<OcrResult> RecognizeAsync(OcrRequest request, CancellationToken cancellationToken)
    {
        var url = UrlHelper.BuildFinalUrl(Settings.Url, "/api/chat", UrlPathMatchRule.Strict);

        var model = Settings.Model.Trim();
        model = string.IsNullOrEmpty(model) ? "gemma3" : model;

        var messages = (Prompts.FirstOrDefault(x => x.IsEnabled) ?? throw new Exception("请先完善Prompt配置"))
            .Clone()
            .Items;
        messages.ToList().ForEach(item => item.Content = item.Content.Replace("$target", ConvertLanguage(request.Language)));

        var userPrompt = messages.LastOrDefault() ?? throw new Exception("Prompt配置为空");
        messages.Remove(userPrompt);

        var requestMessages = new List<object>();
        foreach (var item in messages)
        {
            requestMessages.Add(new
            {
                role = item.Role,
                content = item.Content
            });
        }

        requestMessages.Add(new
        {
            role = "user",
            content = userPrompt.Content,
            images = new[] { Convert.ToBase64String(request.ImageData) }
        });

        var temperature = Math.Clamp(Settings.Temperature, 0, 2);
        var content = new
        {
            model,
            messages = requestMessages.ToArray(),
            stream = false,
            think = Settings.Think,
            options = new
            {
                temperature
            }
        };

        var options = new Options();
        if (!string.IsNullOrWhiteSpace(Settings.ApiKey))
        {
            options.Headers = new Dictionary<string, string>
            {
                { "Authorization", "Bearer " + Settings.ApiKey }
            };
        }

        var response = await Context.HttpService.PostAsync(url, content, options, cancellationToken);
        var parsedData = JsonNode.Parse(response);
        var data = parsedData?["message"]?["content"]?.ToString() ?? throw new Exception($"No data\nRaw: {response}");

        var result = new OcrResult();
        foreach (var item in data.Split("\n").ToList().Select(item => new OcrContent { Text = item }))
        {
            result.OcrContents.Add(item);
        }

        return result;
    }

    private string ConvertLanguage(LangEnum langEnum) => langEnum switch
    {
        LangEnum.Auto => "Requires you to identify automatically",
        LangEnum.ChineseSimplified => "Simplified Chinese",
        LangEnum.ChineseTraditional => "Traditional Chinese",
        LangEnum.Cantonese => "Cantonese",
        LangEnum.English => "English",
        LangEnum.Japanese => "Japanese",
        LangEnum.Korean => "Korean",
        LangEnum.French => "French",
        LangEnum.Spanish => "Spanish",
        LangEnum.Russian => "Russian",
        LangEnum.German => "German",
        LangEnum.Italian => "Italian",
        LangEnum.Turkish => "Turkish",
        LangEnum.PortuguesePortugal => "Portuguese",
        LangEnum.PortugueseBrazil => "Portuguese",
        LangEnum.Vietnamese => "Vietnamese",
        LangEnum.Indonesian => "Indonesian",
        LangEnum.Thai => "Thai",
        LangEnum.Malay => "Malay",
        LangEnum.Arabic => "Arabic",
        LangEnum.Hindi => "Hindi",
        LangEnum.MongolianCyrillic => "Mongolian",
        LangEnum.MongolianTraditional => "Mongolian",
        LangEnum.Khmer => "Central Khmer",
        LangEnum.NorwegianBokmal => "Norwegian Bokmål",
        LangEnum.NorwegianNynorsk => "Norwegian Nynorsk",
        LangEnum.Persian => "Persian",
        LangEnum.Swedish => "Swedish",
        LangEnum.Polish => "Polish",
        LangEnum.Dutch => "Dutch",
        LangEnum.Ukrainian => "Ukrainian",
        _ => "Requires you to identify automatically"
    };
}
