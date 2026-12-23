using System.Diagnostics;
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
    private readonly Queue<Reminder> _queue = new();
    private ToolStripMenuItem _menuPause = null!;
    private ToolStripMenuItem _menuStartup = null!;
    private string _appliedLanguage = Strings.DefaultLanguageCode;

    private PopupConfig _style;
    private ReminderStore _store;
    private Icon _icon;
    private Program.PopupForm? _activePopup;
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

        var open = new ToolStripMenuItem(Strings.Get("Tray_OpenSettings"))
        {
            Font = new Font(SystemFonts.MenuFont ?? Control.DefaultFont, FontStyle.Bold),
        };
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

    /// <summary>
    /// Duraklatma sırasında kaçırılan tekrarlayan tetiklemeleri, devam edince toplu göstermemek için
    /// "son tetiklenme" zamanını şimdiye çeker. Tek seferlik hatırlatıcılar etkilenmez.
    /// </summary>
    private void SuppressMissed(DateTime now)
    {
        foreach (var r in _store.Reminders)
        {
            if (!r.Enabled) continue;
            if (!r.LastTriggeredAt.HasValue || r.LastTriggeredAt.Value < now)
                r.LastTriggeredAt = now;
        }
    }

    private void TrySaveStore()
    {
        try { ReminderStoreManager.Save(_store); } catch { }
    }

    // ===== POPUP KUYRUĞU =====

    private void OnReminderDue(Reminder reminder)
    {
        if (_exiting) return;
        _queue.Enqueue(reminder);
        PumpQueue();
    }

    private void PumpQueue()
    {
        if (_exiting || _activePopup != null) return;
        if (_queue.Count == 0) return;

        var reminder = _queue.Dequeue();

        var cfg = CloneConfig(_style);
        cfg.Title = string.IsNullOrWhiteSpace(reminder.Title) ? Strings.Get("DefaultReminderTitle") : reminder.Title;
        cfg.Name = reminder.Name ?? string.Empty;
        cfg.Message = reminder.Message ?? string.Empty;
        cfg.ButtonText = string.IsNullOrWhiteSpace(reminder.ButtonText) ? Strings.Get("DefaultButtonText") : reminder.ButtonText;

        Guid reminderId = reminder.Id;
        int snoozeMinutes = _store.SnoozeMinutes;
        int snoozeMinutes2 = _store.SnoozeMinutesSecondary;
        Action<int>? onSnooze = snoozeMinutes > 0 ? minutes => ApplySnooze(reminderId, minutes) : null;

        Action? onAction = null;
        string url = (reminder.ActionUrl ?? string.Empty).Trim();
        if (url.Length > 0)
            onAction = () => OpenUrl(url);

        var popup = new Program.PopupForm(cfg,
            onSnooze != null ? snoozeMinutes : 0,
            onSnooze != null ? snoozeMinutes2 : 0,
            onSnooze,
            onAction);
        popup.FormClosed += (_, _) =>
        {
            if (ReferenceEquals(_activePopup, popup)) _activePopup = null;
            try { popup.Dispose(); } catch { }
            // Yeniden girişi ve iç içe modal yığılmasını önlemek için sıradakini asenkron aç.
            if (!_exiting) PostToUi(PumpQueue);
        };

        _activePopup = popup;
        // Ayarlar penceresi açıkken (modal) popup görünmüyordu; sahibine bağlı
        // modal olarak göster ki pencerenin üzerinde ve etkileşimli kalsın.
        if (_settingsForm != null)
            popup.ShowDialog(_settingsForm);
        else
            popup.Show();
    }

    private void ApplySnooze(Guid reminderId, int minutes)
    {
        var reminder = _store.Reminders.FirstOrDefault(r => r.Id == reminderId);
        if (reminder == null) return;

        reminder.SnoozeUntil = DateTime.Now.AddMinutes(Math.Max(1, minutes));
        TrySaveStore();
        _scheduler.Reschedule();
        RefreshTrayState();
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
        try { _icon.Dispose(); } catch { }
        try { _invoker.Dispose(); } catch { }

        ExitThread();
    }
}
