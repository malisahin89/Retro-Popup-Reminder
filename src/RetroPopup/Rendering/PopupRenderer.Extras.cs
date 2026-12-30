using System.Drawing;
using System.Drawing.Drawing2D;
using RetroPopup.Models;
using RetroPopup.Properties;

namespace RetroPopup.Rendering;

public sealed record PopupActionHit(Rectangle Rect, int ActionIndex, PopupActionItem Action);
public sealed record PopupSnoozeHit(Rectangle Rect, int SnoozeIndex, PopupSnoozeItem Snooze);
public sealed record PopupOverflowHit(Rectangle Rect, IReadOnlyList<int> HiddenActionIndices);

public sealed partial class PopupRenderer
{
    public List<PopupActionItem> ActionItems { get; } = new();
    public List<PopupSnoozeItem> SnoozeItems { get; } = new();
    public bool UseExplicitItems { get; private set; }

    public void SetItems(IEnumerable<PopupActionItem>? actions, IEnumerable<PopupSnoozeItem>? snoozes)
    {
        ActionItems.Clear();
        SnoozeItems.Clear();
        if (actions != null) ActionItems.AddRange(actions.Where(a => a != null));
        if (snoozes != null) SnoozeItems.AddRange(snoozes.Where(s => s != null));
        UseExplicitItems = true;
    }

    public int HoverActionIndex { get; set; } = -1;
    public int HoverSnoozeIndex { get; set; } = -1;
    public bool HoverOverflow { get; set; }

    private sealed class ButtonLayout
    {
        public List<PopupActionHit> Actions { get; } = new();
        public List<PopupSnoozeHit> Snoozes { get; } = new();
        public PopupOverflowHit? Overflow { get; set; }
    }

    private List<PopupActionItem> GetEffectiveActions()
    {
        if (UseExplicitItems)
            return ActionItems.ToList();
        return new List<PopupActionItem>
        {
            new()
            {
                Kind = string.IsNullOrWhiteSpace(_config.ButtonText) ? ReminderActionKind.Close : ReminderActionKind.Url,
                Label = string.IsNullOrWhiteSpace(_config.ButtonText) ? Strings.Get("DefaultButtonText") : _config.ButtonText!,
            },
        };
    }

    private List<PopupSnoozeItem> GetEffectiveSnoozes()
    {
        if (UseExplicitItems)
            return SnoozeItems.ToList();

        var list = new List<PopupSnoozeItem>();
        if (!ShowSnooze) return list;
        if (!string.IsNullOrEmpty(SnoozeText))
            list.Add(new PopupSnoozeItem { Seconds = 300, Label = SnoozeText });
        if (!string.IsNullOrEmpty(SnoozeText2))
            list.Add(new PopupSnoozeItem { Seconds = 3600, Label = SnoozeText2 });
        return list;
    }

    private Font ButtonLayoutFont(string family) =>
        new(family, ScaleFont(_config.FontSizeButton), FontStyle.Bold);

    private string ButtonFontFamily =>
        ThemeFontFamily() ?? (_config.Theme is ThemeCatalog.WindowsXp or ThemeCatalog.ClassicMsn
            ? PickFont("Tahoma", "Segoe UI")
            : PickFont("Segoe UI Semibold", "Segoe UI"));

    private int MeasureButtonWidth(string? label)
    {
        using var font = ButtonLayoutFont(ButtonFontFamily);
        Size size = TextRenderer.MeasureText(label ?? string.Empty, font);
        int min = Scale(72);
        int max = Scale(210);
        return Math.Clamp(size.Width + Scale(30), min, max);
    }

    private int MeasureOverflowWidth(int hiddenCount)
    {
        string label = Strings.Get("Action_OverflowMore", hiddenCount);
        using var font = ButtonLayoutFont(ButtonFontFamily);
        Size size = TextRenderer.MeasureText(label, font);
        return Math.Clamp(size.Width + Scale(24), Scale(64), Scale(140));
    }

    public IReadOnlyList<PopupActionHit> ActionHits => ComputeLayout().Actions;
    public IReadOnlyList<PopupSnoozeHit> SnoozeHits => ComputeLayout().Snoozes;
    public PopupOverflowHit? OverflowHit => ComputeLayout().Overflow;

    private Rectangle ActionRowBounds()
    {
        Rectangle card = Card;
        int h = Scale(34);
        int x = card.X + Scale(20);
        int w = Math.Max(Scale(40), card.Width - Scale(40));
        int y = card.Bottom - Scale(46);
        return new Rectangle(x, y, w, h);
    }

