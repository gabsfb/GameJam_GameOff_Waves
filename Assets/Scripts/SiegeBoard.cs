using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(-500)]
public class SiegeBoard : MonoBehaviour
{
    public enum Habitat { Classic, Grotto, Drain, Neon }
    public enum Tile { Void, Ground, Platform, Path, Bridge, Ramp, Stairs }
    [Serializable]
    public class Cell
    {
        public Vector2Int at;
        public Tile kind;
        public Habitat habitat;
        public int height, turn;
        public Vector2Int owner;
        public bool manual;
        public bool Slope => kind==Tile.Ramp || kind==Tile.Stairs;
        public bool Walkable => kind!=Tile.Void && kind!=Tile.Ground;
        public bool Route => Walkable && kind!=Tile.Platform;
        public int Edge(int side)
        {
            if (!Slope) return height;
            if (side==turn) return height+1;
            return side==(turn+2)%4 ? height : int.MinValue;
        }
    }

    [Serializable]
    public class Site
    {
        public Vector2Int at;
        public GameObject prefab;
        public int turn;
        public DefenseTower Tower => prefab ? prefab.GetComponent<DefenseTower>() : null;
        public Vector2Int Size
        {
            get
            {
                var s = Tower ? Vector2Int.Max(Vector2Int.one,Tower.footprint) : Vector2Int.one;
                return turn%2==0 ? s : new Vector2Int(s.y,s.x);
            }
        }
        public RectInt Area => new(at-(Size-Vector2Int.one)/2,Size);
    }

    public int levelId;
    public int columns=24, rows=16;
    public float cellSize=4, rise=1.5f;
    public Vector2 cameraStart=new(3,8);
    public float zoom=1, yaw;
    public bool limitToGrid=true;
    public Rect cameraLimits=new(0,0,23,15);
    [HideInInspector] public List<Cell> cells=new();
    [HideInInspector] public List<Site> sites=new();
    [HideInInspector] public NavMeshData baked;
    [HideInInspector] public string bakedKey;
    public static readonly Vector2Int[] Steps={Vector2Int.up,Vector2Int.right,Vector2Int.down,Vector2Int.left};
    public bool Inside(Vector2Int p) => p.x>=0 && p.y>=0 && p.x<columns && p.y<rows;
    public Vector3 World(Vector2 p,float height=0) => new(p.x*cellSize,height*rise,p.y*cellSize);
    public Vector2Int Index(Vector3 p) => new(Mathf.RoundToInt(p.x/cellSize),Mathf.RoundToInt(p.z/cellSize));
    public Site Hive => sites.Find(s=>s.prefab==SiegeRules.Shared.hivePrefab);
    public Site SiteAt(Vector2Int p) => sites.Find(s=>s.Area.Contains(p));
    readonly Dictionary<Vector2Int,Cell> lookup=new();
    readonly Dictionary<(Vector2Int,int),Cell> layers=new();
    public Cell AtHeight(Vector2Int p,int height) => layers.TryGetValue((p,height),out var c)?c:null;
    // Gameplay sees only the top surface. Lower layers must be scenery.
    public Cell Get(Vector2Int p) => lookup.TryGetValue(p,out var c) ? c : null;
    public void Reindex()
    {
        lookup.Clear();
        layers.Clear();
        foreach(var c in cells)
        {
            layers[(c.at,c.height)]=c;
            if(!lookup.TryGetValue(c.at,out var top) || c.height>top.height)lookup[c.at]=c;
        }
    }
    public Vector3 Center(Site s) => World(s.Area.center-Vector2.one*.5f,Get(s.at)?.height??0);
    public bool Connects(Cell a,int side)
    {
        var b=Get(a.at+Steps[side]);
        return a.Walkable && b!=null && b.Walkable && a.Edge(side)>=0 && a.Edge(side)==b.Edge((side+2)%4);
    }

    public List<string> ValidateGrid()
    {
        Reindex();
        var errors=new List<string>();
        if (sites.Count(s=>s.prefab==SiegeRules.Shared.hivePrefab)!=1) errors.Add("Place exactly one HiveMind.");
        if (sites.Count(s=>s.Tower && s.Tower.IsMain)!=1) errors.Add("Place exactly one main crystal.");
        if (rise>cellSize*.8f) errors.Add("Reduce elevation step to at most 80% of cell width.");
        var used=new HashSet<Vector2Int>();
        foreach(var s in sites)
        {
            if(!s.prefab || (!s.Tower && s!=Hive)) errors.Add("Missing structure at "+s.at);
            foreach(var p in s.Area.allPositionsWithin)
            {
                if (!used.Add(p)) errors.Add("Overlapping structures at "+p);
                if (!Inside(p) || Get(p)?.kind!=Tile.Platform || Get(p)?.height!=Get(s.at)?.height)
                    errors.Add("Invalid footprint at "+p);
            }
        }
        var visit=new HashSet<Vector2Int>();
        var queue=new Queue<Cell>();
        if (Hive!=null && Get(Hive.at)!=null) {visit.Add(Hive.at); queue.Enqueue(Get(Hive.at));}
        while(queue.Count>0)
        {
            var c=queue.Dequeue();
            for(int i=0;i<4;i++)
                if (Connects(c,i) && visit.Add(c.at+Steps[i])) queue.Enqueue(Get(c.at+Steps[i]));
        }
        foreach(var c in cells)
        {
            if(AtHeight(c.at,c.height)!=c || (c.Walkable && Get(c.at)!=c))
                errors.Add("Overlapping terrain "+c.at);
            if(!Inside(c.at)) errors.Add("Outside grid "+c.at);
            if(c.Slope && (!Connects(c,c.turn) || !Connects(c,(c.turn+2)%4))) errors.Add("Incomplete slope "+c.at);
            if(c.Route && !visit.Contains(c.at)) errors.Add("Disconnected route "+c.at);
            if(c.manual && !sites.Exists(s=>s.at==c.owner && s.Tower && !s.Tower.IsMain)) errors.Add("Missing route owner "+c.at);
        }
        foreach(var s in sites)
            if(!visit.Contains(s.at)) errors.Add("Unreachable structure "+s.at);
        return errors;
    }

    NavMeshDataInstance instance;
    NavMeshData transient;
    GameObject visuals;
    public string Key => Hash128.Compute(JsonUtility.ToJson(new Layout{tiles=cells,width=cellSize,step=rise})).ToString();
    [Serializable] class Layout { public List<Cell> tiles; public float width,step; }
    void Awake()
    {
        Reindex();
        RenderSettings.skybox=SiegeRules.Shared.skybox;
        var nav=baked;
        if (!nav || bakedKey!=Key) nav=transient=GridGeometry.Bake(this);
        if (nav) instance=NavMesh.AddNavMeshData(nav);
        visuals=GridGeometry.Draw(this,false);
    }
    void OnDestroy()
    {
        GridGeometry.Release(visuals,false);
        if(instance.valid) instance.Remove();
        if(transient) Destroy(transient);
    }
}
