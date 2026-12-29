using UnityEngine;


[CreateAssetMenu(fileName = "MonsterData", menuName = "Scriptable Objects/MonsterData")]
public class MonsterData : ScriptableObject
{
    [SerializeField] private string monsterName;
    [SerializeField] private float moveSpeed;
    [SerializeField] private float attackDamage;
    [SerializeField] private float healthPoints;
    [SerializeField] private float attackSpeed;
    [SerializeField] private float attackRange;
    [SerializeField] private int cost;
    [SerializeField] private Sprite icon;
    
    [TextArea] public string description;
    [Tooltip("Stable campaign level ID. Leave zero for a starter or event-only card.")]
    [Min(0)] public int unlockAfterLevel;
    public string unlockEvent;
    [Min(1)] public float detectionRadius = 5;

    [SerializeField] private GameObject monsterPrefab;


    public Sprite Icon => icon;
    public string Name => monsterName;
    public float MoveSpeed => moveSpeed;
    public float AttackDamage => attackDamage;
    public float HealthPoints => healthPoints;
    public float AttackSpeed => attackSpeed;
    public float AttackRange => attackRange;
    public int Cost => cost;
    public GameObject MonsterPrefab => monsterPrefab;
    public bool Special => monsterPrefab && monsterPrefab.TryGetComponent<Item>(out _);


    
}
