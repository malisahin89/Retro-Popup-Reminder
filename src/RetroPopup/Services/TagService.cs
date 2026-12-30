using RetroPopup.Models;

namespace RetroPopup.Services;

/// <summary>Etiket işlemleri: referans temizliği, filtreleme ve toplu işlemler.</summary>
public static class TagService
{
    public static Tag? Find(ReminderStore store, Guid id) =>
        store.Tags?.FirstOrDefault(t => t != null && t.Id == id);

    /// <summary>Aynı ada (büyük/küçük harf ve baş/son boşluk yok sayılarak) sahip başka bir etiket var mı?</summary>
    public static bool IsNameTaken(IEnumerable<Tag>? tags, string? name, Guid excludeId)
    {
        string trimmed = (name ?? string.Empty).Trim();
        if (trimmed.Length == 0 || tags == null) return false;
        return tags.Any(t => t != null && t.Id != excludeId &&
            string.Equals((t.Name ?? string.Empty).Trim(), trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public static List<Tag> TagsFor(ReminderStore store, Reminder reminder)
    {
        if (reminder?.TagIds == null || store.Tags == null) return new List<Tag>();
        var map = store.Tags.Where(t => t != null).GroupBy(t => t.Id).ToDictionary(g => g.Key, g => g.First());
        return reminder.TagIds.Where(map.ContainsKey).Select(id => map[id]).ToList();
    }

    public static bool ReminderHasAnyTag(Reminder reminder, IEnumerable<Guid> tagIds)
    {
        if (reminder?.TagIds == null) return false;
        var set = tagIds as ISet<Guid> ?? new HashSet<Guid>(tagIds);
        return reminder.TagIds.Any(set.Contains);
    }

    /// <summary>Etiketi siler ve tüm hatırlatıcılardan referansını temizler.</summary>
    public static bool DeleteTag(ReminderStore store, Guid tagId)
    {
        if (store.Tags == null) return false;
        bool removed = store.Tags.RemoveAll(t => t == null || t.Id == tagId) > 0;
        foreach (var reminder in store.Reminders)
        {
            if (reminder?.TagIds == null) continue;
            int before = reminder.TagIds.Count;
            reminder.TagIds.RemoveAll(id => id == tagId);
            if (reminder.TagIds.Count != before) removed = true;
        }
        return removed;
    }

    public static List<Reminder> Filter(ReminderStore store, IReadOnlyCollection<Guid>? tagFilter, bool untaggedOnly)
    {
        bool hasTagFilter = tagFilter != null && tagFilter.Count > 0;
        if (!untaggedOnly && !hasTagFilter)
            return store.Reminders.ToList();
        var set = hasTagFilter ? new HashSet<Guid>(tagFilter!) : new HashSet<Guid>();
        return store.Reminders.Where(r =>
        {
            bool untagged = r.TagIds == null || r.TagIds.Count == 0;
            if (untaggedOnly && untagged) return true;
            return hasTagFilter && r.TagIds != null && r.TagIds.Any(set.Contains);
        }).ToList();
    }

    public static void ApplySnoozeSettings(Reminder reminder, SnoozeSettings settings)
    {
        if (reminder == null || settings == null) return;
        reminder.Snooze = settings.Clone();
    }

    public static void ApplyAppearance(Reminder reminder, Guid? presetId, AppearanceOverride? appearanceOverride,
        bool useGlobalColorsWithTheme)
    {
        if (reminder == null) return;
        reminder.PresetId = presetId;
        reminder.AppearanceOverride = appearanceOverride?.HasLocalOverrides() == true
            ? appearanceOverride.Clone()
            : null;
        reminder.UseGlobalColorsWithTheme = useGlobalColorsWithTheme;
    }
}
