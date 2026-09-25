using System.Text.RegularExpressions;

namespace FashionAiDashboard.Client.Helpers;

// ViewModel은 "**강조**", "§§링크 스타일§§" 같은 단순 마크업 문자열만 만들고,
// 실제 FormattedString(Bold/색상) 변환은 여기서 담당한다.
// (ViewModel에 Microsoft.Maui.Controls 타입을 넣지 않기 위한 분리)
public static class FormattedTextHelper
{
    private static readonly Regex TokenPattern = new(@"(\*\*.+?\*\*|§§.+?§§)", RegexOptions.Compiled);

    public static FormattedString Parse(string? markup, Color defaultColor)
    {
        var result = new FormattedString();
        if (string.IsNullOrEmpty(markup))
            return result;

        var accent = (Color?)Application.Current?.Resources["Accent"] ?? Colors.HotPink;
        var parts = TokenPattern.Split(markup);

        foreach (var part in parts)
        {
            if (string.IsNullOrEmpty(part)) continue;

            if (part.StartsWith("**") && part.EndsWith("**") && part.Length >= 4)
            {
                result.Spans.Add(new Span { Text = part[2..^2], TextColor = defaultColor, FontAttributes = FontAttributes.Bold });
            }
            else if (part.StartsWith("§§") && part.EndsWith("§§") && part.Length >= 4)
            {
                result.Spans.Add(new Span { Text = part[2..^2], TextColor = accent, FontAttributes = FontAttributes.Bold });
            }
            else
            {
                result.Spans.Add(new Span { Text = part, TextColor = defaultColor });
            }
        }

        return result;
    }
}
