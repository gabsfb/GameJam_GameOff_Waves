using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;

public class Deployment : MonoBehaviour
{
    GameManager game;
    DeploymentTerritory territory;
    GameObject ghost;
    Material tint;
    Camera view;
    NavMeshPath validation;
    Vector3[] offsets;
    Vector3[] formation;
    MonsterController[] previews;
    Mesh surface;
    MeshCollider ground;
    public MonsterData Selected { get; private set; }
    public Vector3 Hive => territory.Hive;

    public void Initialize(GameManager match)
    {
        game = match;
        territory = new DeploymentTerritory(match);
        tint = new Material(game.Rules.overlay);
        view = Camera.main;
        validation = new NavMeshPath();
        // Query the baked navigation surface directly, including elevated bases.
        var tri = NavMesh.CalculateTriangulation();
        surface = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        surface.vertices = tri.vertices;
        surface.triangles = tri.indices;
        ground = new GameObject("Placement surface").AddComponent<MeshCollider>();
        ground.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
        ground.sharedMesh = surface;
    }
    public void Recalculate() => territory.Rebuild();
    void OnDestroy()
    {
        territory?.Dispose();
        if (ghost) Destroy(ghost);
        if (ground) Destroy(ground.gameObject);
        if (surface) Destroy(surface);
        if (tint) Destroy(tint);
    }
    public void Cancel()
    {
        Selected = null;
        if (ghost) Destroy(ghost);
        territory.Show(false);
    }
    bool CanPlay(MonsterData data) => game.Running && data && game.Energy.CanPay(data.Cost)
        && game.Deck.Contains(data) && game.Deck.Unlocked(data);

    public void Select(MonsterData card)
    {
        Cancel();
        if (!CanPlay(card)) return;
        Selected = card;
        bool potion = card.Special;
        territory.Show(!potion);
        ghost = new GameObject("Card preview");
        ghost.SetActive(false);
        if (potion)
        {
            var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            disc.transform.SetParent(ghost.transform,false);
            float diameter = card.MonsterPrefab.GetComponent<Item>().Radius * 2;
            disc.transform.localScale = new Vector3(diameter,.05f,diameter);
        }
        else
        {
            var model = Instantiate(card.MonsterPrefab, ghost.transform, false);
            model.transform.localPosition = Vector3.zero;
            var units = previews = model.GetComponentsInChildren<MonsterController>(true);
            formation = new Vector3[units.Length];
            offsets = new Vector3[units.Length];
            for (int i = 0; i < units.Length; i++) offsets[i] = units[i].transform.position;
        }
        foreach (var b in ghost.GetComponentsInChildren<Behaviour>(true)) b.enabled = false;
        foreach (var c in ghost.GetComponentsInChildren<Collider>(true)) c.enabled = false;
        foreach (var body in ghost.GetComponentsInChildren<Rigidbody>(true)) body.isKinematic = true;
        foreach (var r in ghost.GetComponentsInChildren<Renderer>(true))
        {
            if (!(r is MeshRenderer || r is SkinnedMeshRenderer) || r.GetComponentInParent<Canvas>(true))
            {
                r.enabled = false;
                continue;
            }
            var materials = r.sharedMaterials;
            System.Array.Fill(materials, tint);
            r.sharedMaterials = materials;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    bool Resolve(Vector3 point, out NavMeshHit hit)
    {
        if (!NavMesh.SamplePosition(point, out hit, .65f, NavMesh.AllAreas)) return false;
        if (Selected.Special) return true;
        if (!territory.Allows(hit.position) ||
            !NavMesh.CalculatePath(hit.position,Hive,NavMesh.AllAreas,validation) ||
            validation.status != NavMeshPathStatus.PathComplete) return false;

        // Compress the swarm toward its center at edges of narrow paths.
        for (int i = 0; i < offsets.Length; i++)
        {
            var center = hit.position;
            var pointOnMesh = center;
            if (offsets.Length > 1)
            {
                var desired = center + offsets[i];
                if (NavMesh.Raycast(center,desired,out var edge,NavMesh.AllAreas))
                    desired = Vector3.Lerp(center,edge.position,.9f);
                if (NavMesh.SamplePosition(desired,out var sample,.5f,NavMesh.AllAreas) &&
                    territory.Allows(sample.position)) pointOnMesh = sample.position;
            }
            formation[i] = pointOnMesh;
        }
        return offsets.Length > 0;
    }

    void Update()
    {
        if (!Selected) return;
        if (Input.GetKeyDown(KeyCode.Escape) || !CanPlay(Selected)) { Cancel(); return; }
        Ray ray = view.ScreenPointToRay(Input.mousePosition);
        if (!new Plane(Vector3.up,Hive).Raycast(ray,out float distance)) return;
        var point = ground.Raycast(ray,out var contact,view.farClipPlane) ? contact.point : ray.GetPoint(distance);
        bool overUI = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
        bool valid = Resolve(point,out var hit) && !overUI;
        ghost.transform.position = (valid ? hit.position : point) + Vector3.up*.12f;
        if (!Selected.Special && previews.Length > 1)
            for (int i = 0; i < previews.Length; i++)
                previews[i].transform.position = valid ? formation[i] + Vector3.up*.12f : ghost.transform.position + offsets[i];
        tint.color = valid ? new Color(.1f,.45f,1,.62f) : new Color(1,.08f,.12f,.58f);
        ghost.SetActive(true);
        if (valid && Input.GetMouseButtonDown(0)) Confirm(point);
    }

    public bool Confirm(Vector3 point)
    {
        if (!CanPlay(Selected) || !Resolve(point,out var hit) || !game.Energy.Spend(Selected.Cost)) return false;
        var instance = Instantiate(Selected.MonsterPrefab, hit.position, Quaternion.identity);
        if (Selected.Special) instance.GetComponent<Item>().Cast(game);
        else
        {
            var units = instance.GetComponentsInChildren<MonsterController>(true);
            for (int i = 0; i < units.Length; i++)
            {
                var agent = units[i].GetComponent<NavMeshAgent>();
                if (agent.enabled) agent.Warp(formation[i]);
                else units[i].transform.position = formation[i];
                units[i].Deploy(game,Selected);
            }
        }
        Cancel();
        return true;
    }
}
