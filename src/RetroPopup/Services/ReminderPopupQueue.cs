using RetroPopup.Models;

namespace RetroPopup.Services;

/// <summary>Gösterilmeyi bekleyen popup.</summary>
public sealed record QueuedPopup(Reminder Reminder, bool SnoozeReopened);

/// <summary>
/// Popup'lar sırayla gösterilir. Aynı hatırlatıcı ekrandayken veya sıradayken
/// tekrar eklenmez; böylece bilgisayar başında değilken aynı popup birikmez.
/// </summary>
public sealed class ReminderPopupQueue
{
    private readonly Queue<QueuedPopup> _items = new();

    public int Count => _items.Count;

    public bool TryEnqueue(Reminder reminder, bool snoozeReopened, Guid? activeReminderId)
    {
        if (_items.Any(q => q.Reminder.Id == reminder.Id)) return false;

        // Çok kısa ertelemede eski popup hâlâ kapanıyor olabilir; erteleme dönüşü kaybolmamalı.
        if (!snoozeReopened && activeReminderId == reminder.Id) return false;

        _items.Enqueue(new QueuedPopup(reminder, snoozeReopened));
        return true;
    }

    public QueuedPopup Dequeue() => _items.Dequeue();

    public void Clear() => _items.Clear();
}
