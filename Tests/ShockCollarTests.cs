using System;
using System.Linq;
using HostileEntropyDump;
using RimWorld;
using Verse;

// Run against the shipped collar DLL and the test doubles, not inside RimWorld.
public class Program
{
    private static int checks;
    private static void Check(string name, bool value)
    {
        if (!value) throw new Exception("FAIL: " + name);
        checks++;
        Console.WriteLine("PASS: " + name);
    }
    private static Pawn Slave() { return new Pawn { IsSlaveOfColony = true, Spawned = true }; }
    private static CompShockCollar Collar(Pawn wearer)
    {
        return new CompShockCollar
        {
            parent = new Apparel { Wearer = wearer },
            props = new CompProperties_ShockCollar()
        };
    }
    private static Command_Action Button(CompShockCollar collar)
    {
        return (Command_Action)collar.CompGetWornGizmosExtra().Single();
    }
    public static void Main()
    {
        DefDatabase<HediffDef>.NamedDef = new HediffDef();
        Find.TickManager.TicksGame = 100;
        var pawn = Slave();
        var collar = Collar(pawn);
        var button = Button(collar);
        Check("button visible and ready", !button.Disabled);
        Check("not grouped with other collars", !button.groupable);
        Check("comp class configured", collar.props.compClass == typeof(CompShockCollar));
        button.action();
        var coma = pawn.health.hediffSet.hediffs.Single();
        var timer = coma.TryGetComp<HediffComp_Disappears>();
        Check("click applies vanilla psychic coma", coma.def == DefDatabase<HediffDef>.NamedDef);
        Check("one game hour is exactly 2500 ticks", timer.ticksToDisappear == 2500 && timer.disappearsAfterTicks == 2500);
        Check("no stun applied", pawn.stances.stunner.Calls == 0);
        Check("existing coma disables button", Button(collar).Disabled && Button(collar).disabledReason.Contains("уже"));
        timer.ticksToDisappear = 1200;
        Check("existing coma is not reset", !collar.TryShock(pawn) && timer.ticksToDisappear == 1200 && pawn.health.AddCalls == 1);
        // Simulate removal (for example by a healer) to test the independent cooldown.
        pawn.health.hediffSet.hediffs.Clear();
        Check("cooldown disables button with 30 seconds", Button(collar).Disabled && Button(collar).disabledReason.Contains("30"));
        Check("direct repeat rejected", !collar.TryShock(pawn));
        button.action();
        Check("stale button cannot bypass cooldown", pawn.health.AddCalls == 1);
        Find.TickManager.TicksGame = 1899;
        Check("last cooldown tick remains disabled", Button(collar).Disabled);
        Check("remaining time rounded up", Button(collar).disabledReason.Contains("1 сек."));
        Find.TickManager.TicksGame = 1900;
        Check("cooldown expires exactly", collar.TryShock(pawn) && pawn.health.AddCalls == 2);

        pawn.health.hediffSet.hediffs.Clear();
        Scribe_Values.Data.Clear(); Scribe_Values.Loading = false;
        collar.PostExposeData();
        var loaded = Collar(pawn);
        Scribe_Values.Loading = true; loaded.PostExposeData(); Scribe_Values.Loading = false;
        Check("cooldown survives save/load", !loaded.TryShock(pawn));
        Find.TickManager.TicksGame = 3700;
        Check("loaded cooldown expires", loaded.TryShock(pawn));
        pawn.health.hediffSet.hediffs.Clear();
        var other = Slave();
        ((Apparel)loaded.parent).Wearer = other;
        Check("swapping wearer does not clear cooldown", !loaded.TryShock(other));
        Check("new collar has independent cooldown", Collar(other).TryShock(other));

        collar = Collar(pawn);
        button = Button(collar);
        ((Apparel)collar.parent).Wearer = other;
        button.action();
        Check("stale button cannot shock former wearer", pawn.health.AddCalls == 3);
        Check("explicit former wearer rejected", !collar.TryShock(pawn));
        ((Apparel)collar.parent).Wearer = null;
        Check("unworn has no button", !collar.CompGetWornGizmosExtra().Any());
        Check("unworn cannot shock", !collar.TryShock(pawn));
        Check("null wearer rejected", !collar.TryShock(null));

        foreach (string role in new[] { "free colonist", "prisoner", "enemy slave", "emancipated slave" })
        {
            var invalid = Slave(); invalid.IsSlaveOfColony = false;
            var c = Collar(invalid);
            Check(role + " has no button", !c.CompGetWornGizmosExtra().Any());
            Check(role + " cannot be shocked", !c.TryShock(invalid));
        }
        pawn = Slave(); collar = Collar(pawn); button = Button(collar);
        pawn.IsSlaveOfColony = false; button.action();
        Check("stale button rechecks slave ownership", pawn.health.AddCalls == 0);
        pawn.IsSlaveOfColony = true;
        pawn.Dead = true;
        Check("dead wearer no button", !collar.CompGetWornGizmosExtra().Any());
        Check("dead wearer rejected", !collar.TryShock(pawn)); pawn.Dead = false;
        pawn.Downed = true;
        Check("downed wearer button disabled", Button(collar).Disabled);
        Check("downed wearer rejected", !collar.TryShock(pawn)); pawn.Downed = false;
        pawn.Spawned = false;
        Check("off-map wearer rejected", !collar.TryShock(pawn)); pawn.Spawned = true;
        pawn.health = null;
        Check("missing health tracker rejected", !collar.TryShock(pawn));
        pawn.health = new Pawn_HealthTracker { hediffSet = null };
        Check("missing hediff set rejected", !collar.TryShock(pawn));
        pawn = Slave(); collar = Collar(pawn); collar.parent.Destroyed = true;
        Check("destroyed collar rejected", !collar.TryShock(pawn));
        pawn = Slave(); collar = Collar(pawn);
        DefDatabase<HediffDef>.NamedDef = null;
        Check("missing coma definition rejected", !collar.TryShock(pawn) && Button(collar).Disabled);
        DefDatabase<HediffDef>.NamedDef = new HediffDef();
        HediffMaker.MissingTimer = true;
        Check("missing timer cannot create permanent coma", !collar.TryShock(pawn) && pawn.health.AddCalls == 0);
        HediffMaker.MissingTimer = false;
        Check("failed application does not spend cooldown", collar.TryShock(pawn));
        coma = pawn.health.hediffSet.hediffs.Single();
        timer = coma.TryGetComp<HediffComp_Disappears>();
        ((Apparel)collar.parent).Wearer = null;
        Check("removing collar does not remove coma", pawn.health.hediffSet.hediffs.Single() == coma && timer.ticksToDisappear == 2500);
        ((Apparel)collar.parent).Wearer = pawn;
        timer.ticksToDisappear = 60000;
        Find.TickManager.TicksGame += 2000;
        Check("existing longer coma is not shortened after cooldown", !collar.TryShock(pawn) && timer.ticksToDisappear == 60000);
        Check("coma not duplicated after cooldown", pawn.health.hediffSet.hediffs.Count == 1);
        Console.WriteLine("TOTAL: " + checks + " collar checks passed");
    }
}
