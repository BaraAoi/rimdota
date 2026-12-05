using RimWorld;
using Verse;

namespace HostileEntropyDump
{
    // Native class-ownership rules: they must work even without Harmony and
    // cannot depend on patching small methods which the runtime may inline.
    public static class HealerPathUtility
    {
        public const string Marker = "HED_HealerPath";
        public static bool HasPuppeteerPath(Pawn p) => HasHediff(p, "HED_PuppeteerPath");
        public static bool IsControlled(Pawn p) => HasHediff(p, "HED_MindControlled");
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
        // Zero combat skills are not a viable warrior qualification. A zero
        // skill is different from a disabled work type, so test both explicitly.
        public static bool HasCombatSkill(Pawn p)
        {
            if (p?.skills == null || p.WorkTagIsDisabled(WorkTags.Violent)) return false;
            SkillRecord shooting = p.skills.GetSkill(SkillDefOf.Shooting);
            SkillRecord melee = p.skills.GetSkill(SkillDefOf.Melee);
            return (shooting != null && !shooting.TotallyDisabled && shooting.Level > 0) ||
                (melee != null && !melee.TotallyDisabled && melee.Level > 0);
        }
        public static void RemoveWarriorSpells(Pawn p)
        {
            foreach (string name in new[] { "Psycast_PsiLance", "Psycast_ChainLightning", "Psycast_PsychicWave", "Psycast_PsiStorm" })
            {
                AbilityDef def = DefDatabase<AbilityDef>.GetNamedSilentFail(name);
                if (def != null) p?.abilities?.RemoveAbility(def);
            }
        }
        public static void BeginHealerChoice(Pawn p)
        {
            // Commit ownership and clean up the wrong class BEFORE psylink
            // creation/level-up can synchronously call the allocator again.
            AddDesignation(p);
            RemoveWarriorSpells(p);
        }
        public static void RestoreRecordedHealer(Pawn p)
        {
            // hedTreeHealer is recorded in the old Awakening save component.
            // Honor that recorded healer before base FinalizeInit can strip
            // spells. Do not infer an explicit choice from just being first.
            if (HediffComp_BestHealerPsycast.IsTrueFreeColonist(p) &&
                (IsChosen(p) || HasHealerSpells(p))) BeginHealerChoice(p);
        }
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
