namespace McKeyLib.Puzzle.Loader;

/// <summary>OS-specific default root for the shared AoC input tree.</summary>
public static class AoCConfig
{
    public static string DefaultRoot
    {
        get
        {
            if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            {
                var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return Path.Combine(home, "Devs", "AoC");
            }

            return @"d:\YandexDisk\Devs\AoC";
        }
    }
}

/// <summary>Loads puzzle input files from disk.</summary>
public sealed class FileLoader
{
    private readonly string _root;

    public FileLoader(string? root = null)
    {
        _root = root ?? AoCConfig.DefaultRoot;
    }

    public string Root => _root;

    public string InputPath(int year, int day) =>
        Path.Combine(_root, "AoCInput", year.ToString(), $"day{day:D2}.txt");

    /// <summary>
    /// Reads and trims input for year/day. Normalizes CRLF to LF.
    /// </summary>
    public string LoadInput(int year, int day)
    {
        var path = InputPath(year, day);
        if (!File.Exists(path))
            throw new FileNotFoundException($"Input file not found: {path}", path);

        var text = File.ReadAllText(path)
            .Replace("\r\n", "\n")
            .Replace('\r', '\n')
            .Trim();
        return text;
    }
}
