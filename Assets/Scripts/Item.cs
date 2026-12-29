using UnityEngine;

public class Item : MonoBehaviour
{
    [SerializeField] float lifeTime = 5;
    [SerializeField] int healAmount = 10;
    [SerializeField] GameObject placeIndicator, activeVFX;
    public float Duration => lifeTime;
    public int HealAmount => healAmount;
    public float Radius => GetComponent<SphereCollider>().radius * transform.lossyScale.x;
    GameManager match;
    float expires, next;
    public void Cast(GameManager game)
    {
        match = game;
        expires = game.Elapsed + lifeTime;
        if (placeIndicator) placeIndicator.SetActive(false);
        if (activeVFX) activeVFX.SetActive(true);
        GetComponent<Collider>().enabled = false;
    }
    void Update()
    {
        if (!match || !match.Running) return;
        if (match.Elapsed >= expires) { Destroy(gameObject); return; }
        if (match.Elapsed < next) return;
        next = match.Elapsed + .3f;
        float radius = Radius;
        foreach (var unit in match.Monsters)
            if ((unit.transform.position - transform.position).sqrMagnitude <= radius * radius)
                unit.HP.Heal(healAmount);
    }
}
