using System.Windows;
using SmartAgent.Core;
using SmartAgent.UI.ViewModels;

namespace SmartAgent.UI;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();
        _viewModel = new MainViewModel();
        DataContext = _viewModel;
        Loaded += MainWindow_Loaded;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        GpuStatus.Text = _viewModel.GetGpuStatus();
    }

    private void NewChat_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.NewChat();
        ChatTitle.Text = "Новый чат";
    }

    private async void Send_Click(object sender, RoutedEventArgs e)
    {
        CancelBtn.Visibility = Visibility.Visible;
        SendBtn.IsEnabled = false;
        InputField.IsEnabled = false;
        _viewModel.IsLoading = true;
        try
        {
            await SendMessage();
        }
        finally
        {
            CancelBtn.Visibility = Visibility.Collapsed;
            SendBtn.IsEnabled = true;
            InputField.IsEnabled = true;
            _viewModel.IsLoading = false;
        }
    }

    private async void Input_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter &&
            !System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.ModifierKeys.Shift))
        {
            e.Handled = true;
            if (SendBtn.IsEnabled)
                await SendMessage();
        }
    }

    private async Task SendMessage()
    {
        var text = InputField.Text.Trim();
        if (string.IsNullOrEmpty(text)) return;

        InputField.Text = "";
        _viewModel.AddUserMessage(text);

        _viewModel.AddAssistantMessage("⏳ Думаю...");

        AgentResponse response;
        try
        {
            response = _viewModel.Chat(text);
        }
        catch (Exception ex)
        {
            _viewModel.UpdateLastAssistantMessage($"❌ Ошибка: {ex.Message}");
            MessagesScroll.ScrollToEnd();
            return;
        }

        _viewModel.UpdateRoutingInfo(response);

        var fullResponse = new System.Text.StringBuilder();

        if (response.Stream != null)
        {
            try
            {
                await foreach (var chunk in response.Stream)
                {
                    fullResponse.Append(chunk);
                    _viewModel.UpdateLastAssistantMessage(fullResponse.ToString());
                    MessagesScroll.ScrollToEnd();
                }
            }
            catch (OperationCanceledException)
            {
                _viewModel.UpdateLastAssistantMessage(
                    fullResponse.Length > 0
                        ? fullResponse.ToString() + "\n\n⚠️ Отменено пользователем"
                        : "⚠️ Отменено пользователем");
                return;
            }
            catch (Exception ex)
            {
                _viewModel.UpdateLastAssistantMessage(
                    fullResponse.Length > 0
                        ? fullResponse.ToString() + $"\n\n❌ Ошибка: {ex.Message}"
                        : $"❌ Ошибка: {ex.Message}");
                MessagesScroll.ScrollToEnd();
                return;
            }
        }
        else
        {
            var provider = _viewModel.InfoProvider;
            if (string.IsNullOrEmpty(provider))
                provider = "неизвестный провайдер";
            _viewModel.UpdateLastAssistantMessage(
                $"❌ Провайдер «{provider}» не отвечает.\n\n" +
                "Возможные причины:\n" +
                "• Ollama не запущен (запустите: ollama serve)\n" +
                "• API ключ не указан в Настройках\n" +
                "• Нет доступа к интернету");
        }

        _viewModel.TotalCost += response.Cost;
        CostStatus.Text = $"Стоимость: ${_viewModel.TotalCost:F4}";
        TokenCounter.Text = $"{_viewModel.MessageCount} сообщений";

        MessagesScroll.ScrollToEnd();
    }

    private void Input_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        TokenCounter.Text = $"{_viewModel.MessageCount} сообщений";
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel.Messages.Count == 0)
        {
            MessageBox.Show("Нет сообщений для экспорта.", "Экспорт",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = "Text files (*.txt)|*.txt|Markdown (*.md)|*.md",
            FileName = "chat_export"
        };

        if (dialog.ShowDialog() == true)
        {
            var sb = new System.Text.StringBuilder();
            foreach (var msg in _viewModel.Messages)
            {
                sb.AppendLine($"[{(msg.IsUser ? "Вы" : "Ассистент")}]: {msg.Content}");
                sb.AppendLine();
            }
            System.IO.File.WriteAllText(dialog.FileName, sb.ToString());
            CostStatus.Text = "Экспорт выполнен";
        }
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var settings = new Views.SettingsWindow
        {
            Owner = this
        };
        if (settings.ShowDialog() == true)
        {
            _viewModel.ReloadConfig();
            CostStatus.Text = $"Стоимость: ${_viewModel.TotalCost:F4}";
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.Cancel();
        CancelBtn.Visibility = Visibility.Collapsed;
        SendBtn.IsEnabled = true;
        InputField.IsEnabled = true;
        _viewModel.IsLoading = false;

        var lastMsg = _viewModel.Messages.LastOrDefault();
        if (lastMsg != null && lastMsg.Content == "⏳ Думаю...")
            lastMsg.Content = "⚠️ Отменено";
    }

    private void Search_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Поиск по истории чатов — в разработке.", "Поиск",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Attach_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Все файлы (*.*)|*.*|Текстовые файлы (*.txt)|*.txt|Код (*.cs;*.py;*.js;*.ts)|*.cs;*.py;*.js;*.ts"
        };
        if (dialog.ShowDialog() == true)
        {
            try
            {
                var content = System.IO.File.ReadAllText(dialog.FileName);
                InputField.Text = $"[Файл: {System.IO.Path.GetFileName(dialog.FileName)}]\n\n{content}";
                InputField.CaretIndex = InputField.Text.Length;
                InputField.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Не удалось прочитать файл: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void Image_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Загрузка изображений — в разработке.", "Изображение",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Voice_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Голосовой ввод — в разработке.", "Голос",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
