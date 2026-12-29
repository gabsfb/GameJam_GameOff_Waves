using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using static Invasion.Authoring.WorkshopScenes;
using Entry=SiegeCampaign.Entry;

namespace Invasion.Authoring
{
    public sealed partial class LevelWorkshop : SceneView
    {
        [MenuItem("Tools/Invasion/Level Editor")]
        public static void Open()
        {
            bool fresh=!HasOpenInstances<LevelWorkshop>();
            var w=GetWindow<LevelWorkshop>("Level Editor");
            if(fresh)StudioUI.Fit(w,1370,860);
            w.Show();
            w.Focus();
            w.FrameBoard();
        }

        readonly GridBrush brush=new();
        readonly List<GameObject> palette=new();
        readonly StudioPortraits portraits=new();
        VisualElement rail;
        SiegeBoard editable;
        bool pending;
        bool painting, gridVisible=true, manage;
        int page;
        string status;
        Vector2Int focus;
        System.Action updateRail;

        public override void OnEnable()
        {
            base.OnEnable();
            minSize=new Vector2(840,510);
            showGrid=false;
            drawGizmos=false;
            rootVisualElement.RegisterCallback<KeyDownEvent>(Shortcut,TrickleDown.TrickleDown);
            SceneView.duringSceneGui+=Paint;
            EditorApplication.projectChanged+=LoadPalette;
            EditorSceneManager.activeSceneChangedInEditMode+=SceneChanged;
            Undo.undoRedoPerformed+=RefreshRail;
            EditorApplication.playModeStateChanged+=PlayChanged;
            LoadPalette();
            rootVisualElement.schedule.Execute(BuildPanel);
        }
        public override void OnDisable()
        {
            rootVisualElement.UnregisterCallback<KeyDownEvent>(Shortcut,TrickleDown.TrickleDown);
            SceneView.duringSceneGui-=Paint;
            EditorApplication.projectChanged-=LoadPalette;
            EditorSceneManager.activeSceneChangedInEditMode-=SceneChanged;
            Undo.undoRedoPerformed-=RefreshRail;
            EditorApplication.playModeStateChanged-=PlayChanged;
            rail?.RemoveFromHierarchy();
            rail=null;
            pending=false;
            updateRail=null;
            portraits.Dispose();
            base.OnDisable();
        }
        void PlayChanged(PlayModeStateChange state)
        {
            painting=stroke=false;
            RefreshRail();
        }
        void SceneChanged(UnityEngine.SceneManagement.Scene a,UnityEngine.SceneManagement.Scene b)
        {
            painting=stroke=manage=false;
            status=null;
            focus=Vector2Int.zero;
            page=0;
            RefreshRail();
            rootVisualElement.schedule.Execute(()=>FrameBoard());
        }
        void FrameBoard(bool iso=false)
        {
            var b=Board;
            if(!b)return;
            in2DMode=false;
            var center=b.World(new Vector2(b.columns-1,b.rows-1)*.5f);
            var aspect=Mathf.Max(.3f,(position.width-354)/Mathf.Max(position.height,1));
            float span=iso ? (b.columns+b.rows)*.72f : Mathf.Max(b.columns,b.rows);
            LookAt(center,iso?Quaternion.Euler(36,40,0):Quaternion.Euler(90,0,0),
                span*b.cellSize*.68f/Mathf.Min(1,aspect),true);
        }
        void LoadPalette()
        {
            palette.Clear();
            if(SiegeRules.Shared)palette.Add(SiegeRules.Shared.hivePrefab);
            foreach(string id in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs"}))
            {
                var obj=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id));
                if(obj && obj.GetComponent<DefenseTower>())palette.Add(obj);
            }
            portraits.Dispose();
            RefreshRail();
        }


