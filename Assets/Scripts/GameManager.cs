using UnityEngine;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    SiegeRules level;
    public SiegeBoard Board { get; private set; }
    public SiegeRules Rules => level;
    public EnergyBank Energy { get; private set; }
    public CampaignDeck Deck { get; private set; }
    public DefenseTower[] Towers { get; private set; }
    public readonly List<MonsterController> Monsters = new();
    public Deployment Placement { get; private set; }
    public float Elapsed { get; private set; }
    public bool Running { get; private set; }
    public bool Won { get; private set; }
    public int Down { get; private set; }
    public float RebuildAt { get; private set; }
    CanvasManager hud;

    public MonsterController NearestMonster(Vector3 center, float radius, Vector3? from = null)
    {
        MonsterController best = null;
        float distance = float.PositiveInfinity;
        foreach (var unit in Monsters)
        {
            var p = unit.transform.position;
            if ((p - center).sqrMagnitude > radius * radius) continue;
            float d = (p - (from ?? center)).sqrMagnitude;
            if (d < distance) { distance = d; best = unit; }
        }
        return best;
    }

    void Start()
    {
        level = SiegeRules.Shared;
        Board = FindFirstObjectByType<SiegeBoard>();
        if (!Board || Board.Hive == null || !Board.sites.Exists(site => site.Tower && site.Tower.IsMain))
        {
            Debug.LogError("This draft needs a HiveMind and a main crystal. Use Tools > Invasion > Level Editor to validate it.");
            enabled = false;
            return;
        }
        Energy = new EnergyBank(level);
        Deck = new CampaignDeck(level,Board.levelId);
        Towers = FindObjectsByType<DefenseTower>(FindObjectsSortMode.None);
        foreach (var tower in Towers) tower.Initialize(this);
        Placement = gameObject.AddComponent<Deployment>();
        Placement.Initialize(this);
        hud = FindFirstObjectByType<CanvasManager>();
        hud.Initialize(this);
    }

    public void Begin()
    {
        if (Running || Won || !Deck.Ready) return;
        Running = true;
        hud.Refresh();
    }

    public void DestroyedTower(DefenseTower tower)
    {
        if (!Running) return;
        if (tower.IsMain)
        {
            Running = false;
            Won = true;
            foreach (var unit in Monsters) StopAgent(unit);
            foreach (var defense in Towers)
                foreach (var guard in defense.Guards) StopAgent(guard);
            Placement.Cancel();
            Deck.RecordWin();
            hud.Refresh();
            return;
        }
        Down++;
        RebuildAt = Elapsed + level.rebuildSeconds;
        Placement.Recalculate();
    }

    static void StopAgent(Component unit)
    {
        if (unit.TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent) && agent.isOnNavMesh)
            agent.isStopped = true;
    }

    void Update()
    {
        if (!Running) return;
        float dt = Time.deltaTime;
        float boosted = Mathf.Clamp(RebuildAt - Elapsed, 0, dt);
        Energy.Add(Energy.Rate(Down) * boosted + Energy.Rate(0) * (dt - boosted));
        Elapsed += dt;
        if (Down > 0 && Elapsed >= RebuildAt)
        {
            foreach (var tower in Towers)
                if (!tower.Alive) tower.Restore();
            Down = 0;
            Placement.Recalculate();
        }
    }
}
