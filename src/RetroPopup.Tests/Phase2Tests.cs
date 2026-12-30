using System.Globalization;
using RetroPopup.Models;
using RetroPopup.Properties;
using RetroPopup.Services;

namespace RetroPopup.Tests;

public class ThemeCatalogTests
{
    [Fact]
    public void Catalog_HasStableIdsPalettesAndBehaviorFlags()
    {
        Assert.Equal(48, ThemeCatalog.Themes.Count);
        Assert.All(ThemeCatalog.Themes, t =>
        {
            Assert.False(string.IsNullOrWhiteSpace(t.Id));
            Assert.False(string.IsNullOrWhiteSpace(t.DisplayNameKey));
            Assert.StartsWith("#", t.ColorPrimary);
        });
        Assert.Equal(ThemeCatalog.ClassicMsn, ThemeCatalog.DefaultThemeId);
        Assert.True(ThemeCatalog.ThemeUsesBlur(ThemeCatalog.GlassAero));
        Assert.True(ThemeCatalog.ThemeUsesBlur(ThemeCatalog.WindowsVista));
        Assert.True(ThemeCatalog.ThemeUsesBlur(ThemeCatalog.Windows7));
        Assert.False(ThemeCatalog.ThemeUsesBlur(ThemeCatalog.WindowsXp));
        Assert.Equal(3, ThemeCatalog.MaxRadius(ThemeCatalog.Windows8));
        Assert.Equal(12, ThemeCatalog.MaxRadius(ThemeCatalog.WindowsXp));
        Assert.Equal(14, ThemeCatalog.MaxRadius(ThemeCatalog.Windows10));
    }

    [Theory]
    [InlineData("unknown-theme", ThemeCatalog.ClassicMsn)]
    [InlineData("", ThemeCatalog.ClassicMsn)]
    [InlineData(null, ThemeCatalog.ClassicMsn)]
    [InlineData("windows xp", ThemeCatalog.WindowsXp)]
    public void Catalog_NormalizeUnknownFallsBackToDefault(string? input, string expected)
    {
        Assert.Equal(expected, ThemeCatalog.Normalize(input));
    }

    [Fact]
    public void ApplyThemeDefaults_UsesCatalogPalette()
    {
        var config = new PopupConfig { Theme = ThemeCatalog.WindowsXp };
        config.ApplyThemeDefaults();
        var xp = ThemeCatalog.Find(ThemeCatalog.WindowsXp)!;
        Assert.Equal(xp.ColorPrimary, config.ColorPrimary);
        Assert.Equal(xp.ColorSecondary, config.ColorSecondary);
        Assert.Equal(xp.ColorBorder, config.ColorBorder);
    }

    [Fact]
    public void NormalizeConfig_SetsPaletteOnlyForUnknownTheme()
    {
        var custom = new PopupConfig { Theme = "Bilinmeyen", ColorPrimary = "#123456" };
        ThemeCatalog.NormalizeConfig(custom);
        Assert.Equal(ThemeCatalog.ClassicMsn, custom.Theme);
        Assert.Equal("#123456", custom.ColorPrimary);

        var known = new PopupConfig { Theme = "windows xp", ColorPrimary = "#123456" };
        ThemeCatalog.NormalizeConfig(known);
        Assert.Equal(ThemeCatalog.WindowsXp, known.Theme);
        Assert.Equal("#123456", known.ColorPrimary);
    }
}

public class PopupConfigResolverTests
{
    private static PopupConfig Global() => new()
    {
        Theme = ThemeCatalog.Windows10,
        ColorPrimary = "#111111",
        ColorSecondary = "#222222",
        ColorAccent = "#333333",
        ColorText = "#444444",
        ColorMessage = "#555555",
        ColorBorder = "#666666",
        Radius = 18,
        Width = 500,
        Height = 240,
        FontSizeTitle = 21f,
        FontSizeName = 24f,
        FontSizeMessage = 18f,
        FontSizeButton = 17f,
        DisplaySeconds = 9,
        AnimationSpeed = 22,
        Position = "TopLeft",
        Opacity = 0.8f,
        PlaySound = true,
        SoundPath = "global.wav",
        AvatarImagePath = "global-avatar.png",
        MsnLogoPath = "global-logo.png",
    };

