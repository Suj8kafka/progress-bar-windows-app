using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Yearbar.Core;

public sealed class PreferencesStore(string directory)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter<WidgetTheme>(), new JsonStringEnumConverter<WidgetAccent>() }
    };

    private readonly string _path = Path.Combine(directory, "settings.json");

    public YearbarPreferences Load()
    {
        try
        {
            using var stream = File.OpenRead(_path);
            if (stream.Length <= 16 * 1024 && JsonSerializer.Deserialize<YearbarPreferences>(stream, JsonOptions) is { } saved)
            {
                return saved with
                {
                    Precision = ValidatePrecision(saved.Precision),
                    Theme = Enum.IsDefined(saved.Theme) ? saved.Theme : WidgetTheme.System,
                    Accent = Enum.IsDefined(saved.Accent) ? saved.Accent : WidgetAccent.System,
                    Location = saved.Location is { IsValid: true } ? saved.Location : null
                };
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException)
        {
            // Recover using the only setting stored by earlier versions, if it is available.
        }

        return new YearbarPreferences { Precision = LoadLegacyPrecision() };
    }

    public bool Save(YearbarPreferences preferences)
    {
        string temporaryFile = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            Directory.CreateDirectory(directory);
            try
            {
                using (var stream = File.Create(temporaryFile))
                    JsonSerializer.Serialize(stream, preferences, JsonOptions);

                File.Move(temporaryFile, _path, overwrite: true);
                return true;
            }
            finally
            {
                File.Delete(temporaryFile);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private int LoadLegacyPrecision()
    {
        try
        {
            return int.TryParse(File.ReadAllText(Path.Combine(directory, "precision.txt")), NumberStyles.Integer,
                CultureInfo.InvariantCulture, out int precision) ? ValidatePrecision(precision) : YearbarPreferences.DefaultPrecision;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return YearbarPreferences.DefaultPrecision;
        }
    }

    private static int ValidatePrecision(int precision) => precision is >= 0 and <= YearbarPreferences.MaximumPrecision
        ? precision : YearbarPreferences.DefaultPrecision;
}
