using System.Numerics;

namespace DotAndGame.Shared
{
    public class GameMessage
    {
        public string Type { get; set; } = string.Empty;
        public string? Error { get; set; }
        public string? Color { get; set; }
        public string? Name { get; set; }
        public string? PlayerId { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public List<Player>? Players { get; set; }
        public List<GamePoint>? Points { get; set; }
    }
}
