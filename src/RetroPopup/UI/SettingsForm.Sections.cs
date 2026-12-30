using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using RetroPopup.Properties;
using RetroPopup.Services;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    // Uygulama bölümü
    private ComboBox _cmbLanguage = null!;
    private CheckBox _chkStartup = null!, _chkPaused = null!;
    private NumericUpDown _numSnooze = null!, _numSnooze2 = null!;
    private RoundedButton _btnUninstall = null!;

    private Control BuildGeneralSection()
    {
        var rows = MakeRows(46, 46, 46, 46, 46);

        _cmbTheme = MakeCombo(RetroPopup.Models.ThemeCatalog.GetDisplayNames());
        _cmbTheme.SelectedIndexChanged += (_, _) =>
        {
            if (_loading) return;
            ApplyTheme(GetSelectedThemeId());
        };

        _cmbPosition = MakeCombo(GetPositionNames());
        HookLive(_cmbPosition);

        _numRadius = MakeNumber(0, 60, 1, 0);
        _numWidth = MakeNumber(320, 1920, 10, 0);
        _numHeight = MakeNumber(180, 1080, 10, 0);
        HookLive(_numRadius);
        HookLive(_numWidth);
        HookLive(_numHeight);

        AddRow(rows, 0, Strings.Get("Label_Theme"), _cmbTheme);
        AddRow(rows, 1, Strings.Get("Label_Position"), _cmbPosition);
        AddRow(rows, 2, Strings.Get("Label_Radius"), _numRadius);
        AddRow(rows, 3, Strings.Get("Label_Width"), _numWidth);
        AddRow(rows, 4, Strings.Get("Label_Height"), _numHeight);

        var card = MakeCard(Strings.Get("Card_GeneralTitle"), Strings.Get("Card_GeneralSubtitle"), rows, 5 * 46);

        var info = new Label
        {
            Text = Strings.Get("Card_ScalingText"),
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 9f),
            TextAlign = ContentAlignment.MiddleLeft,
        };
        var infoCard = MakeCard(Strings.Get("Card_ScalingTitle"), string.Empty, info, 34);

        return MakeSection(card, infoCard);
    }

    private Control BuildTextSection()
    {
        var rows = MakeRows(46, 46, 46, 46);

        _txtTitle = MakeTextBox();
        _txtName = MakeTextBox();
        _txtMessage = MakeTextBox();
        _txtButton = MakeTextBox();
        HookLive(_txtTitle);
        HookLive(_txtName);
        HookLive(_txtMessage);
        HookLive(_txtButton);

        AddRow(rows, 0, Strings.Get("Label_Title"), _txtTitle);
        AddRow(rows, 1, Strings.Get("Label_Name"), _txtName);
        AddRow(rows, 2, Strings.Get("Label_Message"), _txtMessage);
        AddRow(rows, 3, Strings.Get("Label_ButtonText"), _txtButton);

        var card = MakeCard(Strings.Get("Card_TextsTitle"), Strings.Get("Card_TextsSubtitle"), rows, 4 * 46);
        return MakeSection(card);
    }

    private Control BuildColorSection()
    {
        var rows = MakeRows(46, 46, 46, 46, 46, 46, 52);

        _swPrimary = MakeSwatch();
        _swSecondary = MakeSwatch();
        _swAccent = MakeSwatch();
        _swText = MakeSwatch();
        _swMessage = MakeSwatch();
        _swBorder = MakeSwatch();

        AddRow(rows, 0, Strings.Get("Label_ColorPrimary"), _swPrimary);
        AddRow(rows, 1, Strings.Get("Label_ColorSecondary"), _swSecondary);
        AddRow(rows, 2, Strings.Get("Label_ColorAccent"), _swAccent);
        AddRow(rows, 3, Strings.Get("Label_ColorText"), _swText);
        AddRow(rows, 4, Strings.Get("Label_ColorMessage"), _swMessage);
        AddRow(rows, 5, Strings.Get("Label_ColorBorder"), _swBorder);

        var reset = MakeSmallButton(Strings.Get("BtnResetColors"), 196);
        reset.Anchor = AnchorStyles.None;
        reset.Click += (_, _) => ApplyTheme(_config.Theme);
        rows.Controls.Add(reset, 0, 6);
        rows.SetColumnSpan(reset, 2);

        var card = MakeCard(Strings.Get("Card_ColorsTitle"), Strings.Get("Card_ColorsSubtitle"), rows, 6 * 46 + 52);
        return MakeSection(card);
    }

    private Control BuildMediaSection()
    {
        var rows = MakeRows(46, 46, 104);

        _chkUseAvatar = MakeCheck(Strings.Get("Check_UseAvatar"));
        _txtAvatar = MakeTextBox();

        var browseAvatar = MakeSmallButton(Strings.Get("BtnBrowse"), 74);
        browseAvatar.Click += (_, _) =>
        {
            PickFile(_txtAvatar, Strings.Get("FileFilter_Image") + "|" + Strings.Get("FileFilter_AllFiles"));
            if (!string.IsNullOrWhiteSpace(_txtAvatar.Text))
                _chkUseAvatar.Checked = true;
        };
        var defaultAvatar = MakeSmallButton(Strings.Get("BtnDefaultAvatar"), 90);
        defaultAvatar.Click += (_, _) => ResetAvatarToDefault();

        _avatarPreview = new PictureBox
        {
            SizeMode = PictureBoxSizeMode.Zoom,
            BackColor = Color.FromArgb(247, 249, 252),
            BorderStyle = BorderStyle.FixedSingle,
            Size = new Size(88, 88),
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, 8, 0, 8),
        };

        AddRow(rows, 0, string.Empty, _chkUseAvatar);
        AddRow(rows, 1, Strings.Get("Label_AvatarFile"), MakePathRow(_txtAvatar, browseAvatar, defaultAvatar));
        AddRow(rows, 2, Strings.Get("Label_AvatarPreview"), _avatarPreview);

        HookLive(_chkUseAvatar);
        HookLive(_txtAvatar);

        var imagesCard = MakeCard(Strings.Get("Card_ImagesTitle"), Strings.Get("Card_ImagesSubtitle"), rows, 2 * 46 + 104);

        var soundRows = MakeRows(46, 46);
        _chkPlaySound = MakeCheck(Strings.Get("Check_PlaySound"));
        _txtSound = MakeTextBox();
        var browseSound = MakeSmallButton(Strings.Get("BtnBrowse"), 74);
        browseSound.Click += (_, _) => PickFile(_txtSound, Strings.Get("FileFilter_Sound") + "|" + Strings.Get("FileFilter_AllFiles"));
        var listen = MakeSmallButton(Strings.Get("BtnListen"), 62);
        listen.Click += (_, _) => PlaySoundPreview();

        AddRow(soundRows, 0, string.Empty, _chkPlaySound);
        AddRow(soundRows, 1, Strings.Get("Label_SoundFile"), MakePathRow(_txtSound, browseSound, listen));

        HookLive(_chkPlaySound);
        HookLive(_txtSound);

        var soundCard = MakeCard(Strings.Get("Card_SoundTitle"), Strings.Get("Card_SoundSubtitle"), soundRows, 2 * 46);

        return MakeSection(imagesCard, soundCard);
    }

    private Control BuildBehaviorSection()
    {
        var timing = MakeRows(46, 46, 46);
        _numSeconds = MakeNumber(0, 120, 1, 0);
        _numAnimSpeed = MakeNumber(1, 80, 1, 0);
        _numOpacity = MakeNumber(0.1m, 1.0m, 0.05m, 2);
        HookLive(_numSeconds);
        HookLive(_numAnimSpeed);
        HookLive(_numOpacity);

        AddRow(timing, 0, Strings.Get("Label_DisplaySeconds"), _numSeconds);
        AddRow(timing, 1, Strings.Get("Label_AnimationSpeed"), _numAnimSpeed);
        AddRow(timing, 2, Strings.Get("Label_Opacity"), _numOpacity);
        var timingCard = MakeCard(Strings.Get("Card_TimingTitle"), Strings.Get("Card_TimingSubtitle"), timing, 3 * 46);

        var fonts = MakeRows(46, 46, 46, 46);
        _numFontTitle = MakeNumber(8, 48, 1, 0);
        _numFontName = MakeNumber(8, 48, 1, 0);
        _numFontMsg = MakeNumber(8, 48, 1, 0);
        _numFontBtn = MakeNumber(8, 48, 1, 0);
        HookLive(_numFontTitle);
        HookLive(_numFontName);
        HookLive(_numFontMsg);
        HookLive(_numFontBtn);

        AddRow(fonts, 0, Strings.Get("Label_FontTitle"), _numFontTitle);
        AddRow(fonts, 1, Strings.Get("Label_FontName"), _numFontName);
        AddRow(fonts, 2, Strings.Get("Label_FontMessage"), _numFontMsg);
        AddRow(fonts, 3, Strings.Get("Label_FontButton"), _numFontBtn);
        var fontCard = MakeCard(Strings.Get("Card_FontsTitle"), Strings.Get("Card_FontsSubtitle"), fonts, 4 * 46);

        return MakeSection(timingCard, fontCard);
    }

    // ===== UYGULAMA BÖLÜMÜ =====

    private Control BuildAppSection()
    {
        var rows = MakeRows(46, 46, 46, 46, 46, 46);
        _chkStartup = MakeCheck(Strings.Get("Check_AppStartup"));
        _chkPaused = MakeCheck(Strings.Get("Check_AppPaused"));
        _numSnooze = MakeNumber(1, 240, 1, 0);
        _numSnooze2 = MakeNumber(0, 1440, 5, 0);
        _cmbLanguage = MakeCombo(Strings.SupportedLanguages.Select(lang => lang.DisplayName).ToArray());
        _cmbLanguage.SelectedIndexChanged += (_, _) => OnLanguageSelectionChanged();

        _btnUninstall = MakeSmallButton(Strings.Get("BtnUninstall"), 150);
        _btnUninstall.Anchor = AnchorStyles.Left;
        _btnUninstall.Click += (_, _) => ConfirmAndUninstall();

        AddRow(rows, 0, Strings.Get("Label_Language"), _cmbLanguage);
        AddRow(rows, 1, string.Empty, _chkStartup);
        AddRow(rows, 2, string.Empty, _chkPaused);
        AddRow(rows, 3, Strings.Get("Label_Snooze1"), _numSnooze);
        AddRow(rows, 4, Strings.Get("Label_Snooze2"), _numSnooze2);
        AddRow(rows, 5, Strings.Get("Label_Uninstall"), _btnUninstall);

        var card = MakeCard(Strings.Get("Card_AppTitle"), Strings.Get("Card_AppSubtitle"), rows, 6 * 46);

        var info = new Label
        {
            Text = Strings.Get("Info_AppStartup"),
            Dock = DockStyle.Fill,
            BackColor = Color.White,
            ForeColor = MutedColor,
            Font = new Font("Segoe UI", 9f),
            TextAlign = ContentAlignment.TopLeft,
        };
        var infoCard = MakeCard(Strings.Get("Card_HowItWorksTitle"), string.Empty, info, 128);

        return MakeSection(card, infoCard);
    }

    private void ConfirmAndUninstall()
    {
        var result = MessageBox.Show(this,
            Strings.Get("Msg_UninstallConfirmBody"),
            Strings.Get("Msg_UninstallConfirmTitle"),
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2);
        if (result != DialogResult.Yes) return;

        if (!UninstallerManager.TryLaunchUninstall())
        {
            MessageBox.Show(this,
                Strings.Get("Msg_UninstallManualBody"),
                Strings.Get("Msg_UninstallManualTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        // Kaldırma betiği kayıtları ve AppData'yu temizleyebilsin diye uygulamayı hemen kapat.
        Environment.Exit(0);
    }

    // ===== DEĞER YÖNETİMİ =====

    private void HookLive(Control control)
    {
        switch (control)
        {
            case TextBox textBox:
                textBox.TextChanged += (_, _) => OnLiveChange();
                break;
            case NumericUpDown number:
                number.ValueChanged += (_, _) => OnLiveChange();
                break;
            case ComboBox combo:
                combo.SelectedIndexChanged += (_, _) => OnLiveChange();
                break;
            case CheckBox check:
                check.CheckedChanged += (_, _) => OnLiveChange();
                break;
            case ColorSwatch swatch:
                swatch.ValueChanged += (_, _) => OnLiveChange();
                break;
        }
    }

    private void OnLiveChange()
    {
        if (_loading) return;
        CollectValues();
        RefreshPreview();
    }

    private string GetSelectedThemeId()
    {
        int index = _cmbTheme.SelectedIndex;
        return index >= 0 && index < RetroPopup.Models.ThemeCatalog.ThemeIds.Count
            ? RetroPopup.Models.ThemeCatalog.ThemeIds[index]
            : _config.Theme;
    }

    private void ApplyTheme(string theme)
    {
        _config.Theme = RetroPopup.Models.ThemeCatalog.Normalize(theme);
        _config.ApplyThemeDefaults();

        _loading = true;
        ApplyThemeToSwatches();
        _loading = false;

        OnLiveChange();
    }

    private void ApplyThemeToSwatches()
    {
        _swPrimary.Hex = _config.ColorPrimary;
        _swSecondary.Hex = _config.ColorSecondary;
        _swAccent.Hex = _config.ColorAccent;
        _swText.Hex = _config.ColorText;
        _swMessage.Hex = _config.ColorMessage;
        _swBorder.Hex = _config.ColorBorder;
    }
}