    [Fact]
    public void Resolve_WithoutPresetOrOverride_UsesGlobalCloneAndAppliesContent()
    {
        var global = Global();
        var reminder = new Reminder
        {
            Title = "Hatırlatma",
            Name = "Ali",
            Message = "Mesaj",
            ButtonText = "Aç",
        };

        var resolved = PopupConfigResolver.Resolve(global, reminder, Array.Empty<ThemePreset>());

        Assert.Equal(global.Theme, resolved.Theme);
        Assert.Equal(global.Width, resolved.Width);
        Assert.Equal("Hatırlatma", resolved.Title);
        Assert.Equal("Ali", resolved.Name);
        Assert.Equal("Mesaj", resolved.Message);
        Assert.Equal("Aç", resolved.ButtonText);

        resolved.Width = 999;
        Assert.Equal(500, global.Width);
    }

    [Fact]
    public void Resolve_EmptyContentFallsBackToLocalizedDefaults()
    {
        var reminder = new Reminder { Title = "", ButtonText = "  " };
        var resolved = PopupConfigResolver.Resolve(Global(), reminder, null);
        Assert.Equal(Strings.Get("DefaultReminderTitle"), resolved.Title);
        Assert.Equal(Strings.Get("DefaultButtonText"), resolved.ButtonText);
    }

    [Fact]
    public void Resolve_PresetBaseIgnoresGlobalAppearance()
    {
        var global = Global();
        var presetConfig = new PopupConfig
        {
            Theme = ThemeCatalog.WindowsXp,
            ColorPrimary = "#AAAAAA",
            Width = 640,
            Height = 300,
            Radius = 8,
        };
        var preset = new ThemePreset { Id = Guid.NewGuid(), Name = "testtema", Config = presetConfig };
        var reminder = new Reminder { PresetId = preset.Id, Title = "x" };

        var resolved = PopupConfigResolver.Resolve(global, reminder, new[] { preset });

        Assert.Equal(ThemeCatalog.WindowsXp, resolved.Theme);
        Assert.Equal("#AAAAAA", resolved.ColorPrimary);
        Assert.Equal(640, resolved.Width);
        Assert.Equal(300, resolved.Height);
        Assert.Equal(8, resolved.Radius);
        Assert.Equal("x", resolved.Title);
        Assert.Equal(ThemeCatalog.Windows10, global.Theme);
        Assert.Equal(500, global.Width);
        Assert.Equal(ThemeCatalog.WindowsXp, presetConfig.Theme);
    }

    [Fact]
    public void Resolve_NonNullOverrideFieldsWinOverPreset_OthersInherit()
    {
        var global = Global();
        var preset = new ThemePreset
        {
            Id = Guid.NewGuid(),
            Name = "t",
            Config = new PopupConfig { Theme = ThemeCatalog.WindowsXp, Width = 600, Height = 260, Radius = 10, Position = "TopRight" },
        };
        var reminder = new Reminder
        {
            PresetId = preset.Id,
            AppearanceOverride = new AppearanceOverride { Width = 720, Position = null, Radius = 4 },
        };

        var resolved = PopupConfigResolver.Resolve(global, reminder, new[] { preset });

        Assert.Equal(720, resolved.Width);
        Assert.Equal(260, resolved.Height);
        Assert.Equal(4, resolved.Radius);
        Assert.Equal("TopRight", resolved.Position);
    }

    [Fact]
    public void Resolve_ThemeOverrideUsesThemePaletteByDefault()
    {
        var global = Global();
        var reminder = new Reminder { AppearanceOverride = new AppearanceOverride { Theme = ThemeCatalog.WindowsXp } };

        var resolved = PopupConfigResolver.Resolve(global, reminder, null);
        var xp = ThemeCatalog.Find(ThemeCatalog.WindowsXp)!;

        Assert.Equal(ThemeCatalog.WindowsXp, resolved.Theme);
        Assert.Equal(xp.ColorPrimary, resolved.ColorPrimary);
        Assert.Equal(xp.ColorMessage, resolved.ColorMessage);
        Assert.Equal("#111111", global.ColorPrimary);
    }

