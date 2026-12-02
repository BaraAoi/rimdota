using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI.Group;

namespace HostileEntropyDump
{
    public class PsychicRitualDef_VitalityDrain : PsychicRitualDef_InvocationCircle
    {
        public const string AbsorbedHediffDefName = "Hediff_AbsorbedVitality";
        public const string DrainedHediffDefName = "Hediff_VitalityDrained";

        public FloatRange brainDamageRange = new FloatRange(3f, 6f);
        public float bonusPerStackPercent = 0.10f;
        public int maxAbsorbedStacks = 10;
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
            if (existing == null || existing.Severity <= 0.01f)
            {
                return 0;
            }
            int s = RoundPos(existing.Severity);
            if (s < 1) s = 1;
            if (s > 100) s = 100;
            return s;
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
            list.Add(new PsychicRitualToil_VitalityDrain(
                InvokerRole,
                TargetRole,
                brainDamageRange,
                bonusPerStackPercent,
                maxAbsorbedStacks,
                victimDebuffDays
            ));
            list.Add(new PsychicRitualToil_TargetCleanup(InvokerRole, TargetRole));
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
                issues.Add("Заклинатель не может поглотить собственную жизненную силу.");
            }

            int maxStacks = maxAbsorbedStacks > 0 ? maxAbsorbedStacks : 10;
            int stepPct = RoundPos((bonusPerStackPercent > 0f ? bonusPerStackPercent : 0.10f) * 100f);
            if (invoker != null && GetAbsorbedStacks(invoker) >= maxStacks)
            {
                issues.Add(invoker.LabelShortCap + " уже достиг(ла) предела поглощённой жизненной силы (" + maxStacks + " чел., +" + (maxStacks * stepPct) + "%).");
            }

            if (target != null)
            {
                if (target.RaceProps == null || !target.RaceProps.Humanlike)
                {
                    issues.Add("Жертвой ритуала должен быть человек.");
                }
                else if (IsVictimAlreadyDrained(target))
                {
                    issues.Add("Жизненная сила " + target.LabelShortCap + " уже истощена предыдущим ритуалом.");
                }
            }

