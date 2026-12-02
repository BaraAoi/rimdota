using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace HostileEntropyDump
{
    public class CompProperties_AbilityVitalityPulse : CompProperties_AbilityEffect
    {
        public int requiredPsylinkLevel = 5;
        public float baseHealAmount = 16f;
        public float bloodLossReduction = 0.15f;
        public float baseTendQuality = 0.70f;
        public int baseBuffDurationTicks = 9000;
        public string buffHediffDefName = "Hediff_BioPsychicSurge";

        public CompProperties_AbilityVitalityPulse()
        {
            compClass = typeof(CompAbilityEffect_VitalityPulse);
        }

        public override IEnumerable<string> ExtraStatSummary()
        {
            List<string> list = new List<string>(4);
            list.Add("Требуемый уровень пси-связи: " + requiredPsylinkLevel);
            list.Add("Групповое исцеление союзников: ~" + ((int)(baseHealAmount + 0.5f)) + " ОЗ + перевязка ран");
            list.Add("Снятие состояний: оглушение, пси-шок и психическая кома");
            list.Add("Бафф «Биопсионический тонус»: боль x25%, кровотечение x50%, +15% сознания/движения");
            return list;
        }
    }

    public class CompAbilityEffect_VitalityPulse : CompAbilityEffect
    {
        public new CompProperties_AbilityVitalityPulse Props
        {
            get { return (CompProperties_AbilityVitalityPulse)props; }
        }

        public override bool ShouldHideGizmo
        {
            get
            {
                return parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn);
            }
        }

        public override bool CanCast
        {
            get
            {
                if (!base.CanCast || parent == null || parent.pawn == null)
                {
                    return false;
                }
                if (SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    return false;
                }
                int req = Props != null ? Props.requiredPsylinkLevel : 5;
                return HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn) >= req;
            }
        }

        public override bool GizmoDisabled(out string reason)
        {
            if (parent != null && parent.pawn != null)
            {
                if (SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    reason = SlaveExclusionUtility.SlaveCasterRejectMessage;
                    return true;
                }
                int req = Props != null ? Props.requiredPsylinkLevel : 5;
                int cur = HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn);
                if (cur < req)
                {
                    reason = "Требуется " + req + "-й уровень пси-связи (сейчас " + cur + ").";
                    return true;
                }
            }
            return base.GizmoDisabled(out reason);
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            if (!target.HasThing)
            {
                return target.IsValid;
            }

            if (!base.Valid(target, throwMessages))
            {
                return false;
            }

            Pawn pawn = target.Pawn;
            if (pawn == null || pawn.Dead)
            {
                return false;
            }
            if (SlaveExclusionUtility.IsSlavePawn(pawn))
            {
                if (throwMessages)
                {
                    Messages.Message(SlaveExclusionUtility.SlaveTargetRejectMessage, pawn, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            if (pawn.RaceProps == null || !pawn.RaceProps.IsFlesh)
            {
                return false;
            }
            if (parent != null && parent.pawn != null && pawn.HostileTo(parent.pawn))
            {
                if (throwMessages)
                {
                    Messages.Message("Импульс жизнестойкости действует только на союзников и невраждебных существ.", pawn, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            if (pawn.GetStatValue(StatDefOf.PsychicSensitivity, true, -1) <= 0.0001f)
            {
                return false;
            }
            return true;
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            if (!target.HasThing)
            {
                return target.IsValid;
            }
            Pawn pawn = target.Pawn;
            if (pawn != null && SlaveExclusionUtility.IsSlavePawn(pawn))
            {
                return false;
            }
            return base.CanApplyOn(target, dest);
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            Pawn pawn = target.Pawn;
            if (pawn != null && SlaveExclusionUtility.IsSlavePawn(pawn))
            {
                return false;
            }
            return base.AICanTargetNow(target);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Pawn caster = parent != null ? parent.pawn : null;
            if (caster != null && SlaveExclusionUtility.IsSlavePawn(caster))
            {
                SlaveExclusionUtility.StripAllModAbilities(caster);
                return;
            }
            Pawn pawn = target.Pawn;
            if (pawn == null || pawn.Dead || SlaveExclusionUtility.IsSlavePawn(pawn) || pawn.health == null || pawn.health.hediffSet == null)
            {
                return;
            }
            if (caster != null && pawn.HostileTo(caster))
            {
                return;
            }

            float casterSensitivity = 1f;
            int medLevel = 10;
            if (caster != null)
            {
                float cs = caster.GetStatValue(StatDefOf.PsychicSensitivity, true, -1);
                if (cs > 0.25f)
                {
                    casterSensitivity = cs;
                }
                if (caster.skills != null)
                {
                    SkillRecord medSkill = caster.skills.GetSkill(SkillDefOf.Medicine);
                    if (medSkill != null && !medSkill.TotallyDisabled)
                    {
                        medLevel = medSkill.Level;
                    }
                }
            }

            float targetSensitivity = pawn.GetStatValue(StatDefOf.PsychicSensitivity, true, -1);
            if (targetSensitivity <= 0.0001f)
            {
                return;
            }
            float clampedTargetSens = targetSensitivity < 0.4f ? 0.4f : targetSensitivity;

            // 1. Снимаем оглушение, психическую кому и психический шок (прямая связка с переносом перегрева!)
            if (pawn.stances != null && pawn.stances.stunner != null)
            {
                pawn.stances.stunner.StopStun();
            }

            HediffDef comaDef = DefDatabase<HediffDef>.GetNamedSilentFail("PsychicComa");
            if (comaDef != null)
            {
                Hediff coma = pawn.health.hediffSet.GetFirstHediffOfDef(comaDef, false);
                if (coma != null)
                {
                    pawn.health.RemoveHediff(coma);
                }
            }

            HediffDef shockDef = DefDatabase<HediffDef>.GetNamedSilentFail("PsychicShock");
            if (shockDef != null)
            {
                Hediff shock = pawn.health.hediffSet.GetFirstHediffOfDef(shockDef, false);
                if (shock != null)
                {
                    pawn.health.RemoveHediff(shock);
                }
            }

            // 2. Перевязка кровоточащих ран и групповое подлечивание свежих повреждений
            float baseTend = Props != null ? Props.baseTendQuality : 0.70f;
            float tendQuality = baseTend + medLevel * 0.025f;
            if (tendQuality > 1.25f)
            {
                tendQuality = 1.25f;
            }

            float baseHeal = Props != null ? Props.baseHealAmount : 16f;
            float medMult = 0.8f + medLevel * 0.035f;
            float healPool = baseHeal * casterSensitivity * clampedTargetSens * medMult;

            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            List<Hediff> tendTargets = new List<Hediff>();
            List<Hediff_Injury> injuryTargets = new List<Hediff_Injury>();

            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null)
                {
                    continue;
                }
                if ((h.Bleeding || h is Hediff_Injury) && h.TendableNow(false))
                {
                    tendTargets.Add(h);
                }
                Hediff_Injury inj = h as Hediff_Injury;
                if (inj != null && !inj.IsPermanent() && inj.Severity > 0f)
                {
                    if (inj.Bleeding)
                    {
                        injuryTargets.Insert(0, inj);
                    }
                    else
                    {
                        injuryTargets.Add(inj);
                    }
                }
            }

            for (int i = 0; i < tendTargets.Count; i++)
            {
                tendTargets[i].Tended(tendQuality, 1.25f, i);
            }

            for (int i = 0; i < injuryTargets.Count && healPool > 0.01f; i++)
            {
                Hediff_Injury inj = injuryTargets[i];
                if (inj == null || inj.Severity <= 0f)
                {
                    continue;
                }
                float sev = inj.Severity;
                float toHeal = sev < healPool ? sev : healPool;
                inj.Heal(toHeal);
                healPool -= toHeal;
            }

            if (HediffDefOf.BloodLoss != null)
            {
                Hediff bloodLoss = pawn.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss, false);
                if (bloodLoss != null && bloodLoss.Severity > 0f)
                {
                    float baseBl = Props != null ? Props.bloodLossReduction : 0.15f;
                    float blRed = baseBl * casterSensitivity;
                    float nextSev = bloodLoss.Severity - blRed;
                    bloodLoss.Severity = nextSev > 0f ? nextSev : 0f;
                }
            }

            // 3. Накладываем/обновляем бафф «Биопсионический тонус» (поднимает упавших от болевого шока!)
            string buffName = (Props != null && Props.buffHediffDefName != null) ? Props.buffHediffDefName : "Hediff_BioPsychicSurge";
            HediffDef buffDef = DefDatabase<HediffDef>.GetNamedSilentFail(buffName);
            if (buffDef != null)
            {
                int baseTicks = Props != null ? Props.baseBuffDurationTicks : 9000;
                int finalTicks = (int)(baseTicks * clampedTargetSens);
                if (finalTicks < 1800)
                {
                    finalTicks = 1800;
                }

                Hediff existingBuff = pawn.health.hediffSet.GetFirstHediffOfDef(buffDef, false);
                if (existingBuff != null)
                {
                    SetDisappearsTicks(existingBuff, finalTicks);
                }
                else
                {
                    Hediff created = HediffMaker.MakeHediff(buffDef, pawn, null);
                    if (created != null)
                    {
                        SetDisappearsTicks(created, finalTicks);
                        pawn.health.AddHediff(created, null, null, null);
                    }
                }
            }

            if (pawn.Map != null)
            {
                FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.HealingCross);
                MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, "+Биотонус", new Color(0.35f, 0.96f, 1f), 2.5f);
            }
        }

        private static void SetDisappearsTicks(Hediff hediff, int ticks)
        {
            HediffWithComps hwc = hediff as HediffWithComps;
            if (hwc == null || hwc.comps == null)
            {
                return;
            }
            for (int i = 0; i < hwc.comps.Count; i++)
            {
                HediffComp_Disappears disp = hwc.comps[i] as HediffComp_Disappears;
                if (disp != null)
                {
                    disp.ticksToDisappear = ticks;
                    disp.disappearsAfterTicks = ticks;
                }
            }
        }
    }
}
