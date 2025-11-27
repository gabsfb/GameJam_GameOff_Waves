using UnityEngine;
using UnityEngine.UI;
using System;

public class WallHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float currentHealth;
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private Image healthBar;
    [SerializeField] private GameObject healthBarContainer;

    [SerializeField] private GameObject wallMesh;
    

    public event Action OnDeath;

    void Awake()
    {
        currentHealth = maxHealth; // Valor inicial de salud
        UpdateHealthBar();
    }

    
    private void UpdateHealthBar()
    {
        if(healthBar != null)
        {
            healthBar.fillAmount = currentHealth / maxHealth;
        }

        if(currentHealth == maxHealth)
        {
            healthBarContainer.SetActive(false); // Oculta la barra de salud si está al máximo
        }
        else
        {
            healthBarContainer.SetActive(true); // Muestra la barra de salud si no está al máximo
        }
    }

    public void TakeDamage(float damage)
    {
        currentHealth -= damage;
        string damageStr = "-" + damage.ToString();
        PopupManager.Instance.TriggerPopup(damageStr, transform, new Vector3(0, 1, 0));

        UpdateHealthBar();
        if(currentHealth <= 0)
        {
            DestroyWall();
        }
    }

    public bool IsAlive()
    {
        return currentHealth > 0;
    }

    private void DestroyWall()
    {
        OnDeath?.Invoke();
        wallMesh.SetActive(false);
        healthBarContainer.SetActive(false);
    }



}
