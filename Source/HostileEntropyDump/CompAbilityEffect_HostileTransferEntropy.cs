using RimWorld;
using Verse;

namespace HostileEntropyDump
{
    // v1.5.5: «Сброс нейроперегрева» возвращён к ванильному виду, но разрешён на неразумных существ.
    // Ванильное правило для разумных (Humanlike, кроме шамблеров): только свои колонисты
    // (включая надёжно закреплённых рабов, т.к. они IsColonist), без ментального срыва,
    // пси-чувствительные, не в коме — как в ванили. Враждебные разумные люди, пленники,
    // нейтралы, союзники других фракций, упыри-колонисты (субгуманоиды) — запрещены.
    // Неразумные (животные, плотоядные твари Anomaly, шамблеры и др. сущности):
    // разрешены даже если дикие/враждебные/в ярости (manhunter), но никогда механоиды и дроны.
    // Пси-глухие блокируются ванильным Psycast.CanApplyPsycastTo (psychic=True в ванильном TransferEntropy).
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
            // Никогда на механоидов и дронов (даже если они не-разумные по интеллекту)
            if (pawn.RaceProps.IsMechanoid || pawn.RaceProps.IsDrone)
            {
                return false;
            }
            // Разумный = Humanlike и не шамблер (шамблеры — безумные сущности Anomaly)
            bool isSapient = pawn.RaceProps.Humanlike && !pawn.IsShambler;
            if (isSapient)
            {
                // Ванильное требование: цель не должна быть в ментальном срыве
                if (!AbilityUtility.ValidateNoMentalState(pawn, throwMessages, parent))
                {
                    return false;
                }
                // Ванильное правило onlyTargetColonists: только свои колонисты
                // (IsColonist включает надёжных рабов, исключает пленников, нейтралов,
                // союзников других фракций, враждебных и субгуманоидов-упырей)
                if (!pawn.IsColonist)
                {
                    return false;
                }
            }
            // Неразумные: разрешены без проверок на враждебность и ментальный срыв
            // (дикие/враждебные животные, плотоядные твари, шамблеры и т.п.)
            return true;
        }
    }

    // Сохраняется в сборке для полной обратной совместимости с сохранениями и патчами v1.5.3–v1.5.4.
    // В v1.5.5 патч больше не использует этот класс (ванильный GiveHediff возвращён),
    // но класс оставлен, чтобы старые сохранения/патчи не падали с ошибкой загрузки.
    public class CompAbilityEffect_HostileEntropyGiveHediff : CompAbilityEffect_GiveHediff
    {
    }
}
