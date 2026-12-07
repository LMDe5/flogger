using DotAndGame.Shared;

namespace GameAndDot.Graphics
{
    public class GameFieldDrawable : IDrawable
    {
        public List<GamePoint> Points { get; } = new();

        public void Draw(
            ICanvas canvas,
            RectF dirtyRect)
        {
            canvas.FillColor = Colors.White;

            canvas.FillRectangle(dirtyRect);

            foreach (GamePoint point in Points)
            {
                float x = point.X * dirtyRect.Width;

                float y = point.Y * dirtyRect.Height;

                canvas.FillColor = Microsoft.Maui.Graphics.Color.FromArgb(point.Color);

                canvas.FillCircle(x, y, 5);
            }
        }
    }
}
