namespace FashionAiDashboard.Client.Graphics;

public class SimpleLineChartDrawable : IDrawable
{
    public List<double> Values { get; set; } = new();
    public Color LineColor { get; set; } = Color.FromArgb("#F33283");

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        if (Values.Count < 2) { DrawEmptyState(canvas, dirtyRect); canvas.RestoreState(); return; }

        float padding = 12;
        float w = dirtyRect.Width - padding * 2;
        float h = dirtyRect.Height - padding * 2;

        double max = Values.Max();
        double min = Values.Min();
        if (Math.Abs(max - min) < 0.001) max += 1;

        var points = new List<PointF>();
        for (int i = 0; i < Values.Count; i++)
        {
            var x = padding + (float)i / (Values.Count - 1) * w;
            var y = padding + h - (float)((Values[i] - min) / (max - min) * h);
            points.Add(new PointF(x, y));
        }

        canvas.StrokeColor = Color.FromArgb("#0D000000");
        canvas.StrokeSize = 1;
        for (int g = 0; g <= 3; g++)
        {
            float y = padding + h / 3 * g;
            canvas.DrawLine(padding, y, padding + w, y);
        }

        // Catmull-Rom 기반 부드러운 곡선 경로 생성
        var path = BuildSmoothPath(points);

        canvas.StrokeLineCap = LineCap.Round;
        canvas.StrokeLineJoin = LineJoin.Round;
        canvas.StrokeColor = LineColor;
        canvas.StrokeSize = 3.5f;
        canvas.DrawPath(path);

        var last = points[^1];
        canvas.FillColor = LineColor;
        canvas.FillCircle(last.X, last.Y, 5);
        canvas.FillColor = Colors.White;
        canvas.FillCircle(last.X, last.Y, 2.5f);

        canvas.RestoreState();
    }

    private static PathF BuildSmoothPath(List<PointF> pts)
    {
        var path = new PathF();
        path.MoveTo(pts[0].X, pts[0].Y);

        for (int i = 0; i < pts.Count - 1; i++)
        {
            var p0 = i == 0 ? pts[i] : pts[i - 1];
            var p1 = pts[i];
            var p2 = pts[i + 1];
            var p3 = i + 2 < pts.Count ? pts[i + 2] : p2;

            var c1 = new PointF(p1.X + (p2.X - p0.X) / 6f, p1.Y + (p2.Y - p0.Y) / 6f);
            var c2 = new PointF(p2.X - (p3.X - p1.X) / 6f, p2.Y - (p3.Y - p1.Y) / 6f);

            path.CurveTo(c1.X, c1.Y, c2.X, c2.Y, p2.X, p2.Y);
        }
        return path;
    }

    // 데이터가 없어도 캔버스를 비워서 이전 프레임(다른 날짜/카테고리 결과)이
    // 그대로 남아있는 것처럼 보이지 않게 한다 — "날짜를 바꿔도 그래프가 안
    // 바뀐다"는 문제의 실제 원인 중 하나였다 (2026-09-27).
    static void DrawEmptyState(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Color.FromArgb("#1B1B20");
        canvas.FillRectangle(dirtyRect);
        canvas.FontColor = Color.FromArgb("#66FFFFFF");
        canvas.FontSize = 13;
        canvas.DrawString("해당 기간 데이터 없음", dirtyRect.X, dirtyRect.Y, dirtyRect.Width, dirtyRect.Height, HorizontalAlignment.Center, VerticalAlignment.Center);
    }
}