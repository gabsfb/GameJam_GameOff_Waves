using UnityEngine;
using System.Collections.Generic;
using System;

public enum DetectorType
{
    PlayerMinion,    // Detecta MainTarget y enemigos
    EnemyMinion      // Solo detecta PlayerMinions
}

public class Detector : MonoBehaviour
{
    [Header("Detector Configuration")]
    [SerializeField] private DetectorType detectorType;
    
    [Header("Detection Settings")]
    [SerializeField] private string[] targetTags = { "MainTarget", "Crystal", "Enemy" };
    [SerializeField] private LayerMask targetLayers = -1;
    
    private Transform primaryTarget; // MainTarget para player minions
    
    [SerializeField] private List<Transform> detectedTargets = new List<Transform>();
    [SerializeField] private Transform closestTarget;
    private IDamageable closestTargetDamageable;
    private bool needsClosestUpdate = false;
    private float lastUpdateTime = 0f;
    private const float UPDATE_INTERVAL = 0.1f; // Actualizar cada 100ms en lugar de cada frame
    
    public Action<Transform> OnTargetEntered; //NO SE USA
    public Action<Transform> OnTargetExited; //NO SE USA
    public Action<Transform> OnClosestTargetChanged; //NO SE USA
 
    void Start()
    {
        InitializeDetector();
    }
    
    void OnDestroy()
    {
        // Unsubscribe from death event to prevent memory leaks
        if(closestTargetDamageable != null)
        {
            closestTargetDamageable.OnDeath -= HandleOnClosestTargetDeath;
        }
    }

    void Update()
    {
        // Clean up dead/destroyed targets more frequently
        if(Time.frameCount % 10 == 0) // Every 10 frames (~0.16 seconds at 60fps) - más frecuente para detectar IsAlive() = false
        {
            CleanupDetectedTargets();
        }
    }
    
    private void InitializeDetector()
    {
        switch(detectorType)
        {
            case DetectorType.PlayerMinion:
                // Buscar MainTarget como objetivo primario
                GameObject mainTargetObject = GameObject.FindGameObjectWithTag("MainTarget");
                if (mainTargetObject != null)
                {
                    primaryTarget = mainTargetObject.transform;
                }
                break;

        }
    }

    

    public Transform GetTarget()
    {
        // Solo actualizar si es necesario y ha pasado suficiente tiempo
        if(needsClosestUpdate && Time.time - lastUpdateTime > UPDATE_INTERVAL || closestTarget == null)
        {
            UpdateClosestTarget();
            needsClosestUpdate = false;
            lastUpdateTime = Time.time;
        }
        
        return closestTarget != null ? closestTarget : primaryTarget;
    }
    
    
    public Transform GetClosestTarget() //NO SE USA
    {
        return closestTarget;
    }
    
    public Transform GetPrimaryTarget() //no se usa
    {
        return primaryTarget;
    }
    
    public List<Transform> GetAllDetectedTargets() //NO SE USA
    {
        return new List<Transform>(detectedTargets);
    }

    void OnTriggerEnter(Collider other)
    {
        //Debug.Log($"{detectorType} detector triggered by: {other.name}");
        if(IsValidTarget(other))
        {
            Transform target = other.transform;
            
            if(!detectedTargets.Contains(target))
            {
                detectedTargets.Add(target);
                OnTargetEntered?.Invoke(target);
                
                needsClosestUpdate = true;
            
            }
        }

    }
    
    void OnTriggerExit(Collider other)
    {
        Transform target = other.transform;
        
        if(detectedTargets.Contains(target))
        {
            detectedTargets.Remove(target);
            OnTargetExited?.Invoke(target);
            
            // Si perdimos el target más cercano, marcar para update inmediato
            if(closestTarget == target)
            {
                closestTarget = null;
                needsClosestUpdate = true;
            }
        }
    }
    
    private bool IsValidTarget(Collider other)
    {
        // Verificar layer
        if(((1 << other.gameObject.layer) & targetLayers) == 0)
        {
            return false;
        }
            
        // Verificar tags
        foreach(string tag in targetTags)
        {
            if(other.CompareTag(tag))
            {
                return true;
            }
                
        }
        return false;
    }
    
    /// <summary>
    /// Validates if a target is still valid: exists, active, and alive
    /// </summary>
    private bool IsTargetValid(Transform target)
    {
        // Check if destroyed
        if(target == null)
            return false;
        
        // Check if deactivated
        if(!target.gameObject.activeInHierarchy)
            return false;
        
        // Check if has Health component and is alive
        IDamageable damageable = target.GetComponent<IDamageable>();
        if(damageable != null && !damageable.IsAlive())
            return false;
        
        return true;
    }
    
    private void UpdateClosestTarget()
    {
        // Unsubscribe from previous target's death event
        if(closestTargetDamageable != null)
        {
            closestTargetDamageable.OnDeath -= HandleOnClosestTargetDeath;
            closestTargetDamageable = null;
        }
        
        Transform previousClosest = closestTarget;
        closestTarget = null;
        float closestDistance = float.MaxValue;
        
        Vector3 myPosition = transform.position;
        
        foreach(Transform target in detectedTargets)
        {
            // Use centralized validation
            if(!IsTargetValid(target))
                continue;
            
            float sqrDistance = (target.position - myPosition).sqrMagnitude;
            if(sqrDistance < closestDistance)
            {
                closestDistance = sqrDistance;
                closestTarget = target;
            }
        }
        
        // Subscribe to new closest target's death event
        if(closestTarget != null)
        {
            closestTargetDamageable = closestTarget.GetComponent<IDamageable>();
            if(closestTargetDamageable != null)
            {
                closestTargetDamageable.OnDeath += HandleOnClosestTargetDeath;
            }
        }
        
        if(closestTarget != previousClosest)
        {
            OnClosestTargetChanged?.Invoke(closestTarget);
        }
    }

    void HandleOnClosestTargetDeath()
    {
        
        closestTarget = null;
        closestTargetDamageable = null;

        needsClosestUpdate = true;
    }
    
    private void CleanupDetectedTargets()
    {
        bool removedAny = false;
        
        // Remove all invalid targets (destroyed, inactive, or dead)
        for(int i = detectedTargets.Count - 1; i >= 0; i--)
        {
            Transform target = detectedTargets[i];
            if(!IsTargetValid(target))
            {
                string reason = "unknown";
                if(target == null)
                    reason = "destroyed/null";
                else if(!target.gameObject.activeInHierarchy)
                    reason = "inactive";
                else
                {
                    IDamageable damageable = target.GetComponent<IDamageable>();
                    if(damageable != null && !damageable.IsAlive())
                        reason = "dead (IsAlive = false)";
                }
                
                Debug.Log($"{gameObject.name}: Removing invalid target from detectedTargets - Reason: {reason}");
                detectedTargets.RemoveAt(i);
                removedAny = true;
            }
        }
        
        // If we removed targets and one was the closest, force update
        if(removedAny && !IsTargetValid(closestTarget))
        {
            Debug.Log($"{gameObject.name}: Closest target became invalid, forcing update");
            needsClosestUpdate = true;
        }
    }
}
