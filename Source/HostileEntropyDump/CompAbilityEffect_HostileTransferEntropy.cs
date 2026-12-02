using RimWorld;
using Verse;

namespace HostileEntropyDump
{
    public class CompAbilityEffect_HostileTransferEntropy : CompAbilityEffect_TransferEntropy
    {
        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            Pawn pawn = target.Pawn;
            if (pawn == null || pawn.Dead)
            {
                return false;
            }
            if (Props != null && !Props.canTargetBosses && pawn.kindDef != null && pawn.kindDef.isBoss)
            {
                return false;
            }
            return true;
        }
    }

    // Сохраняется в сборке для полной обратной совместимости с сохранениями и патчами v1.5.3
    public class CompAbilityEffect_HostileEntropyGiveHediff : CompAbilityEffect_GiveHediff
    {
    }
}
