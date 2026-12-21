using Hvtk.Bridge.Wire;
using System.Globalization;
using System.Text;

namespace Hvtk.Social.UI.Formatting;

internal static class JournalEventFormatter
{
    internal static string RelationKey(HeroRelationType type) => type switch
    {
        HeroRelationType.SWORN_BOND => nameof(HeroRelationType.SWORN_SIBLING),
        HeroRelationType.ACQUAINTED => nameof(HeroRelationType.ACQUAINTANCE),
        HeroRelationType.BROTHER or HeroRelationType.SISTER => nameof(HeroRelationType.SIBLING),
        HeroRelationType.CHILD or HeroRelationType.CHILDREN or HeroRelationType.FATHER or HeroRelationType.MOTHER
            => nameof(HeroRelationType.PARENT),
        _ => type.ToString()
    };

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
        var reason = FormatReasonLabel(entry.PrimaryReason?.Code, tryText);
        return reason == null
            ? $"{formattedDate}  ·  {renderedDescription}"
            : $"{formattedDate}  ·  [{reason}]  {renderedDescription}";
    }

    public static string FormatJournalEntry(
        SocialEvent entry,
        string formattedDate,
        string renderedDescription,
        Func<string, string?> tryText,
        Func<string, object[], string> formatText,
        Func<string, string?>? cityName = null)
    {
        var header = FormatCompactEventLine(entry, formattedDate, renderedDescription, tryText);
        if (entry.ReasonDetails.Count == 0)
            return header;

        var formattedDetails = new List<string>(entry.ReasonDetails.Count);
        for (var i = 0; i < entry.ReasonDetails.Count; i++)
        {
            var detail = entry.ReasonDetails[i];
            if (string.IsNullOrWhiteSpace(detail?.Code))
                continue;
            formattedDetails.Add(FormatReasonDetail(detail, tryText, formatText, cityName));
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
        SocialReason item,
        Func<string, string?> tryText,
        Func<string, object[], string> formatText,
        Func<string, string?>? cityName)
    {
        var key = item.Code.ToLowerInvariant();
        if (!item.Params.TryGetValue("value", out var rawValue))
        {
            var label = FormatReasonLabel(item.Code, tryText) ?? item.Code;
            return item.Params.Count == 0 ? label : $"{label}: {string.Join(", ", item.Params.Values)}";
        }

        var value = key == "city" ? cityName?.Invoke(rawValue) ?? rawValue : ResolveDetailValue(key, rawValue, tryText);
        var detailPattern = tryText($"detail.{key}");
        return detailPattern != null
            ? formatText($"detail.{key}", new object[] { value })
            : $"{key}={rawValue}";
    }

    private static string ResolveDetailValue(string key, string rawValue, Func<string, string?> tryText)
    {
        if (key == "mode" && tryText($"mode.{rawValue}") is { } modeText)
            return modeText;

        if (key is "outcome" or "winner" or "stage" && tryText($"detailValue.{key}.{rawValue}") is { } valueText)
            return valueText;

        if (key == "stage" && Enum.TryParse<HeroRelationType>(rawValue, ignoreCase: false, out var relation))
        {
            var relationKey = RelationKey(relation);
            if (tryText(relationKey) is { } relationText)
                return relationText;
        }

        return rawValue;
    }
}
