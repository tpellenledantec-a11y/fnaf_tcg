namespace FnafTCG.Vues;

public sealed class MarketTrendDrawable : IDrawable
{
    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        canvas.StrokeColor = Color.FromArgb("#37313A");
        canvas.StrokeSize = 1;
        for (int i = 1; i <= 3; i++)
        {
            float y = dirtyRect.Height * i / 4f;
            canvas.DrawLine(0, y, dirtyRect.Width, y);
        }
        var line = new PathF();
        float[] values = { .70f, .66f, .73f, .59f, .62f, .48f, .53f, .37f, .42f, .25f, .29f, .17f };
        for (int i = 0; i < values.Length; i++)
        {
            float x = dirtyRect.Width * i / (values.Length - 1f);
            float y = dirtyRect.Height * values[i];
            if (i == 0) line.MoveTo(x, y); else line.LineTo(x, y);
        }
        canvas.StrokeColor = Color.FromArgb("#F59E0B");
        canvas.StrokeSize = 2.5f;
        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.DrawPath(line);
        canvas.RestoreState();
    }
}
