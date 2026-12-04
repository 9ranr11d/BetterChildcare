using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace BetterChildcare
{
    public class BCSettings : ModSettings
    {
        // 바닐라 Need_Play.ThresholdLow = 0.15
        public float playThreshold = 0.7f;

        public override void ExposeData()
        {
            Scribe_Values.Look(ref playThreshold, "playThreshold", 0.7f);
        }
    }

    public class BetterChildcareMod : Mod
    {
        public static BCSettings Settings;

        public BetterChildcareMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<BCSettings>();
            new Harmony("9ranr11d.BetterChildcare").PatchAll(System.Reflection.Assembly.GetExecutingAssembly());
        }

        public override string SettingsCategory() => "Better Childcare";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var ls = new Listing_Standard();
            ls.Begin(inRect);
            ls.Label("BC_PlayThreshold".Translate(Settings.playThreshold.ToStringPercent()), tooltip: "BC_PlayThresholdTip".Translate());
            Settings.playThreshold = Mathf.Round(ls.Slider(Settings.playThreshold, 0.15f, 0.95f) * 20f) / 20f;
            ls.End();
        }
    }

    // 바닐라: 강제가 아니면 아기가 깨어 있고 놀이가 IsLow(<=15%)일 때만 일감. 기준만 설정값으로 바꾸고 나머지는 원본 그대로.
    [HarmonyPatch(typeof(WorkGiver_PlayWithBaby), nameof(WorkGiver_PlayWithBaby.HasJobOnThing))]
    public static class Patch_PlayWithBaby_HasJobOnThing
    {
        public static bool Prefix(Pawn pawn, Thing t, bool forced, ref bool __result)
        {
            if (forced) return true;
            if (!(t is Pawn baby) || !baby.DevelopmentalStage.Baby() || baby.needs?.play == null) return true;
            if (!baby.Awake()) { __result = false; return false; }
            if (baby.needs.play.CurLevelPercentage >= Mathf.Max(BetterChildcareMod.Settings.playThreshold, 0.15f)) { __result = false; return false; }
            foreach (BabyPlayDef item in DefDatabase<BabyPlayDef>.AllDefs.InRandomOrder())
            {
                if (item.Worker.CanDo(pawn, baby)) { __result = true; return false; }
            }
            __result = false;
            return false;
        }
    }
}
