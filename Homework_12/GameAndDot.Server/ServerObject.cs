using DotAndGame.Shared;
using System.Drawing;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace GameAndDot.Server
{
    public class ServerObject
    {

        TcpListener tcpListener;
        List<ClientObject> clients = new List<ClientObject>();
        private List<Player> players = new();

        private readonly object stateLock = new();
        private readonly SemaphoreSlim stateOrder = new(1, 1);
        private readonly List<GamePoint> gamePoints = new();

        private readonly string[] playerColors =
        {
            "#E74C3C",
            "#3498DB",
            "#2ECC71",
            "#9B59B6",
            "#F39C12",
            "#1ABC9C"
        };

        public ServerObject()
        {
            Settings settings = ReadJson();
            int port = int.Parse(settings.Port);

            tcpListener = new TcpListener(IPAddress.Any, port);
        }

        protected internal async Task RemoveConnection(string id)
        {
            ClientObject? client;
            List<Player> playersDots;

            lock (stateLock)
            {
                client = clients.FirstOrDefault(c => c.Id == id);
                if (client is not null)
                {
                    clients.Remove(client);
                }

                int removedPlayers = players.RemoveAll(p  => p.Id == id);

                if (removedPlayers> 0 && players.Count == 0)
                {
                    gamePoints.Clear();
                }

                playersDots = players.ToList();
            }

            client?.Close();

            var response = new GameMessage
            {
                Type = "Players",
                Players = playersDots,
            };

            await BroadcastMessageAsync(JsonSerializer.Serialize(response), id);
        }
        // прослушивание входящих подключений
        protected internal async Task ListenAsync()
        {
            try
            {
                tcpListener.Start();
                Console.WriteLine("Сервер запущен. Ожидание подключений...");

                while (true)
                {
                    TcpClient tcpClient = await tcpListener.AcceptTcpClientAsync();

                    ClientObject clientObject = new ClientObject(tcpClient, this);
                    clients.Add(clientObject);
                    Task.Run(clientObject.ProcessAsync);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }
            finally
            {
                Disconnect();
            }
        }

        // трансляция сообщения подключенным клиентам
        protected internal async Task BroadcastMessageAsync(string message, string id)
        {
            foreach (var client in clients)
            {
                if (client.Id != id) // если id клиента не равно id отправителя
                {
                    await client.Writer.WriteLineAsync(message); //передача данных
                    await client.Writer.FlushAsync();
                }
            }
        }
        // отключение всех клиентов
        protected internal void Disconnect()
        {
            foreach (var client in clients)
            {
                client.Close(); //отключение клиента
            }
            tcpListener.Stop(); //остановка сервера
        }

        protected Settings ReadJson()
        {
            string jsonString = File.ReadAllText("Settings.Json");
            return JsonSerializer.Deserialize<Settings>(jsonString);
        }

        protected internal async Task<string?> AddPlayerAsync(Player player, ClientObject joiningClient)
        {
            await stateOrder.WaitAsync();

            try
            {
                List<Player> playersDot;
                List<GamePoint> pointsDot;

                lock (stateLock)
                {
                    string? color = playerColors.FirstOrDefault(c => 
                    players.All(existing => existing.Color != c));

                    if (color == null) { return "Все цвета заняты!"; }

                    player.Color= color;
                    Console.WriteLine($"{player.Name}: {player.Color}");
                    players.Add(player);
                    playersDot = players.ToList();
                    pointsDot = gamePoints.ToList();
                }

                var gameState = new GameMessage
                {
                    Type = "GameState",
                    Players = playersDot,
                    Points = pointsDot
                };

                string stateJson = JsonSerializer.Serialize(gameState);
                await joiningClient.Writer.WriteLineAsync(stateJson);
                await joiningClient.Writer.FlushAsync();

                var playersMessage = new GameMessage
                {
                    Type = "Players",
                    Players = playersDot
                };

                await BroadcastMessageAsync(
                    JsonSerializer.Serialize(playersMessage),
                    joiningClient.Id);
                return null;
            }
            finally
            {
                stateOrder.Release();
            }
        }

        protected internal async Task HandlePlacePointAsync(string connectionId, GameMessage message)
        {
            await stateOrder.WaitAsync();

            try
            {
                if (message.Type == "PlacePoint")
                {
                    if (!float.IsFinite(message.X) ||
                        !float.IsFinite(message.Y) ||
                        message.X < 0 || message.X > 1 ||
                        message.Y < 0 || message.Y > 1)
                    {
                        return;
                    }

                    GamePoint point;

                    lock (stateLock)
                    {
                        Player? currentPlayer =
                            players.FirstOrDefault(p => p.Id == connectionId);

                        if (currentPlayer is null)
                            return;

                        point = new GamePoint
                        {
                            X = message.X,
                            Y = message.Y,
                            PlayerId = currentPlayer.Id,
                            Color = currentPlayer.Color
                        };

                        gamePoints.Add(point);
                    }

                    var response = new GameMessage
                    {
                        Type = "PointAdded",
                        PlayerId = point.PlayerId,
                        X = point.X,
                        Y = point.Y,
                        Color = point.Color
                    };

                    string json = JsonSerializer.Serialize(response);

                    // Рассылаем всем, включая отправителя.
                    foreach (var client in clients)
                    {
                        await client.Writer.WriteLineAsync(json);
                        await client.Writer.FlushAsync();
                    }
                }
            }
            finally
            {
                stateOrder.Release();
            }
        }
    }
}
