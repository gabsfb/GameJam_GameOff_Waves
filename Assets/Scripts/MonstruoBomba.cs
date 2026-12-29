using UnityEngine;

public class MonstruoBomba : MonsterController
{
    [SerializeField] GameObject explosionPrefab;
    [Min(1)] public float blastRadius = 5;
    protected override void Strike(Health victim)
    {
        if (explosionPrefab) Destroy(Instantiate(explosionPrefab, transform.position, Quaternion.identity), 3);
        foreach (var tower in game.Towers)
        {
            for (int i = tower.Guards.Count - 1; i >= 0; i--) Blast(tower.Guards[i].HP);
            if (tower.Alive) Blast(tower.HP);
        }
        Die();
        gameObject.SetActive(false);
    }
    void Blast(Health hp)
    {
        if (Vector3.Distance(transform.position, hp.transform.position) <= blastRadius)
            hp.TakeDamage(stats.AttackDamage);
    }
}
