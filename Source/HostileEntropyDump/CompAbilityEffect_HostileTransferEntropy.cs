using RimWorld;
using Verse;

namespace HostileEntropyDump
{
    public class CompAbilityEffect_HostileTransferEntropy : CompAbilityEffect_TransferEntropy
    {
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
                if (!base.CanCast)
                {
                    return false;
                }
                if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    return false;
                }
                return true;
            }
        }

        public override bool GizmoDisabled(out string reason)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                reason = SlaveExclusionUtility.SlaveCasterRejectMessage;
                return true;
            }
            return base.GizmoDisabled(out reason);
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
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
            if (Props != null && !Props.canTargetBosses && pawn.kindDef != null && pawn.kindDef.isBoss)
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
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return;
            }
            Pawn pawn = target.Pawn;
            if (pawn == null || pawn.Dead || SlaveExclusionUtility.IsSlavePawn(pawn))
            {
                return;
            }
            base.Apply(target, dest);
        }
    }

    public class CompAbilityEffect_HostileEntropyGiveHediff : CompAbilityEffect_GiveHediff
    {
        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            Pawn pawn = target.Pawn;
            if (pawn != null && SlaveExclusionUtility.IsSlavePawn(pawn))
            {
                if (throwMessages)
                {
                    Messages.Message(SlaveExclusionUtility.SlaveTargetRejectMessage, pawn, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            return base.Valid(target, throwMessages);
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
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
            return base.CanApplyOn(target, dest);
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            Pawn pawn = target.Pawn;
            if (pawn != null && SlaveExclusionUtility.IsSlavePawn(pawn))
            {
                return false;
            }
            return base.AICanTargetNow(target);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return;
            }
            Pawn pawn = target.Pawn;
            if (pawn != null && SlaveExclusionUtility.IsSlavePawn(pawn))
            {
                return;
            }
            base.Apply(target, dest);
        }
    }
}
