using UnityEngine;
using System.Collections;

public class NPCSoldier : MonoBehaviour
{
    [SerializeField] private Detector detector;
    [SerializeField] private bool isActive = false;
    [SerializeField] private Transform currentTarget;
    [SerializeField] private MonsterData monsterData;
    [SerializeField] private int rewardEnergy = 5;
    [SerializeField] private int rewardExp = 20;

    [SerializeField] private Health health;

    [SerializeField] private Transform shootPoint;
    [SerializeField] private GameObject trailPrefab; // Prefab con TrailRenderer
    [SerializeField] private float projectileSpeed = 50f; // Velocidad muy alta
    
    // Sistema de boost de daño
    private float damageBoost = 0f;

    private Coroutine attackCoroutine;
    [SerializeField] private Animator animator;
    private UnityEngine.AI.NavMeshAgent navMeshAgent;

    [SerializeField] private GameObject damageBoostVFX;



    void Awake()
    {
        if(detector == null)
        {
            detector = GetComponentInChildren<Detector>();
            detector.gameObject.SetActive(false);
        }

        if(health == null) health = GetComponent<Health>();
        if(navMeshAgent == null) navMeshAgent = GetComponent<UnityEngine.AI.NavMeshAgent>();

        if(damageBoostVFX != null) damageBoostVFX.SetActive(false);
        

    }

    void OnEnable()
    {
        CanvasManager.OnEndOfTurn += HandleEndOfTurn;
        CanvasManager.OnStartGame += HandleStartGame;
        health.OnDeath += HandleDeath;
    }

    void OnDisable()
    {
        CanvasManager.OnEndOfTurn -= HandleEndOfTurn;
        CanvasManager.OnStartGame -= HandleStartGame;
        health.OnDeath -= HandleDeath;
        
    }

    private void HandleStartGame()
    {
        detector.gameObject.SetActive(true);
        isActive = true;

    }

    private void HandleEndOfTurn()
    {
        detector.gameObject.SetActive(false);
        animator.SetBool("IsShooting", false);
        isActive = false;
    }

    private void HandleDeath()
    {
        CanvasManager.Instance.AddEnergy(rewardEnergy);
        CanvasManager.Instance.AddExperience(rewardExp);
        CanvasManager.Instance.OnSoliderDeath();
        PopupManager.Instance.TriggerPopup($"+{rewardEnergy} Energy", transform, new Vector3(0.5f, 2, 0));
        PopupManager.Instance.TriggerPopup($"+{rewardExp} Exp", transform, new Vector3(-0.5f, 2, 0));

        //Debug.Log($"{this.name} died and rewarded {rewardEnergy} energy and {rewardExp} experience.");
        isActive = false;
        
        Destroy(gameObject);
    }

    void Update()
    {
        if(isActive)
        {
            if(detector != null)
            {
                Transform target = detector.GetTarget();
                currentTarget = target;

                if(target != null)
                {
                    //Debug.Log("Soldier NPC detected target: " + target.name);
                    
                    // Rotar hacia el target
                    Vector3 direction = (target.position - transform.position).normalized;
                    if(direction != Vector3.zero)
                    {
                        Quaternion targetRotation = Quaternion.LookRotation(direction);
                        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5f);
                    }

                    if(attackCoroutine == null)
                    {
                        attackCoroutine = StartCoroutine(AttackRoutine());
                        animator.SetBool("IsShooting", true);
                    }
                }
                else
                {
                    if(attackCoroutine != null)
                    {
                        StopCoroutine(attackCoroutine);
                        attackCoroutine = null;
                        animator.SetBool("IsShooting", false);
                    }
                }
            }
            
        }

        animator.SetFloat("Speed", navMeshAgent.velocity.magnitude);

    }

    private IEnumerator AttackRoutine()
    {  
        while(currentTarget != null)
        {
            //Debug.Log($"{this.name} ataco a {currentTarget.gameObject.name}");
            //IDamageable damageable = currentTarget.GetComponent<IDamageable>();
 
            
            // Crear y lanzar el proyectil con trail
            StartCoroutine(FireProjectile(currentTarget));
            
            yield return new WaitForSeconds(monsterData.AttackSpeed);
        }
        StopCoroutine(attackCoroutine);
        attackCoroutine = null;
    }
    
    private IEnumerator FireProjectile(Transform target)
    {
        if(shootPoint == null || target == null || trailPrefab == null) yield break;

        GameObject projectile = Instantiate(trailPrefab, shootPoint.position, Quaternion.identity);
        projectile.name = "Tail" + Time.time;
        TrailRenderer trail = projectile.GetComponent<TrailRenderer>();
        
        AudioManager.Instance.Play("SoldierShot");
        
        Vector3 startPos = shootPoint.position;
        
        // Agregar offset random al target position (máximo 1 en cada eje)
        Vector3 randomOffset = new Vector3(
            Random.Range(-0.3f, 0.3f),
            Random.Range(-0.3f, 0.3f),
            Random.Range(-0.3f, 0.3f)
        );
        Vector3 targetPos = target.position + randomOffset;
        
        // Animar hacia el objetivo con velocidad muy alta
        while(Vector3.Distance(projectile.transform.position, targetPos) > 0.1f && target != null)
        {
            projectile.transform.position = Vector3.MoveTowards(
                projectile.transform.position, 
                targetPos, 
                projectileSpeed * Time.deltaTime
            );
            yield return null;
        }

        // Aplicar daño al llegar al objetivo
        if(target != null)
        {
            IDamageable damageable = target.root.GetComponentInChildren<IDamageable>();
            if(damageable != null)
            {
                float finalDamage = monsterData.AttackDamage + damageBoost;
                damageable.TakeDamage(finalDamage);
            }
        }
        
    
        // Detener la emisión del trail y esperar a que se desvanezca
        if(trail != null)
        {
            trail.emitting = false;
            yield return new WaitForSeconds(trail.time);
        }
        
        // Destruir el proyectil después de que el trail se haya desvanecido
        if(projectile != null)
        {
            Destroy(projectile);
        }
    }

    public void SetPosition(Vector3 position)
    {
        if(navMeshAgent.isActiveAndEnabled && navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.SetDestination(position);
        }
    }
    
    // Funciones para el sistema de boost de daño
    public void AddDamageBoost(float boost)
    {
        damageBoost += boost;
        if(damageBoostVFX != null) damageBoostVFX.SetActive(true);
        //Debug.Log($"NPCSoldier {gameObject.name}: Damage boost increased by {boost}. Total boost: {damageBoost}");
    }
    
    public void SetDamageBoost(float totalBoost)
    {
        damageBoost = totalBoost;
        if(damageBoostVFX != null && damageBoost > 0) damageBoostVFX.SetActive(true);
        //Debug.Log($"NPCSoldier {gameObject.name}: Damage boost set to {damageBoost}");
    }
    
    public void ResetDamageBoost()
    {
        damageBoost = 0f;
        if(damageBoostVFX != null) damageBoostVFX.SetActive(false);
        //Debug.Log($"NPCSoldier {gameObject.name}: Damage boost reset to 0");
    }
    
    public float GetCurrentDamage()
    {
        return monsterData.AttackDamage + damageBoost;
    }
}
