using WindowsInput;

namespace TerrariaFishingBot;

public static class Mouse
{
    private const int DelayBetweenClick = 100;

    private static readonly InputSimulator _simulator = new();

    public static async void LeftMouseClick()
    {
        if (!TerrariaWindow.IsActive())
            return;

        _simulator?.Mouse?.LeftButtonDown();

        try
        {
            await Task.Delay(DelayBetweenClick);
        }
        finally
        {
            _simulator?.Mouse?.LeftButtonUp();
        }
    }
}