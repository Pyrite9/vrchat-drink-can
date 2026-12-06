// Pyrite9 Drink Can — last build per avatar (inspector section 'Last build'), on the Kit's KitBuildRecord (0.2.0~).
//   The build plugin writes Library/Pyrite9DrinkCan/last_builds.json keyed by avatar name — the same file as before the Kit
//   (KitBuildRecord.Dir = "Library/Pyrite9" + Id). Library is per project and outside git, so nothing is left in the user's
//   assets. A failed read counts as 'no record'.
//   The entry keeps its own 'fitted' (records written before the Kit have only that): Put copies it to the Kit's 'built'.
#if UNITY_EDITOR
using System.Collections.Generic;
using Pyrite9.DrinkCan.Kit;

namespace Pyrite9.DrinkCan
{
    public static class DcBuildRecord
    {
        public static string Dir => KitBuildRecord.Dir;
        public static string FilePath => KitBuildRecord.FilePath;

        [System.Serializable]
        public class Entry : KitBuildEntry
        {
            public bool fitted;          // the can was built (humanoid avatar found)
            public float canScale;
            public float bodyScale;      // grip offsets are in metres x this (the preview moves the can by it)
            public float handLengthR, handLengthL;   // m
            public int hand;             // DrinkCanHand (spawn hand)
            public int sips;
            public List<string> warnKeys = new List<string>();   // the same as DcWarn keys (shown in the menu language); empty in older records
            // menu install place (0.2.0): where the build put the 'Drink Can' submenu (KitMenuBuild.Place: "" = the root,
            // "menu 'X'", "MA Menu Item 'X'") and where it really is in the built Expression Menu (KitMenuBuild.CheckMenu: the
            // path of control names down to the submenu, "" = not found). menuChecked = false: no check ran (not built, or a
            // record from before 0.2.0)
            public string menuTarget = "";
            public string menuPath = "";
            public bool menuChecked;
        }

        public static string CleanName(string n) => KitBuildRecord.CleanName(n);

        public static Entry Get(string avatar) => KitBuildRecord<Entry>.Get(avatar);

        public static long Stamp() => KitBuildRecord.Stamp();

        public static void Put(Entry e)
        {
            e.built = e.fitted;
            KitBuildRecord<Entry>.Put(e);
        }
    }
}
#endif
