using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections;
using System.Collections.Generic;

public class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private float currentHealth;
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private Image healthBar;
    [SerializeField] private Material damageMaterial;

    public event Action OnDeath;
    
    private List<Renderer> allRenderers = new List<Renderer>();
    private List<Material[]> originalMaterials = new List<Material[]>();
    private Coroutine damageEffectCoroutine;

    void Awake()
    {
        currentHealth = maxHealth; // Valor inicial de salud
        UpdateHealthBar();
        InitializeMaterialSystem();
    }

    public void Revive()
    {
        currentHealth = maxHealth;
        

        if(healthBar != null)
        {
            healthBar.transform.parent.gameObject.SetActive(true);
        }

        UpdateHealthBar();
    }
    
    private void InitializeMaterialSystem()
    {
        //Debug.Log($"[{gameObject.name}] === STARTING MATERIAL SYSTEM INITIALIZATION ===");
        
        // Buscar TODOS los tipos de Renderer (SkinnedMeshRenderer, MeshRenderer, etc.)
        Renderer[] allFoundRenderers = GetComponentsInChildren<Renderer>(true);
        
        //Debug.Log($"[{gameObject.name}] Found {allFoundRenderers.Length} total Renderers in hierarchy");
        
        foreach (Renderer renderer in allFoundRenderers)
        {
            if (renderer != null && renderer.materials != null && renderer.materials.Length > 0)
            {
                string rendererType = renderer.GetType().Name;
                //Debug.Log($"[{gameObject.name}] Processing {rendererType}: {renderer.gameObject.name}");
                //Debug.Log($"  - Active: {renderer.gameObject.activeInHierarchy}");
                //Debug.Log($"  - Enabled: {renderer.enabled}");
                //Debug.Log($"  - Materials: {renderer.materials.Length}");
                
                // Listar todos los materiales
                for (int i = 0; i < renderer.materials.Length; i++)
                {
                    //Debug.Log($"    Material {i}: {(renderer.materials[i] != null ? renderer.materials[i].name : "NULL")}");
                }
                
                allRenderers.Add(renderer);
                
                // Guardar los materiales originales (crear copia para evitar referencias)
                Material[] originalMats = new Material[renderer.materials.Length];
                for (int i = 0; i < renderer.materials.Length; i++)
                {
                    originalMats[i] = renderer.materials[i];
                }
                originalMaterials.Add(originalMats);
                
                //Debug.Log($"[{gameObject.name}] ✓ Added {rendererType}: {renderer.gameObject.name}");
            }
            else
            {
                //Debug.Log($"[{gameObject.name}] ✗ Skipped {renderer.gameObject.name} - No valid materials");
            }
        }
        
        //Debug.Log($"[{gameObject.name}] === INITIALIZATION COMPLETE: {allRenderers.Count} renderers ===");
    }
    public void DisableHealthBar()
    {
        if(healthBar != null)
        {
            healthBar.transform.parent.gameObject.SetActive(false);
        }
    }
    private void UpdateHealthBar()
    {
        if(healthBar != null)
        {
            healthBar.fillAmount = currentHealth / maxHealth;
        }
    }

    public void TakeDamage(float damage)
    {
        if(currentHealth <= 0)
        {
            return;
        }
        
        currentHealth -= damage;

        string damageStr = "-" + damage.ToString();
        PopupManager.Instance.TriggerPopup(damageStr, transform, new Vector3(0, 1, 0));

        // Activar efecto visual de daño
        TriggerDamageEffect();

        UpdateHealthBar();
        if(currentHealth <= 0)
        {
            Die();
        }
    }
    public bool IsAlive()
    {
        return currentHealth > 0;
    }

    private void Die()
    {
        Debug.Log($"{gameObject.name} has died.");
        DisableHealthBar();
        OnDeath?.Invoke();
    }

    public void SetMaxHealth(float health)
    {
        maxHealth = health;
        currentHealth = maxHealth;
        UpdateHealthBar();
    }
    
    public void Heal(int amount)
    {
        if (currentHealth <= 0) return; // No curar si está muerto
        
        currentHealth += amount;
        
        // Asegurar que no exceda la vida máxima
        if (currentHealth > maxHealth)
        {
            currentHealth = maxHealth;
        }
        
        // Mostrar popup de curación
        string healStr = "+" + amount.ToString();
        PopupManager.Instance.TriggerPopup(healStr, transform, new Vector3(0, 1, 0));
        
        UpdateHealthBar();
    }
    
    private void TriggerDamageEffect()
    {
        if (damageMaterial == null || allRenderers.Count == 0) 
        {
            Debug.LogWarning($"[{gameObject.name}] Cannot trigger damage effect - damageMaterial: {(damageMaterial != null ? "OK" : "NULL")}, renderers: {allRenderers.Count}");
            return;
        }
        
        //Debug.Log($"[{gameObject.name}] Triggering damage effect on {allRenderers.Count} renderers");
        
        // Detener cualquier efecto anterior
        if (damageEffectCoroutine != null)
        {
            StopCoroutine(damageEffectCoroutine);
        }
        
        damageEffectCoroutine = StartCoroutine(DamageEffectCoroutine());
    }
    
    private IEnumerator DamageEffectCoroutine()
    {
        // Cambiar a material de daño instantáneamente
        ApplyDamageMaterial();
        
        // Mantener el material de daño por 0.1 segundos
        yield return new WaitForSeconds(0.1f);
        
        // Transición suave de regreso a materiales originales durante 0.2 segundos
        yield return StartCoroutine(TransitionBackToOriginalMaterials(0.2f));
        
        damageEffectCoroutine = null;
    }
    
    private void ApplyDamageMaterial()
    {
        //Debug.Log($"[{gameObject.name}] Applying damage material to {allRenderers.Count} renderers");
        
        for (int i = 0; i < allRenderers.Count; i++)
        {
            if (allRenderers[i] != null && damageMaterial != null)
            {
                //Debug.Log($"[{gameObject.name}] Applying damage to: {allRenderers[i].gameObject.name}");
                
                // Crear un array de materiales con el material de daño
                Material[] damageMaterials = new Material[originalMaterials[i].Length];
                for (int j = 0; j < damageMaterials.Length; j++)
                {
                    damageMaterials[j] = damageMaterial;
                }
                
                try
                {
                    allRenderers[i].materials = damageMaterials;
                    //Debug.Log($"[{gameObject.name}] ✓ Successfully applied damage material to: {allRenderers[i].gameObject.name}");
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[{gameObject.name}] ✗ Failed to apply damage material to: {allRenderers[i].gameObject.name} - Error: {e.Message}");
                }
            }
            else
            {
                Debug.Log($"[{gameObject.name}] ✗ Skipped renderer {i} - Renderer null: {allRenderers[i] == null}, DamageMaterial null: {damageMaterial == null}");
            }
        }
    }
    
    private IEnumerator TransitionBackToOriginalMaterials(float transitionTime)
    {
        float elapsedTime = 0f;
        
        // Crear materiales interpolados para la transición
        List<Material[]> interpolatedMaterials = new List<Material[]>();
        
        // Preparar materiales para interpolación
        for (int i = 0; i < allRenderers.Count; i++)
        {
            Material[] interpMats = new Material[originalMaterials[i].Length];
            for (int j = 0; j < interpMats.Length; j++)
            {
                // Crear una instancia del material original para poder modificarlo
                interpMats[j] = new Material(originalMaterials[i][j]);
            }
            interpolatedMaterials.Add(interpMats);
        }
        
        while (elapsedTime < transitionTime)
        {
            float t = elapsedTime / transitionTime;
            
            // Interpolar entre material de daño y material original usando alpha
            for (int i = 0; i < allRenderers.Count; i++)
            {
                if (allRenderers[i] != null)
                {
                    for (int j = 0; j < interpolatedMaterials[i].Length; j++)
                    {
                        // Simular transición cambiando gradualmente de vuelta
                        Color originalColor = originalMaterials[i][j].color;
                        Color damageColor = damageMaterial.color;
                        
                        interpolatedMaterials[i][j].color = Color.Lerp(damageColor, originalColor, t);
                    }
                    
                    allRenderers[i].materials = interpolatedMaterials[i];
                }
            }
            
            elapsedTime += Time.deltaTime;
            yield return null;
        }
        
        // Asegurar que se restauren los materiales originales completamente
        RestoreOriginalMaterials();
        
        // Limpiar materiales interpolados
        foreach (var materialArray in interpolatedMaterials)
        {
            foreach (var mat in materialArray)
            {
                if (mat != null) Destroy(mat);
            }
        }
    }
    
    private void RestoreOriginalMaterials()
    {
        //Debug.Log($"[{gameObject.name}] Restoring original materials for {allRenderers.Count} renderers");
        
        for (int i = 0; i < allRenderers.Count; i++)
        {
            if (allRenderers[i] != null && i < originalMaterials.Count)
            {
                try
                {
                    allRenderers[i].materials = originalMaterials[i];
                    //Debug.Log($"[{gameObject.name}] ✓ Restored materials for: {allRenderers[i].gameObject.name}");
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[{gameObject.name}] ✗ Failed to restore materials for: {allRenderers[i].gameObject.name} - Error: {e.Message}");
                }
            }
        }
    }

}
