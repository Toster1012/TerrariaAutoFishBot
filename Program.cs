using TerrariaFishingBot;

if (args.Length == 0)
    throw new Exception("Incorect argument");

var catchWhiteList = args[0];
var onlyWithSonar = args.Contains("-s");

using var state = new TerrariaFishingHandler(catchWhiteList, onlyWithSonar);

Console.WriteLine("Бот для авто рыбалки запущен");

while (true)
{
    state.Update();

    await Task.Delay(500);
}