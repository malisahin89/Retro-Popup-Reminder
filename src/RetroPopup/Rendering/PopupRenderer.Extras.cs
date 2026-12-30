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
        /// <summary>Tüm düğmelerde ortak kullanılan yazı boyutu.</summary>
        public float FontSize { get; set; }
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

    private string ButtonFontFamily =>
        ThemeFontFamily() ?? (_config.Theme is ThemeCatalog.WindowsXp or ThemeCatalog.ClassicMsn
            ? PickFont("Tahoma", "Segoe UI")
            : PickFont("Segoe UI Semibold", "Segoe UI"));

    /// <summary>Temanın düğmede gerçekte çizdiği metin; ölçüm de çizim de bunu kullanır.</summary>
    private string ButtonCaption(string? label) =>
        _config.Theme == ThemeCatalog.Terminal ? "[ " + label + " ]" : label ?? string.Empty;

    /// <summary>Metnin iki yanında düğmenin kendisine ayrılan pay (bkz. DrawButtonText).</summary>
    private int ButtonChrome(string? icon) => Scale(string.IsNullOrWhiteSpace(icon) ? 18 : 34);

    internal float ButtonFontSize => ComputeLayout().FontSize;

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

    /// <summary>Toplamı bütçeyi aşan genişlikleri, alt sınırın üstündeki paylarıyla orantılı daraltır.</summary>
    private static void ShrinkToBudget(List<int> widths, int budget, int minWidth)
    {
        int excess = widths.Sum() - budget;
        int slack = widths.Sum(w => w - minWidth);
        if (excess <= 0 || slack <= 0) return;
        double keep = Math.Max(0, slack - excess) / (double)slack;
        for (int i = 0; i < widths.Count; i++)
            widths[i] = minWidth + (int)Math.Floor((widths[i] - minWidth) * keep);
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
        foreach (var a in ActionItems) sb.Append('|').Append((int)a.Kind).Append(':').Append(a.Label).Append(':').Append(a.Icon);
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

    // Önce yazı küçültülür; en küçük boyutta da sığmayan aksiyonlar "+N" menüsüne gider.
    private ButtonLayout ComputeLayoutUncached()
    {
        float size = ScaleFont(_config.FontSizeButton);
        var layout = new ButtonLayout { FontSize = size };
        var actions = GetEffectiveActions();
        var snoozes = GetEffectiveSnoozes();
        Rectangle row = ActionRowBounds();
        int avail = row.Width;
        int count = actions.Count + snoozes.Count;
        if (avail <= 0 || count == 0) return layout;

        int gap = Math.Max(0, Scale(6));
        int minW = Math.Clamp(Scale(72), 1, avail);

        using var surface = new Bitmap(1, 1);
        using var g = Graphics.FromImage(surface);
        g.TextRenderingHint = TextHint;

        int Need(string? label, string? icon, float fontSize) =>
            Math.Clamp(MeasureLine(g, ButtonCaption(label), ButtonFontFamily, fontSize) + ButtonChrome(icon), minW, avail);

        float floor = MinFitSize(size);
        List<int> actionNeed;
        List<int> snoozeNeed;
        while (true)
        {
            actionNeed = actions.Select(a => Need(a.Label, a.Icon, size)).ToList();
            snoozeNeed = snoozes.Select(s => Need(s.Label, null, size)).ToList();
            if (size <= floor || actionNeed.Sum() + snoozeNeed.Sum() + gap * (count - 1) <= avail) break;
            size = Math.Max(floor, size - 0.5f);
        }
        layout.FontSize = size;

        int OverflowWidth(int hidden) => Math.Min(avail,
            Math.Max(Scale(64), MeasureLine(g, ButtonCaption(Strings.Get("Action_OverflowMore", hidden)),
                ButtonFontFamily, size) + ButtonChrome(null)));

        var actionWidths = actionNeed;
        var snoozeWidths = snoozeNeed;
        int overflowWidth = 0;

        if (actionNeed.Sum() + snoozeNeed.Sum() + gap * (count - 1) > avail)
        {
            // Ertelemenin menüsü yok: aksiyonlara en az yeri bırakıp ertelemeleri daraltırız.
            int reserve = actions.Count switch
            {
                0 => 0,
                1 => minW,
                _ => minW + gap + OverflowWidth(actions.Count - 1),
            };
            int sn = snoozes.Count;
            // Ertelemelerin kendi aralarındaki ve aksiyonlardan ayıran boşluklar.
            int SnoozeGaps() => gap * Math.Max(0, sn - (actions.Count == 0 ? 1 : 0));
            while (sn > 0 && reserve + sn * minW + SnoozeGaps() > avail) sn--;
            snoozeWidths = snoozeNeed.Take(sn).ToList();
            ShrinkToBudget(snoozeWidths, avail - reserve - SnoozeGaps(), minW);

            int room = avail - snoozeWidths.Sum() - SnoozeGaps();

            int visible = actions.Count;
            for (; visible > 0; visible--)
            {
                int hidden = actions.Count - visible;
                int needed = actionNeed.Take(visible).Sum() + gap * (visible - 1)
                    + (hidden > 0 ? gap + OverflowWidth(hidden) : 0);
                if (needed <= room) break;
            }

            actionWidths = actionNeed.Take(visible).ToList();
            if (visible == 0 && actions.Count > 0)
            {
                // İlk aksiyon tek başına bile sığmıyorsa menüye gizlemek yerine kırpılarak gösterilir.
                int first = actions.Count == 1 ? room : room - gap - OverflowWidth(actions.Count - 1);
                if (first >= minW) actionWidths.Add(first);
            }

            int hiddenCount = actions.Count - actionWidths.Count;
            if (hiddenCount > 0)
                overflowWidth = actionWidths.Count == 0 ? room : OverflowWidth(hiddenCount);
        }

        int items = actionWidths.Count + snoozeWidths.Count + (overflowWidth > 0 ? 1 : 0);
        int extra = avail - actionWidths.Sum() - snoozeWidths.Sum() - overflowWidth - gap * Math.Max(0, items - 1);
        var stretched = actionWidths.Concat(snoozeWidths).ToList();
        StretchEven(stretched, extra);

        int cursor = row.X;
        Rectangle Next(int width)
        {
            var rect = new Rectangle(cursor, row.Y, Math.Max(1, Math.Min(width, row.Right - cursor)), row.Height);
            cursor = rect.Right + gap;
            return rect;
        }

        for (int i = 0; i < actionWidths.Count; i++)
            layout.Actions.Add(new PopupActionHit(Next(stretched[i]), i, actions[i]));

        if (overflowWidth > 0)
            layout.Overflow = new PopupOverflowHit(Next(overflowWidth),
                Enumerable.Range(actionWidths.Count, actions.Count - actionWidths.Count).ToList());

        for (int i = 0; i < snoozeWidths.Count; i++)
            layout.Snoozes.Add(new PopupSnoozeHit(Next(stretched[actionWidths.Count + i]), i, snoozes[i]));

        return layout;
    }
}
