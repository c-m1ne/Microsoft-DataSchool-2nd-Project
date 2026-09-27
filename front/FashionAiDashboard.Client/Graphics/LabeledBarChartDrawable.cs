namespace FashionAiDashboard.Client.Graphics;

public class LabeledBarChartDrawable : IDrawable
{
    public List<(string Label, double Value, string ValueText)> Bars { get; set; } = new();
    public Color BarColor { get; set; } = Color.FromArgb("#F33283");

    // 2026-09-26: 예측대조 탭 카테고리 필터(HighlightLabel)에 실제 시각 반응을 주기 위해 추가.
    // null이면 기존과 동일하게 전부 BarColor로 그린다 — DataLookup 쪽 재사용에는 영향 없음.
    public string? HighlightLabel { get; set; }
    public Color DimColor { get; set; } = Color.FromArgb("#402A2E38");

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        if (Bars.Count == 0) { DrawEmptyState(canvas, dirtyRect); canvas.RestoreState(); return; }

        float padding = 12;
        float topLabelHeight = 20;
        float bottomLabelHeight = 22;
        float w = dirtyRect.Width - padding * 2;
        float h = dirtyRect.Height - padding * 2 - topLabelHeight - bottomLabelHeight;

        double max = Bars.Max(b => b.Value);
        if (max <= 0) max = 1;

        float slot = w / Bars.Count;
        float barWidth = Math.Min(48, slot * 0.5f);
        const float cornerRadius = 8f;

        for (int i = 0; i < Bars.Count; i++)
        {
            var barHeight = Math.Max(10, (float)(Bars[i].Value / max * h));
            var x = padding + slot * i + (slot - barWidth) / 2;
            var y = padding + topLabelHeight + h - barHeight;

            var isDimmed = HighlightLabel is not null && Bars[i].Label != HighlightLabel;

            canvas.FontSize = 11;
            canvas.FontColor = isDimmed ? Color.FromArgb("#66FFFFFF") : Color.FromArgb("#99FFFFFF");
            canvas.DrawString(Bars[i].ValueText, x - 10, padding, barWidth + 20, topLabelHeight,
                HorizontalAlignment.Center, VerticalAlignment.Center);

            canvas.FillColor = isDimmed ? DimColor : BarColor;
            canvas.FillRoundedRectangle(x, y, barWidth, barHeight, cornerRadius);

            canvas.FontColor = isDimmed ? Color.FromArgb("#99FFFFFF") : Colors.White;
            canvas.DrawString(Bars[i].Label, x - 10, padding + topLabelHeight + h + 4, barWidth + 20, bottomLabelHeight,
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