    private static void StretchEven(List<int> widths, int extra)
    {
        if (extra <= 0 || widths.Count == 0) return;
        int each = extra / widths.Count;
        int rem = extra % widths.Count;
        for (int i = 0; i < widths.Count; i++)
            widths[i] += each + (i < rem ? 1 : 0);
    }

    private static void StretchByNatural(List<int> widths, IReadOnlyList<int> natural, int extra, int minWidth)
    {
        if (extra <= 0 || widths.Count == 0) return;
        int totalSlack = 0;
        for (int i = 0; i < widths.Count; i++)
            totalSlack += Math.Max(0, natural[i] - minWidth);
        if (totalSlack <= 0)
        {
            StretchEven(widths, extra);
            return;
        }

        int used = 0;
        for (int i = 0; i < widths.Count; i++)
        {
            int slack = Math.Max(0, natural[i] - minWidth);
            if (slack == 0) continue;
            int add = i == widths.Count - 1
                ? extra - used
                : (int)Math.Floor(extra * (double)slack / totalSlack);
            add = Math.Clamp(add, 0, Math.Max(0, natural[i] - widths[i]));
            widths[i] += add;
            used += add;
        }
        if (used < extra) widths[^1] += extra - used;
    }

    // Fare hareketi başına birkaç kez istenen düzen; girdiler değişmedikçe yeniden hesaplanmaz.
    private ButtonLayout? _layoutCache;
    private string _layoutKey = string.Empty;

    private string BuildLayoutKey()
    {
        var sb = new System.Text.StringBuilder();
        sb.Append(UseExplicitItems).Append('|').Append(ShowSnooze).Append('|').Append(_size.Width).Append('x').Append(_size.Height)
          .Append('|').Append(_scale).Append('|').Append(_config.Theme).Append('|').Append(_config.FontSizeButton)
          .Append('|').Append(_config.ButtonText).Append('|').Append(SnoozeText).Append('|').Append(SnoozeText2);
        foreach (var a in ActionItems) sb.Append('|').Append((int)a.Kind).Append(':').Append(a.Label);
        sb.Append('#');
        foreach (var s in SnoozeItems) sb.Append('|').Append(s.Seconds).Append(':').Append(s.Label);
        return sb.ToString();
    }

    private ButtonLayout ComputeLayout()
    {
        string key = BuildLayoutKey();
        if (_layoutCache != null && key == _layoutKey) return _layoutCache;
        _layoutCache = ComputeLayoutUncached();
        _layoutKey = key;
        return _layoutCache;
    }

