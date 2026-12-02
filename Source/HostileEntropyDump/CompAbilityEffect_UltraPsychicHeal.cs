using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace HostileEntropyDump
{
    public class CompProperties_AbilityUltraPsychicHeal : CompProperties_AbilityEffect
    {
        public int requiredPsylinkLevel = 6;
        public bool restoreMissingParts = true;
        public bool curePermanentScars = true;
        public bool cureChronicAndDiseases = true;

        public CompProperties_AbilityUltraPsychicHeal()
        {
            compClass = typeof(CompAbilityEffect_UltraPsychicHeal);
        }

        public override IEnumerable<string> ExtraStatSummary()
        {
            List<string> list = new List<string>(2);
            list.Add("Требуемый уровень пси-связи: " + requiredPsylinkLevel);
            list.Add("Восстановление: утраченные органы/конечности, шрамы, раны и недуги");
            return list;
        }
    }

    public class CompAbilityEffect_UltraPsychicHeal : CompAbilityEffect
    {
        public new CompProperties_AbilityUltraPsychicHeal Props
        {
            get { return (CompProperties_AbilityUltraPsychicHeal)props; }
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
                int req = Props != null ? Props.requiredPsylinkLevel : 6;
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
                int req = Props != null ? Props.requiredPsylinkLevel : 6;
                int cur = HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn);
                if (cur < req)
                {
                    reason = "Требуется " + req + "-й (максимальный) уровень пси-связи (сейчас " + cur + ").";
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
                if (throwMessages)
                {
                    Messages.Message("Ультра-исцеление действует только на живых органических существ.", pawn, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            if (!HasAnythingToUltraHeal(pawn))
            {
                if (throwMessages)
                {
                    Messages.Message("Цель полностью здорова: нет шрамов, утраченных органов, ран или недугов.", pawn, MessageTypeDefOf.RejectInput, false);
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
            Pawn pawn = target.Pawn;
            if (pawn == null || pawn.Dead || SlaveExclusionUtility.IsSlavePawn(pawn))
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
            if (pawn == null || pawn.Dead || SlaveExclusionUtility.IsSlavePawn(pawn))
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

            bool doParts = Props == null || Props.restoreMissingParts;
            bool doScars = Props == null || Props.curePermanentScars;
            bool doDiseases = Props == null || Props.cureChronicAndDiseases;

            int restoredPartsCount = 0;
            int scarsRemovedCount = 0;
            int woundsHealedCount = 0;
            int ailmentsCuredCount = 0;

            // 1. Восстановление всех утраченных естественных органов и конечностей (не затрагивая бионику/импланты)
            if (doParts)
            {
                for (int guard = 0; guard < 48; guard++)
                {
                    List<Hediff_MissingPart> missingAncestors = pawn.health.hediffSet.GetMissingPartsCommonAncestors();
                    if (missingAncestors == null || missingAncestors.Count == 0)
                    {
                        break;
                    }
                    BodyPartRecord partToRestore = null;
                    for (int i = 0; i < missingAncestors.Count; i++)
                    {
                        Hediff_MissingPart mp = missingAncestors[i];
                        if (mp != null && mp.Part != null && !pawn.health.hediffSet.PartOrAnyAncestorHasDirectlyAddedParts(mp.Part))
                        {
                            partToRestore = mp.Part;
                            break;
                        }
                    }
                    if (partToRestore == null)
                    {
                        break;
                    }
                    pawn.health.RestorePart(partToRestore);
                    restoredPartsCount++;
                }
            }

            // 2. Снятие всех шрамов (включая шрамы мозга и глаз) и мгновенное заживление свежих ран
            List<Hediff> allHediffs = pawn.health.hediffSet.hediffs;
            List<Hediff_Injury> injuries = new List<Hediff_Injury>();
            for (int i = 0; i < allHediffs.Count; i++)
            {
                Hediff_Injury inj = allHediffs[i] as Hediff_Injury;
                if (inj != null)
                {
                    injuries.Add(inj);
                }
            }

            for (int i = 0; i < injuries.Count; i++)
            {
                Hediff_Injury inj = injuries[i];
                if (inj == null || !pawn.health.hediffSet.hediffs.Contains(inj))
                {
                    continue;
                }
                if (inj.IsPermanent())
                {
                    if (doScars && inj.def != null && inj.def.everCurableByItem)
                    {
                        pawn.health.RemoveHediff(inj);
                        scarsRemovedCount++;
                    }
                }
                else
                {
                    pawn.health.RemoveHediff(inj);
                    woundsHealedCount++;
                }
            }

            // 3. Исцеление хронических болезней, инфекций, кровопотери, токсинов и комы (без удаления имплантов/пси-связи/люциферия)
            if (doDiseases)
            {
                List<Hediff> badHediffs = new List<Hediff>();
                List<Hediff> currentHediffs = pawn.health.hediffSet.hediffs;
                for (int i = 0; i < currentHediffs.Count; i++)
                {
                    Hediff h = currentHediffs[i];
                    if (IsCurableBadCondition(h))
                    {
                        badHediffs.Add(h);
                    }
                }

                for (int i = 0; i < badHediffs.Count; i++)
                {
                    Hediff bh = badHediffs[i];
                    if (bh != null && pawn.health.hediffSet.hediffs.Contains(bh))
                    {
                        pawn.health.RemoveHediff(bh);
                        ailmentsCuredCount++;
                    }
                }
            }

            if (pawn.Map != null)
            {
                FleckMaker.ThrowMetaIcon(pawn.Position, pawn.Map, FleckDefOf.HealingCross);
                MoteMaker.ThrowText(pawn.DrawPos, pawn.Map, "Ультра-исцеление!", new Color(1f, 0.86f, 0.30f), 3.2f);
            }

            int total = restoredPartsCount + scarsRemovedCount + woundsHealedCount + ailmentsCuredCount;
            if (total > 0)
            {
                string summary = "Ультра-исцеление (" + pawn.LabelShortCap + "): ";
                bool first = true;
                if (restoredPartsCount > 0)
                {
                    summary += "органов/частей тела: " + restoredPartsCount;
                    first = false;
                }
                if (scarsRemovedCount > 0)
                {
                    if (!first) summary += ", ";
                    summary += "шрамов: " + scarsRemovedCount;
                    first = false;
                }
                if (woundsHealedCount + ailmentsCuredCount > 0)
                {
                    if (!first) summary += ", ";
                    summary += "ран и недугов: " + (woundsHealedCount + ailmentsCuredCount);
                }
                Messages.Message(summary + ".", pawn, MessageTypeDefOf.PositiveEvent, false);
            }
        }

        private bool HasAnythingToUltraHeal(Pawn pawn)
        {
            if (pawn.health == null || pawn.health.hediffSet == null)
            {
                return false;
            }
            bool doParts = Props == null || Props.restoreMissingParts;
            bool doScars = Props == null || Props.curePermanentScars;
            bool doDiseases = Props == null || Props.cureChronicAndDiseases;

            if (doParts)
            {
                List<Hediff_MissingPart> missing = pawn.health.hediffSet.GetMissingPartsCommonAncestors();
                if (missing != null)
                {
                    for (int i = 0; i < missing.Count; i++)
                    {
                        Hediff_MissingPart mp = missing[i];
                        if (mp != null && mp.Part != null && !pawn.health.hediffSet.PartOrAnyAncestorHasDirectlyAddedParts(mp.Part))
                        {
                            return true;
                        }
                    }
                }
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
                if (inj != null)
                {
                    if (!inj.IsPermanent())
                    {
                        return true;
                    }
                    if (doScars && inj.def != null && inj.def.everCurableByItem)
                    {
                        return true;
                    }
                    continue;
                }
                if (h.Bleeding || h.TendableNow(false))
                {
                    return true;
                }
                if (doDiseases && IsCurableBadCondition(h))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool IsCurableBadCondition(Hediff h)
        {
            if (h == null || !h.Visible || h.def == null)
            {
                return false;
            }
            if (!h.def.isBad || !h.def.everCurableByItem)
            {
                return false;
            }
            if (h is Hediff_Implant || h is Hediff_AddedPart || h is Hediff_Level || h is Hediff_MissingPart || h is Hediff_Injury)
            {
                return false;
            }
            return true;
        }
    }
}
