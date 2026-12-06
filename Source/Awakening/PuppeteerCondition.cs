using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace HostileEntropyDump.Awakening
{
    // A temporary psychic condition, not a race/mutant transformation. Effective
    // need getters are overridden, never refill the underlying stored levels.
    public static class PuppeteerCondition
    {
        private static readonly HashSet<string> SuppressedNeeds = new HashSet<string>
        { "Food", "Rest", "Joy", "Comfort", "Beauty", "Outdoors", "Indoors", "Mood" };
        public static bool Applies(Pawn p) => p != null && HealerPathUtility.IsControlled(p);
        public static bool Suppresses(Need need, Pawn pawn) => Applies(pawn) && need?.def != null && SuppressedNeeds.Contains(need.def.defName);
    }

    [HarmonyPatch]
    public static class PuppetNeedLevelPatch
    {
        public static IEnumerable<MethodBase> TargetMethods() => typeof(Need).Assembly.GetTypes()
            .Where(t => typeof(Need).IsAssignableFrom(t))
            .Select(t => t.GetProperty("CurLevel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)?.GetGetMethod())
            .Where(m => m != null && !m.IsAbstract).Cast<MethodBase>();
        public static bool Prefix(Need __instance, Pawn ___pawn, ref float __result)
        {
            if (!PuppeteerCondition.Suppresses(__instance, ___pawn)) return true;
            __result = __instance.MaxLevel;
            return false;
        }
    }

    [HarmonyPatch(typeof(Need), "get_IsFrozen")]
    public static class PuppetNeedFrozenPatch
    {
        public static void Postfix(Need __instance, Pawn ___pawn, ref bool __result)
        {
            if (PuppeteerCondition.Suppresses(__instance, ___pawn)) __result = true;
        }
    }

    [HarmonyPatch(typeof(MentalStateHandler), nameof(MentalStateHandler.TryStartMentalState))]
    public static class PuppetMentalStatePatch
    {
        public static bool Prefix(Pawn ___pawn, ref bool __result)
        {
            if (!PuppeteerCondition.Applies(___pawn)) return true;
            __result = false;
            return false;
        }
    }
}
