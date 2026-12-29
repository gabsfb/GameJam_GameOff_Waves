using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Invasion.Authoring
{
    internal static class StudioUI
    {
        internal static void Theme(VisualElement root)
        {
            root.AddToClassList("studio");
            var sheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Editor/InvasionStudio.uss");
            if (sheet && !root.styleSheets.Contains(sheet)) root.styleSheets.Add(sheet);
        }

        internal static T Put<T>(this VisualElement parent,T child,string classes="") where T:VisualElement
        {
            foreach(var token in classes.Split(' '))
                if(token.Length>0)child.AddToClassList(token);
            parent.Add(child);
            return child;
        }
        internal static VisualElement Box(this VisualElement parent,string classes) =>
            parent.Put(new VisualElement(),classes);
        internal static Label Caption(this VisualElement parent,string value,string classes="") =>
            parent.Put(new Label(value),classes);
        internal static Button Act(this VisualElement parent,string title,Action action,string classes="") =>
            parent.Put(new Button(action){text=title},classes);
        internal static void Visible(this VisualElement target,bool visible) =>
            target.style.display=visible ? DisplayStyle.Flex : DisplayStyle.None;

        internal static void Brand(VisualElement parent,string title)
        {
            var head=parent.Box("row heading");
            var mark=head.Box("mark");
            mark.Box("mark-core");
            var labels=head.Box("grow");
            labels.Caption("INVASION   /   STUDIO","kicker");
            labels.Caption(title,"title");
        }

        internal static void Fit(EditorWindow window,float width,float height)
        {
            if(window.docked)return;
            var host=EditorGUIUtility.GetMainWindowPosition();
            Vector2 size=new(Mathf.Min(width,host.width*.91f),Mathf.Min(height,host.height*.88f));
            if(size.x>0 && size.y>0)window.position=new Rect(host.center-size*.5f,size);
        }

        internal static string DisplayName(GameObject prefab)
        {
            if(!prefab)return "Missing prefab";
            return prefab.name switch {
                "Cystal_Secondary"=>"Soldier crystal",
                "CrystalMain"=>"Main crystal",
                "HiveMind"=>"HiveMind",
                _=>ObjectNames.NicifyVariableName(prefab.name)
            };
        }
    }
}
