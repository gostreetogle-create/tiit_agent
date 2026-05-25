using System.Windows;

namespace SmartAgent.UI.Views;

public partial class SettingsWindow : Window
{
    public string OpenAiKey { get; set; } = "";
    public string AnthropicKey { get; set; } = "";
    public string OpenRouterKey { get; set; } = "";
    public bool PreferLocal { get; set; } = true;

    public SettingsWindow()
    {
        InitializeComponent();
        LoadSettings();
    }

    private void LoadSettings()
    {
        var configPath = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SmartAgent", "config.json"
        );

        if (System.IO.File.Exists(configPath))
        {
            try
            {
                var json = System.IO.File.ReadAllText(configPath);
                var config = System.Text.Json.JsonSerializer.Deserialize<SmartAgent.Core.AgentConfig>(json);
                if (config != null)
                {
                    OpenAiKeyBox.Text = config.OpenAiKey;
                    AnthropicKeyBox.Text = config.AnthropicKey;
                    OpenRouterKeyBox.Text = config.OpenRouterKey;
                    PreferLocalCheck.IsChecked = config.PreferLocal;
                }
            }
            catch { }
        }
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var config = new SmartAgent.Core.AgentConfig
        {
            OpenAiKey = OpenAiKeyBox.Text,
            AnthropicKey = AnthropicKeyBox.Text,
            OpenRouterKey = OpenRouterKeyBox.Text,
            PreferLocal = PreferLocalCheck.IsChecked ?? true
        };

        var configDir = System.IO.Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SmartAgent"
        );
        System.IO.Directory.CreateDirectory(configDir);

        var json = System.Text.Json.JsonSerializer.Serialize(config, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true
        });
        System.IO.File.WriteAllText(System.IO.Path.Combine(configDir, "config.json"), json);

        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
