using UnityEngine;
using UnityEngine.UI;
using System;

public class Health : MonoBehaviour
{
    [SerializeField, Min(1)] float maxHealth = 100;
    [SerializeField] Image healthBar;
    public event Action OnDeath;
    public event Action Hit;
    public float Current { get; private set; }
    public bool IsAlive() => Current > 0;
    protected virtual void Awake() => Revive();
    public void Revive()
    {
        Current = maxHealth;
        if (healthBar) healthBar.transform.parent.gameObject.SetActive(true);
        Draw();
    }
    public void SetMaxHealth(float value)
    {
        maxHealth = value;
        Revive();
    }
    void Draw()
    {
        if (healthBar) healthBar.fillAmount = Current / maxHealth;
    }
    public void TakeDamage(float amount)
    {
        if (!IsAlive() || amount <= 0) return;
        Current = Mathf.Max(0, Current - amount);
        Draw();
        Hit?.Invoke();
        if (PopupManager.Instance) PopupManager.Instance.TriggerPopup("-" + amount, transform, Vector3.up);
        if (!IsAlive())
        {
            if (healthBar) healthBar.transform.parent.gameObject.SetActive(false);
            OnDeath?.Invoke();
        }
    }
    public void Heal(float amount)
    {
        if (!IsAlive() || Current >= maxHealth || amount <= 0) return;
        Current = Mathf.Min(maxHealth, Current + amount);
        Draw();
    }
}
