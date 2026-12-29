using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public abstract class DefenseTower : MonoBehaviour
{
    public enum Weapon { None, Plasma, Fire }
    public Weapon weapon;
    [Tooltip("Grid width and depth in cells")] public Vector2Int footprint = new(3,3);
    protected abstract int Regulars { get; }
    protected abstract int Tanks { get; }
    [Min(.1f)] public float respawnSeconds = 10;
    [Min(0)] public float healingPerSecond = 3, quietSeconds = 5;
    [Min(1)] public float guardRadius = 12, formationRadius = 4;
    [Min(0)] public float attackRadius = 12, damage = 12, splashRadius = 3;
    [Min(.1f)] public float attackInterval = 1.5f;
    public abstract bool IsMain { get; }
    public Health HP { get; private set; }
    public bool Alive => HP && HP.IsAlive();
    public readonly List<NPCSoldier> Guards = new();
    protected GameManager game;
    readonly Queue<int> vacancies = new();
    float remaining, lastHit, nextAttack, nextHeal;
    int Capacity => Regulars + Tanks;

    public void Initialize(GameManager match)
    {
        game = match;
        HP = GetComponent<Health>();
        HP.Hit += Disturbed;
        HP.OnDeath += Fall;
        SetOnline(true);
        for (int i = 0; i < Capacity; i++) Spawn(i);
    }

    void Disturbed() => lastHit = game.Elapsed;
    void Fall()
    {
        SetOnline(false);
        game.DestroyedTower(this);
    }
    public void Restore()
    {
        HP.Revive();
        Disturbed();
        SetOnline(true);
    }
    protected virtual void SetOnline(bool online) {}

    void Spawn(int slot)
    {
        bool tank = slot >= Regulars;
        Vector3 home = transform.position + Quaternion.Euler(0, 360f * slot / Capacity, 0) *
            Vector3.forward * formationRadius;
        if (!NavMesh.SamplePosition(home, out var hit, formationRadius + 5, NavMesh.AllAreas))
        {
            vacancies.Enqueue(slot);
            return;
        }
        var prefab = tank ? game.Rules.tankPrefab : game.Rules.soldierPrefab;
        var guard = Instantiate(prefab, hit.position, Quaternion.identity).GetComponent<NPCSoldier>();
        guard.Initialize(game, this);
        Guards.Add(guard);
        guard.HP.Hit += Disturbed;
        guard.HP.OnDeath += () =>
        {
            Guards.Remove(guard);
            if (vacancies.Count == 0) remaining = respawnSeconds;
            vacancies.Enqueue(slot);
            game.Energy.Add(game.Rules.killReward);
            Destroy(guard.gameObject);
        };
    }

    protected virtual void Update()
    {
        if (!game || !game.Running || !Alive) return;
        if (vacancies.Count > 0 && (remaining -= Time.deltaTime) <= 0)
        {
            Spawn(vacancies.Dequeue());
            remaining = respawnSeconds;
        }
        if (game.Elapsed >= nextHeal && game.Elapsed - lastHit >= quietSeconds)
        {
            nextHeal = game.Elapsed + 1;
            foreach (var guard in Guards) guard.HP.Heal(healingPerSecond);
        }
        if (weapon == Weapon.None || game.Elapsed < nextAttack) return;
        var target = game.NearestMonster(transform.position, attackRadius);
        if (!target) return;
        nextAttack = game.Elapsed + attackInterval;
        Vector3 point = target.transform.position;
        SiegeShot.Draw(game.Rules.overlay, transform.position + Vector3.up * 2, point,
            weapon == Weapon.Fire ? Color.red : Color.cyan, .16f);
        if (weapon == Weapon.Plasma) target.HP.TakeDamage(damage);
        else
        {
            SiegeShot.Ring(game.Rules.overlay, point, splashRadius);
            for (int i = game.Monsters.Count - 1; i >= 0; i--)
            {
                var unit = game.Monsters[i];
                if ((unit.transform.position - point).sqrMagnitude <= splashRadius * splashRadius)
                    unit.HP.TakeDamage(damage);
            }
        }
    }
}
