using UnityEngine;
using System.Collections;

public class MonstruoBomba : MonsterController
{
    private bool hasDetonated = false;
    private bool isRollActivated = false;
    public float rollActivateRange = 20f;
    public float rollSpeed = 50f;

    [SerializeField] private GameObject explosionPrefab;

    [SerializeField] private float navMeshSpeedReading = 3f;
    
    private float originalAcceleration;
    private float originalAngularSpeed;
    private int frameCounter = 0;

    protected override void EnableMode()
    {
        if(detector != null)
        {
            Transform target = detector.GetTarget();
            if(target != null && navMeshAgent != null)
            {
                currentTarget = target;

                float distanceToTarget = CalculateDistanceToTargetSurface(target);
                if(distanceToTarget <= rollActivateRange && !isRollActivated)
                {
                    StartCoroutine(ActivateRollSequence());
                    isRollActivated = true;
                }
                
                if(distanceToTarget <= attackRange && !hasDetonated)
                {
                    Detonate();
                }
                else if(!hasDetonated)
                {
                    if(isRollActivated)
                    {
                        SetNavMeshDestination();
                    }
                    else if(navMeshAgent.isActiveAndEnabled && navMeshAgent.isOnNavMesh)
                    {
                        navMeshAgent.SetDestination(target.position);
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

    private IEnumerator ActivateRollSequence()
    {
        animator.SetTrigger("Attack");
        
        if(navMeshAgent != null && navMeshAgent.isActiveAndEnabled)
        {
            // Guardar valores originales
            originalAcceleration = navMeshAgent.acceleration;
            originalAngularSpeed = navMeshAgent.angularSpeed;
            
            navMeshAgent.isStopped = true;
            navMeshAgent.velocity = UnityEngine.Vector3.zero;
        }
        
        yield return new WaitForSeconds(1.2f);
        
        if(navMeshAgent != null && navMeshAgent.isActiveAndEnabled)
        {
            navMeshAgent.isStopped = false;
            navMeshAgent.speed = rollSpeed;
            
            // Ajustar acceleration y angularSpeed para el roll
            navMeshAgent.acceleration = 5000f;
            navMeshAgent.angularSpeed = 1000f;
        }
    }

    private void SetNavMeshDestination()
    {
        frameCounter++;
        
        // Cada 20 frames, reiniciar velocidad y setear destino
        if(frameCounter >= 20)
        {
            frameCounter = 0;
            
            if(navMeshAgent != null && navMeshAgent.isActiveAndEnabled && navMeshAgent.isOnNavMesh && currentTarget != null)
            {
                // Reiniciar velocidad a 0
                navMeshAgent.velocity = UnityEngine.Vector3.zero;
                
                // Volver a setear el destino
                navMeshAgent.SetDestination(currentTarget.position);
            }
        }
    }

    private void Detonate()
    {
        if (hasDetonated) return;
        
        hasDetonated = true;
        Debug.Log($"{gameObject.name} se ha detonado al alcanzar el target!");
        if(explosionPrefab != null)
        {
            Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        }

        detector.GetAllDetectedTargets().ForEach(target =>
        {
            IDamageable damageable = target.GetComponent<IDamageable>();
            if(damageable != null)
            {
                damageable.TakeDamage(attackDamage);
            }
        });


        OnDie?.Invoke(this);

        Destroy(gameObject);
    }

    protected override IEnumerator AttackRoutine()
    {
        yield break;
    }

    private void FixedUpdate()
    {
        navMeshSpeedReading = navMeshAgent.velocity.magnitude;
    }
}