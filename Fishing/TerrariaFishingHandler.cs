using TerrariaFishingBot.Memory;

namespace TerrariaFishingBot;

public sealed class TerrariaFishingHandler : IDisposable
{
    private readonly TerrariaMemoryReader _reader;
    private readonly CatchWhiteList _whiteList;

    private readonly bool _onlyWithSonar;

    public TerrariaFishingHandler(string catchWhiteListPath, bool onlyWithSonar)
    {
        _reader = new();
        _whiteList = new(catchWhiteListPath);

        _onlyWithSonar = onlyWithSonar;
    }

    public async Task UpdateAsync()
    {
        if (!TerrariaWindow.IsActive())
            return;

        if (!_reader.CanFish())
            return;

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