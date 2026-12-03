using System;
using HostileEntropyDump;
using RimWorld;
using Verse;

// Checks shipped compatibility subclass delegates to original restrictions at
// any heat. Vanilla heat capacity/cost and healing need an in-game smoke test.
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
        c.parent = new Ability { pawn = new Pawn { psychicEntropy = new Pawn_PsychicEntropyTracker() } };
        foreach (float heat in new[] { 0f, 60f, 79.99f, 80f, 100f, 150f })
        {
            c.parent.pawn.psychicEntropy.EntropyValue = heat;
            Check("no preheat gate " + heat, c.CanCast && c.Valid(target, true) && c.CanApplyOn(target, target) && c.AICanTargetNow(target));
            Check("no preheat UI restriction " + heat, !c.GizmoDisabled(out reason));
        }
        c.BaseAllowed = false;
        Check("original restrictions retained", !c.CanCast && !c.Valid(target) && !c.CanApplyOn(target, target) && !c.AICanTargetNow(target));
        Check("original disabled reason retained", c.GizmoDisabled(out reason) && reason == "original restriction");
        c.BaseAllowed = true;
        c.parent.pawn.psychicEntropy.EntropyValue = 0;
        c.Apply(target, target);
        Check("zero preheat delegates original full heal", c.Applied == 1);
        Console.WriteLine("TOTAL: " + count + " ultra-heal delegation checks passed");
    }
}
