using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using Entry=SiegeCampaign.Entry;

namespace Invasion.Authoring
{
    static class WorkshopScenes
    {
        internal const string Folder="Assets/Scenes/Levels";
        internal const string World="Assets/Prefabs/SiegeWorld.prefab";
        internal static SiegeCampaign Campaign => SiegeCampaign.Shared;
        internal static SiegeBoard Board => Object.FindFirstObjectByType<SiegeBoard>();
        internal static string FileFor(int id) => $"{Folder}/Level{id:00}";
        internal static bool CanSwitch() => !Application.isPlaying && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        internal static void Sync()
        {
            var scenes=EditorBuildSettings.scenes.Where(s=>!s.path.StartsWith(Folder+"/")).ToList();
            int index=scenes.FindIndex(s=>s.path=="Assets/Scenes/MainMenu.unity")+1;
            foreach (var entry in Campaign.levels)
                if(entry.published && File.Exists(entry.scenePath))
                    scenes.Insert(index++,new EditorBuildSettingsScene(entry.scenePath,true));
            EditorBuildSettings.scenes=scenes.ToArray();
            EditorUtility.SetDirty(Campaign);
            AssetDatabase.SaveAssetIfDirty(Campaign);
        }

        internal static void Open(Entry entry)
        {
            if(!CanSwitch()) return;
            EditorSceneManager.OpenScene(entry.scenePath);
        }

        internal static SiegeBoard Create(Entry original=null)
        {
            if(!CanSwitch()) return null;
            int id=Campaign.nextId;
            while(File.Exists(FileFor(id)+".unity") || Campaign.Find(id)!=null) id++;
            string path=FileFor(id)+".unity";
            Scene scene;
            SiegeBoard board;
            if(original!=null)
            {
                if(!AssetDatabase.CopyAsset(original.scenePath,path)) throw new IOException(path);
                scene=EditorSceneManager.OpenScene(path);
                board=Board;
                board.baked=null;
                board.bakedKey=null;
            }
            else
            {
                scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(World));
                board=new GameObject("Level grid").AddComponent<SiegeBoard>();
            }
            board.levelId=id;
            board.Reindex();
            var entry=new Entry {id=id,scenePath=path,title=original==null?$"Level {id:00}":original.title+" copy",
                description=original?.description,requirePrevious=Campaign.levels.Count!=0};
            if(!EditorSceneManager.SaveScene(scene,path)) throw new IOException(path);
            Campaign.nextId=id+1;
            Campaign.levels.Add(entry);
            Sync();
            WorkshopPreview.Refresh();
            return board;
        }


        internal static void Delete(Entry entry)
        {
            if(Campaign.levels.Count<=1 || !CanSwitch()) return;
            if (entry.published && !Campaign.levels.Any(e=>e!=entry && e.published))
            {
                EditorUtility.DisplayDialog("Last playable level","Publish a replacement before deleting the last playable level.","OK");
                return;
            }
            if(Campaign.levels.Any(e=>e.prerequisite==entry.id) ||
                SiegeRules.Shared.roster.Concat(SiegeRules.Shared.specials).Any(c=>c && c.unlockAfterLevel==entry.id) ||
                SiegeRules.Shared.secondSpecialAfterLevel==entry.id)
            {
                EditorUtility.DisplayDialog("Level still in use","Reassign the card, slot or prerequisite that uses this level ID first.","OK");
                return;
            }
            if(!EditorUtility.DisplayDialog("Delete level?",entry.title+" and its generated navigation and thumbnail will move to the trash.","Delete","Cancel"))return;
            if(entry.scenePath!=FileFor(entry.id)+".unity") throw new InvalidOperationException("Unexpected scene path.");
            if(SceneManager.GetActiveScene().path==entry.scenePath)
                EditorSceneManager.OpenScene(Campaign.levels.First(e=>e!=entry).scenePath);
            if(!AssetDatabase.MoveAssetToTrash(entry.scenePath)) throw new IOException(entry.scenePath);
            Campaign.levels.Remove(entry);
            Sync();
            foreach(string ext in new[]{".asset",".png"})
            {
                string path=FileFor(entry.id)+ext;
                if(File.Exists(path)) AssetDatabase.MoveAssetToTrash(path);
            }
        }