            return issues;
        }

        public override TaggedString OutcomeDescription(FloatRange qualityRange, string qualityNumber, PsychicRitualRoleAssignments assignments)
        {
            int maxStacks = maxAbsorbedStacks > 0 ? maxAbsorbedStacks : 10;
            int stepPct = RoundPos((bonusPerStackPercent > 0f ? bonusPerStackPercent : 0.10f) * 100f);
            float quality = Clamp01(qualityRange.min);
            int healHp = RoundPos(20f + 40f * quality);

            Pawn invoker = (assignments != null && InvokerRole != null) ? assignments.FirstAssignedPawn(InvokerRole) : null;
            Pawn target = (assignments != null && TargetRole != null) ? assignments.FirstAssignedPawn(TargetRole) : null;

            string result;
            if (invoker != null)
            {
                int curStacks = GetAbsorbedStacks(invoker);
                int nextStacks = curStacks + 1;
                if (nextStacks > maxStacks) nextStacks = maxStacks;
                int curPct = curStacks * stepPct;
                int nextPct = nextStacks * stepPct;

                result = invoker.LabelShortCap + " навсегда поглотит жизненную силу жертвы (+" + stepPct + "% за человека): " +
                         "общий бонус ко всем показателям эффективности организма, общей скорости работы и скорости обучения вырастет с +" +
                         curPct + "% до +" + nextPct + "% (" + nextStacks + " из " + maxStacks + " чел.).\n\n" +
                         "Дополнительно при текущем качестве ритуала заклинатель мгновенно восстановит до " + healHp + " ед. здоровья.";
            }
            else
            {
                result = "Заклинатель навсегда получит +" + stepPct + "% ко всем показателям эффективности организма, общей скорости работы и скорости обучения за поглощённого человека (суммируется до " + maxStacks + " чел. / +" + (maxStacks * stepPct) + "%), а также восстановит до " + healHp + " ед. здоровья.";
            }

            string targetName = target != null ? target.LabelShortCap : "Жертва";
            result += "\n\n" + targetName + " получит психическую травму мозга, впадёт в тёмную кому и получит истощение жизненной силы на " + RoundPos(victimDebuffDays) + " дн.";

            return result;
        }
    }

    public class PsychicRitualToil_VitalityDrain : PsychicRitualToil
    {
        public PsychicRitualRoleDef invokerRole;
        public PsychicRitualRoleDef targetRole;
        public FloatRange brainDamageRange = new FloatRange(3f, 6f);
        public float bonusPerStackPercent = 0.10f;
        public int maxAbsorbedStacks = 10;
        public float victimDebuffDays = 15f;

        protected PsychicRitualToil_VitalityDrain()
        {
        }

        public PsychicRitualToil_VitalityDrain(
            PsychicRitualRoleDef invokerRole,
            PsychicRitualRoleDef targetRole,
            FloatRange brainDamageRange,
            float bonusPerStackPercent,
            int maxAbsorbedStacks,
            float victimDebuffDays)
        {
            this.invokerRole = invokerRole;
            this.targetRole = targetRole;
            this.brainDamageRange = brainDamageRange;
            this.bonusPerStackPercent = bonusPerStackPercent;
            this.maxAbsorbedStacks = maxAbsorbedStacks;
            this.victimDebuffDays = victimDebuffDays;
        }

        public override void Start(PsychicRitual psychicRitual, PsychicRitualGraph parent)
        {
            base.Start(psychicRitual, parent);
            if (psychicRitual == null || psychicRitual.assignments == null)
            {
                return;
            }

            Pawn invoker = invokerRole != null ? psychicRitual.assignments.FirstAssignedPawn(invokerRole) : null;
            Pawn target = targetRole != null ? psychicRitual.assignments.FirstAssignedPawn(targetRole) : null;
            if (invoker == null || target == null)
            {
                return;
            }

            ApplyOutcome(psychicRitual, invoker, target);
        }

        public void ApplyOutcome(PsychicRitual psychicRitual, Pawn invoker, Pawn target)
        {
            float quality = psychicRitual != null ? PsychicRitualDef_VitalityDrain.Clamp01(psychicRitual.PowerPercent) : 0.5f;
            int maxStacks = maxAbsorbedStacks > 0 ? maxAbsorbedStacks : 10;
            int stepPct = PsychicRitualDef_VitalityDrain.RoundPos((bonusPerStackPercent > 0f ? bonusPerStackPercent : 0.10f) * 100f);

            // 1. Вытягиваем жизненную силу из жертвы (психическая травма мозга + тёмный шок + истощение)
            if (!target.Dead && target.health != null && target.health.hediffSet != null)
            {
                BodyPartRecord brain = target.health.hediffSet.GetBrain();
                if (brain != null && DamageDefOf.Psychic != null)
                {
                    // Чем выше качество ритуала, тем точнее извлечение жизненной силы
                    float rawBrainDmg = brainDamageRange.RandomInRange * (1.15f - 0.30f * quality);
                    if (rawBrainDmg < 1.5f)
                    {
                        rawBrainDmg = 1.5f;
                    }
                    CombatPsycastUtility.ApplyDamageToPartSafe(target, DamageDefOf.Psychic, rawBrainDmg, 2f, invoker, brain, true);
                }
            }

            if (!target.Dead && target.health != null && target.health.hediffSet != null)
            {
                if (HediffDefOf.DarkPsychicShock != null)
                {
                    Hediff shock = HediffMaker.MakeHediff(HediffDefOf.DarkPsychicShock, target, null);
                    if (shock != null)
                    {
                        target.health.AddHediff(shock, null, null, null);
                    }
                }

                HediffDef drainedDef = DefDatabase<HediffDef>.GetNamedSilentFail(PsychicRitualDef_VitalityDrain.DrainedHediffDefName);
                if (drainedDef != null)
                {
                    int debuffTicks = PsychicRitualDef_VitalityDrain.RoundPos((victimDebuffDays > 0.5f ? victimDebuffDays : 15f) * 60000f);
                    Hediff existingDrained = target.health.hediffSet.GetFirstHediffOfDef(drainedDef, false);
                    if (existingDrained != null)
                    {
                        CombatPsycastUtility.SetDisappearsTicks(existingDrained, debuffTicks);
                    }
                    else
                    {
                        Hediff createdDrained = HediffMaker.MakeHediff(drainedDef, target, null);
                        if (createdDrained != null)
                        {
                            CombatPsycastUtility.SetDisappearsTicks(createdDrained, debuffTicks);
                            target.health.AddHediff(createdDrained, null, null, null);
                        }
                    }
                }

                if (target.needs != null && target.needs.mood != null && target.needs.mood.thoughts != null && target.needs.mood.thoughts.memories != null)
                {
                    if (ThoughtDefOf.PsychicRitualVictim != null)
                    {
                        target.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.PsychicRitualVictim, null, null);
                    }
                    if (ThoughtDefOf.UsedMeForPsychicRitual != null && psychicRitual != null && psychicRitual.assignments != null)
                    {
                        foreach (Pawn participant in psychicRitual.assignments.AllAssignedPawns)
                        {
                            if (participant != null && participant != target)
                            {
                                target.needs.mood.thoughts.memories.TryGainMemory(ThoughtDefOf.UsedMeForPsychicRitual, participant, null);
                            }
                        }
                    }
                }
            }

            // 2. Передаём поглощённую жизненную силу заклинателю (+10% эффективности всего и скорости обучения за человека)
            int prevStacks = PsychicRitualDef_VitalityDrain.GetAbsorbedStacks(invoker);
            int newStacks = prevStacks;
            if (!invoker.Dead && invoker.health != null && invoker.health.hediffSet != null)
            {
                HediffDef absorbedDef = DefDatabase<HediffDef>.GetNamedSilentFail(PsychicRitualDef_VitalityDrain.AbsorbedHediffDefName);
                if (absorbedDef != null)
                {
                    Hediff existingAbsorbed = invoker.health.hediffSet.GetFirstHediffOfDef(absorbedDef, false);
                    if (existingAbsorbed == null)
                    {
                        newStacks = 1;
                        Hediff createdAbsorbed = HediffMaker.MakeHediff(absorbedDef, invoker, null);
                        if (createdAbsorbed != null)
                        {
                            createdAbsorbed.Severity = 1f;
                            invoker.health.AddHediff(createdAbsorbed, null, null, null);
                        }
                    }
                    else
                    {
                        newStacks = prevStacks + 1;
                        if (newStacks > maxStacks)
                        {
                            newStacks = maxStacks;
                        }
                        existingAbsorbed.Severity = newStacks;
                    }
                }
            }

            // 3. Мгновенное восстановление ран и кровопотери заклинателя жизненной силой жертвы
            float healedHp = HealInvokerWithDrainedVitality(invoker, 20f + 40f * quality);

            // 4. Визуальные эффекты на карте
            Map map = invoker.MapHeld != null ? invoker.MapHeld : (psychicRitual != null ? psychicRitual.Map : null);
            if (map != null)
            {
                if (target.Spawned && target.Map == map && FleckDefOf.LineEMP != null && invoker.Spawned && invoker.Map == map)
                {
                    FleckMaker.ConnectingLine(target.DrawPos, invoker.DrawPos, FleckDefOf.LineEMP, map, 1.45f);
                }
                if (invoker.Spawned && invoker.Map == map)
                {
                    if (FleckDefOf.HealingCross != null)
                    {
                        FleckMaker.ThrowMetaIcon(invoker.Position, map, FleckDefOf.HealingCross, 0.42f);
                    }
                    MoteMaker.ThrowText(
                        invoker.DrawPos,
                        map,
                        "+" + stepPct + "% жизненная сила! (всего +" + (newStacks * stepPct) + "%)",
                        new Color(0.95f, 0.32f, 0.48f),
                        3.2f
                    );
                }
            }

            // 5. Ванильные последствия Anomaly (казнь при гибели пленника, чувство вины от тёмного ритуала и письмо)
            if (target.Dead)
            {
                PsychicRitualUtility.RegisterAsExecutionIfPrisoner(target, invoker);
            }

            if (psychicRitual != null && psychicRitual.def != null && psychicRitual.Map != null && psychicRitual.Map.mapPawns != null)
            {
                List<Pawn> freeColonists = psychicRitual.Map.mapPawns.FreeColonistsSpawned;
                if (freeColonists != null)
                {
                    List<Pawn> guiltRecipients = new List<Pawn>(freeColonists.Count);
                    for (int i = 0; i < freeColonists.Count; i++)
                    {
                        Pawn col = freeColonists[i];
                        if (col != null && col != target)
                        {
                            guiltRecipients.Add(col);
                        }
                    }
                    PsychicRitualUtility.AddPsychicRitualGuiltToPawns(psychicRitual.def, guiltRecipients);
                }
            }

            if (Current.Game != null && Find.LetterStack != null && LetterDefOf.PositiveEvent != null)
            {
                string ritualLabel = (psychicRitual != null && psychicRitual.def != null && !string.IsNullOrEmpty(psychicRitual.def.label))
                    ? psychicRitual.def.label
                    : "поглощение жизненной силы";
                string letterLabel = "Ритуал завершён: " + ritualLabel;
                string letterText = invoker.LabelShortCap + " провёл(а) тёмный ритуал за биоферрит и поглотил(а) жизненную силу " + target.LabelShortCap + ".\n\n" +
                                    "Постоянный бонус " + invoker.LabelShortCap + " теперь составляет +" + (newStacks * stepPct) + "% (поглощено людей: " + newStacks + ") ко всем показателям эффективности организма, общей скорости работы и скорости обучения.";
                if (healedHp >= 0.5f)
                {
                    letterText += "\nЖизненная энергия жертвы также мгновенно исцелила " + PsychicRitualDef_VitalityDrain.RoundPos(healedHp) + " ед. повреждений заклинателя.";
                }
                if (target.Dead)
                {
                    letterText += "\n\n" + target.LabelShortCap + " не пережил(а) извлечение жизненной силы — мозг жертвы разрушен психическим импульсом.";
                }
                else
                {
                    letterText += "\n\n" + target.LabelShortCap + " выжил(а), но впал(а) в тёмную психическую кому с тяжёлым истощением жизненной силы.";
                }

                List<Pawn> lookPawns = new List<Pawn>(2);
                lookPawns.Add(invoker);
                lookPawns.Add(target);
                Find.LetterStack.ReceiveLetter(letterLabel, letterText, LetterDefOf.PositiveEvent, new LookTargets(lookPawns), null, null, null, null, 0, true);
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
            Scribe_Values.Look(ref brainDamageRange, "brainDamageRange", default(FloatRange), false);
            Scribe_Values.Look(ref bonusPerStackPercent, "bonusPerStackPercent", 0.10f, false);
            Scribe_Values.Look(ref maxAbsorbedStacks, "maxAbsorbedStacks", 10, false);
            Scribe_Values.Look(ref victimDebuffDays, "victimDebuffDays", 15f, false);
        }
    }
}
