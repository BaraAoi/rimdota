using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace HostileEntropyDump
{
    internal static class DarkArtsReligionUtility
    {
        private sealed class PawnThoughtSnapshot
        {
            public Pawn Pawn;
            public List<Thought_Memory> PreMemories;
            public List<int> PreAges;
        }

        public static bool IsDarkArtsIdeo(Ideo ideo)
        {
            if (ideo == null)
            {
                return false;
            }

            bool hasPositiveDarkPrecept = false;
            List<Precept> precepts = ideo.PreceptsListForReading;
            if (precepts != null)
            {
                for (int i = 0; i < precepts.Count; i++)
                {
                    Precept pr = precepts[i];
                    if (pr == null || pr.def == null || string.IsNullOrEmpty(pr.def.defName))
                    {
                        continue;
                    }
                    string pdn = pr.def.defName;
                    // Если идеология прямо осуждает псионические ритуалы — это не культ тёмных искусств
                    if (pdn == "PsychicRituals_Abhorrent" || pdn == "PsychicRituals_Disapproved")
                    {
                        return false;
                    }
                    if (pdn == "PsychicRituals_Exalted" ||
                        pdn == "Inhumanizing_Required" ||
                        pdn == "VoidStudy_Efficient" ||
                        pdn == "VoidStudy_VeryEfficient" ||
                        pdn.IndexOf("DarkArts", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        pdn.IndexOf("BloodRitual", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        pdn.IndexOf("HumanSacrifice", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        hasPositiveDarkPrecept = true;
                    }
                }
            }

            if (hasPositiveDarkPrecept)
            {
                return true;
            }

            if (ideo.memes != null)
            {
                for (int i = 0; i < ideo.memes.Count; i++)
                {
                    MemeDef meme = ideo.memes[i];
                    if (meme == null)
                    {
                        continue;
                    }
                    string mdn = meme.defName;
                    if (!string.IsNullOrEmpty(mdn))
                    {
                        if (mdn == "Ritualist" ||
                            mdn == "Inhuman" ||
                            mdn == "Darkness" ||
                            mdn == "VME_Structure_ChthonianCult" ||
                            mdn == "VME_Structure_Esotericism" ||
                            mdn == "VME_BloodCourt" ||
                            mdn == "VME_Fleshcrafters" ||
                            mdn == "AM_Madness" ||
                            mdn == "AM_Sadist" ||
                            mdn.IndexOf("Dark", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mdn.IndexOf("Occult", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mdn.IndexOf("Necro", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mdn.IndexOf("Eldritch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mdn.IndexOf("Horax", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mdn.IndexOf("Void", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mdn.IndexOf("BloodMagic", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mdn.IndexOf("PsychicVamp", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }

                    string mlabel = meme.label;
                    if (!string.IsNullOrEmpty(mlabel))
                    {
                        if (mlabel.IndexOf("тёмн", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mlabel.IndexOf("темн", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mlabel.IndexOf("оккульт", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mlabel.IndexOf("некро", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mlabel.IndexOf("ритуализм", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mlabel.IndexOf("нечеловеч", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            mlabel.IndexOf("пустот", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }
                }
            }

            if (ideo.thingStyleCategories != null)
            {
                for (int i = 0; i < ideo.thingStyleCategories.Count; i++)
                {
                    ThingStyleCategoryWithPriority sc = ideo.thingStyleCategories[i];
                    if (sc != null && sc.category != null && !string.IsNullOrEmpty(sc.category.defName))
                    {
                        string cdn = sc.category.defName;
                        if (cdn == "Horaxian" || cdn == "Morbid" ||
                            cdn.IndexOf("Dark", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            cdn.IndexOf("Occult", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            cdn.IndexOf("Eldritch", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(ideo.name))
            {
                string nm = ideo.name;
                if (nm.IndexOf("тёмные искусств", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    nm.IndexOf("темные искусств", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    nm.IndexOf("dark arts", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    nm.IndexOf("оккульт", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IdeoExplicitlyRejectsPsychicRituals(Ideo ideo)
        {
            if (ideo == null || ideo.PreceptsListForReading == null)
            {
                return false;
            }
            List<Precept> precepts = ideo.PreceptsListForReading;
            for (int i = 0; i < precepts.Count; i++)
            {
                Precept pr = precepts[i];
                if (pr != null && pr.def != null)
                {
                    string pdn = pr.def.defName;
                    if (pdn == "PsychicRituals_Abhorrent" || pdn == "PsychicRituals_Disapproved")
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool HasVoidOrInhumanHediff(Pawn p)
        {
            if (p == null || p.health == null || p.health.hediffSet == null || p.health.hediffSet.hediffs == null)
            {
                return false;
            }
            List<Hediff> list = p.health.hediffSet.hediffs;
            for (int i = 0; i < list.Count; i++)
            {
                Hediff h = list[i];
                if (h != null && h.def != null)
                {
                    string dn = h.def.defName;
                    if (dn == "Inhumanized" || dn == "VoidTouched")
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static bool IsProtectedByDarkArtsReligion(Pawn observer, Pawn invoker)
        {
            if (observer == null || observer.Dead)
            {
                return false;
            }
            if (HasVoidOrInhumanHediff(observer))
            {
                return true;
            }

            Ideo obsIdeo = observer.Ideo;
            if (obsIdeo != null)
            {
                if (IdeoExplicitlyRejectsPsychicRituals(obsIdeo))
                {
                    return false;
                }
                if (IsDarkArtsIdeo(obsIdeo))
                {
                    return true;
                }
            }

            bool isPlayerMember = observer.IsColonist
                || SlaveExclusionUtility.IsSlavePawn(observer)
                || (observer.Faction != null && observer.Faction.IsPlayer);

            if (isPlayerMember)
            {
                if (observer.Faction != null && observer.Faction.ideos != null && IsDarkArtsIdeo(observer.Faction.ideos.PrimaryIdeo))
                {
                    return true;
                }
                if (invoker != null)
                {
                    if (invoker.Faction != null && invoker.Faction.ideos != null && IsDarkArtsIdeo(invoker.Faction.ideos.PrimaryIdeo))
                    {
                        return true;
                    }
                    if (obsIdeo == null && IsDarkArtsIdeo(invoker.Ideo))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static void AddUniquePawns(List<Pawn> dst, List<Pawn> src)
        {
            if (src == null)
            {
                return;
            }
            for (int i = 0; i < src.Count; i++)
            {
                Pawn p = src[i];
                if (p != null && !p.Dead && !dst.Contains(p))
                {
                    dst.Add(p);
                }
            }
        }

        public static List<Pawn> CollectAllAliveObservers(Map ritualMap, Pawn invoker, Pawn victim)
        {
            List<Pawn> result = new List<Pawn>();
            AddUniquePawns(result, PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists);
            AddUniquePawns(result, PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction);
            AddUniquePawns(result, PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_SlavesOfColony);

            if (ritualMap != null && ritualMap.mapPawns != null)
            {
                AddUniquePawns(result, ritualMap.mapPawns.AllPawns);
            }

            if (Current.Game != null && Current.Game.Maps != null)
            {
                List<Map> maps = Current.Game.Maps;
                for (int m = 0; m < maps.Count; m++)
                {
                    Map map = maps[m];
                    if (map != null && map.mapPawns != null)
                    {
                        AddUniquePawns(result, map.mapPawns.AllPawns);
                    }
                }
            }

            if (invoker != null && !invoker.Dead && !result.Contains(invoker))
            {
                result.Add(invoker);
            }
            if (victim != null)
            {
                for (int i = result.Count - 1; i >= 0; i--)
                {
                    if (result[i] == victim)
                    {
                        result.RemoveAt(i);
                    }
                }
            }

            return result;
        }

        public static object CapturePreRitualMemories(Map ritualMap, Pawn invoker, Pawn victim)
        {
            List<PawnThoughtSnapshot> snapshots = new List<PawnThoughtSnapshot>();
            List<Pawn> observers = CollectAllAliveObservers(ritualMap, invoker, victim);
            for (int i = 0; i < observers.Count; i++)
            {
                Pawn p = observers[i];
                if (!IsProtectedByDarkArtsReligion(p, invoker))
                {
                    continue;
                }
                if (p.needs == null || p.needs.mood == null || p.needs.mood.thoughts == null || p.needs.mood.thoughts.memories == null)
                {
                    continue;
                }
                List<Thought_Memory> curList = p.needs.mood.thoughts.memories.Memories;
                if (curList == null)
                {
                    continue;
                }

                PawnThoughtSnapshot snap = new PawnThoughtSnapshot();
                snap.Pawn = p;
                snap.PreMemories = new List<Thought_Memory>(curList.Count);
                snap.PreAges = new List<int>(curList.Count);
                for (int m = 0; m < curList.Count; m++)
                {
                    Thought_Memory tm = curList[m];
                    snap.PreMemories.Add(tm);
                    snap.PreAges.Add(tm != null ? tm.age : 0);
                }
                snapshots.Add(snap);
            }
            return snapshots;
        }

        private static bool IsNegativeThought(Thought_Memory mem)
        {
            if (mem == null)
            {
                return false;
            }
            if (mem.def != null && mem.def.defName == "PsychicRitualGuilt")
            {
                return true;
            }
            try
            {
                if (mem.MoodOffset() < -0.001f)
                {
                    return true;
                }
            }
            catch
            {
            }

            try
            {
                ThoughtStage st = mem.CurStage;
                if (st != null && (st.baseMoodEffect < -0.001f || st.baseOpinionOffset < -0.001f))
                {
                    return true;
                }
            }
            catch
            {
            }

            Thought_MemorySocial soc = mem as Thought_MemorySocial;
            if (soc != null)
            {
                try
                {
                    if (soc.OpinionOffset() < -0.001f || soc.opinionOffset < -0.001f)
                    {
                        return true;
                    }
                }
                catch
                {
                }
            }

            return false;
        }

        public static void PurgeNegativeRitualMemories(object snapshotObj, Pawn victim)
        {
            List<PawnThoughtSnapshot> snapshots = snapshotObj as List<PawnThoughtSnapshot>;
            if (snapshots == null)
            {
                return;
            }

            for (int i = 0; i < snapshots.Count; i++)
            {
                PawnThoughtSnapshot snap = snapshots[i];
                if (snap == null || snap.Pawn == null || snap.Pawn.needs == null || snap.Pawn.needs.mood == null ||
                    snap.Pawn.needs.mood.thoughts == null || snap.Pawn.needs.mood.thoughts.memories == null)
                {
                    continue;
                }

                MemoryThoughtHandler handler = snap.Pawn.needs.mood.thoughts.memories;
                List<Thought_Memory> curList = handler.Memories;
                if (curList == null)
                {
                    continue;
                }

                for (int m = curList.Count - 1; m >= 0; m--)
                {
                    Thought_Memory mem = curList[m];
                    if (mem == null || !IsNegativeThought(mem))
                    {
                        continue;
                    }

                    int prevIdx = -1;
                    for (int k = 0; k < snap.PreMemories.Count; k++)
                    {
                        if (snap.PreMemories[k] == mem)
                        {
                            prevIdx = k;
                            break;
                        }
                    }

                    if (prevIdx < 0)
                    {
                        // Новая негативная мысль (смерть поселенца/друга/родственника, казнь, чувство вины и т.д.) от ритуала
                        handler.RemoveMemory(mem);
                    }
                    else if (victim != null && mem.otherPawn == victim)
                    {
                        handler.RemoveMemory(mem);
                    }
                    else if (mem.age < snap.PreAges[prevIdx])
                    {
                        // Предотвращаем обновление таймера уже существовавшей негативной мысли (TryMergeWithExistingMemory)
                        mem.age = snap.PreAges[prevIdx];
                    }
                }
            }
        }
    }

    public class PsychicRitualDef_VitalityDrain : PsychicRitualDef_InvocationCircle
    {
        public const string AbsorbedHediffDefName = "Hediff_AbsorbedVitality";
        public const string DrainedHediffDefName = "Hediff_VitalityDrained";

        public FloatRange brainDamageRange = new FloatRange(3f, 6f);
        public float bonusPerStackPercent = 0.10f;
        public int maxAbsorbedStacks = 10;
        public int maxDeathRefusalStacks = 15;
        public float victimDebuffDays = 15f;

        internal static float Clamp01(float v)
        {
            return v < 0f ? 0f : (v > 1f ? 1f : v);
        }

        internal static int RoundPos(float v)
        {
            return v <= 0f ? 0 : (int)(v + 0.5f);
        }

        public static int GetAbsorbedStacks(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null)
            {
                return 0;
            }
            HediffDef absorbedDef = DefDatabase<HediffDef>.GetNamedSilentFail(AbsorbedHediffDefName);
            if (absorbedDef == null)
            {
                return 0;
            }
            Hediff existing = pawn.health.hediffSet.GetFirstHediffOfDef(absorbedDef, false);
            if (existing == null || existing.Severity <= 0.005f)
            {
                return 0;
            }
            int s = RoundPos(existing.Severity);
            if (s < 1) s = 1;
            if (s > 100) s = 100;
            return s;
        }

        public static int GetDeathRefusalCharges(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null || pawn.health.hediffSet.hediffs == null)
            {
                return 0;
            }
            int total = 0;
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null)
                {
                    continue;
                }
                Hediff_DeathRefusal dr = h as Hediff_DeathRefusal;
                if (dr != null)
                {
                    int u = dr.UsesLeft;
                    total += (u > 0 ? u : 1);
                    continue;
                }
                if (h.def != null && !string.IsNullOrEmpty(h.def.defName) &&
                    h.def.defName.StartsWith("DeathRefusal", StringComparison.Ordinal) &&
                    h.def.defName != "DeathRefusalSickness")
                {
                    total += 1;
                }
            }
            return total;
        }

        public static int ComputeTargetNewStacks(int prevStacks, int deathRefusalCharges, int maxNormalStacks, int maxArchotechStacks)
        {
            int normCap = maxNormalStacks > 0 ? maxNormalStacks : 10;
            int archCap = maxArchotechStacks >= normCap ? maxArchotechStacks : 15;

            if (deathRefusalCharges <= 0)
            {
                if (prevStacks >= normCap)
                {
                    return prevStacks;
                }
                int next = prevStacks + 1;
                return next > normCap ? normCap : next;
            }

            // Жертва с «лекарством от смерти» даёт +1 за саму жизнь (до обычного капа) + +1 за каждый заряд лекарства от смерти (вплоть до архо-предела +150%)
            int add = (prevStacks < normCap ? 1 : 0) + deathRefusalCharges;
            int targetTotal = prevStacks + add;
            if (targetTotal > archCap)
            {
                targetTotal = archCap;
            }
            return targetTotal;
        }

        public static bool IsVictimAlreadyDrained(Pawn pawn)
        {
            if (pawn == null || pawn.health == null || pawn.health.hediffSet == null)
            {
                return false;
            }
            HediffDef drainedDef = DefDatabase<HediffDef>.GetNamedSilentFail(DrainedHediffDefName);
            if (drainedDef == null)
            {
                return false;
            }
            return pawn.health.hediffSet.GetFirstHediffOfDef(drainedDef, false) != null;
        }

        public override List<PsychicRitualToil> CreateToils(PsychicRitual psychicRitual, PsychicRitualGraph parent)
        {
            List<PsychicRitualToil> list = base.CreateToils(psychicRitual, parent);

            if (list.Count > 0 && list[list.Count - 1] is PsychicRitualToil_Wait)
            {
                list.RemoveAt(list.Count - 1);
            }

            Pawn initialInvoker = (psychicRitual != null && psychicRitual.assignments != null && InvokerRole != null)
                ? psychicRitual.assignments.FirstAssignedPawn(InvokerRole)
                : null;
            Pawn initialTarget = (psychicRitual != null && psychicRitual.assignments != null && TargetRole != null)
                ? psychicRitual.assignments.FirstAssignedPawn(TargetRole)
                : null;

            list.Add(new PsychicRitualToil_VitalityDrain(
                InvokerRole,
                TargetRole,
                initialInvoker,
                initialTarget,
                brainDamageRange,
                bonusPerStackPercent,
                maxAbsorbedStacks,
                maxDeathRefusalStacks,
                victimDebuffDays
            ));

            return list;
        }

        public override IEnumerable<string> BlockingIssues(PsychicRitualRoleAssignments assignments, Map map)
        {
            List<string> issues = new List<string>();
            IEnumerable<string> baseIssues = base.BlockingIssues(assignments, map);
            if (baseIssues != null)
            {
                foreach (string issue in baseIssues)
                {
                    issues.Add(issue);
                }
            }

            if (assignments == null)
            {
                return issues;
            }

            Pawn invoker = InvokerRole != null ? assignments.FirstAssignedPawn(InvokerRole) : null;
            Pawn target = TargetRole != null ? assignments.FirstAssignedPawn(TargetRole) : null;

            if (invoker != null && target != null && invoker == target)
            {
                issues.Add("Заклинатель не может поглотить самого себя.");
            }

            if (invoker != null && SlaveExclusionUtility.IsSlavePawn(invoker))
            {
                issues.Add("Рабы не могут проводить этот ритуал в роли заклинателя.");
            }

            int normCap = maxAbsorbedStacks > 0 ? maxAbsorbedStacks : 10;
            int archCap = maxDeathRefusalStacks >= normCap ? maxDeathRefusalStacks : 15;
            int stepPct = RoundPos((bonusPerStackPercent > 0f ? bonusPerStackPercent : 0.10f) * 100f);
            int drCharges = target != null ? GetDeathRefusalCharges(target) : 0;

            if (invoker != null)
            {
                int curStacks = GetAbsorbedStacks(invoker);
                if (curStacks >= archCap)
                {
                    issues.Add(invoker.LabelShortCap + " уже достиг(ла) абсолютного архо-предела поглощённой жизненной силы (+" + (archCap * stepPct) + "%).");
                }
                else if (curStacks >= normCap && drCharges <= 0)
                {
                    issues.Add(invoker.LabelShortCap + " уже достиг(ла) обычного предела поглощённой жизненной силы (+" + (normCap * stepPct) + "%). Для дальнейшего усиления (до +" + (archCap * stepPct) + "%) нужна жертва с «лекарством от смерти».");
                }
            }

            if (target != null && (target.RaceProps == null || !target.RaceProps.Humanlike))
            {
                issues.Add("Жертвой ритуала должен быть человек (гуманоид).");
            }

            return issues;
        }

        public override TaggedString OutcomeDescription(FloatRange qualityRange, string qualityNumber, PsychicRitualRoleAssignments assignments)
        {
            int normCap = maxAbsorbedStacks > 0 ? maxAbsorbedStacks : 10;
            int archCap = maxDeathRefusalStacks >= normCap ? maxDeathRefusalStacks : 15;
            int stepPct = RoundPos((bonusPerStackPercent > 0f ? bonusPerStackPercent : 0.10f) * 100f);
            float quality = Clamp01(qualityRange.min);

            Pawn invoker = (assignments != null && InvokerRole != null) ? assignments.FirstAssignedPawn(InvokerRole) : null;
            Pawn target = (assignments != null && TargetRole != null) ? assignments.FirstAssignedPawn(TargetRole) : null;
            int drCharges = target != null ? GetDeathRefusalCharges(target) : 0;
            int healHp = RoundPos(20f + 40f * quality + 20f * drCharges);

            string result;
            if (invoker != null)
            {
                int curStacks = GetAbsorbedStacks(invoker);
                int nextStacks = ComputeTargetNewStacks(curStacks, drCharges, normCap, archCap);
                int gainedPct = (nextStacks - curStacks) * stepPct;
                int curPct = curStacks * stepPct;
                int nextPct = nextStacks * stepPct;
                int shownCap = drCharges > 0 || nextStacks > normCap ? archCap : normCap;

                if (drCharges > 0)
                {
                    result = "У жертвы обнаружено «лекарство от смерти» (зарядов: " + drCharges + ")! " +
                             invoker.LabelShortCap + " получит УСИЛЕННОЕ поглощение (+" + gainedPct + "% за один ритуал): " +
                             "постоянный бонус ко всем показателям эффективности организма, психочувствительности, общей скорости работы и скорости обучения вырастет с +" +
                             curPct + "% до +" + nextPct + "% (ур. " + nextStacks + " из " + shownCap + ").\n\n" +
                             "Дополнительно заклинатель мгновенно восстановит до " + healHp + " ед. здоровья.";
                }
                else
                {
                    result = invoker.LabelShortCap + " навсегда поглотит жизненную силу жертвы (+" + gainedPct + "%): " +
                             "постоянный бонус ко всем показателям эффективности организма, психочувствительности, общей скорости работы и скорости обучения вырастет с +" +
                             curPct + "% до +" + nextPct + "% (ур. " + nextStacks + " из " + shownCap + ").\n\n" +
                             "Дополнительно при текущем качестве ритуала заклинатель мгновенно восстановит до " + healHp + " ед. здоровья.";
                }
            }
            else
            {
                result = "Заклинатель навсегда получит +" + stepPct + "% ко всем показателям эффективности организма, психочувствительности, общей скорости работы и скорости обучения за обычного человека (до +" + (normCap * stepPct) + "%), а за жертву с «лекарством от смерти» — дополнительно ещё по +" + stepPct + "% за каждый заряд (вплоть до +" + (archCap * stepPct) + "%).";
            }

            if (invoker != null && DarkArtsReligionUtility.IsProtectedByDarkArtsReligion(invoker, invoker))
            {
                result += "\n\nТёмные искусства: последователи вашей религии не расстроятся из-за ритуальной смерти жертвы.";
            }

            string targetName = target != null ? target.LabelShortCap : "Жертва";
            result += "\n\nПо завершении ритуала и тело, и кости " + (target != null ? targetName : "жертвы") + " будут полностью поглощены без остатка (экипировка и одежда останутся на земле).";

            return result;
        }
    }

    public class PsychicRitualToil_VitalityDrain : PsychicRitualToil
    {
        public PsychicRitualRoleDef invokerRole;
        public PsychicRitualRoleDef targetRole;
        public Pawn cachedInvoker;
        public Pawn cachedTarget;
        public FloatRange brainDamageRange = new FloatRange(3f, 6f);
        public float bonusPerStackPercent = 0.10f;
        public int maxAbsorbedStacks = 10;
        public int maxDeathRefusalStacks = 15;
        public float victimDebuffDays = 15f;
        private bool outcomeApplied;

        protected PsychicRitualToil_VitalityDrain()
        {
        }

        public PsychicRitualToil_VitalityDrain(
            PsychicRitualRoleDef invokerRole,
            PsychicRitualRoleDef targetRole,
            Pawn initialInvoker,
            Pawn initialTarget,
            FloatRange brainDamageRange,
            float bonusPerStackPercent,
            int maxAbsorbedStacks,
            int maxDeathRefusalStacks,
            float victimDebuffDays)
        {
            this.invokerRole = invokerRole;
            this.targetRole = targetRole;
            this.cachedInvoker = initialInvoker;
            this.cachedTarget = initialTarget;
            this.brainDamageRange = brainDamageRange;
            this.bonusPerStackPercent = bonusPerStackPercent;
            this.maxAbsorbedStacks = maxAbsorbedStacks;
            this.maxDeathRefusalStacks = maxDeathRefusalStacks;
            this.victimDebuffDays = victimDebuffDays;
            this.outcomeApplied = false;
        }

        public override void Start(PsychicRitual psychicRitual, PsychicRitualGraph parent)
        {
            base.Start(psychicRitual, parent);
            if (outcomeApplied)
            {
                return;
            }
            outcomeApplied = true;

            Pawn invoker = null;
            Pawn target = null;
            if (psychicRitual != null && psychicRitual.assignments != null)
            {
                if (invokerRole != null)
                {
                    invoker = psychicRitual.assignments.FirstAssignedPawn(invokerRole);
                }
                if (targetRole != null)
                {
                    target = psychicRitual.assignments.FirstAssignedPawn(targetRole);
                }
            }

            if (invoker == null)
            {
                invoker = cachedInvoker;
            }
            if (target == null)
            {
                target = cachedTarget;
            }

            float quality = psychicRitual != null ? PsychicRitualDef_VitalityDrain.Clamp01(psychicRitual.PowerPercent) : 0.5f;
            PsychicRitualDef ritualDef = psychicRitual != null ? psychicRitual.def : null;
            Map map = null;
            if (invoker != null && invoker.MapHeld != null)
            {
                map = invoker.MapHeld;
            }
            else if (target != null && target.MapHeld != null)
            {
                map = target.MapHeld;
            }
            else if (psychicRitual != null)
            {
                map = psychicRitual.Map;
            }

            if (invoker == null || target == null)
            {
                ReleaseRitualSafe(psychicRitual, null);
                Log.Warning("[HostileEntropyDump] Ритуал «Поглощение жизненной силы»: не удалось определить заклинателя или жертву при завершении.");
                return;
            }

            string targetLabel = !string.IsNullOrEmpty(target.LabelShortCap) ? target.LabelShortCap : "Жертва";
            IntVec3 targetCell = target.PositionHeld;
            bool targetWasSpawned = target.Spawned;
            Vector3 targetDrawPos = targetWasSpawned ? target.DrawPos : targetCell.ToVector3Shifted();

            ReleaseRitualSafe(psychicRitual, target);

            ApplyOutcome(psychicRitual, ritualDef, map, quality, invoker, target, targetLabel, targetCell, targetDrawPos, targetWasSpawned);
        }

        public void ApplyOutcome(
            PsychicRitual psychicRitual,
            PsychicRitualDef ritualDef,
            Map map,
            float quality,
            Pawn invoker,
            Pawn target)
        {
            string targetLabel = (target != null && !string.IsNullOrEmpty(target.LabelShortCap)) ? target.LabelShortCap : "Жертва";
            IntVec3 targetCell = target != null ? target.PositionHeld : IntVec3.Invalid;
            bool targetWasSpawned = target != null && target.Spawned;
            Vector3 targetDrawPos = targetWasSpawned ? target.DrawPos : targetCell.ToVector3Shifted();
            ApplyOutcome(psychicRitual, ritualDef, map, quality, invoker, target, targetLabel, targetCell, targetDrawPos, targetWasSpawned);
        }

        private void ApplyOutcome(
            PsychicRitual psychicRitual,
            PsychicRitualDef ritualDef,
            Map map,
            float quality,
            Pawn invoker,
            Pawn target,
            string targetLabel,
            IntVec3 targetCell,
            Vector3 targetDrawPos,
            bool targetWasSpawned)
        {
            int normCap = maxAbsorbedStacks > 0 ? maxAbsorbedStacks : 10;
            int archCap = maxDeathRefusalStacks >= normCap ? maxDeathRefusalStacks : 15;
            int stepPct = PsychicRitualDef_VitalityDrain.RoundPos((bonusPerStackPercent > 0f ? bonusPerStackPercent : 0.10f) * 100f);

            // Считываем заряды «лекарства от смерти» (DeathRefusal) ДО уничтожения эффекта и тела жертвы!
            int deathRefusalCharges = PsychicRitualDef_VitalityDrain.GetDeathRefusalCharges(target);

            // 1. Гарантированно передаём поглощённую жизненную силу заклинателю (+усиление за лекарство от смерти) + лечим его
            int prevStacks = PsychicRitualDef_VitalityDrain.GetAbsorbedStacks(invoker);
            int newStacks = prevStacks;
            float healedHp = 0f;
            try
            {
                newStacks = GrantInvokerAbsorbedVitality(invoker, deathRefusalCharges, normCap, archCap);
                healedHp = HealInvokerWithDrainedVitality(invoker, 20f + 40f * quality + 20f * deathRefusalCharges);
            }
            catch (Exception ex)
            {
                Log.Error("[HostileEntropyDump] Ошибка при усилении заклинателя в ритуале поглощения жизненной силы: " + ex);
            }

            int gainedStacks = newStacks - prevStacks;
            if (gainedStacks < 0)
            {
                gainedStacks = 0;
            }

            // 2. Визуальные эффекты биопсионического поглощения на карте
            try
            {
                SpawnAbsorptionVfxSafe(map, invoker, targetCell, targetDrawPos, targetWasSpawned, stepPct, gainedStacks, newStacks);
            }
            catch (Exception ex)
            {
                Log.Warning("[HostileEntropyDump] Предупреждение VFX ритуала поглощения жизненной силы: " + ex.Message);
            }

            // 3. Сохраняем снимок мыслей последователей религии на тёмные искусства ДО казни и смерти жертвы
            object darkArtsThoughtSnapshot = null;
            try
            {
                darkArtsThoughtSnapshot = DarkArtsReligionUtility.CapturePreRitualMemories(map, invoker, target);
            }
            catch (Exception ex)
            {
                Log.Warning("[HostileEntropyDump] Предупреждение снимка мыслей тёмных искусств: " + ex.Message);
            }

            // 4. Последствия ритуала и полное поглощение тела и костей жертвы без остатка
            try
            {
                RecordPrisonerExecutionSafe(target, invoker);
            }
            catch (Exception ex)
            {
                Log.Warning("[HostileEntropyDump] Предупреждение учёта казни пленника: " + ex.Message);
            }

            try
            {
                RecordRitualGuiltSafe(ritualDef, map, invoker, target);
            }
            catch (Exception ex)
            {
                Log.Warning("[HostileEntropyDump] Предупреждение наложения чувства вины за тёмный ритуал: " + ex.Message);
            }

            try
            {
                AbsorbVictimBodyAndBones(target, invoker, map, targetCell);
            }
            catch (Exception ex)
            {
                Log.Error("[HostileEntropyDump] Ошибка при поглощении тела и костей жертвы: " + ex);
            }

            // 5. При религии на тёмные искусства очищаем все негативные мысли от смерти/казни жертвы на этом ритуале
            try
            {
                DarkArtsReligionUtility.PurgeNegativeRitualMemories(darkArtsThoughtSnapshot, target);
            }
            catch (Exception ex)
            {
                Log.Warning("[HostileEntropyDump] Предупреждение очистки негативных мыслей тёмных искусств: " + ex.Message);
            }

            // 6. Уведомление и письмо об успешном поглощении
            try
            {
                SendCompletionLetterSafe(ritualDef, invoker, targetLabel, gainedStacks, newStacks, stepPct, deathRefusalCharges, healedHp);
            }
            catch (Exception ex)
            {
                Log.Warning("[HostileEntropyDump] Предупреждение отправки письма ритуала: " + ex.Message);
                SendFallbackMessageSafe(invoker, targetLabel, newStacks, stepPct);
            }

            Log.Message("[HostileEntropyDump] Ритуал «Поглощение жизненной силы» успешно завершён: " +
                        invoker.LabelShortCap + " поглотил(а) тело и кости " + targetLabel +
                        " (зарядов лекарства от смерти: " + deathRefusalCharges + ", получено: +" + (gainedStacks * stepPct) + "%, общий бонус: +" + (newStacks * stepPct) + "%).");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ReleaseRitualSafe(PsychicRitual psychicRitual, Pawn targetToUnassign)
        {
            if (psychicRitual == null)
            {
                return;
            }
            try
            {
                if (targetToUnassign != null && psychicRitual.assignments != null)
                {
                    psychicRitual.assignments.RemoveParticipant(targetToUnassign);
                }
            }
            catch
            {
            }

            try
            {
                psychicRitual.ReleaseAllPawnsAndBuildings();
            }
            catch
            {
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static int GrantInvokerAbsorbedVitality(Pawn invoker, int deathRefusalCharges, int normCap, int archCap)
        {
            int prevStacks = PsychicRitualDef_VitalityDrain.GetAbsorbedStacks(invoker);
            if (invoker == null || invoker.Dead || SlaveExclusionUtility.IsSlavePawn(invoker) || invoker.health == null || invoker.health.hediffSet == null)
            {
                return prevStacks;
            }

            HediffDef absorbedDef = DefDatabase<HediffDef>.GetNamedSilentFail(PsychicRitualDef_VitalityDrain.AbsorbedHediffDefName);
            if (absorbedDef == null)
            {
                Log.Error("[HostileEntropyDump] Не найден HediffDef '" + PsychicRitualDef_VitalityDrain.AbsorbedHediffDefName + "'.");
                return prevStacks;
            }

            int targetStacks = PsychicRitualDef_VitalityDrain.ComputeTargetNewStacks(prevStacks, deathRefusalCharges, normCap, archCap);
            if (targetStacks <= prevStacks)
            {
                return prevStacks;
            }

            Hediff existingAbsorbed = invoker.health.hediffSet.GetFirstHediffOfDef(absorbedDef, false);
            if (existingAbsorbed == null)
            {
                Hediff createdAbsorbed = HediffMaker.MakeHediff(absorbedDef, invoker, null);
                if (createdAbsorbed != null)
                {
                    createdAbsorbed.Severity = targetStacks;
                    invoker.health.AddHediff(createdAbsorbed, null, null, null);
                }
            }
            else
            {
                existingAbsorbed.Severity = targetStacks;
            }

            return targetStacks;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void SpawnAbsorptionVfxSafe(
            Map map,
            Pawn invoker,
            IntVec3 targetCell,
            Vector3 targetDrawPos,
            bool targetWasSpawned,
            int stepPct,
            int gainedStacks,
            int newStacks)
        {
            if (map == null)
            {
                return;
            }

            if (targetCell.IsValid && targetCell.InBounds(map))
            {
                if (FleckDefOf.PsycastAreaEffect != null)
                {
                    FleckMaker.Static(targetCell, map, FleckDefOf.PsycastAreaEffect, 2.2f);
                }
                FleckMaker.ThrowLightningGlow(targetDrawPos, map, 1.8f);
            }

            if (invoker != null && invoker.Spawned && invoker.Map == map)
            {
                if (targetWasSpawned && FleckDefOf.LineEMP != null)
                {
                    FleckMaker.ConnectingLine(targetDrawPos, invoker.DrawPos, FleckDefOf.LineEMP, map, 1.6f);
                }
                if (FleckDefOf.HealingCross != null)
                {
                    FleckMaker.ThrowMetaIcon(invoker.Position, map, FleckDefOf.HealingCross, 0.42f);
                }
                int shownGainPct = (gainedStacks > 0 ? gainedStacks : 1) * stepPct;
                MoteMaker.ThrowText(
                    invoker.DrawPos,
                    map,
                    "+" + shownGainPct + "% жизненная сила! (всего +" + (newStacks * stepPct) + "%)",
                    new Color(0.96f, 0.32f, 0.48f),
                    3.5f
                );
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RecordPrisonerExecutionSafe(Pawn target, Pawn invoker)
        {
            if (target == null || invoker == null)
            {
                return;
            }
            PsychicRitualUtility.RegisterAsExecutionIfPrisoner(target, invoker);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RecordRitualGuiltSafe(PsychicRitualDef ritualDef, Map map, Pawn invoker, Pawn target)
        {
            if (ritualDef == null || map == null || map.mapPawns == null)
            {
                return;
            }
            List<Pawn> freeColonists = map.mapPawns.FreeColonistsSpawned;
            if (freeColonists == null || freeColonists.Count == 0)
            {
                return;
            }

            List<Pawn> guiltRecipients = new List<Pawn>(freeColonists.Count);
            for (int i = 0; i < freeColonists.Count; i++)
            {
                Pawn col = freeColonists[i];
                if (col != null && col != target && !col.Dead && !DarkArtsReligionUtility.IsProtectedByDarkArtsReligion(col, invoker))
                {
                    guiltRecipients.Add(col);
                }
            }

            if (guiltRecipients.Count > 0)
            {
                PsychicRitualUtility.AddPsychicRitualGuiltToPawns(ritualDef, guiltRecipients);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void AbsorbVictimBodyAndBones(Pawn target, Pawn invoker, Map map, IntVec3 targetCell)
        {
            if (target == null)
            {
                return;
            }

            // Поглощаем «лекарство от смерти» (DeathRefusal) ДО смерти жертвы, чтобы архо-наниты перешли заклинателю и труп не запускал самовоскрешение
            RemoveDeathRefusalSafe(target);

            StripVictimSafe(target);

            if (!target.Dead)
            {
                KillVictimSafe(target, invoker);
            }

            DestroyCorpseAndBonesSafe(target, map, targetCell);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void RemoveDeathRefusalSafe(Pawn target)
        {
            if (target.health == null || target.health.hediffSet == null || target.health.hediffSet.hediffs == null)
            {
                return;
            }

            List<Hediff> hediffs = target.health.hediffSet.hediffs;
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                Hediff h = hediffs[i];
                if (h == null)
                {
                    continue;
                }
                if (h is Hediff_DeathRefusal ||
                    (h.def != null && !string.IsNullOrEmpty(h.def.defName) && h.def.defName.StartsWith("DeathRefusal", StringComparison.Ordinal)))
                {
                    target.health.RemoveHediff(h);
                }
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void StripVictimSafe(Pawn target)
        {
            try
            {
                if (target.Spawned || target.Corpse != null)
                {
                    target.Strip(false);
                }
            }
            catch
            {
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void KillVictimSafe(Pawn target, Pawn invoker)
        {
            try
            {
                BodyPartRecord brain = (target.health != null && target.health.hediffSet != null)
                    ? target.health.hediffSet.GetBrain()
                    : null;

                if (DamageDefOf.Psychic != null)
                {
                    CombatPsycastUtility.ApplyDamageToPartSafe(target, DamageDefOf.Psychic, 9999f, 2f, invoker, brain, true);
                }
            }
            catch
            {
            }

            if (!target.Dead)
            {
                target.Kill(null, null);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void DestroyCorpseAndBonesSafe(Pawn target, Map map, IntVec3 targetCell)
        {
            Corpse directCorpse = target.Corpse;
            if (directCorpse != null && !directCorpse.Destroyed)
            {
                try
                {
                    if (directCorpse.AnythingToStrip())
                    {
                        directCorpse.Strip(false);
                    }
                }
                catch
                {
                }
                directCorpse.Destroy(DestroyMode.Vanish);
            }

            if (map != null && targetCell.IsValid && targetCell.InBounds(map))
            {
                List<Thing> thingsAtCell = targetCell.GetThingList(map);
                if (thingsAtCell != null)
                {
                    for (int i = thingsAtCell.Count - 1; i >= 0; i--)
                    {
                        Corpse cellCorpse = thingsAtCell[i] as Corpse;
                        if (cellCorpse != null && !cellCorpse.Destroyed && cellCorpse.InnerPawn == target)
                        {
                            try
                            {
                                if (cellCorpse.AnythingToStrip())
                                {
                                    cellCorpse.Strip(false);
                                }
                            }
                            catch
                            {
                            }
                            cellCorpse.Destroy(DestroyMode.Vanish);
                        }
                    }
                }
            }

            if (!target.Destroyed && target.Spawned)
            {
                target.Destroy(DestroyMode.Vanish);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void SendCompletionLetterSafe(
            PsychicRitualDef ritualDef,
            Pawn invoker,
            string targetLabel,
            int gainedStacks,
            int newStacks,
            int stepPct,
            int deathRefusalCharges,
            float healedHp)
        {
            if (Current.Game == null || Find.LetterStack == null || LetterDefOf.PositiveEvent == null)
            {
                SendFallbackMessageSafe(invoker, targetLabel, newStacks, stepPct);
                return;
            }

            string ritualLabel = (ritualDef != null && !string.IsNullOrEmpty(ritualDef.label))
                ? ritualDef.label
                : "поглощение жизненной силы";
            string letterLabel = "Ритуал завершён: " + ritualLabel;
            string letterText = invoker.LabelShortCap + " завершил(а) тёмный ритуал за биоферрит и полностью поглотил(а) жизненную силу, плоть и кости " + targetLabel + ".";

            if (deathRefusalCharges > 0)
            {
                letterText += "\n\nВ теле " + targetLabel + " также находилось «лекарство от смерти» (зарядов: " + deathRefusalCharges + ") — архотехнологичные наниты были поглощены вместе с жертвой и дали усиленный прирост (+" + (gainedStacks * stepPct) + "% за один ритуал)!";
            }

            letterText += "\n\nПостоянный бонус " + invoker.LabelShortCap + " теперь составляет +" + (newStacks * stepPct) + "% (уровень поглощения: " + newStacks + ") ко всем показателям эффективности организма, психочувствительности, общей скорости работы и скорости обучения.";
            if (healedHp >= 0.5f)
            {
                letterText += "\nБиопсионическая энергия жертвы также мгновенно исцелила " + PsychicRitualDef_VitalityDrain.RoundPos(healedHp) + " ед. повреждений заклинателя.";
            }
            letterText += "\n\nИ тело, и кости " + targetLabel + " растворились и были поглощены без остатка.";

            Find.LetterStack.ReceiveLetter(letterLabel, letterText, LetterDefOf.PositiveEvent, invoker, null, null, null, null, 0, true);
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void SendFallbackMessageSafe(Pawn invoker, string targetLabel, int newStacks, int stepPct)
        {
            try
            {
                if (MessageTypeDefOf.PositiveEvent != null)
                {
                    Messages.Message(
                        invoker.LabelShortCap + " поглотил(а) тело и кости " + targetLabel + ": постоянный бонус +" + (newStacks * stepPct) + "%!",
                        invoker,
                        MessageTypeDefOf.PositiveEvent,
                        true
                    );
                }
            }
            catch
            {
            }
        }

        private static float HealInvokerWithDrainedVitality(Pawn invoker, float maxHealAmount)
        {
            if (invoker == null || invoker.Dead || invoker.health == null || invoker.health.hediffSet == null || maxHealAmount <= 0.1f)
            {
                return 0f;
            }

            List<Hediff> hediffs = invoker.health.hediffSet.hediffs;
            List<Hediff_Injury> injuries = new List<Hediff_Injury>();
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null)
                {
                    continue;
                }
                if (h.TendableNow(false))
                {
                    h.Tended(1.10f, 1.25f, 1);
                }
                Hediff_Injury inj = h as Hediff_Injury;
                if (inj != null && inj.Severity > 0f && !inj.IsPermanent())
                {
                    if (inj.Bleeding)
                    {
                        injuries.Insert(0, inj);
                    }
                    else
                    {
                        injuries.Add(inj);
                    }
                }
            }

            float pool = maxHealAmount;
            float totalHealed = 0f;
            for (int i = 0; i < injuries.Count && pool > 0.05f; i++)
            {
                Hediff_Injury inj = injuries[i];
                if (inj == null || inj.Severity <= 0f)
                {
                    continue;
                }
                float amt = inj.Severity < pool ? inj.Severity : pool;
                inj.Heal(amt);
                pool -= amt;
                totalHealed += amt;
            }

            if (HediffDefOf.BloodLoss != null)
            {
                Hediff bl = invoker.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss, false);
                if (bl != null && bl.Severity > 0f)
                {
                    float next = bl.Severity - 0.30f;
                    bl.Severity = next > 0f ? next : 0f;
                }
            }

            return totalHealed;
        }

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Defs.Look(ref invokerRole, "invokerRole");
            Scribe_Defs.Look(ref targetRole, "targetRole");
            Scribe_References.Look(ref cachedInvoker, "cachedInvoker", false);
            Scribe_References.Look(ref cachedTarget, "cachedTarget", false);
            Scribe_Values.Look(ref brainDamageRange, "brainDamageRange", default(FloatRange), false);
            Scribe_Values.Look(ref bonusPerStackPercent, "bonusPerStackPercent", 0.10f, false);
            Scribe_Values.Look(ref maxAbsorbedStacks, "maxAbsorbedStacks", 10, false);
            Scribe_Values.Look(ref maxDeathRefusalStacks, "maxDeathRefusalStacks", 15, false);
            Scribe_Values.Look(ref victimDebuffDays, "victimDebuffDays", 15f, false);
            Scribe_Values.Look(ref outcomeApplied, "outcomeApplied", false, false);
        }
    }
}
