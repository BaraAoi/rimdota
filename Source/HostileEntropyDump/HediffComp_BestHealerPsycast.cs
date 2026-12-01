using System.Collections.Generic;
using RimWorld;
using Verse;

namespace HostileEntropyDump
{
    public class HediffCompProperties_BestHealerPsycast : HediffCompProperties
    {
        // Ветка Лекаря (3 способности: 2 -> 5 -> 6 ур.)
        public string abilityDefName = "Psycast_PsychicHeal";
        public int usablePsylinkLevel = 2;
        public string level5AbilityDefName = "Psycast_VitalityPulse";
        public int level5PsylinkLevel = 5;
        public string ultraAbilityDefName = "Psycast_UltraPsychicHeal";
        public int ultraPsylinkLevel = 6;

        // Ветка Бойца (4 способности: 2 -> 4 -> 5 -> 6 ур.)
        public string warriorBaseDefName = "Psycast_PsiLance";
        public int warriorBaseLevel = 2;
        public string warriorLvl4DefName = "Psycast_ChainLightning";
        public int warriorLvl4Level = 4;
        public string warriorLvl5DefName = "Psycast_PsychicWave";
        public int warriorLvl5Level = 5;
        public string warriorUltDefName = "Psycast_PsiStorm";
        public int warriorUltLevel = 6;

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
                EvaluateChampionBranches(curLevel, true);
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
                    EvaluateChampionBranches(hl.level, false);
                }
                return;
            }

            if (hl.level > lastRecordedLevel)
            {
                int newLevel = hl.level;
                lastRecordedLevel = newLevel;
                if (Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
                {
                    EvaluateChampionBranches(newLevel, true);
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
                    EvaluateChampionBranches(hl.level, false);
                }
            }
        }

        public static bool IsTrueFreeColonist(Pawn p)
        {
            return p != null && !p.Dead && p.IsColonist && p.IsFreeColonist && !p.IsSlave;
        }

        private void EvaluateChampionBranches(int curPsylinkLevel, bool gainedLevelNow)
        {
            Pawn pawn = Pawn;
            if (pawn == null || pawn.Dead || pawn.abilities == null)
            {
                return;
            }

            AbilityDef healBase = DefDatabase<AbilityDef>.GetNamedSilentFail(Props != null && Props.abilityDefName != null ? Props.abilityDefName : "Psycast_PsychicHeal");
            AbilityDef healLvl5 = DefDatabase<AbilityDef>.GetNamedSilentFail(Props != null && Props.level5AbilityDefName != null ? Props.level5AbilityDefName : "Psycast_VitalityPulse");
            AbilityDef healUlt = DefDatabase<AbilityDef>.GetNamedSilentFail(Props != null && Props.ultraAbilityDefName != null ? Props.ultraAbilityDefName : "Psycast_UltraPsychicHeal");

            AbilityDef warBase = DefDatabase<AbilityDef>.GetNamedSilentFail(Props != null && Props.warriorBaseDefName != null ? Props.warriorBaseDefName : "Psycast_PsiLance");
            AbilityDef warLvl4 = DefDatabase<AbilityDef>.GetNamedSilentFail(Props != null && Props.warriorLvl4DefName != null ? Props.warriorLvl4DefName : "Psycast_ChainLightning");
            AbilityDef warLvl5 = DefDatabase<AbilityDef>.GetNamedSilentFail(Props != null && Props.warriorLvl5DefName != null ? Props.warriorLvl5DefName : "Psycast_PsychicWave");
            AbilityDef warUlt = DefDatabase<AbilityDef>.GetNamedSilentFail(Props != null && Props.warriorUltDefName != null ? Props.warriorUltDefName : "Psycast_PsiStorm");

            // Рабы и не-колонисты НИКОГДА не считаются за колонистов и теряют уникальные ветки при порабощении
            if (!IsTrueFreeColonist(pawn))
            {
                RemoveHealerAbilities(pawn, healBase, healLvl5, healUlt);
                RemoveWarriorAbilities(pawn, warBase, warLvl4, warLvl5, warUlt);
                return;
            }

            List<Pawn> freeColonists = GetAllAliveFreeColonists(pawn);

            int medSkill = GetMedicineLevel(pawn);
            int combatSkill = GetCombatLevel(pawn);

            // Если пешка больше склонна к бою, чем к медицине — сначала проверяем ветку Бойца, иначе сначала ветку Лекаря
            if (combatSkill > medSkill)
            {
                EvaluateWarriorBranch(pawn, curPsylinkLevel, gainedLevelNow, freeColonists, warBase, warLvl4, warLvl5, warUlt, healBase, healLvl5, healUlt);
                EvaluateHealerBranch(pawn, curPsylinkLevel, gainedLevelNow, freeColonists, healBase, healLvl5, healUlt, warBase, warLvl4, warLvl5, warUlt);
            }
            else
            {
                EvaluateHealerBranch(pawn, curPsylinkLevel, gainedLevelNow, freeColonists, healBase, healLvl5, healUlt, warBase, warLvl4, warLvl5, warUlt);
                EvaluateWarriorBranch(pawn, curPsylinkLevel, gainedLevelNow, freeColonists, warBase, warLvl4, warLvl5, warUlt, healBase, healLvl5, healUlt);
            }
        }

        private void EvaluateHealerBranch(
            Pawn pawn,
            int curPsylinkLevel,
            bool gainedLevelNow,
            List<Pawn> freeColonists,
            AbilityDef healDef,
            AbilityDef lvl5Def,
            AbilityDef ultraDef,
            AbilityDef warBase,
            AbilityDef warLvl4,
            AbilityDef warLvl5,
            AbilityDef warUlt)
        {
            if (healDef == null)
            {
                return;
            }

            int healReqLvl = Props != null ? Props.usablePsylinkLevel : 2;
            int lvl5ReqLvl = Props != null ? Props.level5PsylinkLevel : 5;
            int ultraReqLvl = Props != null ? Props.ultraPsylinkLevel : 6;

            List<Pawn> holders = new List<Pawn>();
            for (int i = 0; i < freeColonists.Count; i++)
            {
                Pawn col = freeColonists[i];
                if (IsTrueFreeColonist(col) && col.abilities != null && HasAnyHealerAbility(col, healDef, lvl5Def, ultraDef))
                {
                    holders.Add(col);
                }
            }

            if (holders.Count > 1)
            {
                Pawn winner = PickCanonicalHealerHolder(holders, lvl5Def, ultraDef);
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

            // Уже владелец ветки Лекаря -> 100% пробуждение 5 и 6 уровней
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

            // Не выдаём две ветки одному и тому же поселенцу: Боец и Лекарь — две отдельные роли
            if (HasAnyWarriorAbility(pawn, warBase, warLvl4, warLvl5, warUlt))
            {
                return;
            }

            if (!gainedLevelNow && curPsylinkLevel < ultraReqLvl)
            {
                return;
            }

            if (!IsBestHealerAmong(pawn, freeColonists, !gainedLevelNow, warBase, warLvl4, warLvl5, warUlt))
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

        private void EvaluateWarriorBranch(
            Pawn pawn,
            int curPsylinkLevel,
            bool gainedLevelNow,
            List<Pawn> freeColonists,
            AbilityDef warBase,
            AbilityDef warLvl4,
            AbilityDef warLvl5,
            AbilityDef warUlt,
            AbilityDef healBase,
            AbilityDef healLvl5,
            AbilityDef healUlt)
        {
            if (warBase == null)
            {
                return;
            }

            // Пацифисты не могут владеть боевой веткой
            if (pawn.WorkTagIsDisabled(WorkTags.Violent))
            {
                RemoveWarriorAbilities(pawn, warBase, warLvl4, warLvl5, warUlt);
                return;
            }

            int baseReq = Props != null ? Props.warriorBaseLevel : 2;
            int lvl4Req = Props != null ? Props.warriorLvl4Level : 4;
            int lvl5Req = Props != null ? Props.warriorLvl5Level : 5;
            int ultReq = Props != null ? Props.warriorUltLevel : 6;

            List<Pawn> holders = new List<Pawn>();
            for (int i = 0; i < freeColonists.Count; i++)
            {
                Pawn col = freeColonists[i];
                if (IsTrueFreeColonist(col) && !col.WorkTagIsDisabled(WorkTags.Violent) && col.abilities != null && HasAnyWarriorAbility(col, warBase, warLvl4, warLvl5, warUlt))
                {
                    holders.Add(col);
                }
            }

            if (holders.Count > 1)
            {
                Pawn winner = PickCanonicalWarriorHolder(holders, warLvl4, warLvl5, warUlt);
                if (pawn != winner)
                {
                    RemoveWarriorAbilities(pawn, warBase, warLvl4, warLvl5, warUlt);
                    return;
                }
            }
            else if (holders.Count == 1 && holders[0] != pawn)
            {
                return;
            }

            // Уже владелец ветки Бойца -> 100% пробуждение 4, 5 и 6 уровней
            if (HasAnyWarriorAbility(pawn, warBase, warLvl4, warLvl5, warUlt))
            {
                if (pawn.abilities.GetAbility(warBase, false) == null)
                {
                    pawn.abilities.GainAbility(warBase);
                }
                GrantHigherTierIfEligible(pawn, curPsylinkLevel, warLvl4, lvl4Req);
                GrantHigherTierIfEligible(pawn, curPsylinkLevel, warLvl5, lvl5Req);
                GrantHigherTierIfEligible(pawn, curPsylinkLevel, warUlt, ultReq);
                return;
            }

            // Не выдаём две ветки одному и тому же поселенцу: Лекарь и Боец — две отдельные роли
            if (HasAnyHealerAbility(pawn, healBase, healLvl5, healUlt))
            {
                return;
            }

            if (!gainedLevelNow && curPsylinkLevel < ultReq)
            {
                return;
            }

            if (!IsBestWarriorAmong(pawn, freeColonists, !gainedLevelNow, healBase, healLvl5, healUlt))
            {
                return;
            }

            pawn.abilities.GainAbility(warBase);
            string msg;
            if (curPsylinkLevel >= baseReq)
            {
                msg = pawn.LabelShortCap + " (лучший боец поселения) пробудил(а) боевую пси-способность «" + warBase.label + "»!";
            }
            else
            {
                msg = pawn.LabelShortCap + " (лучший боец поселения) получил(а) боевую пси-способность «" + warBase.label + "» (применение со " + baseReq + "-го уровня пси-связи).";
            }
            Messages.Message(msg, pawn, MessageTypeDefOf.PositiveEvent, true);

            GrantHigherTierIfEligible(pawn, curPsylinkLevel, warLvl4, lvl4Req);
            GrantHigherTierIfEligible(pawn, curPsylinkLevel, warLvl5, lvl5Req);
            GrantHigherTierIfEligible(pawn, curPsylinkLevel, warUlt, ultReq);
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

        private static bool HasAnyWarriorAbility(Pawn pawn, AbilityDef warBase, AbilityDef warLvl4, AbilityDef warLvl5, AbilityDef warUlt)
        {
            if (pawn == null || pawn.abilities == null)
            {
                return false;
            }
            if (warBase != null && pawn.abilities.GetAbility(warBase, false) != null)
            {
                return true;
            }
            if (warLvl4 != null && pawn.abilities.GetAbility(warLvl4, false) != null)
            {
                return true;
            }
            if (warLvl5 != null && pawn.abilities.GetAbility(warLvl5, false) != null)
            {
                return true;
            }
            if (warUlt != null && pawn.abilities.GetAbility(warUlt, false) != null)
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

        private static void RemoveWarriorAbilities(Pawn pawn, AbilityDef warBase, AbilityDef warLvl4, AbilityDef warLvl5, AbilityDef warUlt)
        {
            if (pawn == null || pawn.abilities == null)
            {
                return;
            }
            if (warBase != null && pawn.abilities.GetAbility(warBase, false) != null)
            {
                pawn.abilities.RemoveAbility(warBase);
            }
            if (warLvl4 != null && pawn.abilities.GetAbility(warLvl4, false) != null)
            {
                pawn.abilities.RemoveAbility(warLvl4);
            }
            if (warLvl5 != null && pawn.abilities.GetAbility(warLvl5, false) != null)
            {
                pawn.abilities.RemoveAbility(warLvl5);
            }
            if (warUlt != null && pawn.abilities.GetAbility(warUlt, false) != null)
            {
                pawn.abilities.RemoveAbility(warUlt);
            }
        }

        private static List<Pawn> GetAllAliveFreeColonists(Pawn self)
        {
            List<Pawn> result = new List<Pawn>();
            List<Pawn> globalList = PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists;
            if (globalList != null)
            {
                for (int i = 0; i < globalList.Count; i++)
                {
                    Pawn p = globalList[i];
                    if (IsTrueFreeColonist(p) && !result.Contains(p))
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
                    if (IsTrueFreeColonist(p) && !result.Contains(p))
                    {
                        result.Add(p);
                    }
                }
            }
            if (IsTrueFreeColonist(self) && !result.Contains(self))
            {
                result.Add(self);
            }
            return result;
        }

        private static Pawn PickCanonicalHealerHolder(List<Pawn> holders, AbilityDef lvl5Def, AbilityDef ultraDef)
        {
            Pawn best = holders[0];
            for (int i = 1; i < holders.Count; i++)
            {
                Pawn cand = holders[i];
                int aTier = GetHealerTierScore(cand, lvl5Def, ultraDef);
                int bTier = GetHealerTierScore(best, lvl5Def, ultraDef);
                if (aTier != bTier ? aTier > bTier :
                    (GetMedicineLevel(cand) != GetMedicineLevel(best) ? GetMedicineLevel(cand) > GetMedicineLevel(best) :
                    (cand.GetPsylinkLevel() != best.GetPsylinkLevel() ? cand.GetPsylinkLevel() > best.GetPsylinkLevel() :
                    cand.thingIDNumber < best.thingIDNumber)))
                {
                    best = cand;
                }
            }
            return best;
        }

        private static Pawn PickCanonicalWarriorHolder(List<Pawn> holders, AbilityDef warLvl4, AbilityDef warLvl5, AbilityDef warUlt)
        {
            Pawn best = holders[0];
            for (int i = 1; i < holders.Count; i++)
            {
                Pawn cand = holders[i];
                int aTier = GetWarriorTierScore(cand, warLvl4, warLvl5, warUlt);
                int bTier = GetWarriorTierScore(best, warLvl4, warLvl5, warUlt);
                if (aTier != bTier ? aTier > bTier :
                    (GetCombatLevel(cand) != GetCombatLevel(best) ? GetCombatLevel(cand) > GetCombatLevel(best) :
                    (cand.GetPsylinkLevel() != best.GetPsylinkLevel() ? cand.GetPsylinkLevel() > best.GetPsylinkLevel() :
                    cand.thingIDNumber < best.thingIDNumber)))
                {
                    best = cand;
                }
            }
            return best;
        }

        private static int GetHealerTierScore(Pawn p, AbilityDef lvl5Def, AbilityDef ultraDef)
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

        private static int GetWarriorTierScore(Pawn p, AbilityDef warLvl4, AbilityDef warLvl5, AbilityDef warUlt)
        {
            if (p == null || p.abilities == null)
            {
                return 0;
            }
            if (warUlt != null && p.abilities.GetAbility(warUlt, false) != null)
            {
                return 3;
            }
            if (warLvl5 != null && p.abilities.GetAbility(warLvl5, false) != null)
            {
                return 2;
            }
            if (warLvl4 != null && p.abilities.GetAbility(warLvl4, false) != null)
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

        private static int GetCombatLevel(Pawn p)
        {
            if (p == null || p.skills == null || p.WorkTagIsDisabled(WorkTags.Violent))
            {
                return -1;
            }
            int best = -1;
            SkillRecord shoot = p.skills.GetSkill(SkillDefOf.Shooting);
            if (shoot != null && !shoot.TotallyDisabled && shoot.Level > best)
            {
                best = shoot.Level;
            }
            SkillRecord melee = p.skills.GetSkill(SkillDefOf.Melee);
            if (melee != null && !melee.TotallyDisabled && melee.Level > best)
            {
                best = melee.Level;
            }
            return best;
        }

        private static int GetSecondaryCombatSum(Pawn p)
        {
            if (p == null || p.skills == null)
            {
                return 0;
            }
            int sum = 0;
            SkillRecord shoot = p.skills.GetSkill(SkillDefOf.Shooting);
            if (shoot != null && !shoot.TotallyDisabled)
            {
                sum += shoot.Level;
            }
            SkillRecord melee = p.skills.GetSkill(SkillDefOf.Melee);
            if (melee != null && !melee.TotallyDisabled)
            {
                sum += melee.Level;
            }
            return sum;
        }

        private static bool IsBestHealerAmong(
            Pawn candidate,
            List<Pawn> freeColonists,
            bool strictTieBreak,
            AbilityDef warBase,
            AbilityDef warLvl4,
            AbilityDef warLvl5,
            AbilityDef warUlt)
        {
            int candMed = GetMedicineLevel(candidate);
            if (candMed < 0)
            {
                return false;
            }
            for (int i = 0; i < freeColonists.Count; i++)
            {
                Pawn other = freeColonists[i];
                if (other == null || other == candidate || !IsTrueFreeColonist(other))
                {
                    continue;
                }
                if (HasAnyWarriorAbility(other, warBase, warLvl4, warLvl5, warUlt))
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

        private static bool IsBestWarriorAmong(
            Pawn candidate,
            List<Pawn> freeColonists,
            bool strictTieBreak,
            AbilityDef healBase,
            AbilityDef healLvl5,
            AbilityDef healUlt)
        {
            int candCombat = GetCombatLevel(candidate);
            if (candCombat < 0)
            {
                return false;
            }
            int candSum = GetSecondaryCombatSum(candidate);
            for (int i = 0; i < freeColonists.Count; i++)
            {
                Pawn other = freeColonists[i];
                if (other == null || other == candidate || !IsTrueFreeColonist(other))
                {
                    continue;
                }
                if (HasAnyHealerAbility(other, healBase, healLvl5, healUlt))
                {
                    continue;
                }
                int otherCombat = GetCombatLevel(other);
                if (otherCombat < 0)
                {
                    continue;
                }
                if (otherCombat > candCombat)
                {
                    return false;
                }
                if (strictTieBreak && otherCombat == candCombat && other.GetPsylinkLevel() >= 6)
                {
                    int otherSum = GetSecondaryCombatSum(other);
                    if (otherSum > candSum || (otherSum == candSum && other.thingIDNumber < candidate.thingIDNumber))
                    {
                        return false;
                    }
                }
            }
            return true;
        }
    }
}
