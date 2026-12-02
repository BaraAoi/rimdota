using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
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
            if (existing == null || existing.Severity <= 0.005f)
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

            // Убираем завершающую паузу PsychicRitualToil_Wait(120), чтобы поглощение срабатывало
            // мгновенно в момент завершения призыва — до того, как участники прервут ритуальную позу или покинут круг.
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
                issues.Add("Рабы не считаются за пешек поселения и не могут проводить ритуал или получать поглощённую жизненную силу.");
            }

            int maxStacks = maxAbsorbedStacks > 0 ? maxAbsorbedStacks : 10;
            int stepPct = RoundPos((bonusPerStackPercent > 0f ? bonusPerStackPercent : 0.10f) * 100f);
            if (invoker != null && GetAbsorbedStacks(invoker) >= maxStacks)
            {
                issues.Add(invoker.LabelShortCap + " уже достиг(ла) предела поглощённой жизненной силы (" + maxStacks + " чел., +" + (maxStacks * stepPct) + "%).");
            }

            if (target != null && (target.RaceProps == null || !target.RaceProps.Humanlike))
            {
                issues.Add("Жертвой ритуала должен быть человек (гуманоид).");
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
                         "общий бонус ко всем показателям эффективности организма, психочувствительности, общей скорости работы и скорости обучения вырастет с +" +
                         curPct + "% до +" + nextPct + "% (" + nextStacks + " из " + maxStacks + " чел.).\n\n" +
                         "Дополнительно при текущем качестве ритуала заклинатель мгновенно восстановит до " + healHp + " ед. здоровья.";
            }
            else
            {
                result = "Заклинатель навсегда получит +" + stepPct + "% ко всем показателям эффективности организма, психочувствительности, общей скорости работы и скорости обучения за поглощённого человека (суммируется до " + maxStacks + " чел. / +" + (maxStacks * stepPct) + "%), а также восстановит до " + healHp + " ед. здоровья.";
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
            float victimDebuffDays)
        {
            this.invokerRole = invokerRole;
            this.targetRole = targetRole;
            this.cachedInvoker = initialInvoker;
            this.cachedTarget = initialTarget;
            this.brainDamageRange = brainDamageRange;
            this.bonusPerStackPercent = bonusPerStackPercent;
            this.maxAbsorbedStacks = maxAbsorbedStacks;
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

            // Сначала аккуратно освобождаем всех участников и постройки от ритуального Lord,
            // чтобы последующая гибель и полное поглощение тела и костей жертвы не сбивали завершение ритуала.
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
            int maxStacks = maxAbsorbedStacks > 0 ? maxAbsorbedStacks : 10;
            int stepPct = PsychicRitualDef_VitalityDrain.RoundPos((bonusPerStackPercent > 0f ? bonusPerStackPercent : 0.10f) * 100f);

            // 1. Гарантированно передаём поглощённую жизненную силу заклинателю (+10% эффективности всего и обучения за человека) + лечим его
            int newStacks = PsychicRitualDef_VitalityDrain.GetAbsorbedStacks(invoker);
            float healedHp = 0f;
            try
            {
                newStacks = GrantInvokerAbsorbedVitality(invoker, maxStacks);
                healedHp = HealInvokerWithDrainedVitality(invoker, 20f + 40f * quality);
            }
            catch (Exception ex)
            {
                Log.Error("[HostileEntropyDump] Ошибка при усилении заклинателя в ритуале поглощения жизненной силы: " + ex);
            }

            // 2. Визуальные эффекты биопсионического поглощения на карте
            try
            {
                SpawnAbsorptionVfxSafe(map, invoker, targetCell, targetDrawPos, targetWasSpawned, stepPct, newStacks);
            }
            catch (Exception ex)
            {
                Log.Warning("[HostileEntropyDump] Предупреждение VFX ритуала поглощения жизненной силы: " + ex.Message);
            }

            // 3. Последствия тёмного ритуала Anomaly (казнь пленника и чувство вины поселенцев) до уничтожения тела жертвы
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
                RecordRitualGuiltSafe(ritualDef, map, target);
            }
            catch (Exception ex)
            {
                Log.Warning("[HostileEntropyDump] Предупреждение наложения чувства вины за тёмный ритуал: " + ex.Message);
            }

            // 4. Полное поглощение и тела, и костей жертвы без остатка (экипировка падает на землю)
            try
            {
                AbsorbVictimBodyAndBones(target, invoker, map, targetCell);
            }
            catch (Exception ex)
            {
                Log.Error("[HostileEntropyDump] Ошибка при поглощении тела и костей жертвы: " + ex);
            }

            // 5. Уведомление и письмо об успешном поглощении
            try
            {
                SendCompletionLetterSafe(ritualDef, invoker, targetLabel, newStacks, stepPct, healedHp);
            }
            catch (Exception ex)
            {
                Log.Warning("[HostileEntropyDump] Предупреждение отправки письма ритуала: " + ex.Message);
                SendFallbackMessageSafe(invoker, targetLabel, newStacks, stepPct);
            }

            Log.Message("[HostileEntropyDump] Ритуал «Поглощение жизненной силы» успешно завершён: " +
                        invoker.LabelShortCap + " поглотил(а) тело и кости " + targetLabel +
                        " (поглощено людей: " + newStacks + ", постоянный бонус: +" + (newStacks * stepPct) + "%).");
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
        private static int GrantInvokerAbsorbedVitality(Pawn invoker, int maxStacks)
        {
            int prevStacks = PsychicRitualDef_VitalityDrain.GetAbsorbedStacks(invoker);
            int newStacks = prevStacks;
            if (invoker == null || invoker.Dead || SlaveExclusionUtility.IsSlavePawn(invoker) || invoker.health == null || invoker.health.hediffSet == null)
            {
                return newStacks;
            }

            HediffDef absorbedDef = DefDatabase<HediffDef>.GetNamedSilentFail(PsychicRitualDef_VitalityDrain.AbsorbedHediffDefName);
            if (absorbedDef == null)
            {
                Log.Error("[HostileEntropyDump] Не найден HediffDef '" + PsychicRitualDef_VitalityDrain.AbsorbedHediffDefName + "'.");
                return newStacks;
            }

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

            return newStacks;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void SpawnAbsorptionVfxSafe(
            Map map,
            Pawn invoker,
            IntVec3 targetCell,
            Vector3 targetDrawPos,
            bool targetWasSpawned,
            int stepPct,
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
                MoteMaker.ThrowText(
                    invoker.DrawPos,
                    map,
                    "+" + stepPct + "% жизненная сила! (всего +" + (newStacks * stepPct) + "%)",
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
        private static void RecordRitualGuiltSafe(PsychicRitualDef ritualDef, Map map, Pawn target)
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
                if (col != null && col != target && !col.Dead)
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

            // Убираем отказ от смерти (DeathRefusal), чтобы полностью поглощённое тело не могло воскреснуть из пустоты
            RemoveDeathRefusalSafe(target);

            // Сбрасываем неорганическую одежду, броню, оружие и предметы на землю в круге ритуала —
            // поглощаются именно плоть, тело и кости жертвы
            StripVictimSafe(target);

            // Убиваем жертву корректно через движок RimWorld, чтобы обновились все связи, панели и статусы
            if (!target.Dead)
            {
                KillVictimSafe(target, invoker);
            }

            // Полностью уничтожаем труп и скелет/кости жертвы без остатка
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
                if (h != null && h.def != null && !string.IsNullOrEmpty(h.def.defName) &&
                    h.def.defName.StartsWith("DeathRefusal", StringComparison.Ordinal))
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
            // 1. Прямая ссылка target.Corpse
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

            // 2. Дополнительная проверка клетки ритуала на случай нестандартного спавна трупа у модовых рас (AlienRaces)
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

            // 3. Если модовая раса не создала Corpse и оставила сам объект Pawn на карте — удаляем без следа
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
            int newStacks,
            int stepPct,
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
            string letterText = invoker.LabelShortCap + " завершил(а) тёмный ритуал за биоферрит и полностью поглотил(а) жизненную силу, плоть и кости " + targetLabel + ".\n\n" +
                                "Постоянный бонус " + invoker.LabelShortCap + " теперь составляет +" + (newStacks * stepPct) + "% (поглощено людей: " + newStacks + ") ко всем показателям эффективности организма, психочувствительности, общей скорости работы и скорости обучения.";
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
            Scribe_Values.Look(ref victimDebuffDays, "victimDebuffDays", 15f, false);
            Scribe_Values.Look(ref outcomeApplied, "outcomeApplied", false, false);
        }
    }
}
