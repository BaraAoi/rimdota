using Verse;

namespace HostileEntropyDump
{
    // Only the ultra-heal uses this subclass. All original healing logic and
    // recipient/slave/psylink checks remain in the original component.
    public class CompAbilityEffect_BalancedUltraHeal : CompAbilityEffect_UltraPsychicHeal
    {
        public const float RequiredEntropy = 80f;

        private bool HasRequiredHeat => parent?.pawn?.psychicEntropy != null &&
            parent.pawn.psychicEntropy.EntropyValue >= RequiredEntropy;

        private string HeatRequirementMessage => "Для ультра-исцеления нужно накопить не менее 80 ед. нейроперегрева (сейчас " +
            (parent?.pawn?.psychicEntropy != null ? parent.pawn.psychicEntropy.EntropyValue.ToString("0.#") : "0") + ").";

        public override bool CanCast => HasRequiredHeat && base.CanCast;

        public override bool GizmoDisabled(out string reason)
        {
            if (base.GizmoDisabled(out reason))
                return true;
            if (!HasRequiredHeat)
            {
                reason = HeatRequirementMessage;
                return true;
            }
            return false;
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            return HasRequiredHeat && base.Valid(target, throwMessages);
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            return HasRequiredHeat && base.CanApplyOn(target, dest);
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            return HasRequiredHeat && base.AICanTargetNow(target);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            // Also recheck at the end of the warmup: passive cooling or a heat
            // dump while the order is queued must not bypass the requirement.
            if (!HasRequiredHeat)
                return;
            base.Apply(target, dest);
        }
    }
}
