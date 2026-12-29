using UnityEngine;
using UnityEngine.AI;

public class MonsterController : MonoBehaviour
{
    [SerializeField] Animator animator;
    public bool isAlternateAttack;
    public Health HP { get; private set; }
    protected GameManager game;
    protected MonsterData stats;
    protected NavMeshAgent agent;
    NavMeshPath route;
    readonly Vector3[] corners = new Vector3[96];
    Health target;
    float thinkAt, attackAt;
    bool left, hasWalk, hasDeath;

    public void Deploy(GameManager match, MonsterData data)
    {
        enabled = true;
        game = match;
        if (animator)
            foreach (var parameter in animator.parameters)
            {
                if (parameter.name == "IsWalking") hasWalk = true;
                if (parameter.name == "Die") hasDeath = true;
            }
        route = new NavMeshPath();
        stats = data;
        HP = GetComponent<Health>();
        HP.SetMaxHealth(data.HealthPoints);
        HP.OnDeath += Die;
        agent = GetComponent<NavMeshAgent>();
        agent.enabled = true;
        agent.speed = data.MoveSpeed;
        agent.stoppingDistance = .05f;
        game.Monsters.Add(this);
    }

    protected void Die()
    {
        game.Monsters.Remove(this);
        enabled = false;
        agent.enabled = false;
        if (hasDeath) animator.SetTrigger("Die");
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        Destroy(gameObject, 1);
    }

    void Update()
    {
        if (!game || !game.Running || !agent.isOnNavMesh) return;
        if (hasWalk) animator.SetBool("IsWalking", agent.velocity.sqrMagnitude > .01f);
        if (game.Elapsed >= thinkAt || (target && !target.IsAlive()))
        {
            Acquire();
            thinkAt = game.Elapsed + Random.Range(.28f,.42f);
        }
        if (!target || !target.IsAlive()) return;
        Vector3 delta = target.transform.position - transform.position;
        delta.y = 0;
        float reach = stats.AttackRange + (target.TryGetComponent<DefenseTower>(out _) ? 1f : .35f);
        agent.isStopped = delta.sqrMagnitude <= reach * reach;
        if (!agent.isStopped) return;
        if (delta.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(delta);
        if (game.Elapsed < attackAt) return;
        attackAt = game.Elapsed + stats.AttackSpeed;
        Strike(target);
    }

    // Rank by class first, then by navigable distance. Allow reachable edges of isolated tower bases.
    void Acquire()
    {
        int bestRank = int.MaxValue;
        float bestDistance = float.PositiveInfinity;
        Vector3 destination = default;
        target = null;
        foreach (var tower in game.Towers)
        {
            foreach (var guard in tower.Guards) Consider(guard.HP, 0);
            if (tower.Alive) Consider(tower.HP, tower.IsMain ? 2 : 1);
        }
        if (target) agent.SetDestination(destination);
        else agent.isStopped = true;

        void Consider(Health candidate, int rank)
        {
            Vector3 point = candidate.transform.position;
            float direct = Vector3.Distance(transform.position, point);
            if (direct > stats.detectionRadius)
            {
                if (rank == 0) return;
                rank += 2;
            }
            if (rank > bestRank || (rank == bestRank && direct > bestDistance + 3)) return;
            if (!NavMesh.SamplePosition(point, out var hit, 3, NavMesh.AllAreas) ||
                !agent.CalculatePath(hit.position, route) || route.status == NavMeshPathStatus.PathInvalid) return;
            int count = route.GetCornersNonAlloc(corners);
            Vector3 approach = count == 0 ? hit.position : corners[count-1];
            float length = Vector3.Distance(approach, point);
            if (route.status == NavMeshPathStatus.PathPartial &&
                (rank == 0 || length > stats.AttackRange + .9f)) return;
            for (int i = 1; i < count; i++) length += Vector3.Distance(corners[i-1], corners[i]);
            if (rank == bestRank && length >= bestDistance) return;
            target = candidate;
            bestRank = rank;
            bestDistance = length;
            destination = approach;
        }
    }

    protected virtual void Strike(Health victim)
    {
        if (animator) animator.SetTrigger(!isAlternateAttack ? "Attack" : (left = !left) ? "AttackLeft" : "AttackRight");
        victim.TakeDamage(stats.AttackDamage);
        if (AudioManager.Instance) AudioManager.Instance.PlayBugAttack();
    }
}
