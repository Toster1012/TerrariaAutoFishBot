using TerrariaFishingBot.Memory;

namespace TerrariaFishingBot;

public sealed class TerrariaFishingHandler : IDisposable
{
    private readonly TerrariaMemoryReader _reader;
    private readonly CatchWhiteList _whiteList;

    private readonly bool _onlyWithSonar;

    public TerrariaFishingHandler(string? catchWhiteListPath, bool onlyWithSonar)
    {
        var filePath = string.Empty;
        _reader = new();

        if (!string.IsNullOrEmpty(catchWhiteListPath) && onlyWithSonar)
            filePath = catchWhiteListPath;

        _whiteList = new(filePath);
        _onlyWithSonar = onlyWithSonar;
    }

    public async Task UpdateAsync()
    {
        if (!TerrariaWindow.IsActive())
            return;

        if (!_reader.CanFish())
        { 
            if (_onlyWithSonar)
            {
                if (!_reader.HasSonar)
                {
                    if (_reader.HaveSonarInInventory)
                        Console.WriteLine();
                        //TODO: Выпить
                    else
                        Console.WriteLine("Fishing using the whitelist is not possible without a sonar potion");
                }
            }

            return;
        }

        if (!_reader.HasBobber)
        {
            Mouse.LeftMouseClick();
            return;
        }

        if (!_reader.HasBite || !CanReelIn())
            return;

        Console.WriteLine($"{_reader.CaughtItemName}");
        await FishingStatistics.AddCatchAsync(_reader.CaughtItemName);
        Mouse.LeftMouseClick();
    }

    public void Dispose()
    {
        _reader.Dispose();
    }

    private bool CanReelIn()
    {
        if (!_onlyWithSonar)
            return true;

        if (!_reader.HasSonar)
            return false;

        return _whiteList.Contains(_reader.CaughtItemName);
    }
}