    [Fact]
    public void Resolve_UseGlobalColorsWithTheme_KeepsThemeStyleAndGlobalColors()
    {
        var global = Global();
        var reminder = new Reminder
        {
            UseGlobalColorsWithTheme = true,
            AppearanceOverride = new AppearanceOverride { Theme = ThemeCatalog.WindowsXp },
        };

        var resolved = PopupConfigResolver.Resolve(global, reminder, null);

        Assert.Equal(ThemeCatalog.WindowsXp, resolved.Theme);
        Assert.Equal(global.ColorPrimary, resolved.ColorPrimary);
        Assert.Equal(global.ColorSecondary, resolved.ColorSecondary);
        Assert.Equal(global.ColorAccent, resolved.ColorAccent);
    }

    [Fact]
    public void Resolve_LocalColorOverridesBeatThemePaletteAndGlobalColors()
    {
        var global = Global();
        var reminder = new Reminder
        {
            UseGlobalColorsWithTheme = true,
            AppearanceOverride = new AppearanceOverride
            {
                Theme = ThemeCatalog.WindowsXp,
                ColorPrimary = "#ABCDEF",
            },
        };

        var resolved = PopupConfigResolver.Resolve(global, reminder, null);

        Assert.Equal("#ABCDEF", resolved.ColorPrimary);
        Assert.Equal(global.ColorSecondary, resolved.ColorSecondary);
    }

    [Fact]
    public void Resolve_MissingPresetFallsBackToGlobal()
    {
        var global = Global();
        var reminder = new Reminder { PresetId = Guid.NewGuid() };
        var resolved = PopupConfigResolver.Resolve(global, reminder, Array.Empty<ThemePreset>());
        Assert.Equal(global.Width, resolved.Width);
        Assert.Equal(global.Theme, resolved.Theme);
    }
}

public class PresetServiceTests
{
    private static PopupConfig Global() => new()
    {
        Theme = ThemeCatalog.Windows10,
        ColorPrimary = "#101010",
        Width = 448,
        Radius = 20,
    };

    private static PopupConfig Snapshot(string primary, int width) => new()
    {
        Theme = ThemeCatalog.WindowsXp,
        ColorPrimary = primary,
        ColorSecondary = "#200000",
        ColorAccent = "#300000",
        ColorText = "#FFFFFF",
        ColorMessage = "#EEE",
        ColorBorder = "#111",
        Width = width,
        Height = 216,
        Radius = 12,
    };

    [Fact]
    public void ValidateName_RejectsEmptyAndDuplicateCaseInsensitive_AllowsSelf()
    {
        var id = Guid.NewGuid();
        var presets = new[] { new ThemePreset { Id = id, Name = "TestTema" } };
        Assert.Equal(PresetNameError.Empty, PresetService.ValidateName("  ", null, presets));
        Assert.Equal(PresetNameError.Duplicate, PresetService.ValidateName("testtema", null, presets));
        Assert.Equal(PresetNameError.None, PresetService.ValidateName("testtema", id, presets));
        Assert.Equal(PresetNameError.None, PresetService.ValidateName("other", null, presets));
    }

    [Fact]
    public void CreatePreset_StoresIndependentSnapshot()
    {
        var store = new ReminderStore();
        var snapshot = Snapshot("#AA0000", 600);
        var preset = PresetService.CreatePreset(store, " testtema ", snapshot);
        Assert.NotNull(preset);
        Assert.Equal("testtema", preset!.Name);
        Assert.Equal(snapshot.ColorPrimary, preset.Config.ColorPrimary);
        Assert.Equal(snapshot.Width, preset.Config.Width);
        Assert.True(preset.UpdatedAt >= preset.CreatedAt);

        snapshot.Width = 999;
        preset.Config.ColorPrimary = "#00FF00";
        Assert.Equal(600, snackWidth(preset.Config));
        Assert.Equal("#00FF00", preset.Config.ColorPrimary);

        Assert.Null(PresetService.CreatePreset(store, "TESTTEMA", Snapshot("#000", 100)));
        Assert.Null(PresetService.CreatePreset(store, "", Snapshot("#000", 100)));

        static int snackWidth(PopupConfig c) => c.Width;
    }

