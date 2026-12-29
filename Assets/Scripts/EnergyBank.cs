using UnityEngine;

public sealed class EnergyBank
{
    readonly SiegeRules level;
    float balance;
    public bool Unlimited { get; set; }
    public float Balance => balance;
    public int Available => Mathf.FloorToInt(balance);
    public float Rate(int down) => level.energyPerSecond * (1 + level.bonusPerTower * down);
    public EnergyBank(SiegeRules level)
    {
        this.level = level;
        Add(level.startingEnergy);
    }

    public void Add(float amount) => balance = Mathf.Clamp(balance + amount, 0, level.energyCap);
    public bool CanPay(int cost) => cost >= 0 && (Unlimited || Available >= cost);
    public bool Spend(int cost)
    {
        if (!CanPay(cost)) return false;
        if (!Unlimited) balance -= cost;
        return true;
    }
}
