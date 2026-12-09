using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace Yearbar;

internal static class PrecisionSettings
{
    public const int Default = 2;
    public const int Maximum = 4;

    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Yearbar");
    private static readonly string FilePath = Path.Combine(SettingsDirectory, "precision.txt");

    public static int Load()
    {
        try
        {
            return int.TryParse(File.ReadAllText(FilePath), NumberStyles.Integer, CultureInfo.InvariantCulture,
                out int precision) && precision is >= 0 and <= Maximum ? precision : Default;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return Default;
        }
    }

    public static void Save(int precision)
    {
        string temporaryFile = Path.Combine(SettingsDirectory, Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            try
            {
                File.WriteAllText(temporaryFile, precision.ToString(CultureInfo.InvariantCulture));
                File.Move(temporaryFile, FilePath, overwrite: true);
            }
            finally
            {
                File.Delete(temporaryFile);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Trace.TraceWarning("Could not save the Yearbar precision setting: {0}", error.Message);
        }
    }
}
