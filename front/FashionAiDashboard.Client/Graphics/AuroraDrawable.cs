namespace FashionAiDashboard.Client.Graphics;

public class AuroraDrawable : IDrawable
{
    public float TimeSeconds { get; set; }
    public float MouseX { get; set; } // -1 ~ 1 (부드럽게 보간된 값)
    public float MouseY { get; set; } // -1 ~ 1

    private record Blob(float BaseX, float BaseY, float RadiusFactor, Color CoreColor, Color RimColor,
        float SpeedX, float SpeedY, float AmpX, float AmpY, float PhaseX, float PhaseY, float Parallax);

    private readonly List<Blob> _blobs = new()
    {
        // 좌상단 — 딥 퍼플 (배경 레이어, 패럴랙스 약하게)
        new(0.08f, 0.08f, 0.32f, Color.FromArgb("#4A2E6E"), Color.FromArgb("#8A4FC4"),
            0.10f, 0.08f, 0.045f, 0.045f, 0.0f, 1.1f, 0.02f),

        // 우측 상단 — 핑크 포인트 (중간 레이어)
        new(0.90f, 0.15f, 0.26f, Color.FromArgb("#6E2A52"), Color.FromArgb("#F33283"),
            0.13f, 0.10f, 0.05f, 0.05f, 2.0f, 0.6f, 0.04f),

        // 하단 중앙 — 메인 구체 (가장 앞쪽, 패럴랙스 강하게)
        new(0.42f, 0.92f, 0.38f, Color.FromArgb("#3A1F5C"), Color.FromArgb("#B84FD8"),
            0.08f, 0.11f, 0.04f, 0.04f, 1.3f, 2.4f, 0.06f),

        // 우하단 — 핑크 (앞쪽 레이어)
        new(0.96f, 0.82f, 0.24f, Color.FromArgb("#5C1F45"), Color.FromArgb("#F33283"),
            0.11f, 0.09f, 0.05f, 0.035f, 3.1f, 0.9f, 0.07f),
    };

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.SaveState();

        foreach (var b in _blobs)
        {
            var floatX = MathF.Sin(TimeSeconds * b.SpeedX + b.PhaseX) * b.AmpX;
            var floatY = MathF.Cos(TimeSeconds * b.SpeedY + b.PhaseY) * b.AmpY;

            var parallaxX = MouseX * b.Parallax;
            var parallaxY = MouseY * b.Parallax;

            var cx = (b.BaseX + floatX + parallaxX) * dirtyRect.Width;
            var cy = (b.BaseY + floatY + parallaxY) * dirtyRect.Height;
            var radius = b.RadiusFactor * MathF.Max(dirtyRect.Width, dirtyRect.Height);

            var blobRect = new RectF(cx - radius, cy - radius, radius * 2, radius * 2);

            var fillPaint = new RadialGradientPaint
            {
                GradientStops = new PaintGradientStop[]
                {
                    new(0.0f, b.CoreColor.WithAlpha(0.85f)),
                    new(0.6f, b.CoreColor.WithAlpha(0.65f)),
                    new(0.86f, b.RimColor.WithAlpha(0.35f)),
                    new(1.0f, b.RimColor.WithAlpha(0.0f)),
                }
            };
            canvas.SetFillPaint(fillPaint, blobRect);
            canvas.FillEllipse(blobRect);

            var rimRadius = radius * 0.97f;
            var rimRect = new RectF(cx - rimRadius, cy - rimRadius, rimRadius * 2, rimRadius * 2);
            canvas.StrokeColor = b.RimColor.WithAlpha(0.6f);
            canvas.StrokeSize = 2.5f;
            canvas.DrawEllipse(rimRect);
        }

        canvas.RestoreState();
    }
}