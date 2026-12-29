using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Invasion.Authoring
{
    public abstract class SiegeCatalogWindow : EditorWindow
    {
        protected abstract bool Towers { get; }
        [SerializeField] Object selected;
        [SerializeField] SiegeRules level;
        readonly List<Object> assets = new();
        ScrollView names, details;
        TextField search, newName;
        string Kind => Towers ? "Tower" : "Monster";

        readonly StudioModel model=new();
        readonly StudioPortraits icons=new();
        VisualElement center,editorPane,stats,header;
        Image viewport;
        Label zoom,empty;
        Button spin,save;
        GameObject modelSource;
        bool turning,dirty;
        double previousTime;
        int pointer=-1;
        IVisualElementScheduledItem tick;

        protected static void Launch<T>(string label) where T:SiegeCatalogWindow
        {
            bool fresh=!HasOpenInstances<T>();
            var w=GetWindow<T>(label);
            if(fresh)StudioUI.Fit(w,1330,820);
            w.Show();
            w.Focus();
        }

        public void CreateGUI()
        {
            minSize=new Vector2(900,535);
            tick?.Pause();
            var root=rootVisualElement;
            root.Clear();
            StudioUI.Theme(root);
            var shell=root.Box("row grow");
            var left=shell.Box("library");
            StudioUI.Brand(left,Kind+"s");
            var line=left.Box("row");
            search=line.Put(new TextField {tooltip="Search by filename or display name"},"grow");
            search.textEdition.placeholder="Search "+Kind.ToLowerInvariant()+"s";
            search.RegisterValueChangedCallback(_=>ListAssets());
            line.Act("Reload",()=>{icons.Dispose(); Reload();},"small");
            names=left.Put(new ScrollView(),"grow list");
            var create=left.Box("card");
            create.Caption("NEW FROM SELECTED","kicker");
            newName=create.Put(new TextField());
            newName.textEdition.placeholder="New "+Kind.ToLowerInvariant()+" name";
            create.Act("Create copy",CreateFromSelected,"soft");
            center=shell.Box("grow middle");
            header=center.Box("header");
            BuildStage();
            stats=center.Box("row metrics");
            editorPane=shell.Box("editor");
            var top=editorPane.Box("row actionbar");
            top.Caption("Properties","title grow");
            save=top.Act("Save changes",Save,"primary");
            details=editorPane.Put(new ScrollView(),"grow");
            if (!level) level=SiegeRules.Shared;
            Reload();
            tick=root.schedule.Execute(Tick).Every(33);
            Undo.undoRedoPerformed-=Sync;
            Undo.undoRedoPerformed+=Sync;
        }

        protected void OnDisable()
        {
            tick?.Pause();
            pointer=-1;
            Undo.undoRedoPerformed-=Sync;
            if(viewport!=null)viewport.image=null;
            model.Dispose();
            icons.Dispose();
        }

        void OnFocus()
        {
            if(viewport!=null && selected)dirty=true;
        }

        void Sync()
        {
            if(!selected){Reload();return;}
            ReloadModel(false);
            Summary();
            ListAssets();
        }

        GameObject Prefab => selected is MonsterData card ? card.MonsterPrefab : selected as GameObject;

        void BuildStage()
        {
            var stage=center.Box("grow stage");
            viewport=stage.Put(new Image{scaleMode=ScaleMode.ScaleToFit},"grow viewport");
            empty=stage.Caption("No renderable mesh","overlay-center");
            empty.pickingMode=PickingMode.Ignore;
            viewport.RegisterCallback<GeometryChangedEvent>(_=>dirty=true);
            viewport.RegisterCallback<PointerDownEvent>(e=>{
                if(e.button>2 || !model.Ready)return;
                if(e.clickCount==2){ResetCamera();return;}
                pointer=e.pointerId;
                viewport.CapturePointer(pointer);
                SetSpin(false);
                e.StopPropagation();
            });
            viewport.RegisterCallback<PointerMoveEvent>(e=>{
                if(pointer!=e.pointerId || !viewport.HasPointerCapture(pointer))return;
                if((e.pressedButtons&6)!=0 || e.shiftKey)
                    model.Pan+=new Vector2(-e.deltaPosition.x,e.deltaPosition.y)*2.24f/
                        (Mathf.Max(10,Mathf.Min(viewport.contentRect.width,viewport.contentRect.height))*model.Zoom);
                else
                {
                    model.Yaw-=e.deltaPosition.x*.55f;
                    model.Pitch=Mathf.Clamp(model.Pitch+e.deltaPosition.y*.45f,-89,89);
                }
                dirty=true;
            });
            viewport.RegisterCallback<PointerUpEvent>(e=>{
                if(pointer==e.pointerId)viewport.ReleasePointer(pointer);
                pointer=-1;
            });
            viewport.RegisterCallback<PointerCaptureOutEvent>(_=>pointer=-1);
            viewport.RegisterCallback<WheelEvent>(e=>{Magnify(Mathf.Exp(-e.delta.y*.055f)); e.StopPropagation();});
            var toolbar=stage.Box("row viewer-bar");
            spin=toolbar.Act("Rotate",()=>SetSpin(!turning));
            toolbar.Act("Fit",ResetCamera);
            toolbar.Box("grow");
            toolbar.Act("−",()=>Magnify(.8f),"square");
            zoom=toolbar.Caption("100%","zoom");
            toolbar.Act("+",()=>Magnify(1.25f),"square");
            center.Caption("Drag to orbit     /     Shift + drag to pan     /     Scroll to zoom","hint center");
        }

        void Magnify(float scale)
        {
            model.Zoom=Mathf.Clamp(model.Zoom*scale,.3f,6);
            dirty=true;
        }
        void ResetCamera(){model.Reset();dirty=true;}
        void SetSpin(bool value)
        {
            turning=value;
            spin.text=value?"Pause":"Rotate";
            spin.EnableInClassList("active",value);
        }
        void Tick()
        {
            double now=EditorApplication.timeSinceStartup;
            if(turning && model.Ready)
            {
                model.Yaw+=(float)Math.Min(.1,now-previousTime)*35;
                dirty=true;
            }
            previousTime=now;
            if(!dirty || !model.Ready || !viewport.visible)return;
            var rect=viewport.contentRect;
            if(!(rect.width>5 && rect.height>5))return;
            dirty=false;
            zoom.text=Mathf.RoundToInt(model.Zoom*100)+"%";
            viewport.image=model.Frame(Mathf.RoundToInt(rect.width),Mathf.RoundToInt(rect.height));
            viewport.MarkDirtyRepaint();
        }
        void ReloadModel(bool reset)
        {
            modelSource=Prefab;
            model.Load(modelSource,reset);
            if(!model.Ready)viewport.image=null;
            empty.Visible(!model.Ready);
            dirty=true;
        }

        void Reload()
        {
            assets.Clear();
            foreach (var guid in AssetDatabase.FindAssets(Towers ? "t:Prefab" : "t:MonsterData",new[]{"Assets"}))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Towers)
                {
                    if (!path.EndsWith(".prefab",StringComparison.OrdinalIgnoreCase)) continue;
                    var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (root && root.GetComponent<DefenseTower>()) assets.Add(root);
                }
                else
                {
                    var data = AssetDatabase.LoadAssetAtPath<MonsterData>(path);
                    if (data && !data.Special && (!data.MonsterPrefab ||
                        data.MonsterPrefab.GetComponentInChildren<MonsterController>(true)))
                    {
                        if (!data.MonsterPrefab && AssetDatabase.FindAssets("t:SiegeRules",new[]{"Assets"})
                            .Select(id=>AssetDatabase.LoadAssetAtPath<SiegeRules>(AssetDatabase.GUIDToAssetPath(id)))
                            .Any(l=>l && (Uses(l.soldierPrefab,data) || Uses(l.tankPrefab,data)))) continue;
                        assets.Add(data);
                    }
                }
            }
            assets.Sort((a,b)=>string.Compare(a.name,b.name,StringComparison.OrdinalIgnoreCase));
            if (!assets.Contains(selected)) selected=assets.FirstOrDefault();
            ListAssets();
            ShowDetails();
        }

        static bool Uses(GameObject soldier,MonsterData data) => soldier &&
            soldier.TryGetComponent<NPCSoldier>(out var guard) &&
            new SerializedObject(guard).FindProperty("monsterData").objectReferenceValue==data;

        void ListAssets()
        {
            names.Clear();
            int count=0;
            foreach(var obj in assets)
            {
                if(!obj)continue;
                var card=obj as MonsterData;
                var prefab=card?card.MonsterPrefab:obj as GameObject;
                string title=card ? card.Name : StudioUI.DisplayName(prefab);
                if((title+" "+obj.name).IndexOf(search.value??"",StringComparison.OrdinalIgnoreCase)<0)continue;
                count++;
                var row=names.Act("",()=>{selected=obj; ListAssets(); ShowDetails();},"row asset");
                row.tooltip=AssetDatabase.GetAssetPath(obj);
                row.EnableInClassList("active",obj==selected);
                var icon=row.Put(new Image{scaleMode=ScaleMode.ScaleToFit},"portrait");
                if(card && card.Icon)icon.sprite=card.Icon;
                else icon.image=icons.Get(prefab);
                var info=row.Box("grow");
                info.Caption(title,"asset-title");
                info.Caption(card?obj.name:prefab.GetComponent<DefenseTower>().weapon==DefenseTower.Weapon.None ?
                    "Garrison" : prefab.GetComponent<DefenseTower>().weapon+" attack","hint");
            }
            if(count==0)names.Caption("No matching assets","hint");
        }

        void Summary()
        {
            header.Clear();
            stats.Clear();
            if(!selected)return;
            var data=selected as MonsterData;
            var prefab=Prefab;
            var head=header.Box("row");
            var info=head.Box("grow");
            info.Caption(Kind.ToUpperInvariant()+"   /   3D PREVIEW","kicker");
            info.Caption(data?data.Name:StudioUI.DisplayName(prefab),"headline");
            head.Act("Locate",()=>EditorGUIUtility.PingObject(selected),"small");
            if(data)
            {
                Metric("COST",data.Cost.ToString());
                Metric("HEALTH",data.HealthPoints.ToString("0.#"));
                Metric("DAMAGE",data.AttackDamage.ToString("0.#"));
            }
            else if(prefab)
            {
                var t=prefab.GetComponent<DefenseTower>();
                Metric("GRID",t.footprint.x+" × "+t.footprint.y);
                Metric("GUARD",t.guardRadius.ToString("0.#"));
                Metric("RESPAWN",t.respawnSeconds.ToString("0.#")+"s");
            }
        }
        void Metric(string name,string value)
        {
            var tile=stats.Box("grow metric");
            tile.Caption(name,"hint");
            tile.Caption(value,"number");
        }

        void Group(Object target,string title,params string[] fields)
        {
            if(!target)return;
            var serialized=new SerializedObject(target);
            var card=details.Box("card");
            card.Caption(title,"section");
            foreach(string name in fields)
            {
                var prop=serialized.FindProperty(name);
                if(prop==null)continue;
                var field=card.Put(new PropertyField(prop));
                field.Bind(serialized);
            }
            card.RegisterCallback<SerializedPropertyChangeEvent>(_=>{
                if(!selected)return;
                if(Prefab!=modelSource)details.schedule.Execute(ShowDetails);
                else Summary();
            });
        }

        void ShowDetails()
        {
            details.Clear();
            details.scrollOffset=Vector2.zero;
            save.SetEnabled(selected);
            Summary();
            ReloadModel(true);
            SetSpin(false);
            if(!selected){details.Caption("Select an asset to edit.","hint");return;}
            var data=selected as MonsterData;
            var prefab=Prefab;
            if(data)
            {
                Group(data,"Identity","monsterName","icon","description","monsterPrefab");
                Group(data,"Combat","cost","healthPoints","moveSpeed","attackDamage","attackSpeed","attackRange","detectionRadius");
                Group(data,"Progression","unlockAfterLevel","unlockEvent");
                if(level)
                {
                    bool included=(level.roster??Array.Empty<MonsterData>()).Contains(data);
                    details.Act(included?"Remove from global roster":"Add to global roster",
                        ()=>{SetRoster(level,data,!included); ShowDetails();},"soft");
                }
            }
            else
            {
                var tower=prefab.GetComponent<DefenseTower>();
                Group(tower,"Placement","footprint");
                Group(prefab.GetComponent<Health>(),"Durability","maxHealth","healthBar");
                Group(tower,"Garrison","regularCount","tankCount","baseSoldiers","baseTanks","respawnSeconds",
                    "healingPerSecond","quietSeconds","guardRadius","formationRadius");
                Group(tower,"Weapon","weapon","attackRadius","damage","splashRadius","attackInterval");
                if(!tower.IsMain)Group(tower,"Scene links","doorWay","crystalMesh","crystalCollider","placementBlocker","counterText","labelText");
            }
            if(prefab)
            {
                var visuals=details.Box("card");
                visuals.Caption("Visuals","section");
                visuals.Act("Open prefab",()=>AssetDatabase.OpenAsset(prefab));
                foreach(var r in prefab.GetComponentsInChildren<Renderer>(true))
                {
                    if(!(r is MeshRenderer || r is SkinnedMeshRenderer) || r.GetComponentInParent<Canvas>(true))continue;
                    var so=new SerializedObject(r);
                    var field=visuals.Put(new PropertyField(so.FindProperty("m_Materials"),r.name+" materials"));
                    field.Bind(so);
                }
                visuals.RegisterCallback<SerializedPropertyChangeEvent>(_=>details.schedule.Execute(()=>ReloadModel(false)));
            }
            var path=details.Caption(AssetDatabase.GetAssetPath(selected),"hint wrap");
            path.tooltip=path.text;
            details.Act("Move to trash",Delete,"danger");
        }

        internal static void SetRoster(SiegeRules target,MonsterData data,bool include)
        {
            var list=(target.roster??Array.Empty<MonsterData>()).ToList();
            if (include && (!data.MonsterPrefab || !data.MonsterPrefab.GetComponentInChildren<MonsterController>(true)))
            {
                EditorUtility.DisplayDialog("Invalid monster","Assign a prefab containing a MonsterController first.","OK");
                return;
            }
            Undo.RecordObject(target,"Edit monster roster");
            if (include && !list.Contains(data)) list.Add(data);
            if (!include) list.RemoveAll(x=>x==data);
            target.roster=list.ToArray();
            EditorUtility.SetDirty(target);
            AssetDatabase.SaveAssetIfDirty(target);
        }

        void Save()
        {
            if (!selected) return;
            var prefab=selected is MonsterData card ? card.MonsterPrefab : selected as GameObject;
            if (prefab && PrefabUtility.IsPartOfPrefabAsset(prefab)) PrefabUtility.SavePrefabAsset(prefab);
            AssetDatabase.SaveAssetIfDirty(selected);
            icons.Dispose();
            Sync();
            ShowNotification(new GUIContent("Saved "+selected.name));
        }

        void CreateFromSelected()
        {
            string label=(newName.value??"").Trim();
            if (!selected || string.IsNullOrEmpty(label) || label.IndexOfAny(Path.GetInvalidFileNameChars())>=0 || label.Contains("/") || label.Contains("\\"))
            {
                ShowNotification(new GUIContent("Select a template and enter a valid name"));
                return;
            }
            if(!Prefab){ShowNotification(new GUIContent("Assign a prefab first"));return;}
            Save();
            selected=Duplicate(selected,label);
            newName.value="";
            Reload();
        }

        internal static Object Duplicate(Object template,string label)
        {
            var data=template as MonsterData;
            var source=data ? data.MonsterPrefab : (GameObject)template;
            if (!source) throw new InvalidOperationException("Select a template with a prefab.");
            string path=AssetDatabase.GenerateUniqueAssetPath("Assets/Prefabs/"+(data?"Monsters/":"")+label+".prefab");
            if (!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source),path))
                throw new IOException("Could not create "+path);
            var copy=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!data) return copy;
            var card=Instantiate(data);
            var so=new SerializedObject(card);
            so.FindProperty("monsterName").stringValue=label;
            so.FindProperty("monsterPrefab").objectReferenceValue=copy;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(card,AssetDatabase.GenerateUniqueAssetPath("Assets/Data/"+label+".asset"));
            return card;
        }

        internal static string ReferencedBy(string path)
        {
            foreach (var asset in AssetDatabase.GetAllAssetPaths())
            {
                if (asset==path || !asset.StartsWith("Assets/") ||
                    !(asset.EndsWith(".prefab") || asset.EndsWith(".asset") || asset.EndsWith(".unity"))) continue;
                if (AssetDatabase.GetDependencies(asset,false).Contains(path)) return asset;
            }
            return null;
        }

        void Delete()
        {
            if (!selected) return;
            string path=AssetDatabase.GetAssetPath(selected);
            string owner=ReferencedBy(path);
            if (owner!=null)
            {
                EditorUtility.DisplayDialog("Asset in use","Remove the reference in "+owner+" first.","OK");
                return;
            }
            string warning=Towers ? path : path+"\nThe visual prefab will be kept so other cards can reuse it.";
            if (!EditorUtility.DisplayDialog("Move to trash?",warning,"Move to trash","Cancel")) return;
            if (!AssetDatabase.MoveAssetToTrash(path))
                EditorUtility.DisplayDialog("Could not move asset",path,"OK");
            Reload();
        }
    }
}