        internal static List<string> Bake(SiegeBoard board)
        {
            var errors=board.ValidateGrid();
            if(errors.Count!=0) return errors;
            var data=GridGeometry.Bake(board);
            if(!data){errors.Add("Navigation bake failed.");return errors;}
            var instance=NavMesh.AddNavMeshData(data);
            try
            {
                var start=board.Center(board.Hive);
                var path=new NavMeshPath();
                foreach(var site in board.sites)
                    if(site.Tower && (!NavMesh.CalculatePath(start,board.Center(site),NavMesh.AllAreas,path) ||
                        path.status!=NavMeshPathStatus.PathComplete))
                        errors.Add("NavMesh cannot reach "+site.at);
            }
            finally {if(instance.valid)instance.Remove();}
            if(errors.Count!=0){Object.DestroyImmediate(data);return errors;}
            string file=FileFor(board.levelId)+".asset";
            var previous=AssetDatabase.LoadAssetAtPath<NavMeshData>(file);
            if(previous)
            {
                EditorUtility.CopySerialized(data,previous);
                EditorUtility.SetDirty(previous);
                AssetDatabase.SaveAssetIfDirty(previous);
                Object.DestroyImmediate(data);
                data=previous;
            }
            else AssetDatabase.CreateAsset(data,file);
            board.baked=data;
            board.bakedKey=board.Key;
            EditorSceneManager.MarkSceneDirty(board.gameObject.scene);
            return errors;
        }

        internal static void Thumbnail(SiegeBoard board)
        {
            WorkshopPreview.Refresh();
            var entry=Campaign.Find(board.levelId);
            var obj=new GameObject("Level thumbnail camera"){hideFlags=HideFlags.HideAndDontSave};
            var cam=obj.AddComponent<Camera>();
            cam.enabled=false;
            cam.orthographic=true;
            cam.orthographicSize=board.cellSize*Mathf.Max(board.rows,board.columns*.625f)*.56f;
            cam.clearFlags=CameraClearFlags.SolidColor;
            cam.backgroundColor=new Color(.04f,.07f,.13f);
            cam.transform.SetPositionAndRotation(board.World(new Vector2(board.columns-1,board.rows-1)*.5f)+Vector3.up*200,Quaternion.Euler(90,0,0));
            var old=RenderTexture.active;
            bool asyncShaders=ShaderUtil.allowAsyncCompilation;
            var rt=RenderTexture.GetTemporary(640,400,24);
            var image=new Texture2D(640,400,TextureFormat.RGB24,false);
            try
            {
                ShaderUtil.allowAsyncCompilation=false;
                cam.targetTexture=rt;
                cam.Render();
                RenderTexture.active=rt;
                image.ReadPixels(new Rect(0,0,640,400),0,0);
                image.Apply();
                string path=FileFor(entry.id)+".png";
                File.WriteAllBytes(path,image.EncodeToPNG());
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                entry.thumbnail=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                EditorUtility.SetDirty(Campaign);
                AssetDatabase.SaveAssetIfDirty(Campaign);
            }
            finally
            {
                ShaderUtil.allowAsyncCompilation=asyncShaders;
                RenderTexture.active=old;
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                Object.DestroyImmediate(image);
                Object.DestroyImmediate(obj);
            }
        }
    }

    [InitializeOnLoad]
    static class WorkshopPreview
    {
        static GameObject root;
        static WorkshopPreview()
        {
            EditorApplication.delayCall+=Refresh;
            EditorSceneManager.sceneOpened+=(_,__)=>Refresh();
            EditorSceneManager.sceneClosing+=(_,__)=>Clear();
            AssemblyReloadEvents.beforeAssemblyReload+=Clear;
            Undo.undoRedoPerformed+=Refresh;
            EditorApplication.playModeStateChanged+=s=>{
                if(s==PlayModeStateChange.ExitingEditMode) Clear();
                if(s==PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall+=Refresh;
            };
        }
        static void Clear()
        {
            if(root) GridGeometry.Release(root,true);
            root=null;
        }
        public static void Refresh()
        {
            Clear();
            if(EditorApplication.isPlayingOrWillChangePlaymode || PrefabStageUtility.GetCurrentPrefabStage()!=null)return;
            var board=WorkshopScenes.Board;
            if(!board || !SiegeRules.Shared)return;
            board.Reindex();
            root=GridGeometry.Draw(board,true);
            SceneView.RepaintAll();
        }
    }
}
