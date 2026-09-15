namespace FashionAiDashboard.Client.Graphics;

public class ForecastLineChartDrawable : IDrawable
{
    public List<(DateTime Date, double Actual, double Predicted)> Points { get; set; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();

        if (Points.Count < 2)
        {
            canvas.RestoreState();
            return;
        }

        float padding = 24;
        float chartWidth = dirtyRect.Width - padding * 2;
        float chartHeight = dirtyRect.Height - padding * 2;

        double maxVal = Points.Max(p => Math.Max(p.Actual, p.Predicted));
        double minVal = Points.Min(p => Math.Min(p.Actual, p.Predicted));
        if (Math.Abs(maxVal - minVal) < 0.001) maxVal += 1;

        float XPos(int i) => padding + (float)i / (Points.Count - 1) * chartWidth;
        float YPos(double v) => padding + chartHeight - (float)((v - minVal) / (maxVal - minVal) * chartHeight);

        // 그리드라인
        canvas.StrokeColor = Color.FromArgb("#14FFFFFF");
        canvas.StrokeSize = 1;
        for (int g = 0; g <= 4; g++)
        {
            float y = padding + chartHeight / 4 * g;
            canvas.DrawLine(padding, y, padding + chartWidth, y);
        }

        // 실측 (실선, Poppy Pink)
        canvas.StrokeColor = Color.FromArgb("#F33283");
        canvas.StrokeSize = 3;
        var actualPath = new PathF();
        for (int i = 0; i < Points.Count; i++)
        {
            var x = XPos(i);
            var y = YPos(Points[i].Actual);
            if (i == 0) actualPath.MoveTo(x, y); else actualPath.LineTo(x, y);
        }
        canvas.DrawPath(actualPath);

        // 예측 (점선, 회색)
        canvas.StrokeColor = Color.FromArgb("#66FFFFFF");
        canvas.StrokeSize = 2;
        canvas.StrokeDashPattern = new float[] { 6, 4 };
        var predictedPath = new PathF();
        for (int i = 0; i < Points.Count; i++)
        {
            var x = XPos(i);
            var y = YPos(Points[i].Predicted);
            if (i == 0) predictedPath.MoveTo(x, y); else predictedPath.LineTo(x, y);
        }
        canvas.DrawPath(predictedPath);

        canvas.RestoreState();
    }
}