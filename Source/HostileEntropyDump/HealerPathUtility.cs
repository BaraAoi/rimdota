using RimWorld;
using Verse;

namespace HostileEntropyDump
{
    // Native class-ownership rules: they must work even without Harmony and
    // cannot depend on patching small methods which the runtime may inline.
    public static class HealerPathUtility
    {
        public const string Marker = "HED_HealerPath";
        public static bool HasBerserkerBody(Pawn p) => HasHediff(p, "HED_BerserkerBody");
        public static bool IsChosen(Pawn p) => HasHediff(p, Marker);
        private static bool HasHediff(Pawn p, string name)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(name);
            return def != null && p?.health?.hediffSet?.HasHediff(def) == true;
        }
        private static bool HasSpell(Pawn p, string name)
        {
            AbilityDef def = DefDatabase<AbilityDef>.GetNamedSilentFail(name);
            return def != null && p?.abilities?.GetAbility(def) != null;
        }
        public static bool HasHealerSpells(Pawn p) => HasSpell(p, "Psycast_PsychicHeal") ||
            HasSpell(p, "Psycast_VitalityPulse") || HasSpell(p, "Psycast_UltraPsychicHeal");
        public static bool HasWarriorSpells(Pawn p) => HasSpell(p, "Psycast_PsiLance") ||
            HasSpell(p, "Psycast_ChainLightning") || HasSpell(p, "Psycast_PsychicWave") || HasSpell(p, "Psycast_PsiStorm");
        public static void AddDesignation(Pawn p)
        {
            if (p?.health == null || IsChosen(p)) return;
            p.health.AddHediff(HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed(Marker), p));
        }
        public static void RemoveDesignation(Pawn p)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamedSilentFail(Marker);
            Hediff h = def == null ? null : p?.health?.hediffSet?.GetFirstHediffOfDef(def);
            if (h != null) p.health.RemoveHediff(h);
        }
    }
}
