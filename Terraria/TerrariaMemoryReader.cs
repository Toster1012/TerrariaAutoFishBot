using Microsoft.Diagnostics.Runtime;
using System.Diagnostics;

namespace TerrariaFishingBot.Memory;

internal sealed class TerrariaMemoryReader : IDisposable
{
    private readonly ClrType _mainType;
    private readonly ClrType _langType;
    private readonly ClrAppDomain _domain;
    private readonly DataTarget _target;

    public bool HasSonar => GetLocalPlayer().ReadField<bool>("sonarPotion");
    public bool HasBobber => TryGetBobber(out _);
    public bool HasBite => HasBiteInternal();
    public int? CaughtItemId => GetCaughtItemId();
    public string? CaughtItemName => CaughtItemId is int itemId ? GetItemName(itemId) : null;

    public TerrariaMemoryReader()
    {
        using var process = Process.GetProcessesByName("Terraria")
            .FirstOrDefault()
            ?? throw new InvalidOperationException("Terraria не запущена");

        _target = DataTarget.AttachToProcess(process.Id, suspend: false);

        try
        {
            var runtime = _target.ClrVersions[0].CreateRuntime();

            var module = runtime
                .EnumerateModules()
                .FirstOrDefault(m => m.Name?.EndsWith(
                    "Terraria.exe",
                    StringComparison.OrdinalIgnoreCase) == true)
                ?? throw new InvalidOperationException("Terraria.exe не найден");

            _mainType = module.GetTypeByName("Terraria.Main")
                ?? throw new InvalidOperationException("Terraria.Main не найден");

            _langType = module.GetTypeByName("Terraria.Lang")
                ?? throw new InvalidOperationException("Terraria.Lang не найден");

            _domain = runtime.AppDomains[0];
        }
        catch
        {
            _target.Dispose();
            throw;
        }
    }

    private int GetPlayerIndex()
    {
        return _mainType.GetStaticFieldByName("myPlayer")!.Read<int>(_domain);
    }

    private ClrObject GetLocalPlayer()
    {
        var players = _mainType.GetStaticFieldByName("player")!.ReadObject(_domain).AsArray();

        return players.GetObjectValue(GetPlayerIndex());
    }

    private bool TryGetBobber(out ClrObject bobber)
    {
        var playerIndex = GetPlayerIndex();
        var projectiles = _mainType.GetStaticFieldByName("projectile")!.ReadObject(_domain).AsArray();

        for (int i = 0; i < projectiles.Length; i++)
        {
            var projectile = projectiles.GetObjectValue(i);

            if (projectile.IsNull)
                continue;

            if (!projectile.ReadField<bool>("active"))
                continue;

            if (!projectile.ReadField<bool>("bobber"))
                continue;

            if (projectile.ReadField<int>("owner") != playerIndex)
                continue;

            bobber = projectile;
            return true;
        }

        bobber = default;
        return false;
    }

    private bool HasBiteInternal()
    {
        return TryGetBobber(out var bobber) && IsBiting(bobber);
    }

    private static bool IsBiting(ClrObject bobber)
    {
        var ai = bobber.ReadObjectField("ai").AsArray();

        return ai.GetValue<float>(1) < 0;
    }

    private int? GetCaughtItemId()
    {
        if (!TryGetBobber(out var bobber))
            return null;

        if (!IsBiting(bobber))
            return null;

        var localAI = bobber.ReadObjectField("localAI").AsArray();
        int itemId = (int)localAI.GetValue<float>(1);

        return itemId > 0 ? itemId : null;
    }

    public string? GetItemName(int itemId)
    {
        var items = _langType.GetStaticFieldByName("_itemNameCache")!.ReadObject(_domain).AsArray();

        if (itemId <= 0 || itemId >= items.Length)
            return null;

        var localizedText = items.GetObjectValue(itemId);

        if (localizedText.IsNull)
            return null;

        var value = localizedText.ReadObjectField("_value");

        return value.Type?.Name == "System.String" ? value.AsString() : null;
    }

    public void Dispose()
    {
        _target.Dispose();
    }
}