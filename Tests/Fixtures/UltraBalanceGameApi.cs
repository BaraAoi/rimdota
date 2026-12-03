// API test doubles only; never package as game assemblies.
using System.Reflection;
[assembly: AssemblyVersion("1.6.9676.17735")]
namespace Verse
{
    public struct LocalTargetInfo { }
    public class Pawn { public RimWorld.Pawn_PsychicEntropyTracker psychicEntropy; }
}
namespace RimWorld
{
    public class Pawn_PsychicEntropyTracker { public float EntropyValue { get; set; } }
    public class Ability { public Verse.Pawn pawn; }
    public class AbilityComp
    {
        public Ability parent;
        public virtual bool CanCast { get { return true; } }
        public virtual bool GizmoDisabled(out string reason) { reason = null; return false; }
    }
    public class CompAbilityEffect : AbilityComp
    {
        public virtual bool Valid(Verse.LocalTargetInfo target, bool throwMessages = false) { return true; }
        public virtual bool CanApplyOn(Verse.LocalTargetInfo target, Verse.LocalTargetInfo dest) { return true; }
        public virtual bool AICanTargetNow(Verse.LocalTargetInfo target) { return true; }
        public virtual void Apply(Verse.LocalTargetInfo target, Verse.LocalTargetInfo dest) { }
    }
    public class CompProperties_AbilityEffect { }
}
