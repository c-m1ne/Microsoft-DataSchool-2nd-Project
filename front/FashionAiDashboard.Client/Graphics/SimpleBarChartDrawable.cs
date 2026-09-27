namespace FashionAiDashboard.Client.Graphics;

public class SimpleBarChartDrawable : IDrawable
{
    public List<(string Label, double Value)> Bars { get; set; } = new();
    public Color BarColor { get; set; } = Color.FromArgb("#F33283");

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        if (Bars.Count == 0) { DrawEmptyState(canvas, dirtyRect); canvas.RestoreState(); return; }

        float padding = 12;
        float labelHeight = 22;
        float w = dirtyRect.Width - padding * 2;
        float h = dirtyRect.Height - padding * 2 - labelHeight;

        double max = Bars.Max(b => b.Value);
        if (max <= 0) max = 1;

        float slot = w / Bars.Count;
        float barWidth = Math.Min(40, slot * 0.5f);
        const float cornerRadius = 8f; // 고정 반경 — 막대 폭에 비례시키지 않음 (이전 버그 원인)

        canvas.FontSize = 11;
        canvas.FontColor = Color.FromArgb("#66000000");

        for (int i = 0; i < Bars.Count; i++)
        {
            var barHeight = Math.Max(10, (float)(Bars[i].Value / max * h));
            var x = padding + slot * i + (slot - barWidth) / 2;
            var y = padding + h - barHeight;

            canvas.FillColor = BarColor;
            canvas.FillRoundedRectangle(x, y, barWidth, barHeight, cornerRadius);

            canvas.DrawString(Bars[i].Label, x - 10, padding + h + 6, barWidth + 20, labelHeight,
                HorizontalAlignment.Center, VerticalAlignment.Top);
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