    private ButtonLayout ComputeLayoutUncached()
    {
        var layout = new ButtonLayout();
        var actions = GetEffectiveActions();
        var snoozes = GetEffectiveSnoozes();
        Rectangle row = ActionRowBounds();
        int avail = row.Width;
        int limit = row.Right;
        if (avail <= 0) return layout;

        int gap = Math.Max(0, Scale(6));
        int minW = Math.Clamp(Scale(72), 1, avail);
        int actionCount = actions.Count;
        int snoozeCount = snoozes.Count;
        if (actionCount + snoozeCount == 0) return layout;

        var actionNat = actions.Select(a => Math.Max(1, MeasureButtonWidth(a.Label))).ToList();
        var snoozeNat = snoozes.Select(s => Math.Max(1, MeasureButtonWidth(s.Label))).ToList();
        int gapTotal = gap * Math.Max(0, actionCount + snoozeCount - 1);
        int totalNat = actionNat.Sum() + snoozeNat.Sum() + gapTotal;

        var actionWidths = new List<int>();
        var snoozeWidths = new List<int>();
        int overflowWidth = 0;
        var hiddenIndices = new List<int>();

        if (totalNat <= avail)
        {
            var widths = actionNat.Concat(snoozeNat).ToList();
            StretchEven(widths, avail - totalNat);
            actionWidths.AddRange(widths.Take(actionCount));
            snoozeWidths.AddRange(widths.Skip(actionCount));
        }
        else if (minW * (actionCount + snoozeCount) + gapTotal <= avail)
        {
            var widths = Enumerable.Repeat(minW, actionCount + snoozeCount).ToList();
            StretchByNatural(widths, actionNat.Concat(snoozeNat).ToList(), avail - (minW * (actionCount + snoozeCount) + gapTotal), minW);
            actionWidths.AddRange(widths.Take(actionCount));
            snoozeWidths.AddRange(widths.Skip(actionCount));
        }
        else
        {
            int snoozeCap = Math.Max(minW, Scale(110));
            var overSnooze = snoozeNat.Select(w => Math.Clamp(w, minW, snoozeCap)).ToList();

            int chosenK = -1;
            int chosenSn = 0;
            int chosenOverflow = 0;
            for (int sn = snoozeCount; sn >= 0 && chosenK < 0; sn--)
            {
                if (actionCount == 0 && sn == 0) continue;
                int snWidth = 0;
                for (int i = 0; i < sn; i++) snWidth += overSnooze[i];
                for (int k = actionCount; k >= 0; k--)
                {
                    int hidden = actionCount - k;
                    int ovW = hidden > 0 ? MeasureOverflowWidth(hidden) : 0;
                    int itemCount = k + (hidden > 0 ? 1 : 0) + sn;
                    if (itemCount == 0) continue;
                    int needed = k * minW + ovW + snWidth + gap * Math.Max(0, itemCount - 1);
                    if (needed <= avail)
                    {
                        chosenK = k;
                        chosenSn = sn;
                        chosenOverflow = ovW;
                        break;
                    }
                }
            }

            if (chosenK < 0)
            {
                // Extremely narrow container: single item fills the available row.
                if (actionCount > 0)
                {
                    chosenK = 0;
                    chosenSn = 0;
                    chosenOverflow = Math.Max(1, avail);
                }
                else
                {
                    chosenK = 0;
                    chosenSn = 1;
                    chosenOverflow = 0;
                }
            }

            int hiddenCount = actionCount - chosenK;
            if (hiddenCount > 0)
                hiddenIndices = Enumerable.Range(chosenK, hiddenCount).ToList();

            if (actionCount > 0 && chosenK == 0 && hiddenCount > 0)
                overflowWidth = Math.Min(Math.Max(1, MeasureOverflowWidth(hiddenCount)), avail);
            else
                overflowWidth = chosenOverflow;

            if (chosenK > 0)
            {
                actionWidths = Enumerable.Repeat(minW, chosenK).ToList();
                int fixedWidths = overflowWidth + (chosenSn > 0 ? overSnooze.Take(chosenSn).Sum() : 0);
                int itemCount = chosenK + (overflowWidth > 0 ? 1 : 0) + chosenSn;
                int fixedTotal = fixedWidths + gap * Math.Max(0, itemCount - 1) + chosenK * minW;
                int extra = Math.Max(0, avail - fixedTotal);
                StretchByNatural(actionWidths, actionNat, extra, minW);
            }
            else if (overflowWidth > 0)
            {
                int snWidth = chosenSn > 0 ? overSnooze.Take(chosenSn).Sum() : 0;
                int itemCount = 1 + chosenSn;
                int used = overflowWidth + snWidth + gap * Math.Max(0, itemCount - 1);
                overflowWidth = Math.Max(1, Math.Min(avail, overflowWidth + Math.Max(0, avail - used)));
            }

            if (chosenSn > 0)
            {
                snoozeWidths = overSnooze.Take(chosenSn).ToList();
                if (chosenK == 0 && overflowWidth == 0)
                {
                    // Only snooze buttons: distribute the whole row among them.
                    int used = snoozeWidths.Sum() + gap * Math.Max(0, snoozeWidths.Count - 1);
                    int extra = Math.Max(0, avail - used);
                    if (extra > 0)
                    {
                        int each = extra / snoozeWidths.Count;
                        int rem = extra % snoozeWidths.Count;
                        for (int i = 0; i < snoozeWidths.Count; i++)
                            snoozeWidths[i] += each + (i < rem ? 1 : 0);
                    }
                }
            }

            // Normalize the planned widths so the sum plus gaps never exceeds the row.
            NormalizePlannedWidths(actionWidths, snoozeWidths, ref overflowWidth, hiddenIndices.Count, gap, avail);
        }

        int cursor = row.X;
        for (int i = 0; i < actionWidths.Count && i < actions.Count; i++)
        {
            int maxWidth = limit - cursor;
            if (maxWidth <= 0) break;
            int width = Math.Min(Math.Max(1, actionWidths[i]), maxWidth);
            if (width <= 0) break;
            var rect = new Rectangle(cursor, row.Y, width, row.Height);
            layout.Actions.Add(new PopupActionHit(rect, i, actions[i]));
            cursor += width + gap;
        }

        if (hiddenIndices.Count > 0 && overflowWidth > 0)
        {
            int maxWidth = limit - cursor;
            if (maxWidth > 0)
            {
                int width = Math.Min(Math.Max(1, overflowWidth), maxWidth);
                if (width > 0)
                {
                    var rect = new Rectangle(cursor, row.Y, width, row.Height);
                    layout.Overflow = new PopupOverflowHit(rect, hiddenIndices);
                    cursor += width + gap;
                }
            }
        }

        for (int i = 0; i < snoozeWidths.Count && i < snoozes.Count; i++)
        {
            int maxWidth = limit - cursor;
            if (maxWidth <= 0) break;
            int width = Math.Min(Math.Max(1, snoozeWidths[i]), maxWidth);
            if (width <= 0) break;
            var rect = new Rectangle(cursor, row.Y, width, row.Height);
            layout.Snoozes.Add(new PopupSnoozeHit(rect, i, snoozes[i]));
            cursor += width + gap;
        }

        return layout;
    }

