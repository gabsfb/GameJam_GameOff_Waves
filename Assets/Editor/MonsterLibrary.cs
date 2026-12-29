using UnityEditor;

namespace Invasion.Authoring
{
    public sealed class MonsterLibrary : SiegeCatalogWindow
    {
        protected override bool Towers => false;
        [MenuItem("Tools/Invasion/Monsters")]
        public static void Open() => Launch<MonsterLibrary>("Monsters");
    }
}
