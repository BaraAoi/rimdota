using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace HostileEntropyDump
{
    public class CompProperties_ShockCollar : CompProperties
    {
        public int stunTicks = 300;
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

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref nextShockTick, "nextShockTick", 0);
        }

        private string DisabledReason(Pawn wearer)
        {
            if (wearer == null || wearer != Wearer || parent.Destroyed || !wearer.IsSlaveOfColony)
                return "Ошейник работает только на рабе вашей колонии.";
            if (wearer.Dead || !wearer.Spawned || wearer.Downed)
                return "Нужен живой раб на карте, способный стоять.";
            if (wearer.stances?.stunner == null)
                return "Эту цель нельзя оглушить.";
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

            expectedWearer.stances.stunner.StunFor(Math.Max(1, Props.stunTicks), parent,
                addBattleLog: true, showMote: true, disableRotation: false);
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
                defaultDesc = "Дистанционно оглушить этого раба на " + (Props.stunTicks / 60f).ToString("0.#") +
                    " сек. Перезарядка — " + (Props.cooldownTicks / 60f).ToString("0.#") +
                    " сек. игрового времени. Не наносит ран, не вызывает пси-кому и не прекращает ментальный срыв или восстание.",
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
