using System.Globalization;
using System.Runtime.CompilerServices;
using System.Xml.Linq;
using RetroPopup.Properties;

namespace RetroPopup.Tests;

public class LocalizationTests
{
    public static IEnumerable<object[]> NewKeys()
    {
        foreach (string key in new[]
                 {
                     "RemKind_Chained", "BtnOk", "CountFrom_Opened", "CountFrom_Closed", "CountFrom_ActionInvoked",
                     "CountFrom_SnoozeReopened", "Duration_Day", "Duration_Hour", "Duration_Minute", "Duration_Second",
                     "Hint_RemChainAll", "Label_RemCountAutoDismiss", "Label_RemCountFrom", "Label_RemDelay",
                     "Label_RemMissedPolicy", "Label_RemQuickStart", "Label_RemSourceRule", "Label_RemSources",
                     "MissedPolicy_LastOnly", "MissedPolicy_Show", "MissedPolicy_Skip", "Msg_ConvertedDependentsBody",
                     "Msg_ConvertedDependentsTitle", "MsgBox_CycleBody", "MsgBox_CycleTitle", "MsgBox_DeleteDependentsBody",
                     "MsgBox_DeleteDependentsTitle", "BtnDeleteDependents", "BtnDisableDependents", "BtnConvertDependents",
                     "MsgBox_MissingSourcesBody", "MsgBox_MissingSourcesTitle", "QuickDelay_Add", "QuickDelay_CustomPrompt",
                     "QuickDelay_CustomTitle", "QuickDelay_LabelLabel", "QuickDelay_ListLabel", "QuickDelay_Remove",
                     "QuickDelay_UnitLabel", "QuickDelay_Update", "QuickDelay_ValueLabel", "QuickDelayDialog_Title",
                     "Rule_All", "Rule_Any", "Schedule_ChainedSummary", "Schedule_EveryIntervalSecond", "Schedule_PendingCount",
                     "Schedule_QuickPlaceholder", "Schedule_SourceDisabledWarning", "Schedule_SourceMissingWarning",
                     "Schedule_UnitDay", "Schedule_UnitSecond", "Status_PrefilledNew", "Tray_QuickCustom",
                     "Tray_QuickReminder", "Tray_QuickEdit",
                 })
        {
            yield return new object[] { key };
        }
    }

    [Theory]
    [MemberData(nameof(NewKeys))]
    public void NewKeysExistInAllLanguages(string key)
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

            // Nötr yedek (Türkçe) da anahtarı içermeli.
            Strings.Culture = CultureInfo.InvariantCulture;
            Assert.NotEqual(key, Strings.Get(key));
        }
        finally
        {
            Strings.Culture = previous;
        }
    }

    private static string ResxDirectory([CallerFilePath] string sourcePath = "")
    {
        string testsDir = System.IO.Path.GetDirectoryName(sourcePath)!;
        return System.IO.Path.GetFullPath(System.IO.Path.Combine(testsDir, "..", "RetroPopup", "Properties"));
    }

    private static Dictionary<string, string> LoadResx(string path)
    {
        var doc = XDocument.Load(path);
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var data in doc.Root!.Elements("data"))
        {
            string? name = data.Attribute("name")?.Value;
            if (string.IsNullOrEmpty(name)) continue;
            map[name] = data.Element("value")?.Value ?? string.Empty;
        }
        return map;
    }

    [Fact]
    public void AllResxFiles_HaveIdenticalKeySetsAndNonEmptyTranslations()
    {
        string dir = ResxDirectory();
        string[] files = { "Strings.en.resx", "Strings.resx", "Strings.tr.resx", "Strings.de.resx", "Strings.fr.resx", "Strings.ru.resx" };
        var maps = files.ToDictionary(f => f, f => LoadResx(System.IO.Path.Combine(dir, f)));

        var baseline = maps["Strings.en.resx"].Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        Assert.NotEmpty(baseline);
        Assert.Equal(527, baseline.Length);

        foreach (string file in files)
        {
            var keys = maps[file].Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
            Assert.True(baseline.SequenceEqual(keys),
                $"{file} key set differs from Strings.en.resx");
            foreach (string key in keys)
            {
                string value = maps[file][key];
                Assert.False(string.IsNullOrWhiteSpace(value), $"{file}:{key} is empty");
                Assert.NotEqual(key, value);
            }
        }
    }
}
