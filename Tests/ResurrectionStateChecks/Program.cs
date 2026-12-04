using System;
using System.Linq;
using HostileEntropyDump.Awakening;
using RimWorld;
using Verse;

// Executes source-linked production OriginState, not a copy of the scheduling
// logic. Serialization/game resurrection are test doubles, not an in-game test.
public static class Program
{
    static int checks;
    static void Check(string label, bool yes)
    { if (!yes) throw new Exception("FAIL: " + label); Console.WriteLine("PASS: " + label); checks++; }
    static OriginState Reset(int now = 1000)
    {
        Scribe.Reset(); Find.TickManager.TicksGame = now;
        Find.LetterStack = new LetterStack(); Find.Archive = new Archive();
        PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.Clear();
        ResurrectionUtility.Calls = 0; ResurrectionUtility.Reject = false; ResurrectionUtility.Throw = false;
        Log.Warnings.Clear(); Current.Game = new Game();
        var state = new OriginState(Current.Game); Current.Game.state = state; return state;
    }
    static Pawn Dead()
    {
        // Critical vanilla detail absent from the old tests:
        // Pawn.Destroyed is TRUE after death, even though Corpse survives.
        var p = new Pawn { Dead = true, Destroyed = true, Spawned = false };
        p.Corpse = new Corpse { InnerPawn = p };
        return p;
    }
    static void Save(OriginState s)
    { Scribe.mode = LoadSaveMode.Saving; s.ExposeData(); Scribe.mode = LoadSaveMode.Inactive; }
    static OriginState Reload()
    {
        var s = new OriginState(Current.Game); Current.Game.state = s;
        Scribe.mode = LoadSaveMode.LoadingVars; s.ExposeData();
        Scribe.mode = LoadSaveMode.PostLoadInit; s.ExposeData();
        Scribe.mode = LoadSaveMode.Inactive; return s;
    }
    static void Tick(OriginState s, int now) { Find.TickManager.TicksGame = now; s.GameComponentTick(); }
    public static void Main()
    {
        var s = Reset(); var p = Dead(); var corpse = p.Corpse;
        s.RememberWeapon(p, new ThingWithComps { def = new ThingDef { IsMeleeWeapon = true } });
        s.Schedule(p); int due = s.resurrectionAt;
        Check("dead pawn scheduled despite Destroyed", s.pendingPawn == p && due == 61000);
        Save(s);
        Check("autosave keeps pending pawn and corpse", s.pendingPawn == p && s.pendingCorpse == corpse);
        Check("autosave keeps destroyed corpse-contained holder", s.berserker == p);
        Check("destroyed pawn reference explicitly allowed", Scribe.Flags["hedPendingPawn"] && Scribe.Flags["hedBerserker"]);
        Check("last melee reference explicitly allowed", Scribe.Flags["hedLastWeaponPawns"]);
        s = Reload();
        Check("save/load preserves dead pawn and exact deadline", s.pendingPawn == p && s.resurrectionAt == due);
        Tick(s, due - 1);
        Check("no early resurrection", p.Dead && ResurrectionUtility.Calls == 0);
        Tick(s, due);
        Check("resurrects exactly at one day", !p.Dead && ResurrectionUtility.Calls == 1);
        Check("ticket cleared on return", s.pendingPawn == null && s.pendingCorpse == null && s.resurrectionAt == -1);
        Check("body granted", OriginState.Body(p) != null);
        Check("cooldown starts at actual return", s.nextResurrection == due + Rules.ResurrectionCooldown);
        Check("exhaustion lasts three days from return", OriginState.Body(p).exhaustedUntil == due + Rules.ResurrectionExhaustion);
        Check("exhaustion hediff has fixed timer", p.health.hediffSet.hediffs.Any(h => h.def.defName == "HED_ResurrectionExhaustion" && h.timer.ticksToDisappear == Rules.ResurrectionExhaustion));
        Check("psylink granted", p.Link >= 1);
        Tick(s, due + 1);
        Check("no second resurrection after success", ResurrectionUtility.Calls == 1);

        s = Reset(); p = Dead(); s.Schedule(p); due = s.resurrectionAt;
        Tick(s, due / 2); Save(s); s = Reload(); Tick(s, due - 1); Save(s); s = Reload(); Tick(s, due);
        Check("multiple autosaves do not cancel or restart deadline", !p.Dead && ResurrectionUtility.Calls == 1);

        s = Reset(); p = Dead(); s.Schedule(p); due = s.resurrectionAt; p.Corpse.Destroyed = true;
        Tick(s, due);
        Check("destroyed corpse cancels return", p.Dead && ResurrectionUtility.Calls == 0 && s.pendingPawn == null);
        Save(s); s = Reload(); Tick(s, due + Rules.Day);
        Check("letter cannot recreate destroyed corpse", p.Dead && ResurrectionUtility.Calls == 0);

        s = Reset(); p = Dead(); corpse = p.Corpse; s.Schedule(p); due = s.resurrectionAt;
        // Reproduce the old bad autosave: it erased every pending field.
        s.pendingPawn = null; s.pendingCorpse = null; s.berserker = null; s.resurrectionAt = -1;
        corpse.Rotten = true; // Rot alone is not the destroyed-body predicate.
        Find.LetterStack.LettersListForReading.Clear(); // Dismissed, archived letter remains.
        Tick(s, due + 2 * Rules.Day);
        Check("old lost ticket recovered from dismissed awakening letter", !p.Dead && ResurrectionUtility.Calls == 1);
        Check("late recovery cooldown starts at actual return", s.nextResurrection == due + 2 * Rules.Day + Rules.ResurrectionCooldown);
        Check("rotting but surviving corpse is not rejected by mod", corpse.Rotten && !p.Dead);
        Save(s); s = Reload(); Tick(s, due + 3 * Rules.Day);
        Check("recovery is not replayed after reload", ResurrectionUtility.Calls == 1);

        s = Reset(); p = Dead(); corpse = p.Corpse;
        Find.LetterStack.ReceiveLetter("Смерть поселенца", "ordinary death", LetterDefOf.NeutralEvent, corpse);
        Tick(s, Rules.Day * 3);
        Check("ordinary death letter cannot awaken anyone", p.Dead && ResurrectionUtility.Calls == 0);

        s = Reset(); p = Dead(); s.Schedule(p); due = s.resurrectionAt; s.pendingPawn = null;
        Save(s); Check("missing pawn ref repaired from corpse even on save", s.pendingPawn == p);
        Tick(s, due); Check("repaired pawn ref can return", !p.Dead);

        s = Reset(); p = Dead(); s.Schedule(p); due = s.resurrectionAt; s.pendingCorpse = null;
        Tick(s, due); Check("missing corpse ref repaired from pawn", !p.Dead);

        s = Reset(); p = Dead(); s.Schedule(p); s.resurrectionAt = -1; p.Corpse.Age = Rules.Day * 3;
        Tick(s, Rules.Day * 3 + 1000); Check("known ticket with lost deadline uses corpse age", !p.Dead);

        s = Reset(); p = Dead(); s.Schedule(p); due = s.resurrectionAt;
        ResurrectionUtility.Reject = true; Tick(s, due);
        Check("rejected game call preserves valid ticket", p.Dead && s.pendingPawn == p);
        Check("rejected game call does not start cooldown", s.nextResurrection == 0);
        Check("failure is logged", Log.Warnings.Count == 1);
        Tick(s, due + 1); Check("no per-tick retry spam", ResurrectionUtility.Calls == 1);
        Save(s); s = Reload(); Tick(s, due + Rules.Hour - 1);
        Check("retry deadline survives save/load", ResurrectionUtility.Calls == 1);
        ResurrectionUtility.Reject = false; Tick(s, due + Rules.Hour);
        Check("retained ticket retries and returns", !p.Dead && ResurrectionUtility.Calls == 2);
        Check("retry cooldown from successful return", s.nextResurrection == due + Rules.Hour + Rules.ResurrectionCooldown);

        s = Reset(); p = Dead(); s.Schedule(p); due = s.resurrectionAt;
        ResurrectionUtility.Throw = true; Tick(s, due);
        Check("exception preserves waiting corpse", p.Dead && s.pendingPawn == p);
        ResurrectionUtility.Throw = false; Tick(s, due + Rules.Hour);
        Check("exception retry can return", !p.Dead);

        s = Reset(); p = Dead(); corpse = p.Corpse;
        s.Schedule(p); due = s.resurrectionAt;
        s.pendingPawn = null; s.pendingCorpse = null; s.berserker = null; s.resurrectionAt = -1; s.nextResurrection = due + Rules.ResurrectionCooldown;
        Tick(s, due);
        Check("legacy letter recovery cannot bypass cooldown", p.Dead && ResurrectionUtility.Calls == 0);

        s = Reset(); p = Dead(); s.Schedule(p); due = s.resurrectionAt;
        p.Dead = false; p.Destroyed = false; Tick(s, due);
        Check("external resurrection cancels old ticket", s.pendingPawn == null && ResurrectionUtility.Calls == 0);

        s = Reset(); p = Dead();
        s.RememberWeapon(p, new ThingWithComps { def = new ThingDef { IsMeleeWeapon = true } });
        s.Schedule(p); due = s.resurrectionAt; Save(s); s = Reload(); Tick(s, due);
        var damage = new DamageInfo { Instigator = new Thing(), Def = new DamageDef(), Amount = 10f };
        Tick(s, due + 1);
        Check("death during cooldown does not qualify", !s.QualifiesForDeath(p, damage, null));
        int ready = s.nextResurrection;
        Tick(s, ready);
        Check("saved last melee survives first death and cooldown", s.QualifiesForDeath(p, damage, null));
        p.Dead = true; p.Destroyed = true; p.Corpse = new Corpse { InnerPawn = p };
        s.Schedule(p); int secondDue = s.resurrectionAt;
        Check("repeat resurrection still waits full day", secondDue == ready + Rules.Day);
        Save(s); s = Reload(); Tick(s, secondDue - 1);
        Check("repeat resurrection not early after save/load", p.Dead);
        Tick(s, secondDue);
        Check("repeat resurrection succeeds after saved delay", !p.Dead && ResurrectionUtility.Calls == 2);
        Check("repeat cooldown starts from second return", s.nextResurrection == secondDue + Rules.ResurrectionCooldown);

        s = Reset(); p = Dead(); s.Schedule(p); due = s.resurrectionAt;
        s.pendingPawn = null; s.pendingCorpse = null; s.berserker = new Pawn(); s.resurrectionAt = -1;
        Tick(s, due + Rules.Day);
        Check("legacy recovery cannot replace a living holder", p.Dead && ResurrectionUtility.Calls == 0);

        Check("null anima source rejected", !HealerAnimaSource.CanUse(null));
        var tree = new Thing { def = new ThingDef { defName = "Plant_TreeAnima" } };
        Check("vanilla tree works without optional mod", HealerAnimaSource.CanUse(tree));
        tree.Spawned = false;
        Check("despawned vanilla tree rejected", !HealerAnimaSource.CanUse(tree));
        tree.Spawned = true; tree.Destroyed = true;
        Check("destroyed vanilla tree rejected", !HealerAnimaSource.CanUse(tree));
        Check("unrelated object rejected", !HealerAnimaSource.CanUse(new Thing()));
        Check("anima product is not a tree", !HealerAnimaSource.CanUse(new Thing { def = new ThingDef { defName = "ATP_AnimaFruit" } }));
        Check("non-pawn cannot impersonate pet", !HealerAnimaSource.CanUse(new Thing { def = new ThingDef { defName = HealerAnimaSource.PetDefName } }));
        var pet = new Pawn { def = new ThingDef { defName = HealerAnimaSource.PetDefName }, RaceProps = new RaceProperties { Humanlike = false } };
        Check("player anima pet accepted", HealerAnimaSource.CanUse(pet));
        pet.Faction = null;
        Check("wild anima pet rejected", !HealerAnimaSource.CanUse(pet));
        pet.Faction = new Faction();
        Check("foreign anima pet rejected", !HealerAnimaSource.CanUse(pet));
        pet.Faction = Faction.OfPlayer; pet.Dead = true;
        Check("dead anima pet rejected", !HealerAnimaSource.CanUse(pet));
        pet.Dead = false; pet.InMentalState = true;
        Check("mental-state anima pet rejected", !HealerAnimaSource.CanUse(pet));
        pet.InMentalState = false; pet.Spawned = false;
        Check("despawned anima pet rejected", !HealerAnimaSource.CanUse(pet));
        pet.Spawned = true; pet.Destroyed = true;
        Check("destroyed anima pet rejected", !HealerAnimaSource.CanUse(pet));
        pet.Destroyed = false;
        Check("other animal rejected", !HealerAnimaSource.CanUse(new Pawn { def = new ThingDef { defName = "Muffalo" } }));
        foreach (bool usePet in new[] { false, true })
        {
            s = Reset(); p = new Pawn { Map = new Map() };
            PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.Add(p);
            Thing source = usePet ? pet : new Thing { def = new ThingDef { defName = "Plant_TreeAnima" } };
            source.Map = p.Map;
            source.Position = new IntVec3 { x = 5 };
            Check("far source cannot grant path (pet=" + usePet + ")", !s.AwakenHealer(p, source));
            source.Position = new IntVec3(); source.Map = new Map();
            Check("other map cannot grant path (pet=" + usePet + ")", !s.AwakenHealer(p, source));
            source.Map = p.Map;
            Check("shared awakening accepts source (pet=" + usePet + ")", s.AwakenHealer(p, source));
            Check("only selected colonist gains level 2 and heal (pet=" + usePet + ")",
                s.healer == p && p.Link == 2 && OriginState.HasAbility(p, "Psycast_PsychicHeal"));
            Check("pet does not become healer", s.healer != pet && pet.Link == 0);
            Check("second source cannot create second healer (pet=" + usePet + ")", !s.AwakenHealer(new Pawn { Map = p.Map }, source));
        }
        s = Reset(); p = new Pawn(); pet.Map = p.Map; pet.Faction = null;
        Check("final grant rechecks lost pet ownership", !s.AwakenHealer(p, pet) && s.healer == null && p.Link == 0);

        Console.WriteLine("TOTAL: " + checks + " source-linked lifecycle/anima compatibility checks passed");
    }
}
