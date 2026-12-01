using System.Collections.Generic;
using RimWorld;
using Verse;

namespace HostileEntropyDump
{
    public class HediffCompProperties_BestHealerPsycast : HediffCompProperties
    {
        public string abilityDefName = "Psycast_PsychicHeal";
        public int usablePsylinkLevel = 2;
        public string level5AbilityDefName = "Psycast_VitalityPulse";
        public int level5PsylinkLevel = 5;
        public string ultraAbilityDefName = "Psycast_UltraPsychicHeal";
        public int ultraPsylinkLevel = 6;

        public HediffCompProperties_BestHealerPsycast()
        {
            compClass = typeof(HediffComp_BestHealerPsycast);
        }
    }

    public class HediffComp_BestHealerPsycast : HediffComp
    {
        private int lastRecordedLevel = -1;
        private int tickCounter = 0;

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
                EvaluateHealerAbilities(curLevel, true);
            }
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            Hediff_Level hl = parent as Hediff_Level;
            if (hl == null)
            {
                return;
            }

            if (lastRecordedLevel < 0)
            {
                lastRecordedLevel = hl.level;
                if (Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
                {
                    EvaluateHealerAbilities(hl.level, false);
                }
                return;
            }

            if (hl.level > lastRecordedLevel)
            {
                int newLevel = hl.level;
                lastRecordedLevel = newLevel;
                if (Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
                {
                    EvaluateHealerAbilities(newLevel, true);
                }
                return;
            }

            if (hl.level < lastRecordedLevel)
            {
                lastRecordedLevel = hl.level;
            }

            tickCounter++;
            if (tickCounter >= 60)
            {
                tickCounter = 0;
                if (Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
                {
                    EvaluateHealerAbilities(hl.level, false);
                }
            }
        }

        private void EvaluateHealerAbilities(int curPsylinkLevel, bool gainedLevelNow)
        {
            Pawn pawn = Pawn;
            if (pawn == null || pawn.Dead || !pawn.IsColonist || pawn.abilities == null)
            {
                return;
            }

            string healDefName = (Props != null && Props.abilityDefName != null) ? Props.abilityDefName : "Psycast_PsychicHeal";
            string lvl5DefName = (Props != null && Props.level5AbilityDefName != null) ? Props.level5AbilityDefName : "Psycast_VitalityPulse";
            string ultraDefName = (Props != null && Props.ultraAbilityDefName != null) ? Props.ultraAbilityDefName : "Psycast_UltraPsychicHeal";
            int healReqLvl = Props != null ? Props.usablePsylinkLevel : 2;
            int lvl5ReqLvl = Props != null ? Props.level5PsylinkLevel : 5;
            int ultraReqLvl = Props != null ? Props.ultraPsylinkLevel : 6;

            AbilityDef healDef = DefDatabase<AbilityDef>.GetNamedSilentFail(healDefName);
            if (healDef == null)
            {
                return;
            }
            AbilityDef lvl5Def = DefDatabase<AbilityDef>.GetNamedSilentFail(lvl5DefName);
            AbilityDef ultraDef = DefDatabase<AbilityDef>.GetNamedSilentFail(ultraDefName);

            List<Pawn> aliveColonists = GetAllAliveColonists(pawn);
            List<Pawn> holders = new List<Pawn>();
            for (int i = 0; i < aliveColonists.Count; i++)
            {
                Pawn col = aliveColonists[i];
                if (col != null && !col.Dead && col.abilities != null && HasAnyHealerAbility(col, healDef, lvl5Def, ultraDef))
                {
                    holders.Add(col);
                }
            }

            // 1. Строгий лимит: вся лечебная ветка (2, 5 и 6 ур.) может быть ТОЛЬКО у 1 живого поселенца в колонии
            if (holders.Count > 1)
            {
                Pawn winner = PickCanonicalHolder(holders, lvl5Def, ultraDef);
                if (pawn != winner)
                {
                    RemoveHealerAbilities(pawn, healDef, lvl5Def, ultraDef);
                    return;
                }
            }
            else if (holders.Count == 1 && holders[0] != pawn)
            {
                return;
            }

            // 2. Если поселенец УЖЕ владеет базовым «Пси-исцелением» — выдаём 100% на 5-м уровне и 100% на 6-м уровне
            if (HasAnyHealerAbility(pawn, healDef, lvl5Def, ultraDef))
            {
                if (pawn.abilities.GetAbility(healDef, false) == null)
                {
                    pawn.abilities.GainAbility(healDef);
                }
                GrantHigherTierIfEligible(pawn, curPsylinkLevel, lvl5Def, lvl5ReqLvl);
                GrantHigherTierIfEligible(pawn, curPsylinkLevel, ultraDef, ultraReqLvl);
                return;
            }

            // 3. Ни у одного живого поселенца сейчас нет ветки исцеления (первое получение ИЛИ предыдущий целитель погиб)
            if (!gainedLevelNow && curPsylinkLevel < ultraReqLvl)
            {
                return;
            }

            if (!IsBestHealerAmong(pawn, aliveColonists, !gainedLevelNow))
            {
                return;
            }

            pawn.abilities.GainAbility(healDef);
            string msg;
            if (curPsylinkLevel >= healReqLvl)
            {
                msg = pawn.LabelShortCap + " (лучший лекарь поселения) пробудил(а) пси-способность «" + healDef.label + "»!";
            }
            else
            {
                msg = pawn.LabelShortCap + " (лучший лекарь поселения) получил(а) пси-способность «" + healDef.label + "» (применение со " + healReqLvl + "-го уровня пси-связи).";
            }
            Messages.Message(msg, pawn, MessageTypeDefOf.PositiveEvent, true);

            GrantHigherTierIfEligible(pawn, curPsylinkLevel, lvl5Def, lvl5ReqLvl);
            GrantHigherTierIfEligible(pawn, curPsylinkLevel, ultraDef, ultraReqLvl);
        }

        private static void GrantHigherTierIfEligible(Pawn pawn, int curPsylinkLevel, AbilityDef tierDef, int reqLevel)
        {
            if (tierDef == null || curPsylinkLevel < reqLevel)
            {
                return;
            }
            if (pawn.abilities.GetAbility(tierDef, false) == null)
            {
                pawn.abilities.GainAbility(tierDef);
                Messages.Message(
                    pawn.LabelShortCap + " достиг(ла) " + reqLevel + "-го уровня пси-связи и со 100% шансом пробудил(а) пси-способность «" + tierDef.label + "»!",
                    pawn,
                    MessageTypeDefOf.PositiveEvent,
                    true
                );
            }
        }

        private static bool HasAnyHealerAbility(Pawn pawn, AbilityDef healDef, AbilityDef lvl5Def, AbilityDef ultraDef)
        {
            if (pawn == null || pawn.abilities == null)
            {
                return false;
            }
            if (healDef != null && pawn.abilities.GetAbility(healDef, false) != null)
            {
                return true;
            }
            if (lvl5Def != null && pawn.abilities.GetAbility(lvl5Def, false) != null)
            {
                return true;
            }
            if (ultraDef != null && pawn.abilities.GetAbility(ultraDef, false) != null)
            {
                return true;
            }
            return false;
        }

        private static void RemoveHealerAbilities(Pawn pawn, AbilityDef healDef, AbilityDef lvl5Def, AbilityDef ultraDef)
        {
            if (pawn == null || pawn.abilities == null)
            {
                return;
            }
            if (healDef != null && pawn.abilities.GetAbility(healDef, false) != null)
            {
                pawn.abilities.RemoveAbility(healDef);
            }
            if (lvl5Def != null && pawn.abilities.GetAbility(lvl5Def, false) != null)
            {
                pawn.abilities.RemoveAbility(lvl5Def);
            }
            if (ultraDef != null && pawn.abilities.GetAbility(ultraDef, false) != null)
            {
                pawn.abilities.RemoveAbility(ultraDef);
            }
        }

        private static List<Pawn> GetAllAliveColonists(Pawn self)
        {
            List<Pawn> result = new List<Pawn>();
            List<Pawn> globalList = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists;
            if (globalList != null)
            {
                for (int i = 0; i < globalList.Count; i++)
                {
                    Pawn p = globalList[i];
                    if (p != null && !p.Dead && p.IsColonist && !result.Contains(p))
                    {
                        result.Add(p);
                    }
                }
            }
            Map map = self != null ? self.MapHeld : null;
            if (map != null && map.mapPawns != null && map.mapPawns.FreeColonists != null)
            {
                List<Pawn> mapCols = map.mapPawns.FreeColonists;
                for (int i = 0; i < mapCols.Count; i++)
                {
                    Pawn p = mapCols[i];
                    if (p != null && !p.Dead && p.IsColonist && !result.Contains(p))
                    {
                        result.Add(p);
                    }
                }
            }
            if (self != null && !self.Dead && self.IsColonist && !result.Contains(self))
            {
                result.Add(self);
            }
            return result;
        }

        private static Pawn PickCanonicalHolder(List<Pawn> holders, AbilityDef lvl5Def, AbilityDef ultraDef)
        {
            Pawn best = holders[0];
            for (int i = 1; i < holders.Count; i++)
            {
                Pawn cand = holders[i];
                if (IsBetterCanonicalHolder(cand, best, lvl5Def, ultraDef))
                {
                    best = cand;
                }
            }
            return best;
        }

        private static bool IsBetterCanonicalHolder(Pawn a, Pawn b, AbilityDef lvl5Def, AbilityDef ultraDef)
        {
            int aTier = GetUnlockedTierScore(a, lvl5Def, ultraDef);
            int bTier = GetUnlockedTierScore(b, lvl5Def, ultraDef);
            if (aTier != bTier)
            {
                return aTier > bTier;
            }
            int aMed = GetMedicineLevel(a);
            int bMed = GetMedicineLevel(b);
            if (aMed != bMed)
            {
                return aMed > bMed;
            }
            int aPsy = a.GetPsylinkLevel();
            int bPsy = b.GetPsylinkLevel();
            if (aPsy != bPsy)
            {
                return aPsy > bPsy;
            }
            return a.thingIDNumber < b.thingIDNumber;
        }

        private static int GetUnlockedTierScore(Pawn p, AbilityDef lvl5Def, AbilityDef ultraDef)
        {
            if (p == null || p.abilities == null)
            {
                return 0;
            }
            if (ultraDef != null && p.abilities.GetAbility(ultraDef, false) != null)
            {
                return 2;
            }
            if (lvl5Def != null && p.abilities.GetAbility(lvl5Def, false) != null)
            {
                return 1;
            }
            return 0;
        }

        private static int GetMedicineLevel(Pawn p)
        {
            if (p == null || p.skills == null)
            {
                return -1;
            }
            SkillRecord sk = p.skills.GetSkill(SkillDefOf.Medicine);
            if (sk == null || sk.TotallyDisabled)
            {
                return -1;
            }
            return sk.Level;
        }

        private static bool IsBestHealerAmong(Pawn candidate, List<Pawn> aliveColonists, bool strictTieBreak)
        {
            int candMed = GetMedicineLevel(candidate);
            if (candMed < 0)
            {
                return false;
            }
            for (int i = 0; i < aliveColonists.Count; i++)
            {
                Pawn other = aliveColonists[i];
                if (other == null || other == candidate || other.Dead)
                {
                    continue;
                }
                int otherMed = GetMedicineLevel(other);
                if (otherMed < 0)
                {
                    continue;
                }
                if (otherMed > candMed)
                {
                    return false;
                }
                if (strictTieBreak && otherMed == candMed && other.GetPsylinkLevel() >= 6 && other.thingIDNumber < candidate.thingIDNumber)
                {
                    return false;
                }
            }
            return true;
        }
    }
}
