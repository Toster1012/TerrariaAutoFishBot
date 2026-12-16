namespace TerrariaFishingBot;

public sealed class CatchWhiteList
{
    private readonly string _fishPathFolder;
    private readonly List<string> _exactMatches;
    private readonly List<string> _partialMatches;

    private readonly bool _whiteListWork = true;

    public CatchWhiteList(string? catchWhiteListPath)
    {
        if (string.IsNullOrEmpty(catchWhiteListPath))
            _whiteListWork = false;

        _fishPathFolder = Path.Combine(AppContext.BaseDirectory, "Fish");
        _exactMatches = [];
        _partialMatches = [];

        if (!_whiteListWork)
            return;

        var fishPath = Path.Combine(_fishPathFolder, $"{catchWhiteListPath}.txt");

        if (File.Exists(catchWhiteListPath))
        {
            Parse(catchWhiteListPath);
            return;
        }

        if (File.Exists(fishPath))
        {
            Parse(fishPath);
            return;
        }

        throw new FileNotFoundException($"File not found from path: {catchWhiteListPath} and {fishPath}");
    }

    public bool Contains(string? catchName)
    {
        if (!_whiteListWork)
            return true;

        if (string.IsNullOrEmpty(catchName))
            return false;

        if (_exactMatches.Any(name => string.Equals(name, catchName, StringComparison.OrdinalIgnoreCase)))
            return true;

        if (_partialMatches.Any(pattern => catchName.Contains(pattern, StringComparison.OrdinalIgnoreCase)))
            return true;

        return false;
    }

    private void Parse(string filePath)
    {
        var lines = File.ReadAllLines(filePath);

        foreach (var line in lines)
        {
            if (line.StartsWith('*'))
            {
                var partialName = line[1..];

                if (string.IsNullOrWhiteSpace(partialName))
                    continue;

                _partialMatches.Add(partialName);
                continue;
            }

            _exactMatches.Add(line);
        }
    }
}