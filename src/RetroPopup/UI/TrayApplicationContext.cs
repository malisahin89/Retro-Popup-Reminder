using System.Diagnostics;
using System.IO;
using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;
using RetroPopup.Properties;

using RetroPopup.Models;
using RetroPopup.Services;

namespace RetroPopup.UI;

/// <summary>
/// Gizli tepsi uygulaması: zamanlayıcıyı ve popup kuyruğunu yönetir, ayarlar
/// penceresini açar. Uygulamanın ana formu yoktur; popup'lar kapanınca süreç çalışmaya devam eder.
/// </summary>
internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly Control _invoker = new();
    private readonly ContextMenuStrip _menu = new();
    private readonly NotifyIcon _tray;
    private readonly ReminderScheduler _scheduler;
    private readonly EventWaitHandle _showSettingsEvent;
    private readonly RegisteredWaitHandle _showSettingsWait;
    private readonly ReminderPopupQueue _queue = new();

    private ToolStripMenuItem _menuPause = null!;
    private ToolStripMenuItem _menuStartup = null!;
    private Font? _menuBoldFont;
    private string _appliedLanguage = Strings.DefaultLanguageCode;

    private PopupConfig _style;
    private ReminderStore _store;
    private Icon _icon;
    private Program.PopupForm? _activePopup;
    private Guid? _activeReminderId;
    private SettingsForm? _settingsForm;
    private bool _exiting;

    public TrayApplicationContext()
    {
        _appliedLanguage = Strings.CurrentLanguageCode;
        _style = ConfigManager.Load();
        _store = ReminderStoreManager.Load();
        ReminderStoreManager.Normalize(_store);

        // UI thread'e dışarıdan (thread pool) iş postalayabilmek için gizli pencere.
        _ = _invoker.Handle;

        BuildMenu();

        _icon = AppIcon.Create() ?? (Icon)SystemIcons.Application.Clone();
        _tray = new NotifyIcon
        {
            Icon = _icon,
            Text = Strings.Get("AppTitle"),
            Visible = true,
            ContextMenuStrip = _menu,
        };
        _tray.DoubleClick += (_, _) => OpenSettings(SettingsForm.SectionGeneral);

        _scheduler = new ReminderScheduler(() => _store, TrySaveStore, PostToUi);
        _scheduler.ReminderDue += OnReminderDue;
        _scheduler.Start();

        _showSettingsEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowSettingsEventName);
        _showSettingsWait = ThreadPool.RegisterWaitForSingleObject(
            _showSettingsEvent,
            (_, _) => { if (!_exiting) PostToUi(() => OpenSettings(SettingsForm.SectionGeneral)); },
            null,
            Timeout.Infinite,
            executeOnlyOnce: false);

        RefreshTrayState();
    }

    /// <summary>Uygulama ikinci kez başlatıldığında mevcut örneğe "ayarları göster" sinyali gönderir.</summary>
    public void Start(bool openSettings)
    {
        if (openSettings)
            PostToUi(() => OpenSettings(SettingsForm.SectionGeneral));
    }

    // ===== TEPsi MENÜSÜ =====

    private void BuildMenu()
    {
        while (_menu.Items.Count > 0)
        {
            var old = _menu.Items[0];
            _menu.Items.RemoveAt(0);
            old.Dispose();
        }

        _menuPause = new ToolStripMenuItem(Strings.Get("Tray_Pause"));
        _menuPause.Click += (_, _) => TogglePause();
        _menuStartup = new ToolStripMenuItem(Strings.Get("Tray_Startup"));
        _menuStartup.Click += (_, _) => ToggleStartup();

        _menuBoldFont?.Dispose();
        _menuBoldFont = new Font(SystemFonts.MenuFont ?? Control.DefaultFont, FontStyle.Bold);
        var open = new ToolStripMenuItem(Strings.Get("Tray_OpenSettings")) { Font = _menuBoldFont };
        open.Click += (_, _) => OpenSettings(SettingsForm.SectionGeneral);
        _menu.Items.Add(open);

        var reminders = new ToolStripMenuItem(Strings.Get("Tray_Reminders"));
        reminders.Click += (_, _) => OpenSettings(SettingsForm.SectionReminders);
        _menu.Items.Add(reminders);

        var test = new ToolStripMenuItem(Strings.Get("Tray_TestPopup"));
        test.Click += (_, _) => ShowTestPopup();
        _menu.Items.Add(test);

        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_menuPause);
        _menu.Items.Add(_menuStartup);
        _menu.Items.Add(new ToolStripSeparator());

        var exit = new ToolStripMenuItem(Strings.Get("Tray_Exit"));
        exit.Click += (_, _) => ExitApp();
        _menu.Items.Add(exit);
    }

    private void RefreshTrayState()
    {
        if (_exiting) return;

        _menuPause.Checked = _store.Paused;
        _menuStartup.Checked = StartupManager.IsEnabled();
        _tray.Text = _store.Paused ? Strings.Get("Tray_TextPaused") : Strings.Get("Tray_TextActive");
    }

    private void TogglePause()
    {
        bool newPaused = !_store.Paused;
        _store.Paused = newPaused;

        if (!newPaused)
            SuppressMissed(DateTime.Now);

        TrySaveStore();
        _scheduler.OnResumedFromPause();
        RefreshTrayState();

        if (!newPaused) PumpQueue();
    }

    private void ToggleStartup()
    {
        try
        {
            StartupManager.SetEnabled(!StartupManager.IsEnabled());
        }
        catch
        {
            // Kayıt defterine erişilemiyorsa sessizce devam et.
        }
        RefreshTrayState();
    }

    /// <summary>Duraklatma sırasında kaçırılan tetiklemeler devam edince toplu gösterilmesin.</summary>
    private void SuppressMissed(DateTime now)
    {
        foreach (var r in _store.Reminders)
        {
            if (!r.Enabled) continue;
            if (!r.LastTriggeredAt.HasValue || r.LastTriggeredAt.Value < now)
                r.LastTriggeredAt = now;
            r.PendingTriggers?.RemoveAll(p => p.DueAt <= now);
        }
    }

    private bool _saveErrorNotified;

    private void TrySaveStore()
    {
        try
        {
            ReminderStoreManager.Save(_store);
            _saveErrorNotified = false;
        }
        catch (Exception ex)
        {
            // Her başarısız denemede balon göstermemek için tek seferlik uyarı.
            if (_saveErrorNotified) return;
            _saveErrorNotified = true;
            string message = ex.Message;
            PostToUi(() => _tray.ShowBalloonTip(6000, Strings.Get("Msg_SaveErrorTitle"),
                Strings.Get("Msg_SaveErrorBody", message), ToolTipIcon.Warning));
        }
    }

    // ===== POPUP KUYRUĞU =====

    private void OnReminderDue(ReminderDueEventArgs e)
    {
        if (_exiting) return;
        if (_queue.TryEnqueue(e.Reminder, e.SnoozeReopened, _activeReminderId))
            PumpQueue();
    }

    private void PumpQueue()
    {
        if (_exiting || _activePopup != null) return;
        if (_queue.Count == 0) return;

        var queued = _queue.Dequeue();
        var reminder = queued.Reminder;

        var resolved = PopupConfigResolver.ResolveForDisplay(_style, reminder, _store);
        var cfg = resolved.Config;

        Guid reminderId = reminder.Id;
        Action<PopupSnoozeItem> onSnoozeItem = item =>
        {
            if (item == null) return;
            ApplySnoozeSeconds(reminderId, item.Seconds);
        };
        Action<PopupActionItem> onActionItem = action => ExecuteAction(reminderId, action);

        var popup = new Program.PopupForm(cfg, 0, 0, null, null, queued.SnoozeReopened,
            resolved, onActionItem, onSnoozeItem);

        // Popup yaşam döngüsü olaylarını zincir motoruna ilet.
        popup.PopupOpened += () => DispatchChainEvent(reminderId, ChainEventKind.Opened);
        popup.PopupClosed += () => DispatchChainEvent(reminderId, ChainEventKind.Closed);
        popup.PopupAutoDismissed += () => DispatchChainEvent(reminderId, ChainEventKind.AutoDismissed);
        popup.PopupSnoozed += _ => DispatchChainEvent(reminderId, ChainEventKind.Snoozed);
        popup.PopupActionInvoked += () => DispatchChainEvent(reminderId, ChainEventKind.ActionInvoked);
        popup.PopupSnoozeReopened += () => DispatchChainEvent(reminderId, ChainEventKind.SnoozeReopened);

        popup.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_activePopup, popup))
            {
                _activePopup = null;
                _activeReminderId = null;
            }
            try { popup.Dispose(); } catch { }
            // Yeniden girişi ve iç içe modal yığılmasını önlemek için sıradakini asenkron aç.
            if (!_exiting) PostToUi(PumpQueue);
        };

        _activePopup = popup;
        _activeReminderId = reminderId;
        // Ayarlar penceresi açıkken (modal) popup görünmüyordu; sahibine bağlı
        // modal olarak göster ki pencerenin üzerinde ve etkileşimli kalsın.
        if (_settingsForm != null)
            popup.ShowDialog(_settingsForm);
        else
            popup.Show();
    }

    private void ApplySnoozeSeconds(Guid reminderId, int seconds)
    {
        var reminder = _store.Reminders.FirstOrDefault(r => r.Id == reminderId);
        if (reminder == null) return;

        var custom = reminder.Snooze;
        if (custom != null && !custom.UseGlobal && custom.MaxCount > 0 &&
            Math.Max(0, reminder.SnoozeCount) >= custom.MaxCount)
            return;

        reminder.SnoozeCount = Math.Max(0, reminder.SnoozeCount) + 1;
        reminder.SnoozeUntil = DateTime.Now.AddSeconds(Math.Max(1, seconds));
        TrySaveStore();
        _scheduler.Reschedule();
        RefreshTrayState();
    }

    private void ExecuteAction(Guid reminderId, PopupActionItem action)
    {
        if (action == null) return;
        switch (action.Kind)
        {
            case ReminderActionKind.Url:
                if (!string.IsNullOrWhiteSpace(action.Target))
                    OpenUrl(action.Target.Trim());
                break;

            case ReminderActionKind.Program:
                RunProgram(action);
                break;

            case ReminderActionKind.FileOrFolder:
                OpenFileOrFolder(action);
                break;

            case ReminderActionKind.Close:
                break;

            case ReminderActionKind.Snooze:
                ApplySnoozeSeconds(reminderId, action.SnoozeSeconds);
                DispatchChainEvent(reminderId, ChainEventKind.Snoozed);
                break;

            case ReminderActionKind.CloseAll:
                CloseAllPopups();
                break;
        }
    }

    private void RunProgram(PopupActionItem action)
    {
        string target = Environment.ExpandEnvironmentVariables((action.Target ?? string.Empty).Trim());
        if (target.Length == 0) return;
        string args = action.Arguments ?? string.Empty;

        string confirmText = Strings.Get("Action_ConfirmProgramBody",
            string.IsNullOrWhiteSpace(action.Label) ? target : action.Label, target, args);
        DialogResult answer = MessageBox.Show(confirmText, Strings.Get("Action_ConfirmProgramTitle"),
            MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = target,
                Arguments = args,
                UseShellExecute = true,
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(Strings.Get("Action_ProgramErrorBody", target, ex.Message),
                Strings.Get("Action_ErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OpenFileOrFolder(PopupActionItem action)
    {
        string target = Environment.ExpandEnvironmentVariables((action.Target ?? string.Empty).Trim());
        if (target.Length == 0) return;

        if (!File.Exists(target) && !Directory.Exists(target))
        {
            MessageBox.Show(Strings.Get("Action_TargetMissingBody", target),
                Strings.Get("Action_WarningTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(Strings.Get("Action_FileErrorBody", target, ex.Message),
                Strings.Get("Action_ErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void CloseAllPopups()
    {
        _queue.Clear();
        try { _activePopup?.Dismiss(); } catch { }
    }

    /// <summary>Bir popup olayını zincir motoruna iletir; değişiklik varsa kaydeder ve zamanlayıcıyı uyarır.</summary>
    private void DispatchChainEvent(Guid sourceId, ChainEventKind evt)
    {
        if (_exiting) return;
        if (_store.Paused) return;
        var source = _store.Reminders.FirstOrDefault(r => r.Id == sourceId);
        if (source == null || !source.Enabled) return;

        bool changed = ChainEngine.ApplySourceEvent(_store, sourceId, evt, DateTime.Now);
        if (!changed) return;

        TrySaveStore();
        _scheduler.Reschedule();
    }

    private void ShowTestPopup()
    {
        if (_exiting) return;

        var cfg = CloneConfig(_style);
        using var popup = new Program.PopupForm(cfg);
        if (_settingsForm != null)
            popup.ShowDialog(_settingsForm);
        else
            popup.ShowDialog();
    }

    // ===== AYARLAR =====

    private void OpenSettings(string section)
    {
        if (_exiting) return;

        if (_settingsForm != null)
        {
            if (_settingsForm.WindowState == FormWindowState.Minimized)
                _settingsForm.WindowState = FormWindowState.Normal;
            _settingsForm.Activate();
            _settingsForm.ShowSection(section);
            return;
        }

        var styleEdit = CloneConfig(_style);
        var storeEdit = ReminderStoreManager.Clone(_store);
        bool startup = StartupManager.IsEnabled();
        bool wasPaused = _store.Paused;

        var form = new SettingsForm(styleEdit, storeEdit, startup, section);
        form.LanguagePreviewChanged += ApplyLanguageLive;
        void ApplyRemindersLive()
        {
            ReminderStoreManager.Normalize(storeEdit);
            try
            {
                ReminderStoreManager.Save(storeEdit);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Strings.Get("Msg_SaveErrorBody", ex.Message), Strings.Get("Msg_SaveErrorTitle"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Canlı uygulamada aynı örneği kullan: zamanlayıcının güncellediği tetikleme
            // durumu (LastTriggeredAt, Completed, SnoozeUntil) formdaki kopyayla paylaşılır;
            // böylece 'Kaydet ve Uygula' eski durumu geri yükleyip aynı popup'ı tekrar açmaz.
            _store = storeEdit;

            if (wasPaused && !_store.Paused)
                SuppressMissed(DateTime.Now);
            wasPaused = _store.Paused;

            _scheduler.OnResumedFromPause();
            RefreshTrayState();
            BuildMenu();
        }
        form.RemindersApplied += ApplyRemindersLive;
        _settingsForm = form;
        try
        {
            var result = form.ShowDialog();
            if (_exiting) return;

            if (result == DialogResult.OK)
            {
                ReminderStoreManager.Normalize(storeEdit);
                try
                {
                    ConfigManager.Save(styleEdit);
                    ReminderStoreManager.Save(storeEdit);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(Strings.Get("Msg_SaveErrorBody", ex.Message), Strings.Get("Msg_SaveErrorTitle"),
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }

                try { StartupManager.SetEnabled(form.StartupWithWindows); } catch { }

                _style = styleEdit;
                _store = storeEdit;

                ApplyLanguageLive(_style.Language);

                if (wasPaused && !_store.Paused)
                    SuppressMissed(DateTime.Now);

                _scheduler.OnResumedFromPause();
                BuildMenu();
            }
        }
        finally
        {
            form.LanguagePreviewChanged -= ApplyLanguageLive;
            form.RemindersApplied -= ApplyRemindersLive;
            _settingsForm = null;
            try { form.Dispose(); } catch { }
        }

        if (_exiting) return;
        RefreshTrayState();
        PumpQueue();
    }

    /// <summary>
    /// Dil seçimi değiştiğinde tepsi menüsü ve araç ipucunu beklemeden günceller.
    /// Ayarlar penceresi canlı önizleme için bunu çağırır; İptal'de eski dile geri döner.
    /// </summary>
    private void ApplyLanguageLive(string code)
    {
        if (_exiting) return;

        string language = Strings.NormalizeLanguageCode(code);
        if (string.Equals(language, _appliedLanguage, StringComparison.Ordinal)) return;

        Strings.ApplyLanguage(language);
        _appliedLanguage = language;
        BuildMenu();
        RefreshTrayState();
    }

    // ===== YARDIMCILAR =====

    private void PostToUi(Action action)
    {
        if (_exiting) return;
        try
        {
            if (!_invoker.IsHandleCreated || _invoker.IsDisposed) return;
            _invoker.BeginInvoke(action);
        }
        catch
        {
            // Pencere kapanırken yarış durumu olabilir.
        }
    }

    private static PopupConfig CloneConfig(PopupConfig source)
    {
        var json = JsonSerializer.Serialize(source);
        return JsonSerializer.Deserialize<PopupConfig>(json) ?? new PopupConfig();
    }

    private static void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // Geçersiz adres sessizce yok sayılır.
        }
    }

    // ===== ÇIKIŞ =====

    private void ExitApp()
    {
        if (_exiting) return;
        _exiting = true;

        try { _showSettingsWait.Unregister(null); } catch { }
        try { _scheduler.Dispose(); } catch { }
        try { NotificationSound.Stop(); } catch { }
        try { _activePopup?.Close(); } catch { }
        try { _settingsForm?.Close(); } catch { }
        try { _showSettingsEvent.Dispose(); } catch { }
        try { _tray.Visible = false; _tray.Dispose(); } catch { }
        try { _menu.Dispose(); } catch { }
        try { _menuBoldFont?.Dispose(); } catch { }
        try { _icon.Dispose(); } catch { }
        try { _invoker.Dispose(); } catch { }

        ExitThread();
    }
}