    /// <summary>
    /// Plandaki genişlikler satıra sığmıyorsa veya negatif/0 ise güvenli biçimde düzeltir.
    /// Tüm genişlikler en az 1 piksel kalır ve toplam + boşluklar satır genişliğini aşmaz.
    /// </summary>
    private static void NormalizePlannedWidths(List<int> actionWidths,
        List<int> snoozeWidths, ref int overflowWidth, int hiddenCount, int gap, int avail)
    {
        int itemCount = actionWidths.Count + snoozeWidths.Count + (hiddenCount > 0 && overflowWidth > 0 ? 1 : 0);
        if (itemCount <= 0) return;

        int reservedGaps = gap * Math.Max(0, itemCount - 1);
        int widthsTotal = actionWidths.Sum() + snoozeWidths.Sum() + (hiddenCount > 0 && overflowWidth > 0 ? overflowWidth : 0);
        int excess = widthsTotal + reservedGaps - avail;
        if (excess <= 0) return;

        // Önce sığdırılamayan öğeleri sondan çıkar, sonra kalanları kısalt.
        while (excess > 0 && itemCount > 1)
        {
            bool removed = false;
            if (snoozeWidths.Count > 0)
            {
                int w = snoozeWidths[^1];
                snoozeWidths.RemoveAt(snoozeWidths.Count - 1);
                excess -= w + gap;
                itemCount--;
                removed = true;
            }
            else if (hiddenCount > 0 && overflowWidth > 0 && actionWidths.Count > 0)
            {
                // Aksiyon görünürlüğünü korumak için taşma düğmesini kaldır.
                excess -= overflowWidth + gap;
                overflowWidth = 0;
                itemCount--;
                removed = true;
            }
            else if (hiddenCount > 0 && overflowWidth > 0)
            {
                excess -= overflowWidth;
                overflowWidth = 0;
                itemCount--;
                removed = true;
            }
            else if (actionWidths.Count > 1)
            {
                excess -= actionWidths[^1] + gap;
                actionWidths.RemoveAt(actionWidths.Count - 1);
                itemCount--;
                removed = true;
            }
            if (!removed) break;
        }

        // Kalan tek/az öğeyi satıra sığacak şekilde kısalt.
        if (excess > 0)
        {
            int remainingAvail = Math.Max(1, avail - gap * Math.Max(0, itemCount - 1));
            if (actionWidths.Count > 0)
            {
                int total = actionWidths.Sum() + snoozeWidths.Sum() + overflowWidth;
                if (total > remainingAvail)
                {
                    int over = total - remainingAvail;
                    for (int i = actionWidths.Count - 1; i >= 0 && over > 0; i--)
                    {
                        int cut = Math.Min(over, Math.Max(0, actionWidths[i] - 1));
                        actionWidths[i] -= cut;
                        over -= cut;
                    }
                    for (int i = snoozeWidths.Count - 1; i >= 0 && over > 0; i--)
                    {
                        int cut = Math.Min(over, Math.Max(0, snoozeWidths[i] - 1));
                        snoozeWidths[i] -= cut;
                        over -= cut;
                    }
                    if (overflowWidth > 0 && over > 0)
                    {
                        int cut = Math.Min(over, Math.Max(0, overflowWidth - 1));
                        overflowWidth -= cut;
                        over -= cut;
                    }
                }
            }
            else if (snoozeWidths.Count > 0)
            {
                int total = snoozeWidths.Sum();
                if (total > remainingAvail)
                {
                    int over = total - remainingAvail;
                    for (int i = snoozeWidths.Count - 1; i >= 0 && over > 0; i--)
                    {
                        int cut = Math.Min(over, Math.Max(0, snoozeWidths[i] - 1));
                        snoozeWidths[i] -= cut;
                        over -= cut;
                    }
                }
            }
            else if (overflowWidth > remainingAvail)
            {
                overflowWidth = remainingAvail;
            }
        }
    }
}
