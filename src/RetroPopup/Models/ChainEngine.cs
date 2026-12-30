using RetroPopup.Services;

namespace RetroPopup.Models;

/// <summary>
/// Bağımlı/zincir hatırlatıcıların saf hesaplama katmanı: döngü tespiti,
/// kaynak olayının bağımlılara dağıtılması ve bekleyen tetikleme üretimi.
/// </summary>
public static class ChainEngine
{
    /// <summary>Döngü koruması: verilen hatırlatıcıya bu kaynakları eklemek döngü oluşturur mu?</summary>
    public static bool WouldCreateCycle(IEnumerable<Reminder> reminders, Guid reminderId, IEnumerable<Guid> sources)
    {
        var map = BuildSourceMap(reminders);
        foreach (var sourceId in sources)
        {
            if (sourceId == reminderId) return true;
            if (Reaches(map, sourceId, reminderId, new HashSet<Guid>())) return true;
        }
        return false;
    }

    /// <summary>Kaynağa doğrudan bağımlı olan hatırlatıcılar.</summary>
    public static List<Reminder> GetDependents(IEnumerable<Reminder> reminders, Guid sourceId) =>
        reminders.Where(r => r.Id != sourceId && (r.Sources?.Contains(sourceId) ?? false)).ToList();

    /// <summary>Kaynağa doğrudan veya dolaylı (A→B→C) bağımlı tüm hatırlatıcılar; kaynağın kendisi dahil değildir.</summary>
    public static List<Reminder> GetTransitiveDependents(IEnumerable<Reminder> reminders, Guid sourceId)
    {
        var all = reminders.ToList();
        var result = new List<Reminder>();
        var seen = new HashSet<Guid> { sourceId };
        var queue = new Queue<Guid>();
        queue.Enqueue(sourceId);
        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            foreach (var r in all)
            {
                // Önce bağımlılık: ilgisiz kayıt "görüldü" sayılırsa dolaylı bağımlılar atlanır.
                if (r.Sources == null || !r.Sources.Contains(current) || !seen.Add(r.Id)) continue;
                result.Add(r);
                queue.Enqueue(r.Id);
            }
        }
        return result;
    }

    /// <summary>
    /// Kaynak olayını tüm etkin bağımlılara uygular. Değişiklik olduysa true döner.
    /// Kaynak pasif/duraklatılmışsa olay üretilmemesi çağıranın sorumluluğundadır.
    /// </summary>
    public static bool ApplySourceEvent(ReminderStore store, Guid sourceId, ChainEventKind evt, DateTime at)
    {
        var source = store.Reminders.FirstOrDefault(r => r.Id == sourceId);
        if (source == null || !source.Enabled || store.Paused) return false;

        bool anyChanged = false;
        foreach (var dependent in store.Reminders.ToArray())
        {
            if (dependent.Id == sourceId) continue;
            if (!dependent.Enabled) continue;
            if (dependent.Kind != ScheduleKind.Chained) continue;
            if (dependent.Sources == null || !dependent.Sources.Contains(sourceId)) continue;
            if (!MatchesCountFrom(dependent, evt)) continue;

            dependent.SatisfiedSources ??= new Dictionary<Guid, DateTime>();
            dependent.PendingTriggers ??= new List<PendingTrigger>();

            int delay = Math.Clamp(dependent.DelaySeconds, 0, ReminderSchedule.MaxDelaySeconds);

            if (dependent.SourceRule == ChainSourceRule.All)
            {
                // Kaynak kümesi dışındaki eski tatmin kayıtlarını temizle.
                foreach (var key in dependent.SatisfiedSources.Keys
                             .Where(k => !dependent.Sources.Contains(k)).ToList())
                {
                    dependent.SatisfiedSources.Remove(key);
                    anyChanged = true;
                }

                dependent.SatisfiedSources[sourceId] = at;
                anyChanged = true;

                var required = dependent.Sources.Distinct().ToList();
                if (required.Count > 0 && required.All(s => dependent.SatisfiedSources.ContainsKey(s)))
                {
                    DateTime latest = dependent.SatisfiedSources
                        .Where(pair => required.Contains(pair.Key))
                        .Max(pair => pair.Value);
                    if (latest > at) latest = at;

                    dependent.PendingTriggers.Add(new PendingTrigger
                    {
                        DueAt = latest.AddSeconds(delay),
                        SourceId = sourceId,
                        Reason = evt,
                        CreatedAt = at,
                    });
                    dependent.SatisfiedSources.Clear();
                }
            }
            else
            {
                dependent.PendingTriggers.Add(new PendingTrigger
                {
                    DueAt = at.AddSeconds(delay),
                    SourceId = sourceId,
                    Reason = evt,
                    CreatedAt = at,
                });
                anyChanged = true;
            }
        }

        return anyChanged;
    }

    private static bool MatchesCountFrom(Reminder dependent, ChainEventKind evt)
    {
        return dependent.CountFrom switch
        {
            ChainCountFrom.Opened => evt == ChainEventKind.Opened,
            ChainCountFrom.Closed => evt == ChainEventKind.Closed ||
                                     (evt == ChainEventKind.AutoDismissed && dependent.CountAutoDismiss),
            ChainCountFrom.ActionInvoked => evt == ChainEventKind.ActionInvoked,
            ChainCountFrom.SnoozeReopened => evt == ChainEventKind.SnoozeReopened,
            _ => false,
        };
    }

    private static Dictionary<Guid, List<Guid>> BuildSourceMap(IEnumerable<Reminder> reminders)
    {
        var map = new Dictionary<Guid, List<Guid>>();
        foreach (var reminder in reminders)
        {
            map[reminder.Id] = reminder.Sources?.Where(s => s != Guid.Empty).Distinct().ToList() ?? new List<Guid>();
        }
        return map;
    }

    private static bool Reaches(Dictionary<Guid, List<Guid>> map, Guid from, Guid target, HashSet<Guid> visited)
    {
        if (from == target) return true;
        if (!visited.Add(from)) return false;
        if (!map.TryGetValue(from, out var next)) return false;
        foreach (var source in next)
        {
            if (Reaches(map, source, target, visited)) return true;
        }
        return false;
    }
}
