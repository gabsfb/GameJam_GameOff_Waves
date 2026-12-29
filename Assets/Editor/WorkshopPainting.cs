using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Invasion.Authoring
{
    public sealed partial class LevelWorkshop
    {
        Vector2Int last;
        bool stroke;
        int undoGroup;
        static readonly Brush[] modes={Brush.Inspect,Brush.Ground,Brush.Platform,Brush.Path,Brush.Bridge,Brush.Ramp,Brush.Stairs,Brush.Erase,Brush.Camera};
        void Choose(Brush next)
        {
            brush.mode=next;
            painting=true;
            rootVisualElement.Q("unity-scene-view-camera-rect")?.Focus();
            status=null;
            SceneView.RepaintAll();
        }

        void BrushPanel(VisualElement body,SiegeBoard b)
        {
            var actions=body.Box("row nav");
            var toggle=actions.Act("",()=>{painting=!painting;Repaint();},"grow");
            var grid=actions.Act("Grid",()=>{gridVisible=!gridVisible;Repaint();});
            actions.Act("Top",()=>FrameBoard());
            actions.Act("Iso",()=>FrameBoard(true));
            var style=body.Put(new EnumField("Tile set",brush.habitat));
            Action refreshIcons=null;
            style.RegisterValueChangedCallback(e=>{
                brush.habitat=(SiegeBoard.Habitat)e.newValue;
                refreshIcons?.Invoke();
            });
            style.tooltip="Choose the look of newly painted tiles. Ground stacks at different elevations. Erase affects only the selected height.";
            var tools=body.Box("toolgrid");
            foreach(var mode in modes)
            {
                var tile=tools.Act("",()=>Choose(mode),"tile");
                if(mode is Brush.Inspect or Brush.Camera or Brush.Erase)
                {
                    var icon=tile.Box("tile-icon");
                    icon.generateVisualContent+=ctx=>DrawSymbol(ctx.painter2D,mode);
                }
                else
                {
                    var image=tile.Put(new Image{scaleMode=ScaleMode.ScaleToFit},"terrain-icon");
                    refreshIcons+=()=>image.image=portraits.GetTile(b,brush.habitat,(SiegeBoard.Tile)mode);
                }
                tile.Caption(mode.ToString(),"tile-label");
                updateRail+=()=>tile.EnableInClassList("active",painting && brush.mode==mode);
            }
            refreshIcons?.Invoke();
            var terrain=body.Box("card");
            var elevation=terrain.Put(new SliderInt("Elevation   Q / E",0,12){showInputField=true});
            elevation.RegisterValueChangedCallback(e=>{brush.height=e.newValue;Repaint();});
            var turns=terrain.Box("row nav");
            foreach(var label in new[]{"North","East","South","West"})
            {
                int i=turns.childCount;
                var turn=turns.Act(label,()=>{brush.turn=i;Repaint();},"grow");
                updateRail+=()=>turn.EnableInClassList("active",brush.turn==i);
            }
            body.Caption("STRUCTURES   /   AUTO PLATFORM","kicker");
            var structures=body.Box("toolgrid");
            foreach(var prefab in palette)
            {
                if(!prefab)continue;
                var tower=prefab.GetComponent<DefenseTower>();
                var footprint=tower?tower.footprint:Vector2Int.one;
                var tile=structures.Act("",()=>{brush.structure=prefab;Choose(Brush.Structure);},"tile structure");
                tile.Put(new Image{image=portraits.Get(prefab)},"tile-icon");
                tile.Caption(StudioUI.DisplayName(prefab),"tile-label");
                tile.Caption($"{footprint.x} × {footprint.y}","hint");
                updateRail+=()=>tile.EnableInClassList("active",painting && brush.mode==Brush.Structure && brush.structure==prefab);
            }
            body.Caption("Deployment ownership","section rule");
            var ownerArea=body.Box("");
            int count=-1;
            var cellInfo=body.Caption("","readout");
            var inspect=body.Act("Inspect shared prefab",()=>Selection.activeObject=b.SiteAt(focus)?.prefab);
            body.Caption("P   Paint    /    Esc   Navigate    /    A D   Rotate    /    X   Erase","hint wrap");
            updateRail+=()=>{
                if(!b)return;
                if(count!=b.sites.Count)
                {
                    count=b.sites.Count;
                    Owners(ownerArea,b);
                }
                elevation.SetValueWithoutNotify(brush.height);
                toggle.text=painting?"Painting   [P]":"Paint   [P]";
                toggle.EnableInClassList("active",painting);
                grid.EnableInClassList("active",gridVisible);
                var cell=b.AtHeight(focus,brush.height);
                cellInfo.text=cell==null?$"{b.columns} × {b.rows}    /    {b.cellSize} units per cell":
                    $"{focus}   {cell.habitat} {cell.kind}   H{cell.height}   "+(cell.manual?"Owner "+cell.owner:"Auto");
                inspect.Visible(b.SiteAt(focus)?.prefab);
            };
        }

        void Owners(VisualElement parent,SiegeBoard b)
        {
            parent.Clear();
            var towers=b.sites.Where(s=>s.Tower && !s.Tower.IsMain).ToArray();
            if(towers.Length==0)
            {
                parent.Caption("Place a secondary tower to assign routes.","hint");
                return;
            }
            int at=Mathf.Max(0,Array.FindIndex(towers,s=>s.at==brush.owner));
            var labels=towers.Select(t=>StudioUI.DisplayName(t.prefab)+" "+t.at).ToList();
            var field=parent.Put(new DropdownField(labels,at));
            brush.owner=towers[at].at;
            field.RegisterValueChangedCallback(_=>{brush.owner=towers[field.index].at;Repaint();});
            var row=parent.Box("row");
            row.Act("Assign route",()=>Choose(Brush.Assign),"grow");
            row.Act("Restore automatic",()=>Choose(Brush.Automatic),"grow");
        }

        static void DrawSymbol(Painter2D pen,Brush mode)
        {
            void Shape(Color color,params Vector2[] points)
            {
                pen.fillColor=color;
                pen.BeginPath();
                pen.MoveTo(points[0]);
                for(int i=1;i<points.Length;i++)pen.LineTo(points[i]);
                pen.ClosePath();
                pen.Fill();
            }
            Color mint=new Color32(103,231,190,255), blue=new Color32(113,186,255,255);
            switch(mode)
            {
                case Brush.Inspect:
                    pen.lineWidth=3;pen.strokeColor=mint;pen.BeginPath();
                    pen.Arc(new(22,13),9,0,360);pen.Stroke();
                    Shape(mint,new(27,21),new(30,18),new(41,29),new(38,32));break;
                case Brush.Camera:
                    Shape(blue,new(7,7),new(32,7),new(32,26),new(7,26));
                    Shape(mint,new(34,14),new(45,7),new(45,26),new(34,20));break;
                case Brush.Erase:
                    Shape(new Color32(255,130,146,255),new(8,20),new(25,3),new(42,16),new(29,29),new(18,29));
                    Shape(Color.white,new(8,20),new(14,14),new(29,29),new(18,29));break;
            }
        }

        bool CanPaint => editable && !EditorApplication.isPlayingOrWillChangePlaymode &&
            UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage()==null;

        void Shortcut(KeyDownEvent e)
        {
            if(!CanPaint || focusedWindow!=this || stroke || e.altKey || e.ctrlKey || e.commandKey ||
                EditorGUIUtility.editingTextField)return;
            for(var t=e.target as VisualElement;t!=null;t=t.parent)
                if(t is TextField or IntegerField or FloatField || t.ClassListContains("unity-text-input"))return;
            if(e.keyCode==KeyCode.P)painting=!painting;
            else if(!painting)return;
            else switch(e.keyCode)
            {
                case KeyCode.Escape: painting=false;break;
                case KeyCode.Q:brush.height=Mathf.Max(0,brush.height-1);break;
                case KeyCode.E:brush.height=Mathf.Min(12,brush.height+1);break;
                case KeyCode.A:brush.turn=(brush.turn+3)%4;break;
                case KeyCode.D:brush.turn=(brush.turn+1)%4;break;
                case KeyCode.X:Choose(Brush.Erase);break;
                default:return;
            }
            e.StopImmediatePropagation();
            Repaint();
        }

        void Paint(SceneView view)
        {
            if(view!=this || !CanPaint)return;
            var b=editable;
            var e=Event.current;
            if(e.type==EventType.Repaint)
            {
                if(gridVisible)DrawGrid(b);
                if(b.SiteAt(focus) is SiegeBoard.Site s) Radii(b,s);
                Handles.color=Color.white;
                Handles.Label(b.World(b.cameraStart,1),"Camera");
            }
            if(!painting || (e.alt && !stroke)) return;
            int control=GUIUtility.GetControlID(FocusType.Passive);
            if(e.type==EventType.Layout)HandleUtility.AddDefaultControl(control);
            if(e.rawType==EventType.MouseUp && stroke)
            {
                GUIUtility.hotControl=0;
                stroke=false;
                Undo.CollapseUndoOperations(undoGroup);
                e.Use();return;
            }
            var ray=HandleUtility.GUIPointToWorldRay(e.mousePosition);
            if(!new Plane(Vector3.up,-brush.height*b.rise).Raycast(ray,out var t))return;
            Vector2Int p=b.Index(ray.GetPoint(t));
            if(!b.Inside(p))return;
            string reason=brush.Reason(b,p);
            if(e.type==EventType.MouseMove || e.type==EventType.MouseDrag)view.Repaint();
            if(e.type==EventType.Repaint)
            {
                var site=brush.Candidate(p);
                var size=brush.mode==Brush.Structure?site.Size:Vector2Int.one;
                var center=brush.mode==Brush.Structure?site.Area.center-Vector2.one*.5f:(Vector2)p;
                var pos=b.World(center,brush.height)+Vector3.up*.16f;
                var color=reason!=null || brush.mode==Brush.Erase ? Color.red : Color.cyan;
                RectPreview(pos,size,b.cellSize,color);
                Handles.Label(pos,(reason??brush.mode.ToString())+" "+p);
                if(brush.mode==Brush.Ramp || brush.mode==Brush.Stairs)
                    Handles.ArrowHandleCap(0,pos,Quaternion.Euler(0,brush.turn*90,0),b.cellSize*.48f,EventType.Repaint);
            }
            if(e.button!=0)return;
            if(e.type==EventType.MouseDown && HandleUtility.nearestControl==control)
            {
                GUIUtility.hotControl=control;
                Undo.IncrementCurrentGroup();
                undoGroup=Undo.GetCurrentGroup();
                stroke=true;last=p;
            }
            else if(!(e.type==EventType.MouseDrag && stroke && last!=p)) return;
            focus=p;
            bool changed=false;
            // Interpolate skipped cursor cells with cardinal steps so fast strokes stay connected.
            if(brush.mode!=Brush.Inspect)
            {
                var q=last;
                while(q!=p && brush.mode!=Brush.Structure && brush.mode!=Brush.Camera)
                {
                    if(Mathf.Abs(q.x-p.x)>=Mathf.Abs(q.y-p.y))q.x+=Math.Sign(p.x-q.x);
                    else q.y+=Math.Sign(p.y-q.y);
                    if(q!=p)changed|=brush.Apply(b,q);
                }
                changed|=brush.Apply(b,p);
            }
            last=p;
            status=reason;
            if(changed)WorkshopPreview.Refresh();
            Repaint(); e.Use();
        }

        static void RectPreview(Vector3 p,Vector2 size,float w,Color tint)
        {
            var x=Vector3.right*w*size.x*.5f;
            var y=Vector3.forward*w*size.y*.5f;
            Handles.DrawSolidRectangleWithOutline(new[]{p-x-y,p-x+y,p+x+y,p+x-y},new Color(tint.r,tint.g,tint.b,.22f),tint);
        }
        void DrawGrid(SiegeBoard b)
        {
            Handles.color=new Color(.64f,.88f,1,.38f);
            var origin=new Vector3(-.5f*b.cellSize,brush.height*b.rise+.1f,-.5f*b.cellSize);
            for(int i=0;i<=b.columns;i++)
            {
                var p=origin+Vector3.right*i*b.cellSize;
                Handles.DrawLine(p,p+Vector3.forward*b.rows*b.cellSize);
            }
            for(int i=0;i<=b.rows;i++)
            {
                var p=origin+Vector3.forward*i*b.cellSize;
                Handles.DrawLine(p,p+Vector3.right*b.columns*b.cellSize);
            }
            foreach(var c in b.cells)
                if(c.manual)
                {
                    var pos=b.World(c.at,c.height)+Vector3.up*.2f;
                    RectPreview(pos,Vector2.one,b.cellSize,c.owner==brush.owner?Color.magenta:Color.yellow);
                    Handles.Label(pos,c.owner.ToString());
                }
        }
        static void Radii(SiegeBoard b,SiegeBoard.Site site)
        {
            var pos=b.Center(site)+Vector3.up*.1f;
            var tower=site.Tower;
            Handles.color=Color.green;
            if(!tower || !tower.IsMain)Handles.DrawWireDisc(pos,Vector3.up,tower?SiegeRules.Shared.towerRadius:SiegeRules.Shared.hiveRadius);
            if(!tower)return;
            Handles.color=Color.yellow;
            Handles.DrawWireDisc(pos,Vector3.up,tower.guardRadius);
            Handles.color=Color.red;
            if(tower.weapon!=DefenseTower.Weapon.None)Handles.DrawWireDisc(pos,Vector3.up,tower.attackRadius);
        }
    }
}