    [Fact]
    public void Update_PlainUsers_UpdateChoiceKeepsLink()
    {
        var global = Global();
        var preset = new ThemePreset { Id = Guid.NewGuid(), Name = "t", Config = Snapshot("#AA0000", 600) };
        var reminder = new Reminder { PresetId = preset.Id, Title = "r" };
        var store = new ReminderStore { Presets = new List<ThemePreset> { preset }, Reminders = new List<Reminder> { reminder } };

        bool ok = PresetService.ApplyUpdate(store, preset.Id, global, null, Snapshot("#BB0000", 700),
            PresetUpdatePlainChoice.Update, null);

        Assert.True(ok);
        Assert.Equal(preset.Id, reminder.PresetId);
        Assert.Null(reminder.AppearanceOverride);
        var resolved = PopupConfigResolver.Resolve(global, reminder, store.Presets);
        Assert.Equal("#BB0000", resolved.ColorPrimary);
        Assert.Equal(700, resolved.Width);
        Assert.Equal(global, global);
        Assert.Equal(448, global.Width);
    }

    [Fact]
    public void Update_PlainUsers_KeepOldChoiceDetachesWithFullOverride()
    {
        var global = Global();
        var preset = new ThemePreset { Id = Guid.NewGuid(), Name = "t", Config = Snapshot("#AA0000", 600) };
        var reminder = new Reminder { PresetId = preset.Id, Title = "r" };
        var store = new ReminderStore { Presets = new List<ThemePreset> { preset }, Reminders = new List<Reminder> { reminder } };

        bool ok = PresetService.ApplyUpdate(store, preset.Id, global, null, Snapshot("#BB0000", 700),
            PresetUpdatePlainChoice.KeepOld, null);

        Assert.True(ok);
        Assert.Null(reminder.PresetId);
        Assert.NotNull(reminder.AppearanceOverride);
        Assert.Equal("#AA0000", reminder.AppearanceOverride!.ColorPrimary);
        Assert.Equal(600, reminder.AppearanceOverride.Width);
        var resolved = PopupConfigResolver.Resolve(global, reminder, store.Presets);
        Assert.Equal("#AA0000", resolved.ColorPrimary);
        Assert.Equal(600, resolved.Width);
        Assert.Equal("#BB0000", preset.Config.ColorPrimary);
    }

    [Fact]
    public void Update_RequiresDecisions_AndLeavesStateUnchangedWhenMissing()
    {
        var global = Global();
        var preset = new ThemePreset { Id = Guid.NewGuid(), Name = "t", Config = Snapshot("#AA0000", 600) };
        var plain = new Reminder { PresetId = preset.Id, Title = "plain" };
        var exception = new Reminder
        {
            PresetId = preset.Id,
            Title = "exc",
            AppearanceOverride = new AppearanceOverride { Width = 800 },
        };
        var store = new ReminderStore
        {
            Presets = new List<ThemePreset> { preset },
            Reminders = new List<Reminder> { plain, exception },
        };

        Assert.False(PresetService.ApplyUpdate(store, preset.Id, global, null, Snapshot("#BB0000", 700), null, null));
        Assert.Equal("#AA0000", preset.Config.ColorPrimary);
        Assert.Equal(preset.Id, plain.PresetId);

        Assert.False(PresetService.ApplyUpdate(store, preset.Id, global, null, Snapshot("#BB0000", 700),
            PresetUpdatePlainChoice.Update, null));
        Assert.Equal("#AA0000", preset.Config.ColorPrimary);
    }

