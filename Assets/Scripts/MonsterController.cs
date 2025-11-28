using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using System;
using System.Collections;

public class MonsterController : MonoBehaviour, IPlaceable
{
    public event Action OnPlaced;
    public Action<MonsterController> OnDie;

    [SerializeField] private MonsterMode currentMode;


    protected Detector detector;
    protected NavMeshAgent navMeshAgent;
    protected BoxCollider boxCollider;
    protected Health health;

    protected float moveSpeed;
    protected float attackDamage;
    protected float attackSpeed;
    protected float attackRange;
    
    protected bool isAttacking = false;
    public bool isAlternateAttack = false;
    protected Coroutine attackCoroutine;

    [SerializeField] protected Transform currentTarget;

    [SerializeField] protected Animator animator;

    private int frameCounter = 0;
    private Vector3 lastDestination;

    


    void Awake()
    {
        if(detector == null) detector = GetComponentInChildren<Detector>();
        if(navMeshAgent == null) navMeshAgent = GetComponent<NavMeshAgent>();
        if(boxCollider == null) boxCollider = GetComponent<BoxCollider>();
        if(health == null) health = GetComponent<Health>();
    }

    void OnEnable()
    {
        CanvasManager.OnStartGame += HandleOnStartGame;
        if(health != null)
            health.OnDeath += HandleOnDeath;
    }

    void OnDisable()
    {
        CanvasManager.OnStartGame -= HandleOnStartGame;

        if(health != null)
            health.OnDeath -= HandleOnDeath;
        
    } 

    private void HandleOnStartGame()
    {
        if(currentMode == MonsterMode.StandBy)
        {
            //Debug.Log($"{gameObject.name}: Starting game - enabling active state.");
            EnableActiveState();
        }
    }
    
    void HandleOnDeath()
    {
        OnDie?.Invoke(this);
        if(animator != null)
        {
            animator.SetTrigger("Die");
        }
        if(attackCoroutine != null)
        {
            isAttacking = false;
            StopCoroutine(attackCoroutine);
            attackCoroutine = null;
        }
        
        if(navMeshAgent.isActiveAndEnabled && navMeshAgent.isOnNavMesh)
            navMeshAgent.SetDestination(transform.position);

        if(health != null)
            health.DisableHealthBar();

        currentMode = MonsterMode.Dead;
        Destroy(gameObject, 1.5f);
    }

    //IPLACEABLE INTERFACE
    public void InitiateValues(MonsterData data)
    {
        moveSpeed = data.MoveSpeed;

        attackDamage = data.AttackDamage;
        attackSpeed = data.AttackSpeed;
        attackRange = data.AttackRange;

        if(health != null)
            health.SetMaxHealth(data.HealthPoints);

        if(navMeshAgent != null)
            navMeshAgent.speed = data.MoveSpeed;

    }

    public void EnablePlacingState()
    {
        currentMode = MonsterMode.Placing;
        boxCollider.enabled = true;
        navMeshAgent.enabled = false;
        detector.gameObject.SetActive(false);
    }
    
    public void EnableActiveState()
    {
        CanvasManager.AddActiveMonster(this); // REFACTOR?
            
        boxCollider.enabled = true;
        navMeshAgent.enabled = true;
        detector.gameObject.SetActive(true);

        currentMode = MonsterMode.Enable;
    }

    public void PlaceObject()
    {
        OnPlaced?.Invoke();
        currentMode = MonsterMode.StandBy;
    }
    
    //END IPLACEABLE 
    



    void Update()
    {
        switch(currentMode)
        {
            case MonsterMode.Placing:
                PlacingMode();
                break;
            case MonsterMode.StandBy:
   
                break;
            case MonsterMode.Enable:
                EnableMode();
                break;
            case MonsterMode.Dead:

                break;
        }
    }
    
    private void PlacingMode()
    {
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        
        // Crear un plano en el nivel del NavMesh para obtener posición aproximada
        Plane navMeshPlane = new Plane(Vector3.up, Vector3.zero);
        
        if (navMeshPlane.Raycast(ray, out float distance))
        {
            Vector3 worldPoint = ray.GetPoint(distance);
            
            // Usar NavMesh.SamplePosition para encontrar el punto exacto en la mesh navegable
            if (NavMesh.SamplePosition(worldPoint, out NavMeshHit navHit, 5f, NavMesh.AllAreas))
            {
                // Validar que NO haya objetos bloqueantes en la posición del NavMesh
                int blockPlacementLayer = LayerMask.GetMask("BlockPlacement");
                bool hitBlockingObject = Physics.CheckSphere(navHit.position, 0.5f, blockPlacementLayer);
                
                if (!hitBlockingObject)
                {
                    transform.position = navHit.position;
                    transform.position = new Vector3(transform.position.x, transform.position.y + 0.1f, transform.position.z);
                }
            }
        }

        if (Input.GetMouseButtonDown(0) && !EventSystem.current.IsPointerOverGameObject()) 
        {
            PlaceObject();
        }

    }

