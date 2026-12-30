using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Text.Json;
using System.Windows.Forms;
using RetroPopup.Properties;

using RetroPopup.Models;
using RetroPopup.Services;

namespace RetroPopup.UI;

public sealed partial class SettingsForm : Form
{
    private static readonly Color BgColor = Color.FromArgb(243, 245, 249);
    private static readonly Color InkColor = Color.FromArgb(32, 45, 64);
    private static readonly Color MutedColor = Color.FromArgb(110, 120, 135);
    private static readonly Color LineColor = Color.FromArgb(226, 231, 238);
    private static readonly Color AccentColor = Color.FromArgb(0, 120, 212);

    internal const string SectionGeneral = "general";
    private const string SectionTexts = "texts";
    private const string SectionColors = "colors";
    private const string SectionMedia = "media";
    private const string SectionBehavior = "behavior";
    internal const string SectionReminders = "reminders";
    private const string SectionApp = "app";

    private static readonly (string Id, string LabelKey)[] NavSections =
    {
        (SectionGeneral, "Nav_General"),
        (SectionTexts, "Nav_Texts"),
        (SectionColors, "Nav_Colors"),
        (SectionMedia, "Nav_Media"),
        (SectionBehavior, "Nav_Behavior"),
        (SectionReminders, "Nav_Reminders"),
        (SectionApp, "Nav_App"),
    };

    private static readonly string[] PositionKeys = { "BottomRight", "BottomLeft", "TopRight", "TopLeft" };

    private static string[] GetPositionNames() => new[]
    {
        Strings.Get("Pos_BottomRight"),
        Strings.Get("Pos_BottomLeft"),
        Strings.Get("Pos_TopRight"),
        Strings.Get("Pos_TopLeft"),
    };

    private readonly PopupConfig _config;
    private readonly Dictionary<string, NavItem> _navItems = new();
    private readonly Dictionary<string, Control> _sections = new();

    private Panel _contentHost = null!;
    private PreviewPanel _preview = null!;
    private Label _previewHint = null!;
    private PictureBox _avatarPreview = null!;

    private ComboBox _cmbTheme = null!;
    private ComboBox _cmbPosition = null!;
    private NumericUpDown _numRadius = null!, _numWidth = null!, _numHeight = null!;
    private NumericUpDown _numSeconds = null!, _numAnimSpeed = null!, _numOpacity = null!;
    private NumericUpDown _numFontTitle = null!, _numFontName = null!, _numFontMsg = null!, _numFontBtn = null!;
    private TextBox _txtTitle = null!, _txtName = null!, _txtMessage = null!, _txtButton = null!;
    private TextBox _txtAvatar = null!, _txtSound = null!;
    private CheckBox _chkPlaySound = null!, _chkUseAvatar = null!;
    private ColorSwatch _swPrimary = null!, _swSecondary = null!, _swAccent = null!;
    private ColorSwatch _swText = null!, _swMessage = null!, _swBorder = null!;
    private RoundedButton _btnSave = null!, _btnCancel = null!;

    private bool _loading;
    private Image? _previewAvatar;
    private string _previewAvatarPath = string.Empty;
    private string _initialLanguageCode = Strings.DefaultLanguageCode;
    private string _currentSection = SectionGeneral;

    /// <summary>Dil seçimi anında değiştiğinde (kaydetmeden önce) ana pencereyi bilgilendirir.</summary>
    public event Action<string>? LanguagePreviewChanged;

    /// <summary>Hatırlatıcı kaydedildiğinde/silindiğinde değişikliklerin hemen uygulanmasını ister.</summary>
    public event Action? RemindersApplied;

    /// <summary>İçe aktarma genel ayarları değiştirdiğinde bunların hemen kaydedilip uygulanmasını ister.</summary>
    public event Action? GlobalSettingsImported;

    public SettingsForm(PopupConfig config, ReminderStore? store = null, bool startupWithWindows = false, string? initialSection = null)
    {
        _config = config;
        _store = store ?? new ReminderStore();
        _startupWithWindows = startupWithWindows;
        _initialLanguageCode = Strings.CurrentLanguageCode;

        Text = Strings.Get("SettingsTitle");
        Icon = AppIcon.Create();
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1180, 760);
        MinimumSize = new Size(1060, 700);
        BackColor = BgColor;
        Font = new Font("Segoe UI", 9.5f);
        FormBorderStyle = FormBorderStyle.Sizable;
        AutoScaleMode = AutoScaleMode.Font;
        DoubleBuffered = true;

        BuildUi();
        LoadValues();
        InitializeRemindersUi();
        SelectSection(!string.IsNullOrEmpty(initialSection) && _sections.ContainsKey(initialSection)
            ? initialSection
            : SectionGeneral);
        RefreshPreview();

