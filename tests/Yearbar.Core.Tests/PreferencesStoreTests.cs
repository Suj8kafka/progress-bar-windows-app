using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Yearbar.Core.Tests;

[TestClass]
public sealed class PreferencesStoreTests
{
    private DirectoryInfo _directory = null!;

    [TestInitialize]
    public void CreateDirectory() => _directory = Directory.CreateTempSubdirectory("yearbar-preferences-");

    [TestCleanup]
    public void DeleteDirectory() => _directory.Delete(recursive: true);

    [TestMethod]
    [DataRow(null)]
    [DataRow("{ malformed")]
    [DataRow("null")]
    public void MissingOrCorruptSettingsUseDefaults(string? json)
    {
        if (json is not null)
            File.WriteAllText(Path.Combine(_directory.FullName, "settings.json"), json);

        Assert.AreEqual(new YearbarPreferences(), new PreferencesStore(_directory.FullName).Load());
    }

    [TestMethod]
    public void ReadsLegacyPrecisionAndPrefersSavedSettings()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, "precision.txt"), "4");
        var store = new PreferencesStore(_directory.FullName);

        Assert.AreEqual(4, store.Load().Precision);
        Assert.IsTrue(store.Save(new YearbarPreferences { Precision = 1 }));
        Assert.AreEqual(1, new PreferencesStore(_directory.FullName).Load().Precision);
    }

    [TestMethod]
    public void SavesAndReplacesPreferencesAcrossRestarts()
    {
        var store = new PreferencesStore(_directory.FullName);
        var saved = new YearbarPreferences
        {
            Precision = 3,
            Theme = WidgetTheme.Dark,
            Accent = WidgetAccent.Teal,
            AlwaysOnTop = true,
            ShowRemainingDays = false,
            NearTaskbar = true,
            CompactStrip = true,
            ShowTaskbarProgress = true,
            LiveUpdates = true,
            Location = new WidgetLocation("Display 2", 0.25, 0.75)
        };

        Assert.IsTrue(store.Save(new YearbarPreferences()));
        Assert.IsTrue(store.Save(saved));
        Assert.AreEqual(saved, new PreferencesStore(_directory.FullName).Load());
        Assert.AreEqual(1, _directory.GetFiles().Length);
    }

    [TestMethod]
    public void NormalizesInvalidFieldsWithoutDiscardingValidOptions()
    {
        File.WriteAllText(Path.Combine(_directory.FullName, "settings.json"),
            """{"Precision":99,"Theme":99,"Accent":99,"AlwaysOnTop":true,"Location":{"Monitor":"Display 2","Horizontal":-3,"Vertical":1}}""");

        Assert.AreEqual(new YearbarPreferences { AlwaysOnTop = true }, new PreferencesStore(_directory.FullName).Load());
    }
}
