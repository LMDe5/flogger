using GameAndDot.Services;
using System.Collections.ObjectModel;
using DotAndGame.Shared;
using System.Text.Json;
using GameAndDot.Graphics;

namespace GameAndDot
{
    public partial class MainPage : ContentPage
    {
        private readonly TcpChatClient _client = new();

        public ObservableCollection<string> Messages { get; }
            = new();

        public ObservableCollection<Player> Players { get; }
            = new();

        private readonly GameFieldDrawable _gameField = new();

        public MainPage()
        {
            InitializeComponent();

            MessagesCollectionView.ItemsSource = Messages;
            PlayersCollectionView.ItemsSource = Players;
            GameGraphicsView.Drawable = _gameField;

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

        private async void GameGraphicsView_StartInteraction(
    object sender,
    TouchEventArgs e)
        {
            if (e.Touches.Length == 0)
            {
                return;
            }

            PointF touch = e.Touches[0];

            if (GameGraphicsView.Width <= 0 ||
                GameGraphicsView.Height <= 0)
            {
                return;
            }

            float x = (float)(
                touch.X / GameGraphicsView.Width);

            float y = (float)(
                touch.Y / GameGraphicsView.Height);

            if (x < 0 || x > 1 || y < 0 || y > 1)
            {
                return;
            }

            await _client.SendPointAsync(x, y);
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
            GameMessage? response = null;

            try { response = JsonSerializer.Deserialize<GameMessage>(message); }
            catch (Exception)
            {
                MainThread.BeginInvokeOnMainThread(() => Messages.Add(message));
                return;
            }

            if (response == null) { return; }

            if (response != null && response.Type == "GameState")
            {
                var receivedPlayers = response.Players ?? new List<Player>();
                var receivedPoints = response.Points ?? new List<GamePoint>();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    Players.Clear();
                    foreach (var player in receivedPlayers)
                    {
                        Players.Add(player);
                    }

                    _gameField.Points.Clear();
                    foreach(var point in receivedPoints)
                    {
                        _gameField.Points.Add(point);
                    }

                    GameGraphicsView.Invalidate();
                });

                return;
            }

            if (response != null && response.Type == "PointAdded")
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _gameField.Points.Add(new GamePoint
                    {
                        X = response.X,
                        Y = response.Y,
                        PlayerId = response.PlayerId ?? string.Empty,
                        Color = response.Color ?? string.Empty
                    });

                    GameGraphicsView.Invalidate();
                });

                return;
            }

            if (response?.Type == "Players")
            {
                var receivedPlayer = response.Players ?? new List<Player>();

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    Players.Clear();

                    foreach (var player in receivedPlayer)
                    {
                        Players.Add(player);
                    }
                });

                return;
            }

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