        AcceptButton = _btnSave;
        CancelButton = _btnCancel;
    }

    /// <summary>Ayarlar penceresi açıkken başka bir bölüme geçmek için (tepsi menüsünden).</summary>
    public void ShowSection(string id)
    {
        if (_sections.ContainsKey(id))
            SelectSection(id);
    }

    /// <summary>Pencere açıkken canlı depoda oluşan tetikleme/erteleme durumunu düzenlenen kopyaya aktarır.</summary>
    public void SyncRuntimeState(ReminderStore live)
    {
        ReminderRuntimeState.CopyMatching(live, _store);
        _lstReminders.Invalidate();
    }

    /// <summary>Tepsi menüsünden yapılan duraklatmayı forma yansıtır; kaydedince eski değer geri yazılmaz.</summary>
    public void SetPaused(bool paused)
    {
        _store.Paused = paused;
        _chkPaused.Checked = paused;
    }

    /// <summary>"Windows ile başlat" kutusunun kaydedilecek değeri.</summary>
    public bool StartupWithWindows => _chkStartup.Checked;

    private void BuildUi()
    {
        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            BackColor = BgColor,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 100));

        root.Controls.Add(BuildHeader(), 0, 0);
        root.Controls.Add(BuildBody(), 0, 1);
        root.Controls.Add(BuildFooter(), 0, 2);

        var header = root.GetControlFromPosition(0, 0)!;
        var body = root.GetControlFromPosition(0, 1)!;
        var footer = root.GetControlFromPosition(0, 2)!;
        header.Margin = Padding.Empty;
        body.Margin = Padding.Empty;
        footer.Margin = Padding.Empty;

        Controls.Add(root);
    }

    private Control BuildHeader()
    {
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        var title = new Label
        {
            Text = Strings.Get("SettingsTitle"),
            Font = new Font("Segoe UI Semibold", 15f, FontStyle.Bold),
            ForeColor = InkColor,
            AutoSize = true,
            Location = new Point(24, 15),
        };
        var subtitle = new Label
        {
            Text = Strings.Get("SettingsSubtitle"),
            Font = new Font("Segoe UI", 9f),
            ForeColor = MutedColor,
            AutoSize = true,
            Location = new Point(26, 45),
        };
        header.Controls.Add(title);
        header.Controls.Add(subtitle);
        header.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = LineColor });
        return header;
    }

    private Control BuildFooter()
    {
        var footer = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.White,
            Padding = new Padding(24, 0, 24, 0),
            Margin = Padding.Empty,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Sol: İpucu
        var hint = new Label
        {
            Text = Strings.Get("FooterHint"),
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 8.8f),
            AutoSize = false,
            Margin = new Padding(0, 6, 0, 6),
        };
        layout.Controls.Add(hint, 0, 0);

        // Orta: Yazar imza kartı (monogram + isim + bağlantı hapları)
        var credit = new CreditBadge
        {
            Anchor = AnchorStyles.None,
            Margin = new Padding(12, 6, 16, 6),
        };
        layout.Controls.Add(credit, 1, 0);

        // Sağ: Butonlar
        _btnCancel = new RoundedButton
        {
            Text = Strings.Get("BtnCancel"),
            Width = 96,
            Height = 38,
            FillColor = Color.White,
            HoverFillColor = Color.FromArgb(246, 248, 251),
            BorderColor = Color.FromArgb(208, 215, 224),
            TextColor = InkColor,
            Font = new Font("Segoe UI", 9.5f),
            DialogResult = DialogResult.Cancel,
            Margin = new Padding(0, 0, 8, 0),
        };

        _btnSave = new RoundedButton
        {
            Text = Strings.Get("BtnSave"),
            Width = 168,
            Height = 38,
            FillColor = AccentColor,
            HoverFillColor = Color.FromArgb(0, 104, 190),
            BorderColor = Color.Transparent,
            TextColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            DialogResult = DialogResult.OK,
            Margin = Padding.Empty,
        };

        var buttons = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            Margin = new Padding(0, 6, 0, 6),
            Anchor = AnchorStyles.None,
        };
        buttons.Controls.Add(_btnCancel);
        buttons.Controls.Add(_btnSave);
        layout.Controls.Add(buttons, 2, 0);

        footer.Controls.Add(layout);
        footer.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = LineColor });
        return footer;
    }

    private Control BuildBody()
    {
        var body = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = BgColor,
            Padding = new Padding(16, 14, 16, 10),
        };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var side = BuildSidebar();
        side.Margin = new Padding(0, 0, 14, 0);

        body.Controls.Add(side, 0, 0);
        body.Controls.Add(BuildMain(), 1, 0);
        return body;
    }

    private Control BuildSidebar()
    {
        var side = new CardPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(10, 14, 10, 12),
            Title = string.Empty,
        };

        var info = new Label
        {
            Dock = DockStyle.Bottom,
            Height = 46,
            Text = Strings.Get("SidebarInfo"),
            ForeColor = MutedColor,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 8.5f),
            Padding = new Padding(6, 0, 0, 0),
        };

        var nav = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            ColumnCount = 1,
            RowCount = NavSections.Length,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        nav.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        for (int i = 0; i < NavSections.Length; i++)
        {
            var (id, labelKey) = NavSections[i];
            var item = new NavItem(Strings.Get(labelKey)) { Dock = DockStyle.Top, Height = 42, Margin = new Padding(0, 0, 0, 4) };
            item.Click += (_, _) => SelectSection(id);
            _navItems[id] = item;
            nav.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            nav.Controls.Add(item, 0, i);
        }

        side.Controls.Add(info);
        side.Controls.Add(nav);
        return side;
    }

    private Control BuildMain()
    {
        var main = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = BgColor,
        };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 404));

        _contentHost = new Panel { Dock = DockStyle.Fill, BackColor = BgColor, Margin = new Padding(0, 0, 14, 0) };
        AddSection(SectionGeneral, BuildGeneralSection());
        AddSection(SectionTexts, BuildTextSection());
        AddSection(SectionColors, BuildColorSection());
        AddSection(SectionMedia, BuildMediaSection());
        AddSection(SectionBehavior, BuildBehaviorSection());
        AddSection(SectionReminders, BuildRemindersSection());
        AddSection(SectionApp, BuildAppSection());

        var previewCard = BuildPreviewCard();
        previewCard.Margin = Padding.Empty;

        main.Controls.Add(_contentHost, 0, 0);
        main.Controls.Add(previewCard, 1, 0);
        return main;
    }

    private void AddSection(string id, Control section)
    {
        section.Dock = DockStyle.Fill;
        section.Visible = false;
        _sections[id] = section;
        _contentHost.Controls.Add(section);
    }

    private Control BuildPreviewCard()
    {
        var card = new CardPanel
        {
            Dock = DockStyle.Fill,
            Title = Strings.Get("PreviewCardTitle"),
            Subtitle = Strings.Get("PreviewCardSubtitle"),
            Padding = new Padding(16, 70, 16, 16),
        };

        var host = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        host.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        host.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

        _preview = new PreviewPanel { Dock = DockStyle.Fill, Config = _config };

        _previewHint = new Label
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 8.8f),
        };

        var testButton = new RoundedButton
        {
            Text = Strings.Get("BtnTestPopup"),
            Anchor = AnchorStyles.Right,
            Width = 148,
            Height = 36,
            FillColor = Color.FromArgb(247, 249, 252),
            HoverFillColor = Color.FromArgb(238, 243, 250),
            BorderColor = LineColor,
            TextColor = InkColor,
            Font = new Font("Segoe UI", 9f),
            Margin = new Padding(8, 0, 0, 0),
        };
        testButton.Click += (_, _) => TestPopup();

        var bottomRow = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = Color.White,
            Margin = Padding.Empty,
        };
        bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bottomRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        bottomRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        bottomRow.Controls.Add(_previewHint, 0, 0);
        bottomRow.Controls.Add(testButton, 1, 0);

        host.Controls.Add(_preview, 0, 0);
        host.Controls.Add(bottomRow, 0, 1);

        card.Controls.Add(host);
        return card;
    }

    private void SelectSection(string id)
    {
        _currentSection = id;
        foreach (var pair in _sections)
            pair.Value.Visible = pair.Key == id;

        foreach (var pair in _navItems)
        {
            pair.Value.Selected = pair.Key == id;
            pair.Value.Invalidate();
        }

        RefreshPreview();
    }

    private void TestPopup()
    {
        CollectValues();
        var display = BuildResolvedPreviewDisplay();
        bool hasResolvedActions = _currentSection == SectionReminders && _remTabs != null;
        using var popup = hasResolvedActions
            ? new Program.PopupForm(display.Config, resolved: display)
            : new Program.PopupForm(display.Config);
        popup.ShowDialog(this);
    }

    private static PopupConfig CloneConfig(PopupConfig source) => source.Clone();


    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // "Kaydet ve Uygula" (veya Enter) kaydedilmemiş hatırlatıcı düzenlemesini sessizce atmasın.
        if (DialogResult == DialogResult.OK && !ConfirmDiscardEditorChanges())
        {
            e.Cancel = true;
            DialogResult = DialogResult.None;
            return;
        }
        base.OnFormClosing(e);
        if (DialogResult == DialogResult.OK)
            CollectValues();
        else
            RevertLanguagePreview();
    }
}
