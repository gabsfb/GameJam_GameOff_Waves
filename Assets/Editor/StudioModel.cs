using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Invasion.Authoring
{
    // Render mesh data only. No gameplay components, colliders or agents enter the preview scene.
    internal sealed class StudioModel : IDisposable
    {
        readonly List<(Mesh mesh, Matrix4x4 pose, Material[] materials)> pieces=new();
        readonly List<Mesh> baked=new();
        PreviewRenderUtility preview;
        Bounds bounds;
        public bool Ready => pieces.Count>0;
        public float Yaw, Pitch, Zoom;
        public Vector2 Pan;
        public void Reset()
        {
            Yaw=-148; Pitch=20; Zoom=1; Pan=Vector2.zero;
        }

        public void Load(GameObject prefab,bool reset=true)
        {
            Clear();
            if(reset)Reset();
            if(!prefab)return;
            var root=prefab.transform;
            var local=Matrix4x4.Scale(root.lossyScale)*root.worldToLocalMatrix;
            foreach(var r in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if(!r.enabled || r.forceRenderingOff || r.GetComponentInParent<Canvas>(true))continue;
                bool visible=true;
                for(var t=r.transform;t && t!=root;t=t.parent)
                    if(!t.gameObject.activeSelf){visible=false;break;}
                if(!visible)continue;
                Mesh mesh;
                if(r is SkinnedMeshRenderer skin && skin.sharedMesh)
                {
                    mesh=new Mesh {hideFlags=HideFlags.HideAndDontSave};
                    baked.Add(mesh);
                    skin.BakeMesh(mesh,false);
                    mesh.RecalculateBounds();
                }
                else if(r is MeshRenderer && r.TryGetComponent<MeshFilter>(out var filter))mesh=filter.sharedMesh;
                else continue;
                if(!mesh || mesh.vertexCount==0 || r.sharedMaterials.Length==0)continue;
                var pose=local*r.transform.localToWorldMatrix;
                var box=mesh.bounds;
                if(!Ready)bounds=new Bounds(pose.MultiplyPoint3x4(box.center),Vector3.zero);
                for(int i=0;i<8;i++)
                {
                    var dir=new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
                    bounds.Encapsulate(pose.MultiplyPoint3x4(box.center+Vector3.Scale(dir,box.extents)));
                }
                pieces.Add((mesh,pose,r.sharedMaterials));
            }
        }

        void Render(float aspect)
        {
            var camera=preview.camera;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.078f,.115f,.164f,1);
            camera.allowHDR=false;
            camera.orthographic=true;
            float radius=Mathf.Max(.01f,bounds.extents.magnitude);
            camera.orthographicSize=radius*1.12f/Mathf.Min(1,aspect)/Zoom;
            camera.nearClipPlane=radius*.01f;
            camera.farClipPlane=radius*10;
            var rot=Quaternion.Euler(Pitch,Yaw,0);
            var offset=new Vector3(Pan.x,Pan.y,-4)*radius;
            camera.transform.SetPositionAndRotation(bounds.center+rot*offset,rot);
            preview.ambientColor=new Color(.42f,.47f,.56f);
            preview.lights[0].transform.rotation=rot*Quaternion.Euler(27,-35,0);
            preview.lights[0].intensity=1.35f;
            preview.lights[1].transform.rotation=rot*Quaternion.Euler(-12,120,0);
            preview.lights[1].color=new Color(.54f,.83f,1);
            preview.lights[1].intensity=1.55f;
            foreach(var piece in pieces)
                for(int i=0;i<piece.mesh.subMeshCount;i++)
                {
                    var m=piece.materials[Mathf.Min(i,piece.materials.Length-1)];
                    if(m)preview.DrawMesh(piece.mesh,piece.pose,m,i);
                }
            preview.Render(true);
        }

        public Texture Frame(int width,int height)
        {
            if(!Ready || width<4 || height<4)return null;
            preview??=new PreviewRenderUtility();
            preview.BeginPreview(new Rect(0,0,width,height),GUIStyle.none);
            Texture result;
            try {Render((float)width/height);}
            finally {result=preview.EndPreview();}
            return result;
        }

        public Texture2D Portrait(GameObject obj,bool tile=false)
        {
            Load(obj);
            if(!Ready)return null;
            preview??=new PreviewRenderUtility();
            if(tile)
            {
                Yaw=-32;
                Pitch=34;
                Zoom=1.15f;
            }
            preview.BeginStaticPreview(new Rect(0,0,128,128));
            Texture2D result;
            try {Render(1);}
            finally {result=preview.EndStaticPreview();}
            result.hideFlags=HideFlags.HideAndDontSave;
            return result;
        }
        void Clear()
        {
            foreach(var mesh in baked)if(mesh)Object.DestroyImmediate(mesh);
            baked.Clear();
            pieces.Clear();
        }
        public void Dispose()
        {
            Clear();
            preview?.Cleanup();
            preview=null;
        }
    }

    internal sealed class StudioPortraits : IDisposable
    {
        readonly Dictionary<GameObject,Texture2D> cache=new();
        readonly Dictionary<(SiegeBoard.Habitat,SiegeBoard.Tile),Texture2D> tiles=new();
        Vector2 dimensions;

        public Texture GetTile(SiegeBoard source,SiegeBoard.Habitat habitat,SiegeBoard.Tile kind)
        {
            var size=new Vector2(source.cellSize,source.rise);
            if(dimensions!=size)
            {
                ClearTiles();
                dimensions=size;
            }
            var key=(habitat,kind);
            if(tiles.TryGetValue(key,out var cached) && cached)return cached;

            // Isolate the sample from neighboring cells, towers and the real board's navmesh.
            var sample=new GameObject("Brush sample"){hideFlags=HideFlags.HideAndDontSave};
            sample.SetActive(false);
            GameObject geometry=null;
            try
            {
                var board=sample.AddComponent<SiegeBoard>();
                board.cellSize=size.x;
                board.rise=size.y;
                board.cells.Add(new SiegeBoard.Cell{kind=kind,habitat=habitat});
                board.Reindex();
                geometry=GridGeometry.Draw(board,true);
                using var model=new StudioModel();
                return tiles[key]=model.Portrait(geometry,true);
            }
            finally
            {
                GridGeometry.Release(geometry,true);
                Object.DestroyImmediate(sample);
            }
        }

        void ClearTiles()
        {
            foreach(var t in tiles.Values)if(t)Object.DestroyImmediate(t);
            tiles.Clear();
        }

        public Texture Get(GameObject prefab)
        {
            if(!prefab)return null;
            if(!cache.TryGetValue(prefab,out var texture))
            {
                using var model=new StudioModel();
                cache[prefab]=texture=model.Portrait(prefab);
            }
            return texture;
        }
        public void Dispose()
        {
            foreach(var t in cache.Values)if(t)Object.DestroyImmediate(t);
            cache.Clear();
            ClearTiles();
        }
    }
}