    [Fact]
    public void Update_ExceptionUsers_ThreeChoices()
    {
        foreach (var choice in new[]
                 {
                     PresetUpdateOverrideChoice.KeepOverrides,
                     PresetUpdateOverrideChoice.SwitchFull,
                     PresetUpdateOverrideChoice.DetachKeepOld,
                 })
        {
            var global = Global();
            var preset = new ThemePreset { Id = Guid.NewGuid(), Name = "t", Config = Snapshot("#AA0000", 600) };
            var reminder = new Reminder
            {
                PresetId = preset.Id,
                Title = "exc",
                AppearanceOverride = new AppearanceOverride { Width = 800, ColorPrimary = "#CC0000" },
            };
            var store = new ReminderStore
            {
                Presets = new List<ThemePreset> { preset },
                Reminders = new List<Reminder> { reminder },
            };

            bool ok = PresetService.ApplyUpdate(store, preset.Id, global, null, Snapshot("#BB0000", 700),
                null, choice);
            Assert.True(ok);

            if (choice == PresetUpdateOverrideChoice.KeepOverrides)
            {
                Assert.Equal(preset.Id, reminder.PresetId);
                Assert.Equal(800, reminder.AppearanceOverride!.Width);
                Assert.Equal("#CC0000", reminder.AppearanceOverride.ColorPrimary);
                var resolved = PopupConfigResolver.Resolve(global, reminder, store.Presets);
                Assert.Equal("#CC0000", resolved.ColorPrimary);
                Assert.Equal(800, resolved.Width);
                Assert.Equal(216, resolved.Height);
            }
            else if (choice == PresetUpdateOverrideChoice.SwitchFull)
            {
                Assert.Equal(preset.Id, reminder.PresetId);
                Assert.Null(reminder.AppearanceOverride);
                var resolved = PopupConfigResolver.Resolve(global, reminder, store.Presets);
                Assert.Equal("#BB0000", resolved.ColorPrimary);
                Assert.Equal(700, resolved.Width);
            }
            else
            {
                Assert.Null(reminder.PresetId);
                Assert.NotNull(reminder.AppearanceOverride);
                var resolved = PopupConfigResolver.Resolve(global, reminder, store.Presets);
                Assert.Equal("#CC0000", resolved.ColorPrimary);
                Assert.Equal(800, resolved.Width);
                Assert.Equal("#BB0000", preset.Config.ColorPrimary);
            }
        }
    }

    [Fact]
    public void Delete_NoUsers_RemovesPreset()
    {
        var store = new ReminderStore { Presets = new List<ThemePreset> { new() { Name = "p" } } };
        var id = store.Presets[0].Id;
        Assert.True(PresetService.DeletePreset(store, id, Global(), null));
        Assert.Empty(store.Presets);
    }

    [Fact]
    public void Delete_Users_RequiresChoice_AndHandlesReturnGlobalAndKeepCopy()
    {
        foreach (var choice in new[] { PresetDeleteChoice.ReturnGlobal, PresetDeleteChoice.KeepCopy })
        {
            var global = Global();
            var preset = new ThemePreset { Id = Guid.NewGuid(), Name = "t", Config = Snapshot("#AA0000", 600) };
            var plain = new Reminder { PresetId = preset.Id, Title = "plain" };
            var exception = new Reminder
            {
                PresetId = preset.Id,
                Title = "exc",
                AppearanceOverride = new AppearanceOverride { Width = 800 },
            };
            var store = new ReminderStore
            {
                Presets = new List<ThemePreset> { preset },
                Reminders = new List<Reminder> { plain, exception },
            };

            Assert.False(PresetService.DeletePreset(store, preset.Id, global, null));
            Assert.Single(store.Presets);
            Assert.Equal(preset.Id, plain.PresetId);

            Assert.True(PresetService.DeletePreset(store, preset.Id, global, choice));
            Assert.Empty(store.Presets);
            Assert.All(store.Reminders, r => Assert.Null(r.PresetId));

            if (choice == PresetDeleteChoice.ReturnGlobal)
            {
                Assert.Null(plain.AppearanceOverride);
                Assert.Equal(800, exception.AppearanceOverride!.Width);
                Assert.Equal(global.Width, PopupConfigResolver.Resolve(global, plain, store.Presets).Width);
                Assert.Equal(800, PopupConfigResolver.Resolve(global, exception, store.Presets).Width);
            }
            else
            {
                Assert.Equal("#AA0000", plain.AppearanceOverride!.ColorPrimary);
                Assert.Equal(600, plain.AppearanceOverride.Width);
                Assert.Equal("#AA0000", exception.AppearanceOverride!.ColorPrimary);
                Assert.Equal(800, exception.AppearanceOverride.Width);
                Assert.Equal(600, PopupConfigResolver.Resolve(global, plain, store.Presets).Width);
            }
        }
    }

