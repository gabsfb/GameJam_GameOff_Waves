using UnityEngine;

// Uses the same damage and death rules as units while retaining the wall prefab's mesh.
public class WallHealth : Health
{
    [SerializeField] GameObject healthBarContainer, wallMesh;

    protected override void Awake()
    {
        base.Awake();
        if (healthBarContainer) healthBarContainer.SetActive(false);
        Hit += ShowDamage;
        OnDeath += DestroyWall;
    }

    void ShowDamage()
    {
        if (healthBarContainer) healthBarContainer.SetActive(IsAlive());
    }

    void DestroyWall()
    {
        if (wallMesh) wallMesh.SetActive(false);
    }
}
