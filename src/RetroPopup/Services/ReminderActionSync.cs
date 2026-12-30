using RetroPopup.Models;
using RetroPopup.Properties;

namespace RetroPopup.Services;

/// <summary>Düzenleyicideki "buton metni" ve "bağlantı adresi" alanlarını ilk aksiyonla eşitler.</summary>
public static class ReminderActionSync
{
    /// <summary>
    /// Alanları ilk aksiyona yazar. Close + dolu adres → Url, Url + boş adres → Close.
    /// Diğer türlerde (program, dosya vb.) adres alanı kullanılmaz; yalnızca etiket yazılır.
    /// </summary>
    public static void ApplyFieldsToFirst(List<ReminderAction> actions, string? label, string? url)
    {
        if (actions.Count == 0) actions.Add(new ReminderAction { Kind = ReminderActionKind.Close });

        var first = actions[0];
        first.Label = label ?? string.Empty;
        if (!UsesUrlField(first.Kind)) return;

        bool hasUrl = !string.IsNullOrWhiteSpace(url);
        first.Kind = hasUrl ? ReminderActionKind.Url : ReminderActionKind.Close;
        first.Target = hasUrl ? url! : string.Empty;
    }

    public static bool UsesUrlField(ReminderActionKind kind) =>
        kind is ReminderActionKind.Url or ReminderActionKind.Close;

    /// <summary>
    /// Kullanıcının değiştirmediği varsayılan metinleri (aksiyon etiketleri dahil) aktif dile çevirir.
    /// </summary>
    public static void LocalizeDefaults(Reminder reminder)
    {
        reminder.Title = LocalizeTitle(reminder.Title);
        reminder.Message = LocalizeMessage(reminder.Message);
        reminder.ButtonText = LocalizeButton(reminder.ButtonText);
        LocalizeLabels(reminder.Actions);
    }

    public static void LocalizeLabels(IEnumerable<ReminderAction>? actions)
    {
        if (actions == null) return;
        foreach (var action in actions)
            if (action != null) action.Label = LocalizeButton(action.Label);
    }

    public static string LocalizeTitle(string? value) =>
        Strings.LocalizeDefault(new[] { "DefaultReminderTitle", "DefaultRemTitleInEditor" }, value);

    public static string LocalizeMessage(string? value) =>
        Strings.LocalizeDefault(new[] { "DefaultRemMessageInEditor" }, value);

    public static string LocalizeButton(string? value) =>
        Strings.LocalizeDefault(new[] { "DefaultButtonText", "DefaultRemButtonInEditor" }, value);
}
