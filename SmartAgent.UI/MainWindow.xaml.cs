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
    }

    private async void Send_Click(object sender, RoutedEventArgs e)
    {
        CancelBtn.Visibility = Visibility.Visible;
        SendBtn.IsEnabled = false;
        _viewModel.IsLoading = true;
        try
        {
            await SendMessage();
        }
        finally
        {
            CancelBtn.Visibility = Visibility.Collapsed;
            SendBtn.IsEnabled = true;
            _viewModel.IsLoading = false;
        }
    }

    private async void Input_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == System.Windows.Input.Key.Enter &&
            !System.Windows.Input.Keyboard.Modifiers.HasFlag(System.Windows.Input.KeyboardModifierKeys.Shift))
        {
            e.Handled = true;
            await SendMessage();
        }
    }

    private async Task SendMessage()
    {
        var text = InputField.Text.Trim();
        if (string.IsNullOrEmpty(text)) return;

        InputField.Text = "";
        InputField.IsEnabled = false;

        _viewModel.AddUserMessage(text);

        var response = _viewModel.Chat(text);
        _viewModel.UpdateRoutingInfo(response);

        _viewModel.AddAssistantMessage("...");

        var fullResponse = new System.Text.StringBuilder();

        if (response.Stream != null)
        {
            try
            {
                await foreach (var chunk in response.Stream)
                {
                    fullResponse.Append(chunk);
                    _viewModel.UpdateLastAssistantMessage(fullResponse.ToString());
                }
            }
            catch (Exception ex)
            {
                _viewModel.UpdateLastAssistantMessage($"Ошибка: {ex.Message}");
            }
        }
        else
        {
            _viewModel.UpdateLastAssistantMessage("Ошибка: ни один провайдер не доступен. Проверьте настройки.");
        }

        _viewModel.TotalCost += response.Cost;
        CostStatus.Text = $"Стоимость: ${_viewModel.TotalCost:F4}";
        TokenCounter.Text = $"{_viewModel.MessageCount} сообщений";

        InputField.IsEnabled = true;
        InputField.Focus();

        MessagesScroll.ScrollToEnd();
    }

    private void Input_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        TokenCounter.Text = $"{_viewModel.MessageCount} сообщений";
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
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
    }

    private void Search_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Поиск по истории чатов будет доступен в следующей версии.", "Поиск",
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
        MessageBox.Show("Загрузка изображений будет доступна в следующей версии.", "Изображение",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void Voice_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Голосовой ввод будет доступен в следующей версии.", "Голос",
            MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
