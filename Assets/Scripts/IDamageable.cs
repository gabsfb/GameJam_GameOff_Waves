
using System;

public interface IDamageable
{
    event Action OnDeath;
    void TakeDamage(float damage);

    bool IsAlive();
}