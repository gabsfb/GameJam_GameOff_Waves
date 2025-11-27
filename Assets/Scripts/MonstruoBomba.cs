using UnityEngine;
using System.Collections;

public class MonstruoBomba : MonsterController
{
    private bool hasDetonated = false;

    [SerializeField] private GameObject explosionPrefab;

    protected override void EnableMode()
    {
        if(detector != null)
        {
            Transform target = detector.GetTarget();
            if(target != null && navMeshAgent != null)
            {
                currentTarget = target;
                
                // Calcular distancia al target
                float distanceToTarget = CalculateDistanceToTargetSurface(target);
                
                // Si está dentro del rango de ataque, detonar
                if(distanceToTarget <= attackRange && !hasDetonated)
                {
                    Detonate();
                }
                else if(!hasDetonated)
                {
                    // Moverse hacia el target
                    if(navMeshAgent.isActiveAndEnabled && navMeshAgent.isOnNavMesh)
                    {
                        navMeshAgent.SetDestination(target.position);
                    }
                }
            }
        }
        
        // Manejar animación de movimiento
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

    // Override del AttackRoutine para prevenir ataques normales
    protected override IEnumerator AttackRoutine()
    {
        // Los monstruos bomba no atacan normalmente, solo se detonan
        yield break;
    }
}