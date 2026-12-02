using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace HostileEntropyDump
{
    public class CompProperties_AbilityPsychicHeal : CompProperties_AbilityEffect
    {
        public int requiredPsylinkLevel = 2;
        public float baseHealAmount = 24f;
        public float bloodLossReduction = 0.25f;
        public float baseTendQuality = 0.75f;

        public CompProperties_AbilityPsychicHeal()
        {
            compClass = typeof(CompAbilityEffect_PsychicHeal);
        }

        public override IEnumerable<string> ExtraStatSummary()
        {
            List<string> list = new List<string>(3);
            list.Add("Требуемый уровень пси-связи: " + requiredPsylinkLevel);
            list.Add("Базовое исцеление ран: " + ((int)(baseHealAmount + 0.5f)) + " ОЗ");
            list.Add("Снижение кровопотери: " + ((int)(bloodLossReduction * 100f + 0.5f)) + "%");
            return list;
        }
    }

    public class CompAbilityEffect_PsychicHeal : CompAbilityEffect
    {
        public new CompProperties_AbilityPsychicHeal Props
        {
            get { return (CompProperties_AbilityPsychicHeal)props; }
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
                return HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn) >= Props.requiredPsylinkLevel;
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
                if (HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn) < Props.requiredPsylinkLevel)
                {
                    reason = "Требуется пси-связь " + Props.requiredPsylinkLevel + "-го уровня";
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
            if (!base.Valid(target, throwMessages))
            {
                return false;
            }
            Pawn patient = target.Pawn;
            if (patient == null || patient.Dead)
            {
                return false;
            }
            if (SlaveExclusionUtility.IsSlavePawn(patient))
            {
                if (throwMessages)
                {
                    Messages.Message(SlaveExclusionUtility.SlaveTargetRejectMessage, patient, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            if (patient.RaceProps == null || !patient.RaceProps.IsFlesh)
            {
                if (throwMessages)
                {
                    Messages.Message("Пси-исцеление действует только на живых органических существ.", patient, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            if (!HasHealableCondition(patient))
            {
                if (throwMessages)
                {
                    Messages.Message(patient.LabelShortCap + " не нуждается в исцелении.", patient, MessageTypeDefOf.RejectInput, false);
                }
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
            Pawn patient = target.Pawn;
            if (patient == null || patient.Dead || SlaveExclusionUtility.IsSlavePawn(patient))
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
            Pawn patient = target.Pawn;
            if (patient == null || patient.Dead || SlaveExclusionUtility.IsSlavePawn(patient))
            {
                return false;
            }
            return base.AICanTargetNow(target);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            if (parent == null || parent.pawn == null)
            {
                return;
            }
            Pawn caster = parent.pawn;
            if (SlaveExclusionUtility.IsSlavePawn(caster))
            {
                SlaveExclusionUtility.StripAllModAbilities(caster);
                return;
            }
            Pawn patient = target.Pawn;
            if (patient == null || patient.Dead || SlaveExclusionUtility.IsSlavePawn(patient) || patient.health == null || patient.health.hediffSet == null)
            {
                return;
            }

            float psychSens = caster.GetStatValue(StatDefOf.PsychicSensitivity, true, -1);
            if (psychSens < 0.5f)
            {
                psychSens = 0.5f;
            }

            int medLevel = 0;
            if (caster.skills != null)
            {
                SkillRecord medSkill = caster.skills.GetSkill(SkillDefOf.Medicine);
                if (medSkill != null && !medSkill.TotallyDisabled)
                {
                    medLevel = medSkill.Level;
                }
            }

            float medFactor = 0.85f + medLevel * 0.035f;
            float tendQuality = Props.baseTendQuality + medLevel * 0.025f;
            if (tendQuality > 1.30f)
            {
                tendQuality = 1.30f;
            }

            List<Hediff> hediffs = patient.health.hediffSet.hediffs;
            int tendedCount = 0;
            for (int i = hediffs.Count - 1; i >= 0; i--)
            {
                Hediff h = hediffs[i];
                if (h != null && h.TendableNow(false))
                {
                    h.Tended(tendQuality, 1.30f, 1);
                    tendedCount++;
                }
            }

            List<Hediff_Injury> injuries = new List<Hediff_Injury>();
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff_Injury inj = hediffs[i] as Hediff_Injury;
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

            float remainingHeal = Props.baseHealAmount * psychSens * medFactor;
            float totalHealed = 0f;
            for (int i = 0; i < injuries.Count && remainingHeal > 0.05f; i++)
            {
                Hediff_Injury inj = injuries[i];
                if (inj == null || inj.Severity <= 0f)
                {
                    continue;
                }
                float amount = inj.Severity < remainingHeal ? inj.Severity : remainingHeal;
                inj.Heal(amount);
                remainingHeal -= amount;
                totalHealed += amount;
            }

            if (HediffDefOf.BloodLoss != null)
            {
                Hediff bloodLoss = patient.health.hediffSet.GetFirstHediffOfDef(HediffDefOf.BloodLoss, false);
                if (bloodLoss != null && bloodLoss.Severity > 0f)
                {
                    float drop = Props.bloodLossReduction * psychSens;
                    float nextSev = bloodLoss.Severity - drop;
                    bloodLoss.Severity = nextSev > 0f ? nextSev : 0f;
                }
            }

            Map map = patient.Map;
            if (map != null)
            {
                if (FleckDefOf.HealingCross != null)
                {
                    FleckMaker.ThrowMetaIcon(patient.Position, map, FleckDefOf.HealingCross, 0.42f);
                }
                string moteText = null;
                if (totalHealed >= 0.5f)
                {
                    moteText = "+" + ((int)(totalHealed + 0.5f)) + " ОЗ";
                }
                else if (tendedCount > 0)
                {
                    moteText = "Залечено: " + tendedCount;
                }
                if (moteText != null)
                {
                    MoteMaker.ThrowText(patient.DrawPos, map, moteText, new Color(0.35f, 1f, 0.45f, 1f), 3.2f);
                }
            }
        }

        private static bool HasHealableCondition(Pawn pawn)
        {
            if (pawn.health == null || pawn.health.hediffSet == null)
            {
                return false;
            }
            List<Hediff> hediffs = pawn.health.hediffSet.hediffs;
            for (int i = 0; i < hediffs.Count; i++)
            {
                Hediff h = hediffs[i];
                if (h == null)
                {
                    continue;
                }
                Hediff_Injury inj = h as Hediff_Injury;
                if (inj != null && inj.Severity > 0f && !inj.IsPermanent())
                {
                    return true;
                }
                if (h.TendableNow(false))
                {
                    return true;
                }
                if (HediffDefOf.BloodLoss != null && h.def == HediffDefOf.BloodLoss && h.Severity > 0.01f)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
