using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using RetroPopup.Properties;

using RetroPopup.Models;
using RetroPopup.Rendering;
using RetroPopup.Services;

namespace RetroPopup.UI;

public sealed partial class SettingsForm
{
    // ===== CANLI DİL DEĞİŞİMİ =====

    private void OnLanguageSelectionChanged()
    {
        if (_loading) return;

        int languageIndex = _cmbLanguage.SelectedIndex;
        if (languageIndex < 0 || languageIndex >= Strings.SupportedLanguages.Length) return;

        string code = Strings.SupportedLanguages[languageIndex].Code;
        _config.Language = code;
        if (string.Equals(code, Strings.CurrentLanguageCode, StringComparison.Ordinal)) return;

        CollectValues();
        Strings.ApplyLanguage(code);
        LocalizeDefaultTexts();
        LanguagePreviewChanged?.Invoke(code);
        RebuildUiForLanguage();
    }

    private void RevertLanguagePreview()
    {
        if (string.Equals(Strings.CurrentLanguageCode, _initialLanguageCode, StringComparison.Ordinal)) return;
        Strings.ApplyLanguage(_initialLanguageCode);
        LanguagePreviewChanged?.Invoke(_initialLanguageCode);
    }

    /// <summary>
    /// Varsayılan metinler (kullanıcı değiştirmediyse) yeni dile çevrilir.
    /// Kullanıcının elle yazdığı özel metinlere dokunulmaz.
    /// </summary>
    private void LocalizeDefaultTexts()
    {
        _config.Title = Strings.LocalizeDefault("PopupConfig_DefaultTitle", _config.Title);
        _config.Message = Strings.LocalizeDefault("PopupConfig_DefaultMessage", _config.Message);
        _config.ButtonText = Strings.LocalizeDefault("PopupConfig_DefaultButtonText", _config.ButtonText);

        foreach (var reminder in _store.Reminders)
            ReminderActionSync.LocalizeDefaults(reminder);
    }

    /// <summary>
    /// Ayarlar penceresinin tüm kontrollerini aktif dilin dizgileriyle baştan kurar;
    /// kullanıcının girdiği değerler ve açık bölüm korunur.
    /// </summary>
    private void RebuildUiForLanguage()
    {
        var draft = CaptureReminderDraft();
        // Kontrollerde hâlâ eski dildeki varsayılanlar var; çevrilmezse geri yazılırlar.
        draft.Title = ReminderActionSync.LocalizeTitle(draft.Title);
        draft.Message = ReminderActionSync.LocalizeMessage(draft.Message);
        draft.ButtonText = ReminderActionSync.LocalizeButton(draft.ButtonText);
        ReminderActionSync.LocalizeLabels(draft.Actions);

        bool moreOpen = _remMoreOpen;
        string section = _currentSection;

        SuspendLayout();
        try
        {
            _previewAvatar?.Dispose();
            _previewAvatar = null;
            _previewAvatarPath = string.Empty;

            var oldControls = new List<Control>();
            foreach (Control control in Controls) oldControls.Add(control);
            Controls.Clear();
            foreach (Control control in oldControls) control.Dispose();

            _navItems.Clear();
            _sections.Clear();

            Text = Strings.Get("SettingsTitle");
            _remMoreOpen = false; // yeni kart kapalı kurulur
            BuildUi();
            LoadValues();
            InitializeRemindersUi();
            RestoreReminderDraft(draft);
            SetRemindersMore(moreOpen);
            SelectSection(_sections.ContainsKey(section) ? section : SectionGeneral);
            RefreshPreview();

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;
        }
        finally
        {
            ResumeLayout(true);
            Invalidate(true);
        }
    }