        void BuildPanel()
        {
            var viewport=rootVisualElement.Q("unity-scene-view-camera-rect");
            if(viewport!=null)
            {
                viewport.style.left=354;
                viewport.style.right=0;
                viewport.style.width=StyleKeyword.Auto;
            }
            titleContent=new GUIContent("Level Editor");
            rail?.RemoveFromHierarchy();
            rail=new VisualElement {name="invasion-workshop"};
            StudioUI.Theme(rail);
            rail.AddToClassList("rail");
            rootVisualElement.Insert(0,rail);
            rail.schedule.Execute(()=>updateRail?.Invoke()).Every(120);
            DrawRail();
        }
        void RefreshRail()
        {
            if(rail==null || pending)return;
            pending=true;
            rail.schedule.Execute(()=>{pending=false;DrawRail();});
            Repaint();
        }
        void DrawRail()
        {
            if(rail==null)return;
            updateRail=null;
            editable=null;
            rail.Clear();
            StudioUI.Brand(rail,"Level workshop");
            if(EditorApplication.isPlayingOrWillChangePlaymode)
            {
                rail.Act("Stop playtest",EditorApplication.ExitPlaymode,"primary");
                return;
            }
            var campaign=Campaign;
            if(!campaign){rail.Caption("Missing SiegeCampaign in Resources.","message");return;}
            var b=Board;
            var entry=b?campaign.Find(b.levelId):null;
            var nav=rail.Box("row nav");
            nav.Act(manage && entry!=null?"Back":"Levels",()=>{manage=!manage;RefreshRail();},"grow soft");
            nav.Act("+ New",()=>Create(),"grow");
            nav.Act("Duplicate",()=>Create(entry),"grow").SetEnabled(entry!=null);
            if(manage || entry==null)
            {
                DrawList(rail.Put(new ScrollView(),"grow"),campaign);
                return;
            }
            if(b.gameObject.scene.path!=entry.scenePath)
            {
                rail.Caption("Open the registered scene in Levels before editing.","message");
                return;
            }
            b.Reindex();
            var head=rail.Box("row");
            var title=head.Caption("","section grow");
            head.Caption(entry.published?"IN BUILD":"DRAFT","pill");
            var actions=rail.Box("row nav");
            actions.Act("Play level",()=>Test(b,entry,true),"primary grow");
            actions.Act("Validate + bake",()=>Test(b,entry,false));
            actions.Act("Save",()=>status=Save(b)?"Scene saved.":"Could not save the scene.");
            var message=rail.Caption("","message");
            var tabs=rail.Box("row nav");
            foreach(var name in new[]{"Paint","Settings","Progression"})
            {
                int i=tabs.childCount;
                tabs.Act(name,()=>{page=i;painting=false;RefreshRail();},i==page?"grow active":"grow");
            }
            var body=rail.Put(new ScrollView(),"grow");
            updateRail=()=>{
                if(!b)return;
                title.text=$"#{entry.id:00}   {entry.title}";
                message.text=status??"";
                message.Visible(!string.IsNullOrEmpty(status));
            };
            if(page==0)
            {
                editable=b;
                BrushPanel(body,b);
            }
            else
            {
                if(page==1)
                {
                    Fields(body,"Level & grid",()=>{EditEntry(entry,false);GridSettings(b);});
                    Fields(body,"Game camera",()=>DrawCamera(b));
                    if(entry.thumbnail)body.Put(new Image{image=entry.thumbnail},"thumbnail");
                    var row=body.Box("row");
                    row.Act("Thumbnail",()=>{Thumbnail(b);RefreshRail();},"grow");
                    row.Act(entry.published?"Remove from build":"Add to build",()=>{
                        if(entry.published && !campaign.levels.Any(e=>e!=entry && e.published))status="Keep at least one level in the build.";
                        else if(entry.published || Test(b,entry,false))
                        {
                            entry.published=!entry.published;
                            Save(b);
                            RefreshRail();
                        }
                    });
                }
                else Fields(body,"Requirements & rewards",()=>EditEntry(entry,true));
                body.Act("Select shared gameplay rules",()=>Selection.activeObject=SiegeRules.Shared,"soft");
            }
            updateRail();
        }

        static void Fields(VisualElement parent,string title,System.Action draw)
        {
            var box=parent.Box("card");
            box.Caption(title,"section");
            box.Put(new IMGUIContainer(()=>{
                float width=EditorGUIUtility.labelWidth;
                try { EditorGUIUtility.labelWidth=115;draw(); }
                finally {EditorGUIUtility.labelWidth=width;}
            }));
        }
        void DrawList(VisualElement parent,SiegeCampaign campaign)
        {
            parent.Caption("CAMPAIGN ORDER   /   FIXED IDS","kicker");
            foreach(var entry in campaign.levels)
            {
                int index=campaign.levels.IndexOf(entry);
                var card=parent.Box("card");
                if(entry.thumbnail)card.Put(new Image{image=entry.thumbnail},"thumbnail");
                card.Caption($"#{entry.id:00}   {entry.title}   {(entry.published?"In build":"Draft")}","section");
                var row=card.Box("row nav");
                row.Act("Edit",()=>{WorkshopScenes.Open(entry);manage=false;RefreshRail();},"primary");
                row.Act("Copy",()=>Create(entry));
                row.Act("Up",()=>Move(index,index-1)).SetEnabled(index>0);
                row.Act("Down",()=>Move(index,index+1)).SetEnabled(index+1<campaign.levels.Count);
                row.Act("Delete",()=>{Delete(entry);RefreshRail();},"danger").SetEnabled(campaign.levels.Count>1);
            }
        }

        static bool Save(SiegeBoard b)
        {
            Sync();
            return EditorSceneManager.SaveScene(b.gameObject.scene);
        }

