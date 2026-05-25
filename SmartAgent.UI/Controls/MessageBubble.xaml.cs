using System.Windows;
using System.Windows.Controls;

namespace SmartAgent.UI.Controls;

public partial class MessageBubble : UserControl
{
    public static readonly DependencyProperty MessageRoleProperty =
        DependencyProperty.Register(nameof(MessageRole), typeof(string), typeof(MessageBubble));

    public static readonly DependencyProperty MessageContentProperty =
        DependencyProperty.Register(nameof(MessageContent), typeof(string), typeof(MessageBubble));

    public string MessageRole
    {
        get => (string)GetValue(MessageRoleProperty);
        set => SetValue(MessageRoleProperty, value);
    }

    public string MessageContent
    {
        get => (string)GetValue(MessageContentProperty);
        set => SetValue(MessageContentProperty, value);
    }

    public MessageBubble()
    {
        InitializeComponent();
        DataContextChanged += MessageBubble_DataContextChanged;
    }

    private void MessageBubble_DataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (DataContext is ViewModels.ChatMessageViewModel msg)
        {
            RoleText.Text = msg.IsUser ? "Вы" : "Ассистент";
            ContentText.Text = msg.Content;

            if (msg.IsUser)
            {
                BubbleBorder.Background = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2D5AA0"));
                BubbleBorder.HorizontalAlignment = HorizontalAlignment.Right;
            }
            else
            {
                BubbleBorder.Background = new System.Windows.Media.SolidColorBrush(
                    (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#2D2D2D"));
                BubbleBorder.HorizontalAlignment = HorizontalAlignment.Left;
            }
        }
    }
}
