using GameAndDot.Services;
using System.Collections.ObjectModel;

namespace GameAndDot
{
    public partial class MainPage : ContentPage
    {
        private readonly TcpChatClient _client = new();

        public ObservableCollection<string> Messages { get; }
            = new();

        public MainPage()
        {
            InitializeComponent();

            MessagesCollectionView.ItemsSource = Messages;

            _client.MessageReceived += OnMessageReceived;   
            _client.ConnectionLost += OnConnectionLost;
        }

        private async void Connect()
        {
            string userName =
                UserNameEntry.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(userName))
            {
                await DisplayAlertAsync(
                    "Ошибка",
                    "Введите имя пользователя",
                    "ОК");

                return;
            }

            try
            {
                await _client.ConnectAsync(
                    "127.0.0.1",
                    8888,
                    userName);

                UserNameLabel.Text =
                    $"Пользователь: {userName}";

                LoginLayout.IsVisible = false;
                ChatLayout.IsVisible = true;
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync(
                    "Ошибка подключения",
                    ex.Message,
                    "ОК");
            }
        }

        private async Task SendMessage()
        {
            string message =
                MessageEntry.Text?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            try
            {
                await _client.SendMessageAsync(message);

                MessageEntry.Text = string.Empty;
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync(
                    "Ошибка отправки",
                    ex.Message,
                    "ОК");
            }
        }

        private async void SendButton_Clicked(
            object sender,
            EventArgs e)
        {
            await SendMessage();
        }

        private async void SendEnterButton_Clicked(object sender,
            EventArgs e)
        {
            await SendMessage();
        }

        private void ConnectEnterButton_Clicked(object sender,
            EventArgs e)
        {
            Connect();
        }

        private void ConnectButton_Clicked(object sender,
            EventArgs e)
        {
            Connect();
        }

        private void OnMessageReceived(string message)
        {
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Messages.Add(message);
            });
        }
        private void OnConnectionLost()
        {
            MainThread.BeginInvokeOnMainThread(async() =>
            {
                await DisplayAlertAsync(
                    "Ошибка подключения",
                    "Подключение с сервером потеряно",
                    "ОК");
                ChatLayout.IsVisible = false;
                LoginLayout.IsVisible = true;
                _client.Dispose();
            });
        }
    }
}