using TerrariaFishingBot;

public sealed class Program
{
    private static int _isExiting;

    private static async Task Main(string[] args)
    {
        await FishingStatistics.Init();

        using var cts = new CancellationTokenSource();

        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        AppDomain.CurrentDomain.ProcessExit += (_, _) => OnExit();

        try
        {
            if (args.Length > 0 && args[0] == "--stat")
            {
                if (args.Length >= 2 && args[1] == "-d")
                {
                    await FishingStatistics.DeleteStatisticAsync();
                    return;
                }

                await FishingStatistics.PrintStatisticAsync();
                return;
            }

            var onlyWithSonar = args.Length != 0 && !args[0].StartsWith('-');
            var catchWhiteList = onlyWithSonar ? args[0] : null;
            var noBeep = args.Contains("-nb");
            var printCatch = args.Contains("-p");

            using var state = new TerrariaFishingHandler(catchWhiteList, onlyWithSonar, noBeep, printCatch);

            Console.WriteLine("Бот для авто рыбалки запущен\n");

            while (!cts.IsCancellationRequested)
            {
                await state.UpdateAsync();
                await Task.Delay(state.GetPollingDelay(), cts.Token);
            }
        }
        catch (OperationCanceledException) 
            when (cts.IsCancellationRequested)
        {
        }
        finally
        {
            OnExit();
        }
    }

    private static void OnExit()
    {
        if (Interlocked.Exchange(ref _isExiting, 1) != 0)
            return;

        FishingStatistics.DisposeAsync().GetAwaiter().GetResult();
    }
}