using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Tile=SiegeBoard.Tile;
using Site=SiegeBoard.Site;
using Cell=SiegeBoard.Cell;

namespace Invasion.Authoring
{
    internal enum Brush { Inspect, Ground, Platform, Path, Bridge, Ramp, Stairs, Structure, Assign, Automatic, Erase, Camera }

    internal class GridBrush
    {
        internal Brush mode=Brush.Path;
        internal int height,turn;
        internal SiegeBoard.Habitat habitat=SiegeBoard.Habitat.Grotto;
        internal GameObject structure;
        internal Vector2Int owner;
        internal Site Candidate(Vector2Int p) => new Site{at=p,prefab=structure,turn=turn};
        internal string Reason(SiegeBoard board,Vector2Int p)
        {
            if(!board.Inside(p))return "Outside grid";
            var site=board.SiteAt(p);
            if(mode==Brush.Inspect || mode==Brush.Camera || mode==Brush.Erase) return null;
            var top=board.Get(p);
            if(mode==Brush.Ground && top!=null && height<top.height)return null;
            if(mode==Brush.Ground && top!=null && top.Walkable && height>top.height)
                return "Cannot cover a route or platform";
            if(mode!=Brush.Ground && mode!=Brush.Assign && mode!=Brush.Automatic &&
                top!=null && !top.Walkable && top.height>height)return "Erase higher ground first";
            if(site!=null)return "Occupied by a structure";
            if(mode==Brush.Assign || mode==Brush.Automatic)
            {
                if(board.Get(p)?.Route!=true)return "Choose a route cell";
                if(mode==Brush.Assign && !board.sites.Exists(s=>s.at==owner && s.Tower && !s.Tower.IsMain))
                    return "Choose a secondary tower";
            }
            if(mode!=Brush.Structure)return null;
            if(!structure)return "Select a structure";
            var next=Candidate(p);
            if(next.Tower && next.Tower.IsMain && board.sites.Exists(s=>s.Tower && s.Tower.IsMain))return "Remove the existing main crystal first";
            if(!next.Tower && board.Hive!=null)return "Remove the existing HiveMind first";
            foreach(var q in next.Area.allPositionsWithin)
            {
                if(!board.Inside(q))return "Footprint extends outside grid";
                if(board.Get(q) is Cell surface && !surface.Walkable && surface.height>height)return "Erase higher ground first";
                if(board.SiteAt(q)!=null)return "Footprint overlaps a structure";
            }
            return null;
        }
        internal bool Apply(SiegeBoard board,Vector2Int p)
        {
            if(mode==Brush.Inspect || Reason(board,p)!=null) return false;
            var c=board.Get(p);
            if(mode==Brush.Erase)
            {
                c=board.AtHeight(p,height);
                if(c==null)return false;
            }
            Undo.RecordObject(board,"Paint "+mode);
            switch(mode)
            {
                case Brush.Camera: board.cameraStart=p; break;
                case Brush.Assign:
                case Brush.Automatic:
                    c.manual=mode==Brush.Assign;
                    c.owner=c.manual ? owner : default;
                    break;
                case Brush.Structure:
                    var next=Candidate(p);
                    board.sites.Add(next);
                    foreach(var q in next.Area.allPositionsWithin) Paint(q,Tile.Platform);
                    if(next.Tower && !next.Tower.IsMain)owner=p;
                    break;
                case Brush.Erase:
                    var site=board.SiteAt(p);
                    if(site==null || c!=board.Get(p)) board.cells.Remove(c);
                    else
                    {
                        board.sites.Remove(site);
                        foreach(var cell in board.cells)
                            if(cell.manual && cell.owner==site.at)cell.manual=false;
                    }
                    break;
                default: Paint(p,(Tile)mode); break;
            }
            board.Reindex();
            EditorSceneManager.MarkSceneDirty(board.gameObject.scene);
            return true;

            void Paint(Vector2Int pos,Tile kind)
            {
                var cell=board.AtHeight(pos,height);
                var old=board.Get(pos);
                if(kind!=Tile.Ground && old!=null && old.Walkable && old!=cell)
                    board.cells.Remove(old);
                if(cell==null) {cell=new Cell{at=pos};board.cells.Add(cell);}
                cell.height=height;
                cell.kind=kind;
                cell.habitat=habitat;
                cell.turn=cell.Slope || kind==Tile.Bridge ? turn : 0;
                if(!cell.Route)cell.manual=false;
            }
        }
    }
}
