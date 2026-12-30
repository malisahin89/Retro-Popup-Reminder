using System.Reflection;
using RetroPopup.Models;
using RetroPopup.Properties;
using RetroPopup.Services;
using RetroPopup.UI;

namespace RetroPopup.Tests;

public class EditorTests
{
    private static readonly BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;

    private static T Field<T>(SettingsForm form, string name) =>
        (T)typeof(SettingsForm).GetField(name, Hidden)!.GetValue(form)!;

    private static object? Call(SettingsForm form, string name, params object?[] args) =>
        typeof(SettingsForm).GetMethod(name, Hidden)!.Invoke(form, args);

    private static void WithForm(ReminderStore store, Action<SettingsForm> test) => Sta.Run(() =>
    {
        var previous = Strings.CurrentLanguageCode;
        Strings.ApplyLanguage("tr");
        try
        {
            ReminderStoreManager.Normalize(store);
            using var form = new SettingsForm(new PopupConfig { Language = "tr" }, store, false, "reminders");
            test(form);
        }
        finally
        {
            Strings.ApplyLanguage(previous);
        }
    });

    [Theory]
    [InlineData(ReminderActionKind.Close, "https://a", ReminderActionKind.Url, "https://a")]
    [InlineData(ReminderActionKind.Url, "https://b", ReminderActionKind.Url, "https://b")]
    [InlineData(ReminderActionKind.Url, " ", ReminderActionKind.Close, "")]
    [InlineData(ReminderActionKind.Program, "", ReminderActionKind.Program, "old")]
    public void ActionSync_ConvertsBetweenCloseAndUrl(ReminderActionKind kind, string url,
        ReminderActionKind expectedKind, string expectedTarget)
    {
        var actions = new List<ReminderAction> { new() { Kind = kind, Label = "old", Target = "old" }, new() { Label = "second" } };
        ReminderActionSync.ApplyFieldsToFirst(actions, "new", url);
        Assert.Equal(expectedKind, actions[0].Kind);
        Assert.Equal(expectedTarget, actions[0].Target);
        Assert.Equal("new", actions[0].Label);
        Assert.Equal("second", actions[1].Label);
    }

    [Fact]
    public void LocalizeDefaults_TranslatesDefaultActionLabelsButKeepsCustomOnes()
    {
        var previous = Strings.CurrentLanguageCode;
        try
        {
            Strings.ApplyLanguage("tr");
            var reminder = new Reminder { Actions = { new() { Label = Strings.Get("DefaultButtonText") }, new() { Label = "Özel" } } };
            Strings.ApplyLanguage("en");
            ReminderActionSync.LocalizeDefaults(reminder);
            Assert.Equal("OK", reminder.Actions[0].Label);
            Assert.Equal("Özel", reminder.Actions[1].Label);
        }
        finally
        {
            Strings.ApplyLanguage(previous);
        }
    }

    [Fact]
    public void Editor_UrlFieldIsEnabledForNewReminderAndTypedTextSurvivesMove() => WithForm(new ReminderStore(), form =>
    {
        var button = Field<TextBox>(form, "_txtRemButton");
        var url = Field<TextBox>(form, "_txtRemAction");
        Assert.True(url.Enabled);

        button.Text = "Go";
        url.Text = "https://example.com";
        Field<List<ReminderAction>>(form, "_remActions").Add(new ReminderAction { Kind = ReminderActionKind.Close, Label = "Bye" });
        Call(form, "RefreshActionList", false);
        Field<ListBox>(form, "_lstRemActions").SelectedIndex = 0;
        Call(form, "MoveSelectedAction", 1);

        Assert.Equal("Bye", button.Text);
        var moved = Field<List<ReminderAction>>(form, "_remActions")[1];
        Assert.Equal(("Go", ReminderActionKind.Url, "https://example.com"), (moved.Label, moved.Kind, moved.Target));
    });

    [Fact]
    public void Editor_SaveKeepsTypedButtonAndUrlInFields()
    {
        var reminder = new Reminder { OneTimeAt = DateTime.Now.AddDays(1) };
        WithForm(new ReminderStore { Reminders = { reminder } }, form =>
        {
            Field<TextBox>(form, "_txtRemButton").Text = "Go";
            Field<TextBox>(form, "_txtRemAction").Text = "https://example.com";
            Call(form, "SaveReminderFromEditor");

            Assert.Equal("https://example.com", Assert.Single(reminder.Actions).Target);
            Assert.Equal("Go", Field<TextBox>(form, "_txtRemButton").Text);
            Assert.Equal("https://example.com", Field<TextBox>(form, "_txtRemAction").Text);
            Assert.False((bool)Call(form, "IsEditorDirty")!);
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LanguageChange_KeepsMorePanelStateAndTranslatesDraft(bool open) =>
        WithForm(new ReminderStore { Reminders = { new Reminder { OneTimeAt = DateTime.Now.AddDays(1), Title = "Hatırlatıcı", ButtonText = "Tamam" } } }, form =>
        {
            Call(form, "SetRemindersMore", open);
            int height = Field<Control>(form, "_remListCard").Height;
            int english = Array.FindIndex(Strings.SupportedLanguages, l => l.Code == "en");
            Field<ComboBox>(form, "_cmbLanguage").SelectedIndex = english;

            Assert.Equal("en", Strings.CurrentLanguageCode);
            Assert.Equal(open, Field<bool>(form, "_remMoreOpen"));
            Assert.Equal(height, Field<Control>(form, "_remListCard").Height);
            Assert.Equal(open ? 42f : 0f, Field<TableLayoutPanel>(form, "_remListRows").RowStyles[3].Height);
            Assert.Equal(Strings.Get(open ? "Btn_ListLess" : "Btn_ListMore"), Field<Control>(form, "_btnReminderMore").Text);

            Assert.Equal("OK", Field<TextBox>(form, "_txtRemButton").Text);
            Assert.Equal("OK", Field<List<ReminderAction>>(form, "_remActions")[0].Label);
            Assert.Equal("Reminder", Field<TextBox>(form, "_txtRemTitle").Text);
            Assert.Equal(Field<string>(form, "_cleanEditorSnapshot"), (string)Call(form, "SnapshotEditor")!);
        });

    [Fact]
    public void LiveStateAndTrayPause_AreMirroredIntoOpenSettings()
    {
        var edit = new ReminderStore { Reminders = { new Reminder { OneTimeAt = DateTime.Now.AddDays(-1) } } };
        WithForm(edit, form =>
        {
            var live = ReminderStoreManager.Clone(edit);
            live.Reminders[0].Completed = true;
            form.SyncRuntimeState(live);
            form.SetPaused(true);

            Assert.True(edit.Reminders[0].Completed);
            Assert.True(edit.Paused);
            Call(form, "CollectValues"); // "Kaydet ve Uygula" formdaki değeri yazar
            Assert.True(edit.Paused);
        });
    }
}
