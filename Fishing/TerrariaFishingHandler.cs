using TerrariaFishingBot.Memory;

namespace TerrariaFishingBot;

public sealed class TerrariaFishingHandler : IDisposable
{
    private const int BiteDelay = 50;
    private const int WaitDelay = 500;

    private readonly TerrariaMemoryReader _reader;
    private readonly CatchWhiteList _whiteList;

    private readonly bool _onlyWithSonar;
    private readonly bool _noBeep;
    private readonly bool _printCatch;

    public TerrariaFishingHandler(string? catchWhiteListPath, bool onlyWithSonar, bool noBeeb, bool printCatch)
    {
        var filePath = string.Empty;
        _reader = new();

        if (!string.IsNullOrEmpty(catchWhiteListPath) && onlyWithSonar)
            filePath = catchWhiteListPath;

        _whiteList = new(filePath);
        _onlyWithSonar = onlyWithSonar;
        _noBeep = noBeeb;
        _printCatch = printCatch;
    }

    public async Task UpdateAsync()
    {
        if (!TerrariaWindow.IsActive())
            return;

        if (_onlyWithSonar)
        {
            if (!_reader.HasSonar)
            {
                if (_reader.HaveSonarInInventory)
                {
                    Console.WriteLine("Use sonar potion");
                    //TODO: Выпить
                }
                else
                {
                    Console.WriteLine("Fishing using the whitelist is not possible without a sonar potion");

                    if (!_noBeep)
                        Console.Beep();
                }
            }
        }

        if (!_reader.CanFish())
            return;

        if (!_reader.HasBobber)
        {
            Mouse.LeftMouseClick();
            return;
        }

        if (_reader.HasBobber && !_reader.BobberInLiquid() 
            && !_reader.IsReelingIn && !_reader.CatchFellThrough)
        {
            Console.WriteLine("The float is not in the liquid");

            if (!_noBeep)
            {
                Console.Beep();
                return;
            }
        }

        if (!_reader.HasBite || !CanReelIn())
            return;
      
        Mouse.LeftMouseClick();

        if (_printCatch)
            Console.WriteLine($"{_reader.CaughtItemName}");

        await FishingStatistics.AddCatchAsync(_reader.CaughtItemName);
    }

    public int GetPollingDelay()
    {
        return _reader.HasBite ? BiteDelay : WaitDelay;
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