    [Fact]
    public void Update_CanRename_ValidatesAgainstOtherPresets()
    {
        var store = new ReminderStore
        {
            Presets = new List<ThemePreset>
            {
                new() { Name = "one", Config = Snapshot("#111", 500) },
                new() { Name = "two", Config = Snapshot("#222", 600) },
            },
        };
        var first = store.Presets[0];
        Assert.False(PresetService.ApplyUpdate(store, first.Id, Global(), "two", Snapshot("#333", 700), null, null));
        Assert.True(PresetService.ApplyUpdate(store, first.Id, Global(), "renamed", Snapshot("#333", 700), null, null));
        Assert.Equal("renamed", first.Name);
        Assert.Equal("#333", first.Config.ColorPrimary);
        Assert.Equal("two", store.Presets[1].Name);
    }
}

public class AppearanceNormalizeTests
{
    [Fact]
    public void LegacyStoreWithoutAppearanceFields_LoadsDefaultsAndRoundtrips()
    {
        string json = """
        {
          "reminders": [
            { "id": "11111111-1111-1111-1111-111111111111", "title": "old", "kind": "daily", "times": ["09:00"] }
          ]
        }
        """;
        var store = ReminderStoreManager.Deserialize(json);
        var reminder = Assert.Single(store.Reminders);
        Assert.Null(reminder.PresetId);
        Assert.Null(reminder.AppearanceOverride);
        Assert.False(reminder.UseGlobalColorsWithTheme);
        Assert.Empty(store.Presets);

        string serialized = ReminderStoreManager.Serialize(store);
        Assert.DoesNotContain("\"presetId\"", serialized);
        Assert.DoesNotContain("\"appearanceOverride\"", serialized);
        Assert.DoesNotContain("\"useGlobalColorsWithTheme\"", serialized);
    }

    [Fact]
    public void Normalize_ClearsMissingPresetAndNormalizesOverrideTheme()
    {
        var store = new ReminderStore
        {
            Reminders = new List<Reminder>
            {
                new()
                {
                    Title = "r",
                    PresetId = Guid.NewGuid(),
                    AppearanceOverride = new AppearanceOverride { Theme = "NoSuchTheme", Width = 500 },
                    UseGlobalColorsWithTheme = true,
                },
                new()
                {
                    Title = "empty",
                    AppearanceOverride = new AppearanceOverride(),
                },
            },
        };
        ReminderStoreManager.Normalize(store);
        Assert.Null(store.Reminders[0].PresetId);
        Assert.Equal(500, store.Reminders[0].AppearanceOverride!.Width);
        Assert.Null(store.Reminders[0].AppearanceOverride!.Theme);
        Assert.True(store.Reminders[0].UseGlobalColorsWithTheme);
        Assert.Null(store.Reminders[1].AppearanceOverride);
    }

    [Fact]
    public void Normalize_Presets_NameUniquenessAndThemeFallback()
    {
        var id = Guid.NewGuid();
        var store = new ReminderStore
        {
            Presets = new List<ThemePreset>
            {
                new() { Id = id, Name = "  ", Config = new PopupConfig { Theme = "Nope" } },
                new() { Id = id, Name = "dup", Config = new PopupConfig { Theme = "windows xp" } },
                new() { Name = "DUP", Config = null! },
            },
        };
        ReminderStoreManager.Normalize(store);
        Assert.Equal(3, store.Presets.Count);
        Assert.Equal(3, store.Presets.Select(p => p.Id).Distinct().Count());
        Assert.All(store.Presets, p => Assert.False(string.IsNullOrWhiteSpace(p.Name)));
        Assert.Equal(ThemeCatalog.ClassicMsn, store.Presets[0].Config.Theme);
        Assert.Equal(ThemeCatalog.WindowsXp, store.Presets[1].Config.Theme);
        Assert.NotNull(store.Presets[2].Config);
        Assert.Equal(store.Presets[2].CreatedAt, store.Presets[2].UpdatedAt);
    }

