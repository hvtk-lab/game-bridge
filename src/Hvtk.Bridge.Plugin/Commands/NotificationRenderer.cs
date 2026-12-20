using Hvtk.Bridge.Game.Interop.World;
using Hvtk.Bridge.Wire;

namespace Hvtk.Bridge.Game.Commands;

internal static class NotificationRenderer
{
    public static bool Notify(ShowNotification notice)
    {
        WorldInterop.ShowToast($"{Render(notice.Title)}\n{Render(notice.Message)}");
        return true;
    }

    internal static string Render(LocalizedText text)
    {
        if (!string.IsNullOrWhiteSpace(text.FallbackText))
            return text.FallbackText;
        var args = text.Params.Values.Select(value => value.Value ?? value.FallbackName ?? value.HeroId ?? value.CityId ?? value.FactionId);
        var label = text.TemplateKey.Split('.').Last().Replace('_', ' ');
        var details = string.Join(", ", args.Where(value => !string.IsNullOrWhiteSpace(value)));
        return details.Length == 0 ? label : $"{label} · {details}";
    }
}
