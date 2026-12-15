using System.Text.RegularExpressions;

namespace TerrariaFishingBot;

public static class FishingStatistics
{
    private static readonly string _statisticsFilePath;
    private static readonly SemaphoreSlim _semaphore;

    private static readonly Dictionary<string, int> _catchCount;
    private static int _totalCatch;

    static FishingStatistics()
    {
        _statisticsFilePath = Path.Combine(AppContext.BaseDirectory, "StatisticsFile.txt");
        _semaphore = new(1, 1);

        _catchCount = [];
        _totalCatch = 0;
    }

    public static async ValueTask Init()
    {
        await CreateFileAsync();
        await LoadStatisticAsync();
    }

    public static async ValueTask AddCatchAsync(string? catchObject)
    {
        if (string.IsNullOrEmpty(catchObject))
            return;

        _catchCount[catchObject] = _catchCount.GetValueOrDefault(catchObject) + 1;
        _totalCatch++;

        await SaveStatisticAsync();
    }

    public static async ValueTask DeleteStatisticAsync()
    {
        await _semaphore.WaitAsync();

        try
        {
            if (!File.Exists(_statisticsFilePath))
                return;

            File.Delete(_statisticsFilePath);
        }
        catch (IOException)
        {
            throw;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public static async ValueTask PrintStatisticAsync()
    {
        await _semaphore.WaitAsync();

        try
        {
            if (!File.Exists(_statisticsFilePath))
            {
                Console.WriteLine("Статистика пока пустая");
                return;
            }

            var file = await File.ReadAllTextAsync(_statisticsFilePath);

            if (string.IsNullOrEmpty(file) || string.IsNullOrWhiteSpace(file))
            {
                Console.WriteLine("Статистика пока пустая");
                return;
            }

            Console.WriteLine("Статистика:");
            Console.WriteLine(file);
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public static async ValueTask DisposeAsync()
    {
        await SaveStatisticAsync();

        _semaphore.Dispose();
    }

    private static async ValueTask SaveStatisticAsync()
    {
        if (_catchCount.Count == 0 || _totalCatch == 0)
            return;

        await _semaphore.WaitAsync();

        try
        {
            using var stream = File.Open(_statisticsFilePath, FileMode.Open, FileAccess.Write, FileShare.Read);
            using var writer = new StreamWriter(stream) { AutoFlush = true };

            foreach (var (catchName, count) in _catchCount)
                await writer.WriteLineAsync($"{catchName} [{count}]");

            await writer.WriteLineAsync($"\nВыловленно всего: {_totalCatch}");
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private static async ValueTask LoadStatisticAsync()
    {
        await _semaphore.WaitAsync();

        try
        {
            using var stream = File.Open(_statisticsFilePath, FileMode.Open, FileAccess.Read, FileShare.Read);
            using var reader = new StreamReader(stream);

            string? line;

            while ((line = await reader.ReadLineAsync()) != null)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                if (line.StartsWith("Выловленно всего:"))
                {
                    _totalCatch = int.Parse(Regex.Match(line, @"\d+").Value);
                    break;
                }

                var match = Regex.Match(line, @"^(?<name>.+?)\s*\[(?<count>\d+)\]$");

                if (!match.Success)
                    continue;

                var catchName = match.Groups["name"].Value;
                var count = int.Parse(match.Groups["count"].Value);

                _catchCount[catchName] = count;
            }
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private static async ValueTask CreateFileAsync()
    {
        await _semaphore.WaitAsync();

        try
        {
            if (File.Exists(_statisticsFilePath))
                return;

            using var stream = File.Create(_statisticsFilePath);
        }
        catch (IOException)
        {
            throw;
        }
        finally
        {
            _semaphore.Release();
        }
    }
}