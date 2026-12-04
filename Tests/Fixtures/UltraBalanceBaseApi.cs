// Substitutes for the original healing component in unit tests only.
using System.Reflection;
using RimWorld;
using Verse;
[assembly: AssemblyVersion("99.0.0.0")]
namespace HostileEntropyDump
{
    public class CompAbilityEffect_UltraPsychicHeal : CompAbilityEffect
    {
        public bool BaseAllowed = true;
        public int Applied;
        public override bool CanCast { get { return BaseAllowed; } }
        public override bool GizmoDisabled(out string reason) { reason = BaseAllowed ? null : "original restriction"; return !BaseAllowed; }
        public override bool Valid(LocalTargetInfo target, bool throwMessages = false) { return BaseAllowed; }
        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest) { return BaseAllowed; }
        public override bool AICanTargetNow(LocalTargetInfo target) { return BaseAllowed; }
        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest) { Applied++; }
    }
}
