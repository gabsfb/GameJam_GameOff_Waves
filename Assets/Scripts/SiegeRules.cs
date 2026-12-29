using UnityEngine;


public class SiegeRules : ScriptableObject
{
    public Material skybox;
    public Material ground, platform, path, bridge, accent, rim;
    [Range(1,10)] public int deckSlots = 5;
    public MonsterData[] roster;
    public MonsterData[] specials;
    [Min(0)] public int secondSpecialAfterLevel = 2;
    public GameObject soldierPrefab;
    public GameObject tankPrefab;
    public Material overlay;
    public GameObject hivePrefab;
    static SiegeRules cached;
    public static SiegeRules Shared => cached ? cached : cached = Resources.Load<SiegeRules>("SiegeRules");
    [Min(1)] public float hiveRadius = 13, towerRadius = 10, pathRadius = 3;
    [Min(1)] public float rebuildSeconds = 60;
    [Min(0)] public int startingEnergy = 10, killReward = 1;
    [Min(1)] public int energyCap = 20;
    [Min(0)] public float energyPerSecond = .5f, bonusPerTower = .5f;
}
