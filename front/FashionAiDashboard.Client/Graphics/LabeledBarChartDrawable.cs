namespace FashionAiDashboard.Client.Graphics;

public class LabeledBarChartDrawable : IDrawable
{
    public List<(string Label, double Value, string ValueText)> Bars { get; set; } = new();
    public Color BarColor { get; set; } = Color.FromArgb("#F33283");

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();
        if (Bars.Count == 0) { canvas.RestoreState(); return; }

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

            canvas.FontSize = 11;
            canvas.FontColor = Color.FromArgb("#99FFFFFF");
            canvas.DrawString(Bars[i].ValueText, x - 10, padding, barWidth + 20, topLabelHeight,
                HorizontalAlignment.Center, VerticalAlignment.Center);

            canvas.FillColor = BarColor;
            canvas.FillRoundedRectangle(x, y, barWidth, barHeight, cornerRadius);

            canvas.FontColor = Colors.White;
            canvas.DrawString(Bars[i].Label, x - 10, padding + topLabelHeight + h + 4, barWidth + 20, bottomLabelHeight,
                HorizontalAlignment.Center, VerticalAlignment.Top);
        }

        canvas.RestoreState();
    }
}