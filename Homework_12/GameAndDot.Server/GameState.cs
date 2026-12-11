using DotAndGame.Shared;

namespace GameAndDot.Server
{
    public class GameState
    {
        private static readonly string[] playerColors =
        {
            "#E74C3C",
            "#3498DB",
            "#2ECC71",
            "#9B59B6",
            "#F39C12",
            "#1ABC9C"
        };

        private readonly object stateLock = new();
        private readonly List<Player> players = new();
        private readonly List<GamePoint> gamePoints = new();

        public bool TryAddPlayer(Player player, out string? rejectionReason)
        {
            lock (stateLock)
            {
                if (players.Any(existing => existing.Id == player.Id))
                {
                    rejectionReason = "Игрок с таким идентификатором уже подключён.";
                    return false;
                }

                string? color = playerColors.FirstOrDefault(candidate =>
                    players.All(existing => existing.Color != candidate));

                if (color is null)
                {
                    rejectionReason = "Все цвета заняты. Попробуйте подключиться позже.";
                    return false;
                }

                player.Color = color;
                players.Add(ClonePlayer(player));

                rejectionReason = null;
                return true;
            }
        }

        public GamePoint? TryPlacePoint(string connectionId, float x, float y)
        {
            if (!float.IsFinite(x) || !float.IsFinite(y) ||
                x < 0 || x > 1 || y < 0 || y > 1)
            {
                return null;
            }

            lock (stateLock)
            {
                Player? currentPlayer = players.FirstOrDefault(p => p.Id == connectionId);

                if (currentPlayer is null)
                    return null;

                var point = new GamePoint
                {
                    X = x,
                    Y = y,
                    PlayerId = currentPlayer.Id,
                    Color = currentPlayer.Color
                };

                gamePoints.Add(ClonePoint(point));
                return ClonePoint(point);
            }
        }

        public bool RemovePlayer(string id)
        {
            lock (stateLock)
            {
                int removedPlayers = players.RemoveAll(p => p.Id == id);

                // Точки остаются, пока подключён хотя бы один игрок
                // После ухода последнего начинается пустая сессия
                if (removedPlayers > 0 && players.Count == 0)
                    gamePoints.Clear();

                return removedPlayers > 0;
            }
        }

        public (List<Player> Players, List<GamePoint> Points) GetSnapshot()
        {
            lock (stateLock)
            {
                return (
                    players.Select(ClonePlayer).ToList(),
                    gamePoints.Select(ClonePoint).ToList());
            }
        }

        private static Player ClonePlayer(Player player)
        {
            return new Player
            {
                Id = player.Id,
                Name = player.Name,
                Color = player.Color
            };
        }

        private static GamePoint ClonePoint(GamePoint point)
        {
            return new GamePoint
            {
                X = point.X,
                Y = point.Y,
                PlayerId = point.PlayerId,
                Color = point.Color
            };
        }
    }
}