    protected float CalculateDistanceToTargetSurface(Transform target)
    {
        if(target == null) return float.MaxValue;
        
        Collider targetCollider = target.GetComponent<Collider>();
        
        if(targetCollider == null)
        {
            targetCollider = target.GetComponentInChildren<Collider>();
        }
        
        if(targetCollider != null)
        {
            Vector3 closestPoint = targetCollider.ClosestPoint(transform.position);
            return Vector3.Distance(transform.position, closestPoint);
        }
        else
        {
            Debug.LogWarning($"Target {target.name} has no Collider. Using fallback distance calculation.");
            return Vector3.Distance(transform.position, target.position);
        }
    }

    protected virtual void EnableMode()
    {
        if(detector != null)
        {
            Transform target = detector.GetTarget();

            if(target != currentTarget)
            {
                //Debug.Log($"{gameObject.name}: New target acquired: {(target != null ? target.name : "NULL")}");
                currentTarget = target;
                navMeshAgent.SetDestination(currentTarget.position);
            }
            
            
            if(target != null && navMeshAgent != null)
            {
                currentTarget = target;
                float distanceToTarget = CalculateDistanceToTargetSurface(target);
                
                if(distanceToTarget <= attackRange)
                {

                    if(navMeshAgent.isActiveAndEnabled && navMeshAgent.isOnNavMesh)
                    {
                        navMeshAgent.SetDestination(transform.position);
                    }
                    
                    if(!isAttacking && attackCoroutine == null)
                    {
                        attackCoroutine = StartCoroutine(AttackRoutine());
                    }
                }
                else
                {
                    if(isAttacking && attackCoroutine != null)
                    {
                        isAttacking = false;
                        StopCoroutine(attackCoroutine);
                        attackCoroutine = null;
                    }
                    
                    // Validar que el NavMeshAgent esté activo y en el NavMesh antes de setear destino
                    if(navMeshAgent.isActiveAndEnabled && navMeshAgent.isOnNavMesh && target != currentTarget)
                    {
                        
                        navMeshAgent.SetDestination(currentTarget.position);
                    }
                    else
                    {
                        Debug.LogWarning($"{gameObject.name}: Cannot set destination - NavMeshAgent not ready!");
                    }
            
                }
            }
            
        }
        
        if(animator != null)
        {
            if(navMeshAgent != null && navMeshAgent.velocity.magnitude > 0.1f)
            {
                animator.SetBool("IsWalking", true);
            }
            else
            {
                animator.SetBool("IsWalking", false);
            }
        }
    }
    protected virtual IEnumerator AttackRoutine()
    {
        isAttacking = true;
        bool useRightAttack = true; 

        while(isAttacking && currentTarget != null)
        {
            // Verificar si sigue dentro del rango de ataque
            float distanceToTarget = CalculateDistanceToTargetSurface(currentTarget);
            if(distanceToTarget > attackRange)
            {
                isAttacking = false;
                yield break;
            }

            IDamageable damageable = currentTarget.root.GetComponentInChildren<IDamageable>();
            if(damageable != null)
            {
                // Alternar entre AttackRight y AttackLeft
                if(!isAlternateAttack)
                {
                    if(animator != null) animator.SetTrigger("Attack");
                }
                else
                {
                    if(useRightAttack)
                    {
                        if(animator != null) animator.SetTrigger("AttackRight");
                    }
                    else
                    {
                        if(animator != null) animator.SetTrigger("AttackLeft");
                    }
                }
                
                // Cambiar para la próxima iteración
                useRightAttack = !useRightAttack;
                
                damageable.TakeDamage(attackDamage);
                AudioManager.Instance.Play("BugAttack");
                //Debug.Log($"Monster Attack {currentTarget.name}.");
            }
            
            // Esperar según attackSpeed
            yield return new WaitForSeconds(attackSpeed);
        }
        
        
        isAttacking = false;
    }


}