    private void LoadValues()
    {
        _loading = true;

        int languageIndex = Array.FindIndex(Strings.SupportedLanguages,
            lang => string.Equals(lang.Code, Strings.NormalizeLanguageCode(_config.Language), StringComparison.Ordinal));
        _cmbLanguage.SelectedIndex = languageIndex < 0 ? 0 : languageIndex;

        _cmbTheme.SelectedIndex = RetroPopup.Models.ThemeCatalog.IndexOf(_config.Theme);
        if (_cmbTheme.SelectedIndex < 0) _cmbTheme.SelectedIndex = 0;

        int positionIndex = Array.IndexOf(PositionKeys, _config.Position);
        _cmbPosition.SelectedIndex = positionIndex < 0 ? 0 : positionIndex;

        _numRadius.Value = Clamp(_config.Radius, _numRadius);
        _numWidth.Value = Clamp(_config.Width, _numWidth);
        _numHeight.Value = Clamp(_config.Height, _numHeight);
        _numSeconds.Value = Clamp(_config.DisplaySeconds, _numSeconds);
        _numAnimSpeed.Value = Clamp(_config.AnimationSpeed, _numAnimSpeed);
        _numOpacity.Value = ClampFloat(_config.Opacity, _numOpacity, 1.0m);
        _numFontTitle.Value = ClampFloat(_config.FontSizeTitle, _numFontTitle, 19m);
        _numFontName.Value = ClampFloat(_config.FontSizeName, _numFontName, 22m);
        _numFontMsg.Value = ClampFloat(_config.FontSizeMessage, _numFontMsg, 17m);
        _numFontBtn.Value = ClampFloat(_config.FontSizeButton, _numFontBtn, 16m);

        _txtTitle.Text = _config.Title;
        _txtName.Text = _config.Name;
        _txtMessage.Text = _config.Message;
        _txtButton.Text = _config.ButtonText;

        bool useAvatar = !string.IsNullOrWhiteSpace(_config.AvatarImagePath);
        _txtAvatar.Text = useAvatar ? _config.AvatarImagePath : PopupRenderer.DefaultImageKey;
        _txtSound.Text = _config.SoundPath;

        _chkUseAvatar.Checked = useAvatar;
        _chkPlaySound.Checked = _config.PlaySound;

        ApplyThemeToSwatches();

        _chkStartup.Checked = _startupWithWindows;
        _chkPaused.Checked = _store.Paused;
        _numSnooze.Value = Clamp(Math.Clamp(_store.SnoozeMinutes, 1, 240), _numSnooze);
        _numSnooze2.Value = Clamp(Math.Clamp(_store.SnoozeMinutesSecondary, 0, 1440), _numSnooze2);

        _loading = false;
    }

    private void CollectValues()
    {
        int languageIndex = _cmbLanguage.SelectedIndex;
        if (languageIndex >= 0 && languageIndex < Strings.SupportedLanguages.Length)
            _config.Language = Strings.SupportedLanguages[languageIndex].Code;

        _config.Theme = GetSelectedThemeId();

        int positionIndex = _cmbPosition.SelectedIndex;
        _config.Position = positionIndex >= 0 && positionIndex < PositionKeys.Length
            ? PositionKeys[positionIndex]
            : "BottomRight";

        _config.Radius = (int)_numRadius.Value;
        _config.Width = (int)_numWidth.Value;
        _config.Height = (int)_numHeight.Value;
        _config.DisplaySeconds = (int)_numSeconds.Value;
        _config.AnimationSpeed = (int)_numAnimSpeed.Value;
        _config.Opacity = (float)_numOpacity.Value;
        _config.FontSizeTitle = (float)_numFontTitle.Value;
        _config.FontSizeName = (float)_numFontName.Value;
        _config.FontSizeMessage = (float)_numFontMsg.Value;
        _config.FontSizeButton = (float)_numFontBtn.Value;

        _config.Title = _txtTitle.Text;
        _config.Name = _txtName.Text;
        _config.Message = _txtMessage.Text;
        _config.ButtonText = _txtButton.Text;

        if (!_chkUseAvatar.Checked)
        {
            _config.AvatarImagePath = string.Empty;
        }
        else
        {
            string avatarPath = _txtAvatar.Text.Trim();
            _config.AvatarImagePath = string.IsNullOrWhiteSpace(avatarPath) ||
                                      string.Equals(avatarPath, PopupRenderer.DefaultImageKey, StringComparison.OrdinalIgnoreCase)
                ? PopupRenderer.DefaultImageKey
                : avatarPath;
        }
        _config.SoundPath = _txtSound.Text.Trim();
        _config.PlaySound = _chkPlaySound.Checked;

        _config.ColorPrimary = _swPrimary.Hex;
        _config.ColorSecondary = _swSecondary.Hex;
        _config.ColorAccent = _swAccent.Hex;
        _config.ColorText = _swText.Hex;
        _config.ColorMessage = _swMessage.Hex;
        _config.ColorBorder = _swBorder.Hex;

        _store.Paused = _chkPaused.Checked;
        _store.SnoozeMinutes = (int)_numSnooze.Value;
        _store.SnoozeMinutesSecondary = (int)_numSnooze2.Value;
    }

