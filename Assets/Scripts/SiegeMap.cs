using UnityEngine;
using UnityEngine.AI;
using UnityEngine.UI;

// Cache the walkable footprint once. All markers share one UI mesh.
[RequireComponent(typeof(CanvasRenderer))]
public class SiegeMap : MaskableGraphic
{
    public Color terrain = new(.24f,.38f,.47f);
    public Color hive = new(.39f,1,.7f), enemy = new(1,.47f,.26f), crystal = new(1,.83f,.3f);
    public Color offline = new(.45f,.55f,.63f);
    NavMeshTriangulation map;
    GameManager match;
    Vector2 origin;
    float span, next;

    public void Bind(GameManager game)
    {
        match = game;
        map = NavMesh.CalculateTriangulation();
        var bounds = new Bounds(game.Placement.Hive,Vector3.zero);
        foreach (var v in map.vertices) bounds.Encapsulate(v);
        foreach (var tower in game.Towers) bounds.Encapsulate(tower.transform.position);
        origin = new Vector2(bounds.center.x,bounds.center.z);
        span = Mathf.Max(1,new Vector2(bounds.size.x,bounds.size.z).magnitude);
        SetVerticesDirty();
    }

    void Update()
    {
        if (match && match.Running && Time.unscaledTime >= next)
        {
            next = Time.unscaledTime+.12f;
            SetVerticesDirty();
        }
    }

    Vector2 Plot(Vector3 p) => rectTransform.rect.center +
        (new Vector2(p.x,p.z)-origin) * (rectTransform.rect.width*.93f/span);

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!match) return;
        foreach (var v in map.vertices) mesh.AddVert(Plot(v),terrain,Vector2.zero);
        for (int i=0; i<map.indices.Length; i+=3)
            mesh.AddTriangle(map.indices[i],map.indices[i+1],map.indices[i+2]);
        foreach (var t in match.Towers)
            foreach (var guard in t.Guards) Mark(guard.transform.position,2.9f,enemy,3);
        foreach (var bug in match.Monsters) Mark(bug.transform.position,2.7f,hive,8);
        foreach (var t in match.Towers)
        {
            Mark(t.transform.position,t.IsMain ? 7 : 5,t.Alive ? crystal : offline,4);
            if (t.IsMain || !t.Alive) Mark(t.transform.position,3,Color.black,4);
        }
        Mark(match.Placement.Hive,6,hive,6);

        void Mark(Vector3 pos,float r,Color tint,int sides)
        {
            int start = mesh.currentVertCount;
            Vector2 center = Plot(pos);
            mesh.AddVert(center,tint,Vector2.zero);
            for (int i=0; i<sides; i++)
            {
                float a = i*Mathf.PI*2/sides;
                mesh.AddVert(center + new Vector2(Mathf.Sin(a),Mathf.Cos(a))*r,tint,Vector2.zero);
                mesh.AddTriangle(start,start+1+i,start+1+(i+1)%sides);
            }
        }
    }
}
