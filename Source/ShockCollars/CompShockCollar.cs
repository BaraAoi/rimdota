using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace HostileEntropyDump
{
    public class CompProperties_ShockCollar : CompProperties
    {
        public int comaTicks = 2500; // One in-game hour, not 3600 real-time seconds.
        public int cooldownTicks = 1800;

        public CompProperties_ShockCollar()
        {
            compClass = typeof(CompShockCollar);
        }
    }

    // Apparel gizmo, not a pawn ability: the wearer never gains a psycast.
    public class CompShockCollar : ThingComp
    {
        private int nextShockTick;

        private CompProperties_ShockCollar Props => (CompProperties_ShockCollar)props;
        private Pawn Wearer => (parent as Apparel)?.Wearer;
        private int TicksNow => Find.TickManager.TicksGame;
        private HediffDef ComaDef => DefDatabase<HediffDef>.GetNamedSilentFail("PsychicComa");

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref nextShockTick, "nextShockTick", 0);
        }

        private string DisabledReason(Pawn wearer)
        {
            if (wearer == null || wearer != Wearer || parent.Destroyed || !wearer.IsSlaveOfColony)
                return "Ошейник работает только на рабе вашей колонии.";
            HediffDef comaDef = ComaDef;
            if (comaDef == null || wearer.health?.hediffSet == null)
                return "Психическая кома недоступна для этой цели.";
            if (wearer.health.hediffSet.HasHediff(comaDef))
                return "Носитель уже находится в пси-коме.";
            if (wearer.Dead || !wearer.Spawned || wearer.Downed)
                return "Нужен живой раб на карте, способный стоять.";
            int remaining = nextShockTick - TicksNow;
            if (remaining > 0)
                return "Перезарядка: " + ((remaining + 59) / 60) + " сек.";
            return null;
        }

        // Recheck ownership, wearer and cooldown on click, not only while drawing the gizmo.
        public bool TryShock(Pawn expectedWearer)
        {
            if (DisabledReason(expectedWearer) != null)
                return false;

            // Use the vanilla coma and its saved disappearance timer. Never shorten or
            // extend a coma from another source, and never add a permanent hediff if a
            // third-party mod removed its timer. The effect outlives collar removal.
            Hediff coma = HediffMaker.MakeHediff(ComaDef, expectedWearer);
            HediffComp_Disappears timer = coma?.TryGetComp<HediffComp_Disappears>();
            if (timer == null)
                return false;
            timer.ticksToDisappear = Math.Max(1, Props.comaTicks);
            timer.disappearsAfterTicks = timer.ticksToDisappear;
            expectedWearer.health.AddHediff(coma);
            nextShockTick = TicksNow + Math.Max(1, Props.cooldownTicks);
            return true;
        }

        public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
        {
            Pawn wearer = Wearer;
            if (wearer == null || !wearer.IsSlaveOfColony || wearer.Dead)
                yield break;

            Command_Action command = new Command_Action
            {
                defaultLabel = "Разряд ошейника",
                defaultDesc = "Погрузить этого раба в пси-кому на " + (Props.comaTicks / 2500f).ToString("0.#") +
                    " игровой ч. Перезарядка — " + (Props.cooldownTicks / 60f).ToString("0.#") +
                    " сек. игрового времени. Не наносит ран. Уже действующая пси-кома не продлевается и не сокращается.",
                icon = ContentFinder<Texture2D>.Get("UI/Abilities/ChainLightning"),
                groupable = false,
                action = () => TryShock(wearer)
            };
            string reason = DisabledReason(wearer);
            if (reason != null)
                command.Disable(reason);
            yield return command;
        }
    }
}
