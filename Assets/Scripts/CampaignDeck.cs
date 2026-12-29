using System;
using UnityEngine;

public sealed class CampaignDeck
{
    readonly SiegeRules level;
    readonly MonsterData[] monsters, specials = new MonsterData[2];
    public bool UnlockAll { get; private set; }
    public int Capacity => monsters.Length;
    public bool Ready => Array.Exists(monsters, m => m);
    public MonsterData At(bool special, int i) => (special ? specials : monsters)[i];
    public bool Contains(MonsterData card) => card && Array.IndexOf(card.Special ? specials : monsters, card) >= 0;
    readonly int levelId;
    public bool SecondSpecial => UnlockAll || SiegeCampaign.Cleared(level.secondSpecialAfterLevel);
    public bool Unlocked(MonsterData card) => card && card.MonsterPrefab && (UnlockAll ||
        SiegeCampaign.Unlocked(card.unlockAfterLevel,card.unlockEvent));

    public CampaignDeck(SiegeRules level,int id)
    {
        this.level = level;
        levelId = id;
        monsters = new MonsterData[Mathf.Clamp(level.deckSlots,1,10)];
        Fill(level.roster);
        Fill(level.specials);
    }

    public void RecordWin()
    {
        SiegeCampaign.Shared.Complete(levelId);

    }

    public bool Set(bool special, int index, MonsterData card)
    {
        var slots = special ? specials : monsters;
        if (index < 0 || index >= slots.Length || (special && index == 1 && !SecondSpecial)) return false;
        if (card)
        {
            var pool = special ? level.specials : level.roster;
            if (!Unlocked(card) || card.Special != special || pool == null || Array.IndexOf(pool,card) < 0) return false;
            int previous = Array.IndexOf(slots,card);
            if (previous >= 0) slots[previous] = null;
        }
        slots[index] = card;
        return true;
    }

    void Fill(MonsterData[] pool)
    {
        if (pool == null) return;
        foreach (var card in pool)
            if (Unlocked(card) && !Contains(card))
                Set(card.Special,Array.IndexOf(card.Special ? specials : monsters,null),card);
    }

    public void DebugUnlock(bool equip)
    {
        UnlockAll = true;
        if (!equip) return;
        Fill(level.roster);
        Fill(level.specials);
    }

    public void ResetOverrides()
    {
        UnlockAll = false;
        foreach (var slots in new[]{ monsters, specials })
            for (int i = 0; i < slots.Length; i++)
                if (!Unlocked(slots[i])) slots[i] = null;
        if (!SecondSpecial) specials[1] = null;
        if (!specials[0] && !specials[1]) Fill(level.specials);
        if (!Ready) Fill(level.roster);
    }
}