        bool Test(SiegeBoard board,Entry entry,bool play)
        {
            var errors=Bake(board);
            if(entry.prerequisite!=0 && (entry.prerequisite==entry.id || Campaign.Find(entry.prerequisite)==null))
                errors.Add("Invalid prerequisite ID.");
            if(errors.Count>0)
            {
                status=string.Join("\n",errors.Take(5));
                return false;
            }
            status="Grid and routes validated. Navigation baked.";
            if(!Save(board)){status="Could not save the scene.";return false;}
            if(play)
            {
                painting=false;
                EditorApplication.EnterPlaymode();
            }
            return true;
        }

        void Move(int from,int to)
        {
            var list=Campaign.levels;
            (list[from],list[to])=(list[to],list[from]);
            Sync();
            RefreshRail();
        }

        void EditEntry(Entry entry,bool gates)
        {
            var so=new SerializedObject(Campaign);
            var item=so.FindProperty("levels").GetArrayElementAtIndex(Campaign.levels.IndexOf(entry));
            foreach(string name in gates ? new[]{"requirePrevious","prerequisite","requiredEvent","rewardEvent"} :
                new[]{"title","description"})
                EditorGUILayout.PropertyField(item.FindPropertyRelative(name));
            if(so.ApplyModifiedProperties())AssetDatabase.SaveAssetIfDirty(Campaign);
            if(gates)
            {
                EditorGUILayout.HelpBox("Previous means previous published level. Use 0 for no extra prerequisite. Event keys match monster unlock events.",MessageType.None);
                foreach(var m in SiegeRules.Shared.roster.Concat(SiegeRules.Shared.specials))
                    if(m && (m.unlockAfterLevel==entry.id || (!string.IsNullOrEmpty(entry.rewardEvent) && entry.rewardEvent==m.unlockEvent)))
                        GUILayout.Label("Rewards   "+m.Name);
                foreach (var card in SiegeRules.Shared.roster.Concat(SiegeRules.Shared.specials))
                {
                    if (!card) continue;
                    bool assigned=card.unlockAfterLevel==entry.id;
                    var label=card.Name+(card.unlockAfterLevel>0 ? "   (level "+card.unlockAfterLevel+")" : "   (no level gate)");
                    if (EditorGUILayout.ToggleLeft(label,assigned)==assigned) continue;
                    Undo.RecordObject(card,"Change campaign reward");
                    card.unlockAfterLevel=assigned ? 0 : entry.id;
                    EditorUtility.SetDirty(card);
                    AssetDatabase.SaveAssetIfDirty(card);
                }
                EditorGUILayout.HelpBox("Checking a card changes its global unlock level. Unchecked cards without an event unlock are starters.",MessageType.None);
                if(GUILayout.Button("Edit card unlocks"))MonsterLibrary.Open();
            }
        }

        void GridSettings(SiegeBoard b)
        {
            int x=Mathf.Clamp(EditorGUILayout.DelayedIntField("Columns",b.columns),3,128);
            int y=Mathf.Clamp(EditorGUILayout.DelayedIntField("Rows",b.rows),3,128);
            float w=Mathf.Clamp(EditorGUILayout.DelayedFloatField("Cell size",b.cellSize),2,16);
            float h=Mathf.Clamp(EditorGUILayout.DelayedFloatField("Elevation step",b.rise),.5f,w*.8f);
            if(b.columns==x && b.rows==y && b.cellSize==w && b.rise==h)return;
            if(b.cells.Any(c=>c.at.x>=x || c.at.y>=y)){status="Erase occupied cells outside the smaller grid first.";return;}
            Undo.RecordObject(b,"Resize board");
            b.columns=x;b.rows=y;b.cellSize=w;b.rise=h;
            b.cameraStart=Vector2.Min(b.cameraStart,new Vector2(x-1,y-1));
            EditorSceneManager.MarkSceneDirty(b.gameObject.scene);
            WorkshopPreview.Refresh();
            status=null;
        }
        void DrawCamera(SiegeBoard b)
        {
            EditorGUI.BeginChangeCheck();
            var p=EditorGUILayout.Vector2Field("Start cell",b.cameraStart);
            var z=EditorGUILayout.Slider("Zoom distance",b.zoom,.5f,3);
            var a=EditorGUILayout.Slider("Yaw",b.yaw,-180,180);
            var auto=EditorGUILayout.Toggle("Use grid bounds",b.limitToGrid);
            var rect=auto ? b.cameraLimits : EditorGUILayout.RectField("Bounds in cells",b.cameraLimits);
            if(!EditorGUI.EndChangeCheck())return;
            Undo.RecordObject(b,"Set camera");
            b.cameraStart=Vector2.Max(Vector2.zero,Vector2.Min(p,new Vector2(b.columns-1,b.rows-1)));
            b.zoom=z;b.yaw=a;b.limitToGrid=auto;
            rect.width=Mathf.Max(1,rect.width);rect.height=Mathf.Max(1,rect.height);
            b.cameraLimits=rect;
            EditorSceneManager.MarkSceneDirty(b.gameObject.scene);
        }
    }
}
