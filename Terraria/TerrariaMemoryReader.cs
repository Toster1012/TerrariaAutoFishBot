using Microsoft.Diagnostics.Runtime;
using System;
using System.Diagnostics;

namespace TerrariaFishingBot.Memory;

internal sealed class TerrariaMemoryReader : IDisposable
{
    private const int SonarItemId = 2355;
    private const int MaxRequestLocalPlayer = 5;

    private readonly ClrType _langType;
    private readonly ClrAppDomain _domain;
    private readonly DataTarget _target;
    private readonly ClrModule _module;

    private ClrType _mainType;

    public TerrariaMemoryReader()
    {
        using var process = Process.GetProcessesByName("Terraria").FirstOrDefault() ?? throw new InvalidOperationException("Terraria not started");

        _target = DataTarget.AttachToProcess(process.Id, suspend: false);

        try
        {
            var runtime = _target.ClrVersions[0].CreateRuntime();

            _module = runtime
                .EnumerateModules()
                .FirstOrDefault(m => m.Name?.EndsWith("Terraria.exe", StringComparison.OrdinalIgnoreCase) == true)
                    ?? throw new InvalidOperationException("Terraria.exe not found");

            _mainType = _module.GetTypeByName("Terraria.Main") ?? throw new InvalidOperationException("Terraria.Main not found");
            _langType = _module.GetTypeByName("Terraria.Lang") ?? throw new InvalidOperationException("Terraria.Lang not found");
            _domain = runtime.AppDomains[0];
        }
        catch
        {
            _target.Dispose();
            throw;
        }
    }

    public bool HasSonar => GetLocalPlayer().ReadField<bool>("sonarPotion");
    public bool HasBobber => TryGetBobber(out _);
    public bool IsDead => GetLocalPlayer().ReadField<bool>("dead");
    public bool IsMenu => IsMenuInternal();
    public bool IsInGameOptionsWindow => IsInGameOptionsWindowInternal();
    public bool IsGamePaused => IsGamePausedInternal();
    public bool SelectItemIsFishingRod => SelectItemIsFishingRodInternal();
    public bool HaveSonarInInventory => HaveSonarInInventoryInternal();
    public bool HasBite => HasBiteInternal();
    public bool OnHooked => OnHookedInternal();
    public bool CatchFellThrough => CatchFellThroughInternal();
    public bool IsReelingIn => IsReelingInInternal();
    public int GetSelectItemId => GetSelectedItemIdInternal();
    public int? CaughtItemId => GetCaughtItemId();
    public string? CaughtItemName => CaughtItemId is int itemId ? GetItemName(itemId) : null;

    public bool CanFish()
    {
        return !IsDead && !IsMenu && !IsInGameOptionsWindow && !IsGamePaused && SelectItemIsFishingRod;
    }

    public bool BobberInLiquid()
    {
        if (!TryGetBobber(out var bobber))
            return false;

        return bobber.ReadField<bool>("wet") 
            || bobber.ReadField<bool>("lavaWet") 
            || bobber.ReadField<bool>("honeyWet") 
            || bobber.ReadField<bool>("shimmerWet");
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

    private int GetPlayerIndex()
    {
        return _mainType.GetStaticFieldByName("myPlayer")!.Read<int>(_domain);
    }

    private ClrObject GetLocalPlayer()
    {
        for (int i = 0; i < MaxRequestLocalPlayer; i++)
        {
            try
            {
                var arrayObject = _mainType.GetStaticFieldByName("player")!.ReadObject(_domain);

                if (!arrayObject.IsValid || arrayObject.IsNull)
                    continue;

                var players = arrayObject.AsArray();
                var playerIndex = GetPlayerIndex();

                if (playerIndex < 0 || playerIndex >= players.Length)
                    continue;

                return players.GetObjectValue(playerIndex);
            }
            catch (InvalidOperationException)
            {
                _mainType = _module.GetTypeByName("Terraria.Main") ?? throw new InvalidOperationException("Terraria.Main not found");
                continue;
            }
        }

        throw new InvalidOperationException("The number of requests from the local player has been exceeded");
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

    private bool IsMenuInternal()
    {
        return _mainType.GetStaticFieldByName("gameMenu")!.Read<bool>(_domain);
    }

    private bool IsInGameOptionsWindowInternal()
    {
        return _mainType.GetStaticFieldByName("ingameOptionsWindow")!.Read<bool>(_domain);
    }

    private bool IsGamePausedInternal()
    {
        return _mainType.GetStaticFieldByName("gamePaused")!.Read<bool>(_domain);
    }

    private bool SelectItemIsFishingRodInternal()
    {
        var item = GetSelectItem();

        if (item is null)
            return false;

        return !item.Value.IsNull && item.Value.ReadField<int>("fishingPole") > 0;
    }

    private bool IsReelingInInternal()
    {
        if (!TryGetBobber(out var bobber))
            return false;

        var ai = bobber.ReadObjectField("ai").AsArray();
        return ai.GetValue<float>(0) is 1f;
    }

    private int GetSelectedItemIdInternal()
    {
        var item = GetSelectItem();

        if (item is null)
            return -1;

        return item.Value.ReadField<int>("type");
    }

    private bool HaveSonarInInventoryInternal()
    {
        var inventory = GetLocalPlayer().ReadObjectField("inventory").AsArray();

        for (int i = 0; i < inventory.GetLength(0); i++)
        {
            var item = inventory.GetObjectValue(i);

            if (item.IsNull || !item.IsValid)
                continue;

            if (item.ReadField<int>("type") == SonarItemId)
                return true;
        }

        return false;
    }

    private bool OnHookedInternal()
    {
        if (!TryGetBobber(out var bobber))
            return false;

        var ai = bobber.ReadObjectField("ai").AsArray();
        return ai.GetValue<float>(0) >= 1f;
    }

    private bool CatchFellThroughInternal()
    {
        if (!TryGetBobber(out var bobber))
            return false;

        var ai = bobber.ReadObjectField("ai").AsArray();
        return ai.GetValue<float>(0) is 2f or 3f;
    }

    private ClrObject? GetSelectItem()
    {
        var state = GetLocalPlayer().ReadValueTypeField("selectedItemState");
        var hotBarSelectId = state.ReadField<int>("selected");
        var inventory = GetLocalPlayer().ReadObjectField("inventory").AsArray();

        return inventory.GetObjectValue(hotBarSelectId);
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
}