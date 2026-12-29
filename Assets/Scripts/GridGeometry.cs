using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;
using Tile=SiegeBoard.Tile;

public static class GridGeometry
{
    // A continuous slope under stairs keeps agent navigation independent of visual step count.
    static Matrix4x4 Surface(SiegeBoard board,SiegeBoard.Cell c,float thickness)
    {
        float size=board.cellSize, rise=c.Slope ? board.rise : 0;
        var rot=Quaternion.Euler(-Mathf.Atan2(rise,size)*Mathf.Rad2Deg,c.turn*90,0);
        var pos=board.World(c.at,c.height)+Vector3.up*(rise*.5f)-rot*Vector3.up*(thickness*.5f);
        return Matrix4x4.TRS(pos,rot,new Vector3(size,thickness,Mathf.Sqrt(size*size+rise*rise)));
    }

    public static NavMeshData Bake(SiegeBoard board)
    {
        var sources=new List<NavMeshBuildSource>();
        int high=1;
        foreach(var c in board.cells)
        {
            if(!c.Walkable) continue;
            high=Mathf.Max(high,c.height+1);
            sources.Add(new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,
                transform=Surface(board,c,.45f),size=Vector3.one,area=0});
        }
        if(sources.Count==0) return null;
        var top=board.World(new Vector2(board.columns,board.rows),high);
        var settings=NavMesh.GetSettingsByID(0);
        settings.overrideVoxelSize=true;
        settings.voxelSize=Mathf.Min(.15f,board.cellSize/20);
        return NavMeshBuilder.BuildNavMeshData(settings,sources,
            new Bounds(top*.5f,top+Vector3.one*(10+board.cellSize*2)),Vector3.zero,Quaternion.identity);
    }

    public static GameObject Draw(SiegeBoard board,bool preview)
    {
        var rules=SiegeRules.Shared;
        var root=new GameObject(preview ? "Workshop preview" : "Battlefield");
        if(preview) root.hideFlags=HideFlags.HideAndDontSave;
        else root.transform.SetParent(board.transform,false);
        var cube=Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var batches=new Dictionary<Material,List<CombineInstance>>();
        void Box(Material mat,Matrix4x4 matrix,Mesh shape=null)
        {
            if (!batches.TryGetValue(mat,out var list)) batches[mat]=list=new();
            list.Add(new CombineInstance{mesh=shape ? shape : cube,transform=matrix});
        }
        void Block(Material mat,Vector3 pos,Vector3 size) => Box(mat,Matrix4x4.TRS(pos,Quaternion.identity,size));
        var kit=new Dictionary<(SiegeBoard.Habitat,Tile),Mesh>();
        var finish=Resources.Load<Material>("TerrainKit/Surface");
        float w=board.cellSize;
        foreach(var c in board.cells)
        {
            var p=board.World(c.at,c.height);
            var yaw=Quaternion.Euler(0,90*c.turn,0);
            if(c.habitat!=SiegeBoard.Habitat.Classic && finish)
            {
                // Use the plain cap underneath stacks so plants never poke through the next floor.
                var kind=c.kind==Tile.Ground && board.AtHeight(c.at,c.height+1)!=null ? Tile.Platform : c.kind;
                if(kind==Tile.Path || kind==Tile.Bridge)
                {
                    bool across=board.Connects(c,1) || board.Connects(c,3);
                    bool along=board.Connects(c,0) || board.Connects(c,2);
                    if(across && along && kind==Tile.Path)kind=Tile.Platform;
                    else if(across!=along)yaw=Quaternion.Euler(0,across?90:0,0);
                }
                var key=(c.habitat,kind);
                if(!kit.TryGetValue(key,out var shape))
                {
                    var model=Resources.Load<GameObject>($"TerrainKit/{c.habitat}{kind}");
                    kit[key]=shape=model?model.GetComponentInChildren<MeshFilter>()?.sharedMesh:null;
                }
                if(shape)
                {
                    Box(finish,Matrix4x4.TRS(p,yaw,new Vector3(w/4,board.rise/1.5f,w/4)),shape);
                    continue;
                }
            }
            var mat=c.kind switch {Tile.Platform=>rules.platform,Tile.Ground=>rules.ground,
                Tile.Bridge=>rules.bridge,_=>rules.path};
            if(c.kind==Tile.Stairs)
            {
                for(int i=0;i<8;i++)
                {
                    var center=p+yaw*Vector3.forward*w*((i+.5f)/8-.5f)+Vector3.up*((i+.5f)*board.rise/8-.25f);
                    Box(i==7 ? rules.accent : mat,Matrix4x4.TRS(center,yaw,new Vector3(w,.5f,w/8)));
                }
            }
            else Box(mat,Surface(board,c,.38f));
            if(!c.Slope && c.kind!=Tile.Bridge)
            {
                float depth=Mathf.Max(.01f,board.rise-.38f);
                Block(rules.rim,p-Vector3.up*(.38f+depth*.5f),new Vector3(w*.97f,depth,w*.97f));
            }
            if(!c.Route || c.Slope) continue;
            for(int i=0;i<4;i++)
            {
                var dir=Quaternion.Euler(0,90*i,0);
                bool link=board.Connects(c,i);
                Vector3 center=p+dir*Vector3.forward*w*(link ? .25f : .47f);
                var dimensions=link ? new Vector3(w*.055f,.024f,w*.5f) : new Vector3(w*.92f,.14f,w*.055f);
                Box(link?rules.accent:rules.rim,Matrix4x4.TRS(center,dir,dimensions));
            }
        }
        foreach(var pair in batches)
        {
            var obj=new GameObject(pair.Key.name);
            obj.transform.SetParent(root.transform,false);
            var mesh=new Mesh {name="Grid batch",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.CombineMeshes(pair.Value.ToArray());
            obj.AddComponent<MeshFilter>().sharedMesh=mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
        }
        foreach(var site in board.sites)
        {
            if(!site.prefab) continue;
            bool hive=site.prefab==rules.hivePrefab;
            var pos=board.Center(site)+(hive ? Vector3.up*1.5f : Vector3.zero);
            var obj=Object.Instantiate(site.prefab,pos,Quaternion.Euler(0,90*site.turn,0),root.transform);
            if(preview)
                foreach(var ui in obj.GetComponentsInChildren<Canvas>(true)) ui.enabled=false;
        }
        if(preview)
            foreach(var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.hideFlags=HideFlags.HideAndDontSave;
        return root;
    }

    public static void Release(GameObject root,bool preview)
    {
        if(!root) return;
        foreach(Transform child in root.transform)
            if(child.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh && mf.sharedMesh.name=="Grid batch")
            {
                if(preview) Object.DestroyImmediate(mf.sharedMesh);
                else Object.Destroy(mf.sharedMesh);
            }
        if(preview) Object.DestroyImmediate(root);
    }
}
