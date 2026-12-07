using DotAndGame.Shared;
using System.Net.Sockets;
using System.Text.Json;

namespace GameAndDot.Server
{
    public class ClientObject
    {
        protected internal string Id { get; } = Guid.NewGuid().ToString();
        protected internal StreamWriter Writer { get; }
        protected internal StreamReader Reader { get; }

        TcpClient client;
        ServerObject server; // объект сервера

        public ClientObject(TcpClient tcpClient, ServerObject serverObject)
        {
            client = tcpClient;
            server = serverObject;
            // получаем NetworkStream для взаимодействия с сервером
            var stream = client.GetStream();
            // создаем StreamReader для чтения данных
            Reader = new StreamReader(stream);
            // создаем StreamWriter для отправки данных
            Writer = new StreamWriter(stream);
        }

        public async Task ProcessAsync()
        {
            try
            {
                string? str = await Reader.ReadLineAsync();
                if (string.IsNullOrEmpty(str)) { return; }
                // получаем имя пользователя
                GameMessage? join = JsonSerializer.Deserialize<GameMessage>(str);

                if (join?.Type != "Join" || string.IsNullOrEmpty(join.Name)){ return; }

                string? userName = join.Name.Trim();
                string? message = $"{userName} вошел в чат!";

                var player = new Player
                {
                    Name = userName,
                    Id = this.Id
                };
                string? error = await server.AddPlayerAsync(player, this);
                if (error != null)
                {
                    var reject = new GameMessage
                    {
                        Type = "JoinRejected",
                        Error = error
                    };

                    await Writer.WriteLineAsync(JsonSerializer.Serialize(reject));
                    await Writer.FlushAsync();
                    return;
                }
                // посылаем сообщение о входе в чат всем подключенным пользователям
                await server.BroadcastMessageAsync(message, Id);
                Console.WriteLine(message);
                // в бесконечном цикле получаем сообщения от клиента
                while (true)
                {
                    string? line = await Reader.ReadLineAsync();

                    if (line == null){ break; }

                    GameMessage? incoming = null;

                    try
                    {
                        incoming = JsonSerializer.Deserialize<GameMessage>(line);
                    }
                    catch
                    {
                    }
                    
                    if (incoming != null && incoming.Type == "PlacePoint")
                    {
                        await server.HandlePlacePointAsync(Id, incoming);
                        continue;
                    }

                    message = $"{userName}: {line}";
                    Console.WriteLine(message);
                    await server.BroadcastMessageAsync(message, Id);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
            finally
            {
                // в случае выхода из цикла закрываем ресурсы
                await server.RemoveConnection(Id);
            }
        }
        // закрытие подключения
        protected internal void Close()
        {
            Writer.Close();
            Reader.Close();
            client.Close();
        }
    }
}
