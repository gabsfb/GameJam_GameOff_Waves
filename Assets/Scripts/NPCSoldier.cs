using UnityEngine;
using UnityEngine.AI;

public class NPCSoldier : MonoBehaviour
{
    [SerializeField] MonsterData monsterData;
    [SerializeField] Animator animator;
    [SerializeField] Transform shootPoint;
    public bool melee;
    public float range = 5;
    public Health HP { get; private set; }
    GameManager game;
    DefenseTower tower;
    Vector3 home;
    NavMeshAgent agent;
    float nextAttack, thinkAt;

    public void Initialize(GameManager match, DefenseTower owner)
    {
        game = match;
        tower = owner;
        home = transform.position;
        HP = GetComponent<Health>();
        HP.SetMaxHealth(monsterData.HealthPoints);
        agent = GetComponent<NavMeshAgent>();
        agent.enabled = true;
        agent.speed = monsterData.MoveSpeed;
        agent.stoppingDistance = .15f;
    }

    void Update()
    {
        if (!game || !game.Running || !HP.IsAlive() || !agent.isOnNavMesh) return;
        if (animator) animator.SetFloat("Speed", agent.velocity.magnitude);
        if (game.Elapsed < thinkAt) return;
        thinkAt = game.Elapsed + .1f;
        var target = game.NearestMonster(tower.transform.position, tower.guardRadius, transform.position);
        Vector3 destination = target ? target.transform.position : home;
        Vector3 delta = destination - transform.position;
        delta.y = 0;
        bool attack = target && delta.sqrMagnitude <= range * range;
        if (animator) animator.SetBool("IsShooting", attack && !melee);
        agent.isStopped = attack;
        if (!attack)
        {
            if ((agent.destination - destination).sqrMagnitude > .04f) agent.SetDestination(destination);
            return;
        }
        if (delta.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(delta);
        if (game.Elapsed < nextAttack) return;
        nextAttack = game.Elapsed + monsterData.AttackSpeed;
        Vector3 from = shootPoint && !melee ? shootPoint.position : transform.position + Vector3.up;
        SiegeShot.Draw(game.Rules.overlay, from, destination, melee ? Color.red : Color.yellow, melee ? .16f : .045f);
        target.HP.TakeDamage(monsterData.AttackDamage);
    }
}
