namespace FashionAiDashboard.Client.Helpers;

// 카드/그래프에 마우스를 올리면 살짝 떠오르는(스케일업) 효과를 붙여주는 재사용 헬퍼
// 나중에 다른 화면 카드에도 HoverEffect.Attach(border)만 호출하면 동일 효과 적용 가능
public static class HoverEffect
{
    public static void Attach(View element, double scale = 1.035, uint duration = 140)
    {
        var pointer = new PointerGestureRecognizer();

        pointer.PointerEntered += async (s, e) =>
        {
            await element.ScaleTo(scale, duration, Easing.CubicOut);
        };

        pointer.PointerExited += async (s, e) =>
        {
            await element.ScaleTo(1.0, duration, Easing.CubicOut);
        };

        element.GestureRecognizers.Add(pointer);
    }
}