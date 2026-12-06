using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace HostileEntropyDump.Awakening
{
    public sealed class PuppetControl : IExposable
    {
        public Pawn owner, target;
        public Faction originalFaction, originalHost, originalSlaveFaction;
        public PawnKindDef originalKind;
        public GuestStatus originalGuest;
        public void ExposeData()
        {
            Scribe_References.Look(ref owner, "owner", true);
            Scribe_References.Look(ref target, "target", true);
            Scribe_References.Look(ref originalFaction, "faction");
            Scribe_References.Look(ref originalHost, "host");
            Scribe_References.Look(ref originalSlaveFaction, "slaveFaction");
            Scribe_Defs.Look(ref originalKind, "kind");
            Scribe_Values.Look(ref originalGuest, "guest");
        }
    }

    public sealed class PuppetLink : IExposable
    {
        public Pawn owner, primary, receiver;
        public void ExposeData()
        {
            Scribe_References.Look(ref owner, "owner", true);
            Scribe_References.Look(ref primary, "primary", true);
            Scribe_References.Look(ref receiver, "receiver", true);
        }
    }

    public sealed class PuppeteerState : GameComponent
    {
        public List<PuppetControl> controls = new List<PuppetControl>();
        public List<PuppetLink> links = new List<PuppetLink>();
        [ThreadStatic] private static bool redirecting;
        public PuppeteerState(Game game) { }
        public static PuppeteerState Current => Verse.Current.Game?.GetComponent<PuppeteerState>();
        public static bool Alive(Pawn p) => p != null && !p.Dead && !p.Discarded && !p.Destroyed;
        // Ordinary sleep is NOT loss of consciousness. Downing/coma ends control.
        public static bool Conscious(Pawn p) => Alive(p) && !p.Downed &&
            p.health?.capacities?.CapableOf(PawnCapacityDefOf.Consciousness) == true;
        public static Hediff_Puppeteer Path(Pawn p) => p?.health?.hediffSet?.hediffs.OfType<Hediff_Puppeteer>().FirstOrDefault();
        public bool Controls(Pawn owner, Pawn target) => controls.Any(c => c.owner == owner && c.target == target);
        public int Count(Pawn owner) => controls.Count(c => c.owner == owner);

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref controls, "hedPuppetControls", LookMode.Deep);
            Scribe_Collections.Look(ref links, "hedPuppetLinks", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                controls = controls ?? new List<PuppetControl>();
                links = links ?? new List<PuppetLink>();
                controls.RemoveAll(c => c == null);
                links.RemoveAll(l => l == null);
                // World/component order is not guaranteed at PostLoadInit.
                // Validate on the first normal tick, after all references resolve.
            }
        }

        public override void GameComponentTick()
        {
            Validate();
        }

        public void Validate()
        {
            foreach (PuppetControl c in controls.ToList())
            {
                if (!Conscious(c.owner) || !OriginState.Free(c.owner) || Path(c.owner) == null || c.owner.GetPsylinkLevel() < 1 ||
                    !Conscious(c.target) || c.target.Faction != Faction.OfPlayer ||
                    controls.TakeWhile(x => x != c).Count(x => x.owner == c.owner) >= PuppeteerRules.ControlLimit(c.owner.GetPsylinkLevel()))
                    Release(c);
            }
            foreach (PuppetLink l in links.ToList())
                if (!Alive(l.primary) || !Alive(l.receiver)) EndLink(l);
        }

        public string CanControl(Pawn owner, Pawn target)
        {
            if (!Conscious(owner) || Path(owner) == null || !OriginState.Free(owner)) return "Кукловод должен быть в сознании.";
            if (!Conscious(target) || target == owner || !target.RaceProps.Humanlike || target.IsQuestLodger()) return "Нужна живая человекоподобная пешка в сознании, не квестовый гость.";
            if (target.GetStatValue(StatDefOf.PsychicSensitivity) <= 0f) return "Цель пси-глуха.";
            if (target.Faction == Faction.OfPlayer && !target.IsPrisoner && !SlaveExclusionUtility.IsSlavePawn(target)) return "Эта пешка уже принадлежит колонии.";
            if (HealerPathUtility.HasPuppeteerPath(target) || HealerPathUtility.HasBerserkerBody(target) ||
                HealerPathUtility.IsChosen(target) || HealerPathUtility.HasHealerSpells(target) || HealerPathUtility.HasWarriorSpells(target)) return "Владелец другого пси-класса не подходит.";
            if (controls.Any(c => c.target == target)) return "Цель уже под контролем.";
            if (Count(owner) >= PuppeteerRules.ControlLimit(owner.GetPsylinkLevel())) return "Достигнут лимит подконтрольных пешек.";
            return null;
        }

        public bool Capture(Pawn owner, Pawn target)
        {
            if (CanControl(owner, target) != null) return false;
            var c = new PuppetControl { owner = owner, target = target, originalFaction = target.Faction,
                originalHost = target.guest?.IsSlave == true ? target.Faction : target.guest?.HostFaction,
                originalSlaveFaction = target.guest?.SlaveFaction, originalGuest = target.guest?.GuestStatus ?? GuestStatus.Guest,
                originalKind = target.kindDef };
            // Record BEFORE changing faction; native class allocator must never
            // mistake a temporary puppet for a new free warrior/healer.
            controls.Add(c);
            AddMarker(target, "HED_MindControlled");
            if (target.Faction != Faction.OfPlayer) target.SetFaction(Faction.OfPlayer);
            else target.guest?.SetGuestStatus(null);
            target.jobs?.StopAll();
            target.MentalState?.RecoverFromState();
            return true;
        }

        public void Release(PuppetControl c)
        {
            // Keep marker until faction/guest restoration is complete.
            Pawn target = c.target;
            if (target != null && !target.Discarded)
            {
                if (!target.Dead && target.drafter != null) target.drafter.Drafted = false;
                if (!target.Dead) target.jobs?.StopAll();
                // Do not overwrite a third-party faction change during control.
                if (target.Faction == Faction.OfPlayer)
                {
                    if (c.originalGuest == GuestStatus.Slave && c.originalHost != null && !target.Dead)
                    {
                        // Vanilla slaves have HostFaction=null, and their
                        // underlying faction is stored separately by guest.
                        if (target.Faction != c.originalSlaveFaction) target.SetFaction(c.originalSlaveFaction);
                        target.guest?.SetGuestStatus(c.originalHost, GuestStatus.Slave);
                    }
                    else
                    {
                        if (target.Faction != c.originalFaction) target.SetFaction(c.originalFaction);
                        if (c.originalHost != null && !target.Dead) target.guest?.SetGuestStatus(c.originalHost, c.originalGuest);
                    }
                    if (c.originalKind != null && target.kindDef != c.originalKind) target.ChangeKind(c.originalKind);
                }
                RemoveMarker(target, "HED_MindControlled");
            }
            controls.Remove(c);
        }

        public string CanLink(Pawn owner, Pawn primary, Pawn receiver)
        {
            if (!Conscious(owner) || !OriginState.Free(owner) || Path(owner) == null) return "Нужен Кукловод в сознании.";
            if (!Alive(primary) || !Alive(receiver)) return "Нужны две живые пешки.";
            if (!Controls(owner, receiver) && !(receiver.IsPrisoner && receiver.guest?.HostFaction == Faction.OfPlayer))
                return "Принимать урон может только ваша подконтрольная пешка или заключённый колонии.";
            if (PuppeteerRules.LinkConflicts(primary == receiver, links.Any(l => l.owner == owner),
                links.Any(l => l.primary == primary || l.receiver == primary || l.primary == receiver || l.receiver == receiver)))
                return "Одна связь на Кукловода; участник не может состоять в другой связи.";
            return null;
        }

        public bool Bind(Pawn owner, Pawn primary, Pawn receiver)
        {
            if (CanLink(owner, primary, receiver) != null) return false;
            links.Add(new PuppetLink { owner = owner, primary = primary, receiver = receiver });
            AddMarker(owner, "HED_LinkBurden");
            AddMarker(primary, "HED_LinkProtected");
            AddMarker(receiver, "HED_LinkReceiver");
            return true;
        }

        private void EndLink(PuppetLink l)
        {
            links.Remove(l);
            RemoveMarker(l.primary, "HED_LinkProtected");
            RemoveMarker(l.receiver, "HED_LinkReceiver");
            if (!links.Any(x => x.owner == l.owner)) RemoveMarker(l.owner, "HED_LinkBurden");
        }

        public bool Redirect(Pawn primary, DamageInfo damage)
        {
            if (redirecting || damage.Amount <= 0 || damage.Def?.harmsHealth != true) return false;
            PuppetLink l = links.FirstOrDefault(x => x.primary == primary);
            if (l == null) return false;
            if (!Alive(l.primary) || !Alive(l.receiver)) { EndLink(l); return false; }
            // A body part from the primary may not exist on the receiver.
            damage.SetHitPart(null);
            try
            {
                redirecting = true;
                l.receiver.TakeDamage(damage);
                return true;
            }
            finally { redirecting = false; }
        }

        public static void AddMarker(Pawn p, string name)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamed(name);
            if (p?.health != null && !p.health.hediffSet.HasHediff(def)) p.health.AddHediff(HediffMaker.MakeHediff(def, p));
        }
        public static void RemoveMarker(Pawn p, string name)
        {
            HediffDef def = DefDatabase<HediffDef>.GetNamed(name);
            Hediff h = p?.health?.hediffSet?.GetFirstHediffOfDef(def);
            if (h != null) p.health.RemoveHediff(h);
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.PreApplyDamage))]
    public static class PuppetDamagePatch
    {
        [HarmonyPriority(Priority.First)]
        public static bool Prefix(Pawn __instance, DamageInfo dinfo, ref bool absorbed)
        {
            if (PuppeteerState.Current?.Redirect(__instance, dinfo) != true) return true;
            absorbed = true;
            return false;
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    public static class PuppetDeathPatch
    {
        [HarmonyPriority(Priority.Last)]
        public static void Postfix() => PuppeteerState.Current?.Validate();
    }
}
