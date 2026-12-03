using System;
using HostileEntropyDump;
using RimWorld;
using Verse;

// Tests the shipped balance subclass with test doubles for its original base.
// Does not simulate healing, the game's psyfocus system or cooldown persistence.
public class Program
{
    private static int count;
    private static void Check(string name, bool value)
    {
        if (!value) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name); count++;
    }
    public static void Main()
    {
        var c = new CompAbilityEffect_BalancedUltraHeal();
        var target = new LocalTargetInfo();
        string reason;
        Check("missing ability rejected", !c.CanCast && !c.Valid(target) && !c.CanApplyOn(target, target));
        c.parent = new Ability();
        Check("missing caster rejected", !c.CanCast);
        c.parent.pawn = new Pawn();
        Check("missing heat tracker rejected", !c.CanCast);
        var tracker = new Pawn_PsychicEntropyTracker();
        c.parent.pawn.psychicEntropy = tracker;
        foreach (float heat in new[] { 0f, 60f, 79f, 79.99f })
        {
            tracker.EntropyValue = heat;
            Check("below 80: CanCast " + heat, !c.CanCast);
            Check("below 80: target validation " + heat, !c.Valid(target, true));
            Check("below 80: application/AI " + heat, !c.CanApplyOn(target, target) && !c.AICanTargetNow(target));
            Check("below 80: disabled explanation " + heat, c.GizmoDisabled(out reason) && reason.Contains("80"));
            c.Apply(target, target);
            Check("below 80: no healing " + heat, c.Applied == 0);
        }
        foreach (float heat in new[] { 80f, 85f, 100f })
        {
            tracker.EntropyValue = heat;
            Check("at/above threshold accepted " + heat, c.CanCast && c.Valid(target) && c.CanApplyOn(target, target) && c.AICanTargetNow(target));
            Check("gizmo enabled " + heat, !c.GizmoDisabled(out reason));
        }
        c.BaseAllowed = false;
        Check("original caster/target restrictions retained", !c.CanCast && !c.Valid(target) && !c.CanApplyOn(target, target) && !c.AICanTargetNow(target));
        Check("original disabled reason retained", c.GizmoDisabled(out reason) && reason == "original restriction");
        c.BaseAllowed = true;
        tracker.EntropyValue = 85f;
        Check("queued cast initially valid", c.Valid(target));
        tracker.EntropyValue = 79f;
        c.Apply(target, target);
        Check("cooling during warmup prevents healing", c.Applied == 0);
        tracker.EntropyValue = 80f;
        c.Apply(target, target);
        Check("original full heal called exactly once", c.Applied == 1);
        Check("heat neither removed nor added", tracker.EntropyValue == 80f);
        Console.WriteLine("TOTAL: " + count + " ultra-heal balance checks passed");
    }
}
