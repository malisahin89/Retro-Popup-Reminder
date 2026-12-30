using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using RetroPopup.Models;
using RetroPopup.Properties;
using RetroPopup.Rendering;
using RetroPopup.Services;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    // Hatırlatıcıya özel görünüm durumu
    private ComboBox _cmbRemAppearanceBase = null!;
    private ComboBox _cmbRemPreset = null!;
    private readonly List<Guid> _remPresetIds = new();
    private Label _lblRemAppearanceStatus = null!;
    private ComboBox _cmbRemTheme = null!;
    private CheckBox _chkRemUseGlobalColors = null!;
    private ColorSwatch _rswPrimary = null!, _rswSecondary = null!, _rswAccent = null!;
    private ColorSwatch _rswText = null!, _rswMessage = null!, _rswBorder = null!;
    private NumericUpDown _rnumRemRadius = null!, _rnumRemWidth = null!, _rnumRemHeight = null!;
    private NumericUpDown _rnumRemSeconds = null!, _rnumRemAnimSpeed = null!, _rnumRemOpacity = null!;
    private NumericUpDown _rnumRemFontTitle = null!, _rnumRemFontName = null!;
    private NumericUpDown _rnumRemFontMsg = null!, _rnumRemFontBtn = null!;
    private ComboBox _cmbRemPosition = null!;
    private CheckBox _chkRemPlaySound = null!;
    private TextBox _txtRemSound = null!, _txtRemAvatar = null!;
    private RoundedButton _btnRemSavePreset = null!, _btnRemUpdatePreset = null!, _btnRemManagePresets = null!;

    private Guid? _remPresetId;
    private AppearanceOverride? _remOverride;
    private bool _remUseGlobalColors;
    private bool _appearanceLoading;

    private TabPage BuildReminderAppearanceTab()
    {
        var page = MakeReminderTabPage("RemTab_Appearance");
        var scroll = MakeTabScrollHost();
        var table = MakePageTable(150);
        int row = 0;

        // Durum: Genelden devral / Preset kullan / Özel
        _cmbRemAppearanceBase = MakeCombo(new[]
        {
            Strings.Get("AppearanceBase_Global"),
            Strings.Get("AppearanceBase_Preset"),
            Strings.Get("AppearanceBase_Custom"),
        });
        _cmbRemAppearanceBase.Width = 170;
        _cmbRemAppearanceBase.Margin = new Padding(0, 6, 6, 6);

        _cmbRemPreset = MakeCombo(Array.Empty<string>());
        _cmbRemPreset.Width = 180;
        _cmbRemPreset.Margin = new Padding(0, 6, 6, 6);

        _btnRemManagePresets = MakeSmallButton(Strings.Get("Btn_RemManagePresets"), 150);
        _btnRemManagePresets.Margin = new Padding(0, 5, 0, 0);

        _cmbRemAppearanceBase.SelectedIndexChanged += (_, _) =>
        {
            if (_appearanceLoading || _loadingReminder) return;
            OnReminderAppearanceBaseChanged();
        };
        _cmbRemPreset.SelectedIndexChanged += (_, _) =>
        {
            if (_appearanceLoading || _loadingReminder) return;
            OnReminderPresetChanged();
        };
        _btnRemManagePresets.Click += (_, _) => OpenPresetManager();

        var baseFlow = MakeFlowRow(_cmbRemAppearanceBase, _cmbRemPreset, _btnRemManagePresets);
        AddPageRow(table, row++, Strings.Get("Label_RemAppearanceBase"), baseFlow, 44);

        _lblRemAppearanceStatus = new Label
        {
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 8.8f),
            TextAlign = ContentAlignment.MiddleLeft,
            AutoSize = false,
        };
        AddPageRow(table, row++, string.Empty, _lblRemAppearanceStatus, 30);

        // Tema
        _cmbRemTheme = MakeCombo(ThemeCatalog.GetDisplayNames());
        _cmbRemTheme.SelectedIndexChanged += (_, _) =>
        {
            if (_appearanceLoading || _loadingReminder) return;
            int index = _cmbRemTheme.SelectedIndex;
            if (index < 0 || index >= ThemeCatalog.ThemeIds.Count) return;
            SetReminderOverride(o => o.Theme = ThemeCatalog.ThemeIds[index], refreshControls: true);
        };
        AddPageRow(table, row++, Strings.Get("Label_RemTheme"), _cmbRemTheme, 42);

        _chkRemUseGlobalColors = MakeCheck(Strings.Get("Check_RemUseGlobalColors"));
        _chkRemUseGlobalColors.CheckedChanged += (_, _) =>
        {
            if (_appearanceLoading || _loadingReminder) return;
            _remUseGlobalColors = _chkRemUseGlobalColors.Checked;
            RefreshReminderAppearanceUi();
            RefreshPreviewIfReminders();
        };
        AddPageRow(table, row++, string.Empty, _chkRemUseGlobalColors, 34);

        // Renkler grubu
        _rswPrimary = MakeReminderSwatch();
        _rswSecondary = MakeReminderSwatch();
        _rswAccent = MakeReminderSwatch();
        _rswText = MakeReminderSwatch();
        _rswMessage = MakeReminderSwatch();
        _rswBorder = MakeReminderSwatch();
        _rswPrimary.ValueChanged += (_, _) => SetReminderOverride(o => o.ColorPrimary = _rswPrimary.Hex!, false);
        _rswSecondary.ValueChanged += (_, _) => SetReminderOverride(o => o.ColorSecondary = _rswSecondary.Hex!, false);
        _rswAccent.ValueChanged += (_, _) => SetReminderOverride(o => o.ColorAccent = _rswAccent.Hex!, false);
        _rswText.ValueChanged += (_, _) => SetReminderOverride(o => o.ColorText = _rswText.Hex!, false);
        _rswMessage.ValueChanged += (_, _) => SetReminderOverride(o => o.ColorMessage = _rswMessage.Hex!, false);
        _rswBorder.ValueChanged += (_, _) => SetReminderOverride(o => o.ColorBorder = _rswBorder.Hex!, false);

        AddGroupHeader(table, ref row, "Group_RemColors",
            () =>
            {
                _remUseGlobalColors = false;
                ClearOverride(o =>
                {
                    o.Theme = null;
                    o.ColorPrimary = o.ColorSecondary = o.ColorAccent = null;
                    o.ColorText = o.ColorMessage = o.ColorBorder = null;
                });
            },
            () =>
            {
                _remUseGlobalColors = false;
                CopyGlobalOverrides(o =>
                {
                    o.Theme = _config.Theme;
                    o.ColorPrimary = _config.ColorPrimary;
                    o.ColorSecondary = _config.ColorSecondary;
                    o.ColorAccent = _config.ColorAccent;
                    o.ColorText = _config.ColorText;
                    o.ColorMessage = _config.ColorMessage;
                    o.ColorBorder = _config.ColorBorder;
                });
            });

        AddPageRow(table, row++, Strings.Get("Label_ColorPrimary"), _rswPrimary, 40);
        AddPageRow(table, row++, Strings.Get("Label_ColorSecondary"), _rswSecondary, 40);
        AddPageRow(table, row++, Strings.Get("Label_ColorAccent"), _rswAccent, 40);
        AddPageRow(table, row++, Strings.Get("Label_ColorText"), _rswText, 40);
        AddPageRow(table, row++, Strings.Get("Label_ColorMessage"), _rswMessage, 40);
        AddPageRow(table, row++, Strings.Get("Label_ColorBorder"), _rswBorder, 40);

        // Boyut ve konum grubu
        _rnumRemRadius = MakeNumber(0, 60, 1, 0);
        _rnumRemWidth = MakeNumber(320, 1920, 10, 0);
        _rnumRemHeight = MakeNumber(180, 1080, 10, 0);
        _rnumRemOpacity = MakeNumber(0.1m, 1.0m, 0.05m, 2);
        _rnumRemSeconds = MakeNumber(0, 120, 1, 0);
        _rnumRemAnimSpeed = MakeNumber(1, 80, 1, 0);
        _rnumRemRadius.ValueChanged += (_, _) => SetReminderOverride(o => o.Radius = (int)_rnumRemRadius.Value, false);
        _rnumRemWidth.ValueChanged += (_, _) => SetReminderOverride(o => o.Width = (int)_rnumRemWidth.Value, false);
        _rnumRemHeight.ValueChanged += (_, _) => SetReminderOverride(o => o.Height = (int)_rnumRemHeight.Value, false);
        _rnumRemOpacity.ValueChanged += (_, _) => SetReminderOverride(o => o.Opacity = (float)_rnumRemOpacity.Value, false);
        _rnumRemSeconds.ValueChanged += (_, _) => SetReminderOverride(o => o.DisplaySeconds = (int)_rnumRemSeconds.Value, false);
        _rnumRemAnimSpeed.ValueChanged += (_, _) => SetReminderOverride(o => o.AnimationSpeed = (int)_rnumRemAnimSpeed.Value, false);

        _cmbRemPosition = MakeCombo(GetPositionNames());
        _cmbRemPosition.SelectedIndexChanged += (_, _) =>
        {
            if (_appearanceLoading || _loadingReminder) return;
            int index = _cmbRemPosition.SelectedIndex;
            if (index < 0 || index >= PositionKeys.Length) return;
            SetReminderOverride(o => o.Position = PositionKeys[index], false);
        };

        AddGroupHeader(table, ref row, "Group_RemLayout",
            () => ClearOverride(o =>
            {
                o.Radius = o.Width = o.Height = null;
                o.Position = null;
                o.Opacity = o.DisplaySeconds = o.AnimationSpeed = null;
            }),
            () => CopyGlobalOverrides(o =>
            {
                o.Radius = _config.Radius;
                o.Width = _config.Width;
                o.Height = _config.Height;
                o.Position = _config.Position;
                o.Opacity = _config.Opacity;
                o.DisplaySeconds = _config.DisplaySeconds;
                o.AnimationSpeed = _config.AnimationSpeed;
            }));

        AddPageRow(table, row++, Strings.Get("Label_Radius"), _rnumRemRadius, 40);
        AddPageRow(table, row++, Strings.Get("Label_Width"), _rnumRemWidth, 40);
        AddPageRow(table, row++, Strings.Get("Label_Height"), _rnumRemHeight, 40);
        AddPageRow(table, row++, Strings.Get("Label_Position"), _cmbRemPosition, 40);
        AddPageRow(table, row++, Strings.Get("Label_Opacity"), _rnumRemOpacity, 40);
        AddPageRow(table, row++, Strings.Get("Label_DisplaySeconds"), _rnumRemSeconds, 40);
        AddPageRow(table, row++, Strings.Get("Label_AnimationSpeed"), _rnumRemAnimSpeed, 40);

        // Yazı tipleri grubu
        _rnumRemFontTitle = MakeNumber(8, 48, 1, 0);
        _rnumRemFontName = MakeNumber(8, 48, 1, 0);
        _rnumRemFontMsg = MakeNumber(8, 48, 1, 0);
        _rnumRemFontBtn = MakeNumber(8, 48, 1, 0);
        _rnumRemFontTitle.ValueChanged += (_, _) => SetReminderOverride(o => o.FontSizeTitle = (float)_rnumRemFontTitle.Value, false);
        _rnumRemFontName.ValueChanged += (_, _) => SetReminderOverride(o => o.FontSizeName = (float)_rnumRemFontName.Value, false);
        _rnumRemFontMsg.ValueChanged += (_, _) => SetReminderOverride(o => o.FontSizeMessage = (float)_rnumRemFontMsg.Value, false);
        _rnumRemFontBtn.ValueChanged += (_, _) => SetReminderOverride(o => o.FontSizeButton = (float)_rnumRemFontBtn.Value, false);

        AddGroupHeader(table, ref row, "Group_RemTypography",
            () => ClearOverride(o =>
            {
                o.FontSizeTitle = o.FontSizeName = o.FontSizeMessage = o.FontSizeButton = null;
            }),
            () => CopyGlobalOverrides(o =>
            {
                o.FontSizeTitle = _config.FontSizeTitle;
                o.FontSizeName = _config.FontSizeName;
                o.FontSizeMessage = _config.FontSizeMessage;
                o.FontSizeButton = _config.FontSizeButton;
            }));

        AddPageRow(table, row++, Strings.Get("Label_FontTitle"), _rnumRemFontTitle, 40);
        AddPageRow(table, row++, Strings.Get("Label_FontName"), _rnumRemFontName, 40);
        AddPageRow(table, row++, Strings.Get("Label_FontMessage"), _rnumRemFontMsg, 40);
        AddPageRow(table, row++, Strings.Get("Label_FontButton"), _rnumRemFontBtn, 40);

        // Ses ve avatar grubu
        _chkRemPlaySound = MakeCheck(Strings.Get("Check_PlaySound"));
        _chkRemPlaySound.CheckedChanged += (_, _) =>
        {
            if (_appearanceLoading || _loadingReminder) return;
            SetReminderOverride(o => o.PlaySound = _chkRemPlaySound.Checked, false);
        };

        _txtRemSound = MakeTextBox();
        _txtRemSound.TextChanged += (_, _) =>
        {
            if (_appearanceLoading || _loadingReminder) return;
            SetReminderOverride(o => o.SoundPath = _txtRemSound.Text.Trim(), false);
        };
        var browseSound = MakeSmallButton(Strings.Get("BtnBrowse"), 74);
        browseSound.Click += (_, _) =>
        {
            string before = _txtRemSound.Text;
            PickFile(_txtRemSound, Strings.Get("FileFilter_Sound") + "|" + Strings.Get("FileFilter_AllFiles"));
            if (string.Equals(before, _txtRemSound.Text, StringComparison.Ordinal))
                SetReminderOverride(o => o.SoundPath = _txtRemSound.Text.Trim(), false);
        };
        var listenSound = MakeSmallButton(Strings.Get("BtnListen"), 62);
        listenSound.Click += (_, _) =>
        {
            var path = ResolveCurrentAppearanceConfig().SoundPath;
            if (!string.IsNullOrWhiteSpace(path) && LaunchPolicy.LocalFileExists(path))
                NotificationSound.Play(path);
        };
        var soundRow = MakePathRow(_txtRemSound, browseSound, listenSound);

        _txtRemAvatar = MakeTextBox();
        _txtRemAvatar.TextChanged += (_, _) =>
        {
            if (_appearanceLoading || _loadingReminder) return;
            SetReminderOverride(o => o.AvatarImagePath = _txtRemAvatar.Text.Trim(), false);
        };
        var browseAvatar = MakeSmallButton(Strings.Get("BtnBrowse"), 74);
        browseAvatar.Click += (_, _) =>
        {
            string before = _txtRemAvatar.Text;
            PickFile(_txtRemAvatar, Strings.Get("FileFilter_Image") + "|" + Strings.Get("FileFilter_AllFiles"));
            if (string.Equals(before, _txtRemAvatar.Text, StringComparison.Ordinal))
                SetReminderOverride(o => o.AvatarImagePath = _txtRemAvatar.Text.Trim(), false);
        };
        var defaultAvatar = MakeSmallButton(Strings.Get("BtnDefaultAvatar"), 90);
        defaultAvatar.Click += (_, _) =>
        {
            _txtRemAvatar.Text = PopupRenderer.DefaultImageKey;
            SetReminderOverride(o => o.AvatarImagePath = _txtRemAvatar.Text.Trim(), false);
        };
        var avatarRow = MakePathRow(_txtRemAvatar, browseAvatar, defaultAvatar);

        AddGroupHeader(table, ref row, "Group_RemMedia",
            () => ClearOverride(o =>
            {
                o.PlaySound = null;
                o.SoundPath = null;
                o.AvatarImagePath = null;
                o.MsnLogoPath = null;
            }),
            () => CopyGlobalOverrides(o =>
            {
                o.PlaySound = _config.PlaySound;
                o.SoundPath = _config.SoundPath;
                o.AvatarImagePath = _config.AvatarImagePath;
                o.MsnLogoPath = _config.MsnLogoPath;
            }));

        AddPageRow(table, row++, string.Empty, _chkRemPlaySound, 36);
        AddPageRow(table, row++, Strings.Get("Label_SoundFile"), soundRow, 44);
        AddPageRow(table, row++, Strings.Get("Label_AvatarFile"), avatarRow, 44);

        // Preset eylemleri
        _btnRemSavePreset = MakeSmallButton(Strings.Get("Btn_RemSavePreset"), 170);
        _btnRemSavePreset.Margin = new Padding(0, 0, 8, 0);
        _btnRemUpdatePreset = MakeSmallButton(Strings.Get("Btn_RemUpdatePreset"), 140);
        _btnRemUpdatePreset.Margin = new Padding(0, 0, 8, 0);
        _btnRemSavePreset.Click += (_, _) => SaveCurrentAppearanceAsPreset();
        _btnRemUpdatePreset.Click += (_, _) => UpdateSelectedPresetFromEditor();

        var presetActions = MakeFlowRow(_btnRemSavePreset, _btnRemUpdatePreset);
        AddPageRow(table, row++, string.Empty, presetActions, 44);

        scroll.Controls.Add(table);
        page.Controls.Add(scroll);
        return page;
    }

    private ColorSwatch MakeReminderSwatch()
    {
        return new ColorSwatch
        {
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
            Height = 30,
            Margin = new Padding(0, 5, 8, 5),
        };
    }

    private void AddGroupHeader(TableLayoutPanel table, ref int row, string titleKey, Action reset, Action copyGlobal)
    {
        var title = new Label
        {
            Text = Strings.Get(titleKey),
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
            ForeColor = InkColor,
            Margin = new Padding(0, 8, 12, 0),
        };
        var resetButton = MakeSmallButton(Strings.Get("Btn_ResetGroup"), 82);
        resetButton.Margin = new Padding(0, 3, 6, 3);
        resetButton.Click += (_, _) => reset();
        var copyButton = MakeSmallButton(Strings.Get("Btn_CopyFromGlobal"), 138);
        copyButton.Margin = new Padding(0, 3, 0, 3);
        copyButton.Click += (_, _) => copyGlobal();

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Color.White,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
        };
        flow.Controls.Add(title);
        flow.Controls.Add(resetButton);
        flow.Controls.Add(copyButton);
        AddPageRow(table, row++, string.Empty, flow, 38);
    }

    private void SetReminderOverride(Action<AppearanceOverride> apply, bool refreshControls)
    {
        if (_appearanceLoading || _loadingReminder) return;
        _remOverride ??= new AppearanceOverride();
        apply(_remOverride);
        if (!_remOverride.HasLocalOverrides()) _remOverride = null;
        if (refreshControls)
            RefreshReminderAppearanceUi();
        else
        {
            UpdateReminderAppearanceBaseSelections();
            UpdateReminderAppearanceStatus();
            RefreshPreviewIfReminders();
        }
    }

    private void ClearOverride(Action<AppearanceOverride> clear)
    {
        if (_appearanceLoading || _loadingReminder) return;
        if (_remOverride != null)
        {
            clear(_remOverride);
            if (!_remOverride.HasLocalOverrides()) _remOverride = null;
        }
        RefreshReminderAppearanceUi();
        RefreshPreviewIfReminders();
    }

    private void CopyGlobalOverrides(Action<AppearanceOverride> copy)
    {
        if (_appearanceLoading || _loadingReminder) return;
        CollectValues();
        _remOverride ??= new AppearanceOverride();
        copy(_remOverride);
        RefreshReminderAppearanceUi();
        RefreshPreviewIfReminders();
    }

    private void OnReminderAppearanceBaseChanged()
    {
        int index = _cmbRemAppearanceBase.SelectedIndex;
        if (index == 0)
        {
            _remPresetId = null;
            _remOverride = null;
            _remUseGlobalColors = false;
        }
        else if (index == 1)
        {
            if (_store.Presets == null || _store.Presets.Count == 0)
            {
                RefreshReminderAppearanceUi();
                MessageBox.Show(this, Strings.Get("Msg_PresetNoPresets"),
                    Strings.Get("PresetManager_Title"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!_remPresetId.HasValue || !_store.Presets.Any(p => p != null && p.Id == _remPresetId.Value))
            {
                int presetIndex = _cmbRemPreset.SelectedIndex;
                if (presetIndex < 0 || presetIndex >= _remPresetIds.Count) presetIndex = 0;
                _remPresetId = _remPresetIds.Count > 0 ? _remPresetIds[presetIndex] : null;
            }
            _remOverride = null;
            _remUseGlobalColors = false;
        }
        else
        {
            var effective = ResolveCurrentAppearanceConfig();
            _remPresetId = null;
            _remOverride = AppearanceOverride.FromConfig(effective);
            _remUseGlobalColors = false;
        }

        RefreshReminderAppearanceUi();
        RefreshPreviewIfReminders();
    }

    private void OnReminderPresetChanged()
    {
        int index = _cmbRemPreset.SelectedIndex;
        if (index < 0 || index >= _remPresetIds.Count) return;
        _remPresetId = _remPresetIds[index];
        _remOverride = null;
        _remUseGlobalColors = false;
        RefreshReminderAppearanceUi();
        RefreshPreviewIfReminders();
    }

    private ThemePreset? CurrentReminderPreset()
    {
        if (!_remPresetId.HasValue) return null;
        return _store.Presets?.FirstOrDefault(p => p != null && p.Id == _remPresetId.Value);
    }

    private PopupConfig ResolveCurrentAppearanceConfig()
    {
        PopupConfig baseConfig = _config;
        var preset = CurrentReminderPreset();
        if (preset?.Config != null) baseConfig = preset.Config;
        return PopupConfigResolver.ResolveAppearanceFromBase(
            _config, baseConfig, _remOverride, _remUseGlobalColors);
    }

    private void RefreshReminderAppearanceUi()
    {
        if (_cmbRemAppearanceBase == null) return;

        bool wasLoading = _appearanceLoading;
        _appearanceLoading = true;
        try
        {
            if (_remPresetId.HasValue && CurrentReminderPreset() == null)
                _remPresetId = null;

            RefreshReminderPresetCombo();
            var effective = ResolveCurrentAppearanceConfig();

            _cmbRemTheme.SelectedIndex = ThemeCatalog.IndexOf(effective.Theme);
            if (_cmbRemTheme.SelectedIndex < 0) _cmbRemTheme.SelectedIndex = 0;

            _rswPrimary.Hex = effective.ColorPrimary;
            _rswSecondary.Hex = effective.ColorSecondary;
            _rswAccent.Hex = effective.ColorAccent;
            _rswText.Hex = effective.ColorText;
            _rswMessage.Hex = effective.ColorMessage;
            _rswBorder.Hex = effective.ColorBorder;

            _rnumRemRadius.Value = Clamp(effective.Radius, _rnumRemRadius);
            _rnumRemWidth.Value = Clamp(effective.Width, _rnumRemWidth);
            _rnumRemHeight.Value = Clamp(effective.Height, _rnumRemHeight);
            _rnumRemOpacity.Value = ClampFloat(effective.Opacity, _rnumRemOpacity, 1.0m);
            _rnumRemSeconds.Value = Clamp(effective.DisplaySeconds, _rnumRemSeconds);
            _rnumRemAnimSpeed.Value = Clamp(effective.AnimationSpeed, _rnumRemAnimSpeed);

            _rnumRemFontTitle.Value = ClampFloat(effective.FontSizeTitle, _rnumRemFontTitle, 19m);
            _rnumRemFontName.Value = ClampFloat(effective.FontSizeName, _rnumRemFontName, 22m);
            _rnumRemFontMsg.Value = ClampFloat(effective.FontSizeMessage, _rnumRemFontMsg, 17m);
            _rnumRemFontBtn.Value = ClampFloat(effective.FontSizeButton, _rnumRemFontBtn, 16m);

            int positionIndex = Array.IndexOf(PositionKeys, effective.Position);
            _cmbRemPosition.SelectedIndex = positionIndex < 0 ? 0 : positionIndex;

            _chkRemPlaySound.Checked = effective.PlaySound;
            _txtRemSound.Text = effective.SoundPath ?? string.Empty;
            _txtRemAvatar.Text = effective.AvatarImagePath ?? string.Empty;
            _chkRemUseGlobalColors.Checked = _remUseGlobalColors;

            UpdateReminderAppearanceBaseSelections();
            UpdateReminderAppearanceStatus();
        }
        finally
        {
            _appearanceLoading = wasLoading;
        }
    }

    private void RefreshReminderPresetCombo()
    {
        _remPresetIds.Clear();
        _cmbRemPreset.Items.Clear();
        if (_store.Presets != null)
        {
            foreach (var preset in _store.Presets)
            {
                if (preset == null) continue;
                _remPresetIds.Add(preset.Id);
                _cmbRemPreset.Items.Add(preset.Name);
            }
        }

        int selected = _remPresetId.HasValue ? _remPresetIds.IndexOf(_remPresetId.Value) : -1;
        _cmbRemPreset.SelectedIndex = selected >= 0 && selected < _cmbRemPreset.Items.Count ? selected : -1;
    }

    private void UpdateReminderAppearanceBaseSelections()
    {
        if (_cmbRemAppearanceBase == null) return;
        bool wasLoading = _appearanceLoading;
        _appearanceLoading = true;
        try
        {
            var preset = CurrentReminderPreset();
            int baseIndex = preset != null ? 1
                : (_remOverride?.HasLocalOverrides() == true ? 2 : 0);
            if (_cmbRemAppearanceBase.SelectedIndex != baseIndex)
                _cmbRemAppearanceBase.SelectedIndex = baseIndex;
            _cmbRemPreset.Enabled = baseIndex == 1 && _store.Presets.Count > 0;
            if (preset != null)
            {
                int presetIndex = _remPresetIds.IndexOf(preset.Id);
                if (presetIndex >= 0 && _cmbRemPreset.SelectedIndex != presetIndex)
                    _cmbRemPreset.SelectedIndex = presetIndex;
            }
        }
        finally
        {
            _appearanceLoading = wasLoading;
        }
    }

    private void UpdateReminderAppearanceStatus()
    {
        if (_lblRemAppearanceStatus == null) return;
        var preset = CurrentReminderPreset();
        int localCount = _remOverride?.CountLocalOverrides() ?? 0;
        if (preset != null)
        {
            _lblRemAppearanceStatus.Text = localCount > 0
                ? Strings.Get("Status_RemAppearancePresetWithOverrides", preset.Name, localCount)
                : Strings.Get("Status_RemAppearancePreset", preset.Name);
        }
        else if (localCount > 0)
        {
            _lblRemAppearanceStatus.Text = Strings.Get("Status_RemAppearanceCustom", localCount);
        }
        else
        {
            _lblRemAppearanceStatus.Text = Strings.Get("Status_RemAppearanceGlobal");
        }

        if (_btnRemUpdatePreset != null)
            _btnRemUpdatePreset.Enabled = preset != null;
    }

    private Reminder BuildEditorReminderDraft()
    {
        var draft = CaptureReminderDraft();
        var kind = (ScheduleKind)Math.Clamp(draft.KindIndex, 0, ReminderKindLabelKeys.Length - 1);
        var reminder = BuildDraftTemplate(draft, kind);
        reminder.Id = _editingReminder?.Id ?? Guid.Empty;
        reminder.Title = _txtRemTitle?.Text ?? string.Empty;
        reminder.Name = _txtRemName?.Text ?? string.Empty;
        reminder.Message = _txtRemMessage?.Text ?? string.Empty;
        reminder.ButtonText = _txtRemButton?.Text ?? string.Empty;
        reminder.ActionUrl = _txtRemAction?.Text ?? string.Empty;
        reminder.Enabled = draft.Enabled;
        reminder.PresetId = _remPresetId;
        reminder.AppearanceOverride = _remOverride?.HasLocalOverrides() == true ? _remOverride.Clone() : null;
        reminder.UseGlobalColorsWithTheme = _remUseGlobalColors;
        reminder.Actions = CloneEditorActions();
        reminder.Snooze = SnapshotSnoozeControls();
        reminder.TagIds = GetEditorTagIds();
        if (_editingReminder != null)
        {
            reminder.LastTriggeredAt = _editingReminder.LastTriggeredAt;
            reminder.TriggerCount = _editingReminder.TriggerCount;
            reminder.SnoozeCount = _editingReminder.SnoozeCount;
            reminder.SnoozeUntil = _editingReminder.SnoozeUntil;
        }
        return reminder;
    }
}
