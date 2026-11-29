using System.Collections.Generic;
using RimWorld;
using Verse;

namespace HostileEntropyDump
{
    public class HediffCompProperties_BestHealerPsycast : HediffCompProperties
    {
        public string abilityDefName = "Psycast_PsychicHeal";
        public int usablePsylinkLevel = 2;

        public HediffCompProperties_BestHealerPsycast()
        {
            compClass = typeof(HediffComp_BestHealerPsycast);
        }
    }

    public class HediffComp_BestHealerPsycast : HediffComp
    {
        private int lastRecordedLevel = -1;

        public HediffCompProperties_BestHealerPsycast Props
        {
            get { return (HediffCompProperties_BestHealerPsycast)props; }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref lastRecordedLevel, "lastRecordedLevel", -1, false);
        }

        public override void CopyFrom(HediffComp other)
        {
            base.CopyFrom(other);
            HediffComp_BestHealerPsycast otherComp = other as HediffComp_BestHealerPsycast;
            if (otherComp != null)
            {
                lastRecordedLevel = otherComp.lastRecordedLevel;
            }
        }

        public override void CompPostPostAdd(DamageInfo? dinfo)
        {
            base.CompPostPostAdd(dinfo);
            Hediff_Level hl = parent as Hediff_Level;
            int curLevel = hl != null ? hl.level : 1;
            lastRecordedLevel = curLevel;
            if (Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
            {
                CheckAndGrant(curLevel);
            }
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            CheckLevelChange();
        }

        private void CheckLevelChange()
        {
            Hediff_Level hl = parent as Hediff_Level;
            if (hl == null)
            {
                return;
            }
            if (lastRecordedLevel < 0)
            {
                lastRecordedLevel = hl.level;
                return;
            }
            if (hl.level > lastRecordedLevel)
            {
                int newLevel = hl.level;
                lastRecordedLevel = newLevel;
                if (Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
                {
                    CheckAndGrant(newLevel);
                }
            }
            else if (hl.level < lastRecordedLevel)
            {
                lastRecordedLevel = hl.level;
            }
        }

        private void CheckAndGrant(int newPsylinkLevel)
        {
            Pawn pawn = Pawn;
            if (pawn == null || pawn.Dead || !pawn.IsColonist || pawn.abilities == null)
            {
                return;
            }

            string defName = Props != null && Props.abilityDefName != null ? Props.abilityDefName : "Psycast_PsychicHeal";
            AbilityDef abilityDef = DefDatabase<AbilityDef>.GetNamedSilentFail(defName);
            if (abilityDef == null)
            {
                return;
            }

            if (pawn.abilities.GetAbility(abilityDef, false) != null)
            {
                return;
            }

            if (!IsSettlementBestHealer(pawn, abilityDef))
            {
                return;
            }

            pawn.abilities.GainAbility(abilityDef);

            int reqLvl = Props != null ? Props.usablePsylinkLevel : 2;
            string msg;
            if (newPsylinkLevel >= reqLvl)
            {
                msg = pawn.LabelShortCap + " (лучший лекарь поселения) пробудил(а) пси-способность «" + abilityDef.label + "»!";
            }
            else
            {
                msg = pawn.LabelShortCap + " (лучший лекарь поселения) получил(а) пси-способность «" + abilityDef.label + "» (применение со " + reqLvl + "-го уровня пси-связи).";
            }
            Messages.Message(msg, pawn, MessageTypeDefOf.PositiveEvent, true);
        }

        private static bool IsSettlementBestHealer(Pawn candidate, AbilityDef healAbilityDef)
        {
            if (candidate.skills == null)
            {
                return false;
            }
            SkillRecord candMed = candidate.skills.GetSkill(SkillDefOf.Medicine);
            if (candMed == null || candMed.TotallyDisabled)
            {
                return false;
            }
            int candLevel = candMed.Level;

            List<Pawn> peers = null;
            Map map = candidate.MapHeld;
            if (map != null && map.IsPlayerHome && map.mapPawns != null)
            {
                peers = map.mapPawns.FreeColonists;
            }
            if (peers == null || peers.Count == 0)
            {
                peers = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists;
            }
            if (peers == null)
            {
                return true;
            }

            for (int i = 0; i < peers.Count; i++)
            {
                Pawn other = peers[i];
                if (other == null || other == candidate || other.Dead || other.skills == null)
                {
                    continue;
                }
                SkillRecord otherMed = other.skills.GetSkill(SkillDefOf.Medicine);
                if (otherMed == null || otherMed.TotallyDisabled)
                {
                    continue;
                }
                if (otherMed.Level > candLevel)
                {
                    return false;
                }
                if (otherMed.Level == candLevel && other.abilities != null && other.abilities.GetAbility(healAbilityDef, false) != null)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
