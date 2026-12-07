using System;

public enum ArcaneSiegeState { Unavailable, SiegeReady, Charging, Firing, Impact, Exhausted }

/// <summary>Immutable command payload: resource changes after acceptance cannot alter damage.</summary>
[Serializable]
public struct ArcaneSiegeShot
{
    public int sequence, turn, player, mana, damage;
}

/// <summary>Unity-independent turn ledger, also usable by a future authoritative match host.</summary>
public sealed class ArcaneSiegeRules
{
    readonly int[] used = new int[2];
    int player = -1, turn, sequence;
    bool busy, impacted;
    ArcaneSiegeShot shot;
    public bool Busy => busy;
    public int Used(int side) => side >= 0 && side < 2 ? used[side] : 0;
    public ArcaneSiegeShot Shot => shot;

    public void BeginTurn(int side)
    {
        if (side < 0 || side > 1 || side == player) return;
        player = side;
        used[side] = 0;
        turn++;
    }

    public bool CanFire(int side, int mana, int minimum, int limit, bool hasEnemy, bool blocked, bool ended)
        => side >= 0 && side < 2 && side == player && !busy && !blocked && !ended &&
           !hasEnemy && mana >= Math.Max(1, minimum) && used[side] < Math.Max(1, limit);

    public bool TryFire(int side, int mana, int minimum, int limit, float multiplier,
        bool hasEnemy, bool blocked, bool ended, out ArcaneSiegeShot accepted)
    {
        accepted = default;
        if (!CanFire(side, mana, minimum, limit, hasEnemy, blocked, ended)) return false;
        double scaled = mana * (double)multiplier;
        if (double.IsNaN(scaled) || double.IsInfinity(scaled) || scaled < 0) return false;
        shot = new ArcaneSiegeShot { sequence = ++sequence, turn = turn, player = side, mana = mana,
            damage = (int)Math.Min(int.MaxValue, Math.Floor(scaled + .5d)) };
        used[side]++;
        busy = true;
        impacted = false;
        accepted = shot;
        return true;
    }

    public bool TryImpact(int id, out ArcaneSiegeShot accepted)
    {
        accepted = shot;
        if (!busy || impacted || id != shot.sequence) return false;
        impacted = true; // reserve before any callbacks
        return true;
    }

    public void Finish() { busy = false; }
}