    [Fact]
    public void AppearanceState_RoundtripsThroughJson()
    {
        var presetId = Guid.NewGuid();
        var store = new ReminderStore
        {
            Presets = new List<ThemePreset>
            {
                new() { Id = presetId, Name = "testtema", Config = new PopupConfig { Theme = ThemeCatalog.WindowsXp, Width = 620 } },
            },
            Reminders = new List<Reminder>
            {
                new()
                {
                    Title = "with appearance",
                    PresetId = presetId,
                    UseGlobalColorsWithTheme = true,
                    AppearanceOverride = new AppearanceOverride { Width = 700, ColorPrimary = "#AABBCC", Theme = ThemeCatalog.Windows7 },
                },
            },
        };
        ReminderStoreManager.Normalize(store);
        var reloaded = ReminderStoreManager.Deserialize(ReminderStoreManager.Serialize(store));
        var preset = Assert.Single(reloaded.Presets);
        Assert.Equal(presetId, preset.Id);
        Assert.Equal("testtema", preset.Name);
        Assert.Equal(620, preset.Config.Width);
        var reminder = Assert.Single(reloaded.Reminders);
        Assert.Equal(presetId, reminder.PresetId);
        Assert.True(reminder.UseGlobalColorsWithTheme);
        Assert.Equal(700, reminder.AppearanceOverride!.Width);
        Assert.Equal("#AABBCC", reminder.AppearanceOverride.ColorPrimary);
        Assert.Equal(ThemeCatalog.Windows7, reminder.AppearanceOverride.Theme);
    }
}

public class Phase2LocalizationTests
{
    public static IEnumerable<object[]> Phase2Keys()
    {
        foreach (string key in new[]
                 {
                     "ThemeName_ClassicMsn", "ThemeName_WindowsXp", "ThemeName_WindowsVista", "ThemeName_Windows7",
                     "ThemeName_Windows8", "ThemeName_Windows10", "ThemeName_GlassAero", "Preset_DefaultName",
                     "RemTab_Content", "RemTab_Timing", "RemTab_Appearance", "RemTab_SnoozeActions",
                     "RemTab_SnoozeActionsPlaceholder", "Label_RemAppearanceBase", "AppearanceBase_Global",
                     "AppearanceBase_Preset", "AppearanceBase_Custom", "Label_RemPreset", "Check_RemUseGlobalColors",
                     "Btn_RemManagePresets", "Btn_RemSavePreset", "Btn_RemUpdatePreset", "Btn_ResetGroup",
                     "Btn_CopyFromGlobal", "Group_RemColors", "Group_RemLayout", "Group_RemTypography", "Group_RemMedia",
                     "Status_RemAppearanceGlobal", "Status_RemAppearanceCustom", "Status_RemAppearancePreset",
                     "Status_RemAppearancePresetWithOverrides", "PresetNameDialog_Title", "PresetRenameDialog_Title",
                     "PresetNameDialog_Label", "PresetName_ErrorEmpty", "PresetName_ErrorDuplicate", "Msg_PresetNoPresets",
                     "Msg_PresetCreated", "Msg_PresetSelectFirst", "PresetUpdate_Title", "PresetUpdate_PlainBody",
                     "Option_PresetUpdate", "Option_PresetKeepOld", "PresetUpdate_OverrideTitle",
                     "PresetUpdate_OverrideBody", "Option_KeepOverrides", "Option_SwitchFull", "Option_DetachOld",
                     "PresetDelete_Title", "PresetDelete_UsersBody", "Option_ReturnGlobal", "Option_KeepCopy",
                     "PresetDelete_Confirm", "PresetManager_Title", "PresetManager_ListLabel", "PresetManager_New",
                     "PresetManager_Duplicate", "PresetManager_Edit", "PresetManager_Rename", "PresetManager_Delete",
                     "PresetManager_Close", "PresetManager_Empty", "PresetManager_UsersSuffix", "PreviewHint_Reminder",
                 })
        {
            yield return new object[] { key };
        }
    }

    [Theory]
    [MemberData(nameof(Phase2Keys))]
    public void Phase2KeysExistInAllLanguages(string key)
    {
        var previous = Strings.Culture;
        try
        {
            foreach (var lang in new[] { "en", "tr", "de", "fr", "ru" })
            {
                Strings.Culture = CultureInfo.GetCultureInfo(lang);
                string value = Strings.Get(key);
                Assert.False(string.IsNullOrWhiteSpace(value), $"{lang}:{key} is empty");
                Assert.NotEqual(key, value);
            }

            Strings.Culture = CultureInfo.InvariantCulture;
            Assert.NotEqual(key, Strings.Get(key));
        }
        finally
        {
            Strings.Culture = previous;
        }
    }
}
