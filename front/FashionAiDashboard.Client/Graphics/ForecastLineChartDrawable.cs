namespace FashionAiDashboard.Client.Graphics;

public class ForecastLineChartDrawable : IDrawable
{
    // Predicted가 null이면 그 날짜는 아직 예측이 없다는 뜻 — 예측대조 탭 설계서 7.1절:
    // "예측이 없는 날은 predicted: null — 차트에서 선을 끊는다."
    public List<(DateTime Date, double Actual, double? Predicted)> Points { get; set; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();

        if (Points.Count < 2)
        {
            DrawEmptyState(canvas, dirtyRect);
            canvas.RestoreState();
            return;
        }

        float padding = 24;
        float chartWidth = dirtyRect.Width - padding * 2;
        float chartHeight = dirtyRect.Height - padding * 2;

        var predictedValues = Points.Where(p => p.Predicted.HasValue).Select(p => p.Predicted!.Value).ToList();
        double maxVal = Math.Max(Points.Max(p => p.Actual), predictedValues.Count > 0 ? predictedValues.Max() : 0);
        double minVal = Math.Min(Points.Min(p => p.Actual), predictedValues.Count > 0 ? predictedValues.Min() : double.MaxValue);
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

        // 실측 (실선, Poppy Pink) — 항상 이어져 있음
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

        // 예측 (점선, 회색) — predicted가 null인 구간은 선을 끊는다
        canvas.StrokeColor = Color.FromArgb("#66FFFFFF");
        canvas.StrokeSize = 2;
        canvas.StrokeDashPattern = new float[] { 6, 4 };
        var predictedPath = new PathF();
        bool pathOpen = false;
        for (int i = 0; i < Points.Count; i++)
        {
            if (!Points[i].Predicted.HasValue) { pathOpen = false; continue; }
            var x = XPos(i);
            var y = YPos(Points[i].Predicted!.Value);
            if (!pathOpen) { predictedPath.MoveTo(x, y); pathOpen = true; }
            else predictedPath.LineTo(x, y);
        }
        canvas.DrawPath(predictedPath);

        // 실측 라인의 마지막 지점에 흰 점 마커 표시 (목업 디자인 반영)
        if (Points.Count > 0)
        {
            var lastX = XPos(Points.Count - 1);
            var lastY = YPos(Points[^1].Actual);
            canvas.FillColor = Colors.White;
            canvas.FillEllipse(lastX - 4, lastY - 4, 8, 8);
        }

        canvas.RestoreState();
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
