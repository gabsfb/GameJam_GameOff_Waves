using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class DeploymentTerritory
{
    readonly List<(Vector3 a, Vector3 b, float radius)> zones = new();
    readonly List<(Vector3 a, Vector3 b, float radius)> coverage = new();
    readonly HashSet<Vector2Int> conquered = new();
    readonly Mesh mesh = new() {name = "Deployment territory", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32};
    readonly GameManager game;
    readonly GameObject overlay;
    readonly Material tint;
    readonly int blockers = LayerMask.GetMask("BlockPlacement");
    public Vector3 Hive { get; }

    public DeploymentTerritory(GameManager game)
    {
        this.game = game;
        Hive = game.Board.Center(game.Board.Hive);
        if (NavMesh.SamplePosition(Hive, out var sample, game.Rules.hiveRadius, NavMesh.AllAreas))
            Hive = sample.position;

        overlay = new GameObject("Deployment territory");
        overlay.AddComponent<MeshFilter>().sharedMesh = mesh;
        tint = new Material(game.Rules.overlay) {color = new Color(.12f,.7f,1,.22f)};
        overlay.AddComponent<MeshRenderer>().sharedMaterial = tint;
        Show(false);
        Rebuild();
    }

    public void Show(bool visible) => overlay.SetActive(visible);
    public void Dispose()
    {
        Object.Destroy(mesh);
        Object.Destroy(tint);
        Object.Destroy(overlay);
    }
    public void Rebuild()
    {
        zones.Clear(); coverage.Clear(); conquered.Clear();
        zones.Add((Hive,Hive,game.Rules.hiveRadius));
        foreach (var tower in game.Towers)
        {
            if (tower.Alive || tower.IsMain) continue;
            Vector3 end = tower.transform.position;
            zones.Add((end,end,game.Rules.towerRadius));
            var site=game.Board.SiteAt(game.Board.Index(end));
            if(site!=null) conquered.Add(site.at);
            foreach(var cell in game.Board.cells)
                if (cell.manual && site!=null && cell.owner==site.at)
                {
                    var p=game.Board.World(cell.at,cell.height);
                    coverage.Add((p,p,game.Board.cellSize*.85f));
                }
            var route = new NavMeshPath();
            if (!NavMesh.SamplePosition(end, out var hit, 5, NavMesh.AllAreas) ||
                !NavMesh.CalculatePath(Hive, hit.position, NavMesh.AllAreas, route) ||
                route.status == NavMeshPathStatus.PathInvalid) continue;
            var path = route.corners;
            if (path.Length == 0 || Vector3.Distance(path[^1],end) > game.Rules.towerRadius) continue;
            for (int i = 1; i < path.Length; i++)
                zones.Add((path[i-1], path[i], game.Rules.pathRadius));
        }
        coverage.AddRange(zones);
        BuildSurface();
    }

    static bool Inside(Vector3 p, Vector3 a, Vector3 b, float radius)
    {
        Vector3 v = b - a;
        float t = Mathf.Clamp01(Vector3.Dot(p-a,v) / Mathf.Max(.001f,v.sqrMagnitude));
        return (p - a - t*v).sqrMagnitude <= radius*radius;
    }
    public bool Allows(Vector3 p)
    {
        var cell=game.Board.Get(game.Board.Index(p));
        if (cell!=null && cell.manual)
        {
            return conquered.Contains(cell.owner) && !Physics.CheckSphere(p,.45f,blockers,QueryTriggerInteraction.Collide);
        }
        foreach (var z in zones)
            if (Inside(p,z.a,z.b,z.radius))
                return !Physics.CheckSphere(p,.45f,blockers, QueryTriggerInteraction.Collide);
        return false;
    }

    // Rasterize only when territory changes. A single mesh avoids overlap darkening.
    void BuildSurface()
    {
        const float step = .6f;
        var cells = new HashSet<Vector2Int>();
        var verts = new List<Vector3>();
        var indices = new List<int>();
        Vector3 x = Vector3.right * step * .5f, z = Vector3.forward * step * .5f;
        foreach (var zone in coverage)
        {
            var low = (Vector3.Min(zone.a,zone.b)-Vector3.one*zone.radius)/step;
            var high = (Vector3.Max(zone.a,zone.b)+Vector3.one*zone.radius)/step;
            for (int i = Mathf.FloorToInt(low.x); i <= high.x; i++)
            for (int j = Mathf.FloorToInt(low.z); j <= high.z; j++)
            {
                Vector3 p = new(i*step,zone.a.y,j*step);
                var tile=game.Board.Get(game.Board.Index(p));
                if (tile!=null) p.y=(tile.height+(tile.Slope ? .5f : 0))*game.Board.rise;
                if (!Inside(p,zone.a,zone.b,zone.radius) || !cells.Add(new(i,j)) ||
                    !NavMesh.SamplePosition(p,out var hit,2.5f,NavMesh.AllAreas) ||
                    Mathf.Abs(p.x-hit.position.x) > .32f || Mathf.Abs(p.z-hit.position.z) > .32f || !Allows(hit.position)) continue;
                p.y = hit.position.y + .08f;
                int k = verts.Count;
                verts.Add(p-x-z); verts.Add(p-x+z); verts.Add(p+x+z); verts.Add(p+x-z);
                indices.Add(k); indices.Add(k+1); indices.Add(k+2);
                indices.Add(k); indices.Add(k+2); indices.Add(k+3);
            }
        }
        mesh.Clear();
        mesh.SetVertices(verts);
        mesh.SetTriangles(indices,0);
    }
}