    private ResolvedPopup ResolveEditorDisplay(bool sample)
    {
        var draft = BuildEditorReminderDraft();
        return PopupConfigResolver.ResolveForDisplay(_config, draft, _store, sample: sample);
    }

    private void RefreshPreview()
    {
        bool reminderPreview = _currentSection == SectionReminders && _remTabs != null;
        ResolvedPopup? resolved = reminderPreview ? ResolveEditorDisplay(sample: true) : null;
        PopupConfig previewConfig = resolved?.Config ?? _config;
        _preview.Config = previewConfig;
        _preview.Actions = resolved?.Actions;
        _preview.Snoozes = resolved?.Snoozes;

        if (!string.Equals(_previewAvatarPath, previewConfig.AvatarImagePath, StringComparison.OrdinalIgnoreCase))
        {
            _previewAvatarPath = previewConfig.AvatarImagePath;
            _avatarPreview.Image = null;
            _previewAvatar?.Dispose();
            _previewAvatar = PopupRenderer.LoadImage(previewConfig.AvatarImagePath);
            _avatarPreview.Image = _previewAvatar;
            _preview.Avatar = _previewAvatar;
        }
        _preview.Avatar = _previewAvatar;

        if (reminderPreview)
        {
            string hint = Strings.Get("PreviewHint_Reminder");
            if (resolved != null && resolved.UnknownPlaceholders.Count > 0)
                hint += "  -  " + Strings.Get("Hint_UnknownPlaceholder",
                    string.Join(", ", resolved.UnknownPlaceholders.Select(k => "{" + k + "}")));
            _previewHint.Text = hint;
        }
        else
        {
            int positionIndex = Array.IndexOf(PositionKeys, previewConfig.Position);
            string positionName = positionIndex >= 0 && positionIndex < PositionKeys.Length
                ? Strings.Get("Pos_" + PositionKeys[positionIndex])
                : Strings.Get("Pos_BottomRight");
            _previewHint.Text = $"{previewConfig.Width} x {previewConfig.Height} px  -  {positionName}";
        }

        _preview.Invalidate();
    }

    private void RefreshPreviewIfReminders()
    {
        if (_currentSection == SectionReminders && _preview != null)
            RefreshPreview();
    }

    /// <summary>Test popup'i icin etkin gorunum: baska bolumde global, Hatirlaticilar'da cozumlenmis.</summary>
    private ResolvedPopup BuildResolvedPreviewDisplay()
    {
        CollectValues();
        if (_currentSection == SectionReminders && _remTabs != null)
            return ResolveEditorDisplay(sample: true);
        return new ResolvedPopup { Config = _config.Clone(), Actions = new List<PopupActionItem>(), Snoozes = new List<PopupSnoozeItem>() };
    }

    private void ResetAvatarToDefault()
    {
        _chkUseAvatar.Checked = true;
        _txtAvatar.Text = PopupRenderer.DefaultImageKey;
        OnLiveChange();
    }

    private void PickFile(TextBox box, string filter)
    {
        using var dlg = new OpenFileDialog { Filter = filter, Title = Strings.Get("Dialog_SelectFile") };
        string current = PopupRenderer.ResolveImagePath(box.Text);
        if (!LaunchPolicy.IsNetworkPath(box.Text) && File.Exists(current))
        {
            try
            {
                dlg.InitialDirectory = Path.GetDirectoryName(current);
                dlg.FileName = Path.GetFileName(current);
            }
            catch { }
        }
        if (dlg.ShowDialog(this) == DialogResult.OK)
            box.Text = dlg.FileName;
    }

    private void PlaySoundPreview()
    {
        var path = _txtSound.Text.Trim();
        if (!LaunchPolicy.LocalFileExists(path)) return;
        NotificationSound.Play(path);
    }
}
