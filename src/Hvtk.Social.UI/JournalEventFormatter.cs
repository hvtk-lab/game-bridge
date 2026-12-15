using Hvtk.Bridge.Wire;
using System.Globalization;
using System.Text;

namespace Hvtk.Social.UI;

internal static class JournalEventFormatter
{
    public static string? FormatReasonLabel(string? primaryReasonCode, Func<string, string?> tryText)
    {
        if (string.IsNullOrWhiteSpace(primaryReasonCode))
            return null;

        var localized = tryText($"reason.{primaryReasonCode}");
        if (!string.IsNullOrWhiteSpace(localized))
            return localized;

        var words = primaryReasonCode.Replace('_', ' ').ToLowerInvariant();
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(words);
    }

    public static string FormatCompactEventLine(
        SocialEvent entry,
        string formattedDate,
        string renderedDescription,
        Func<string, string?> tryText)
    {
        var reason = FormatReasonLabel(entry.PrimaryReasonCode, tryText);
        return reason == null
            ? $"{formattedDate}  ·  {renderedDescription}"
            : $"{formattedDate}  ·  [{reason}]  {renderedDescription}";
    }

    public static string FormatJournalEntry(
        SocialEvent entry,
        string formattedDate,
        string renderedDescription,
        Func<string, string?> tryText,
        Func<string, object[], string> formatText)
    {
        var header = FormatCompactEventLine(entry, formattedDate, renderedDescription, tryText);
        if (entry.ReasonDetails.Count == 0)
            return header;

        var formattedDetails = new List<string>(entry.ReasonDetails.Count);
        for (var i = 0; i < entry.ReasonDetails.Count; i++)
        {
            var detail = entry.ReasonDetails[i];
            if (string.IsNullOrWhiteSpace(detail))
                continue;
            formattedDetails.Add(FormatReasonDetail(detail, tryText, formatText));
        }

        if (formattedDetails.Count == 0)
            return header;

        var joined = string.Join("  ·  ", formattedDetails);
        var detailsLine = tryText("reasonDetailsLine") != null
            ? formatText("reasonDetailsLine", new object[] { joined })
            : joined;
        return new StringBuilder(header.Length + detailsLine.Length + 8)
            .Append(header)
            .Append("\n    ")
            .Append(detailsLine)
            .ToString();
    }

    public static string FormatReasonDetail(
        string item,
        Func<string, string?> tryText,
        Func<string, object[], string> formatText)
    {
        var separator = item.IndexOf('=');
        if (separator <= 0 || separator >= item.Length - 1)
            return item;

        var key = item.Substring(0, separator).Trim();
        var rawValue = item.Substring(separator + 1).Trim();
        var value = ResolveDetailValue(key, rawValue, tryText);
        var detailPattern = tryText($"detail.{key}");
        return detailPattern != null
            ? formatText($"detail.{key}", new object[] { value })
            : item;
    }

    private static string ResolveDetailValue(string key, string rawValue, Func<string, string?> tryText)
    {
        if (key == "mode" && tryText($"mode.{rawValue}") is { } modeText)
            return modeText;

        if (key is "outcome" or "winner" or "stage" && tryText($"detailValue.{key}.{rawValue}") is { } valueText)
            return valueText;

        if (key == "stage" && Enum.TryParse<HeroRelationType>(rawValue, ignoreCase: false, out var relation))
        {
            var relationKey = relation == HeroRelationType.CHILD ? nameof(HeroRelationType.PARENT) : relation.ToString();
            if (tryText(relationKey) is { } relationText)
                return relationText;
        }

        return rawValue;
    }
}
