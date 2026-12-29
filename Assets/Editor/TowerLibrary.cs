using UnityEditor;

namespace Invasion.Authoring
{
    public sealed class TowerLibrary : SiegeCatalogWindow
    {
        protected override bool Towers => true;
        [MenuItem("Tools/Invasion/Towers")]
        public static void Open() => Launch<TowerLibrary>("Towers");
    }
}
