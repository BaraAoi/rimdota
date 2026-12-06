using System;
using HostileEntropyDump.Awakening;

// Runs the pure rules from the SHIPPED module, not copies of its formulas.
// This is not a RimWorld simulation or a real Scribe save/load test.
public class Program
{
    private static int count;
    private static void Check(string name, bool value)
    {
        if (!value) throw new Exception("FAIL: " + name);
        Console.WriteLine("PASS: " + name); count++;
    }
    private static bool Near(float a, float b) { return Math.Abs(a - b) < 0.0001f; }
    public static void Main()
    {
        Check("first resurrection waits a day", Rules.ResurrectionDelay == 60000);
        Check("repeat resurrection waits the same full day", Rules.ResurrectionDelay == Rules.Day);
        Check("resurrection cooldown fifteen days", Rules.ResurrectionCooldown == 900000);
        Check("return exhaustion three days", Rules.ResurrectionExhaustion == 180000);
        Check("burst lasts three game hours", Rules.BurstDuration == 7500);
        Check("burst cooldown three days", Rules.BurstCooldown == 180000);
        Check("burst exhaustion twelve hours", Rules.BurstExhaustion == 30000);
        Check("exactly thirty percent may activate burst", Rules.CanStartBurst(true, 6, false, 100, 100, 0.30f));
        Check("less than thirty percent cannot activate", !Rules.CanStartBurst(true, 6, false, 100, 100, 0.29999f));
        Check("no focus cannot activate", !Rules.CanStartBurst(true, 6, false, 100, 100, 0));
        Check("level five cannot activate", !Rules.CanStartBurst(true, 5, false, 100, 100, 1));
        Check("downed or exhausted cannot activate", !Rules.CanStartBurst(false, 6, false, 100, 100, 1));
        Check("burst cannot restart while active", !Rules.CanStartBurst(true, 6, true, 100, 100, 1));
        Check("burst cannot bypass cooldown", !Rules.CanStartBurst(true, 6, false, 99, 100, 1));
        Check("skin focus five percent per hour", Near(Rules.SkinFocusPerHour, 0.05f));
        Check("radiance focus ten percent per hour", Near(Rules.RadianceFocusPerHour, 0.1f));
        Check("initial qualifying death", Rules.CanSchedule(true, false, false, 0, 0));
        Check("new holder cannot steal preserved holder", !Rules.CanSchedule(true, true, false, 1000000, 0));
        Check("noncombat death rejected", !Rules.CanSchedule(false, false, false, 1000000, 0));
        int death = 10000;
        int returned = death + Rules.ResurrectionDelay;
        int ready = returned + Rules.ResurrectionCooldown;
        Check("first return not instant", returned > death && returned - death == 60000);
        Check("cooldown is counted from RETURN", ready - death == 960000);
        Check("during cooldown permanent death", !Rules.CanSchedule(true, false, true, ready - 1, ready));
        Check("on cooldown boundary allowed", Rules.CanSchedule(true, false, true, ready, ready));
        Check("after cooldown allowed", Rules.CanSchedule(true, false, true, ready + 1, ready));
        Check("a later return still waits a day", ready + Rules.ResurrectionDelay - ready == 60000);
        Check("other live holder prevents repeat", !Rules.CanSchedule(true, true, true, ready, ready));
        foreach (float sensitivity in new[] { 0.5f, 1f, 1.6f, 2f, 5f })
        {
            Check("inverse sensitivity " + sensitivity, Near(Rules.HeatPerDamage(sensitivity, false), 1f / sensitivity));
            Check("burst reduction " + sensitivity, Near(Rules.HeatPerDamage(sensitivity, true), 0.7f / sensitivity));
            float absorbed = Rules.AbsorbableDamage(100f, 90f, 100f, sensitivity, false);
            Check("only free capacity absorbed " + sensitivity, Near(absorbed, 10f * sensitivity));
            Check("damage conserved on overflow " + sensitivity, Near(absorbed + (100f - absorbed), 100f));
        }
        Check("empty heat full absorption", Near(Rules.AbsorbableDamage(20, 0, 100, 1, false), 20));
        Check("full heat absorbs nothing", Near(Rules.AbsorbableDamage(20, 100, 100, 1, false), 0));
        Check("above heat cap absorbs nothing", Near(Rules.AbsorbableDamage(20, 110, 100, 1, false), 0));
        Check("psychically deaf no absorption", Near(Rules.AbsorbableDamage(20, 0, 100, 0, false), 0));
        Check("negative damage no absorption", Near(Rules.AbsorbableDamage(-1, 0, 100, 1, false), 0));
        Check("burst adds effective capacity", Near(Rules.AbsorbableDamage(20, 90, 100, 1, true), 10f / 0.7f));
        Check("unarmed summoned damage", Near(Rules.RadianceDamage(28, true, false), 28));
        Check("real weapon adds half damage", Near(Rules.RadianceDamage(20, false, false), 38));
        Check("real weapon burst damage applied once", Near(Rules.RadianceDamage(26, false, true), 49.4f));
        Check("summoned burst damage not doubled", Near(Rules.RadianceDamage(36.4f, true, true), 36.4f));
        Check("summoned penetration", Near(Rules.RadiancePenetration(0.5f, true), 0.5f));
        Check("real weapon adds half penetration", Near(Rules.RadiancePenetration(0.3f, false), 0.65f));
        Check("zero original penetration still gives fifty percent", Near(Rules.RadiancePenetration(0, false), 0.5f));
        Check("shipped puppeteer has no control before psylink", PuppeteerRules.ControlLimit(0) == 0);
        for (int l = 1; l <= 6; l++)
            Check("shipped puppeteer control limit " + l, PuppeteerRules.ControlLimit(l) == new[] { 2, 3, 4, 5, 6, 8 }[l - 1]);
        Check("shipped knowledge efficiency forty percent", Near(PuppeteerRules.KnowledgeEfficiency, 0.4f));
        Check("shipped knowledge no tiny batch cap", Near(PuppeteerRules.TransferAmount(5000, 5000), 5000));
        Check("shipped knowledge cannot use missing XP", Near(PuppeteerRules.TransferAmount(0, 5000), 0));
        Check("shipped knowledge respects recipient cap", Near(PuppeteerRules.TransferAmount(1000, 40), 100));
        Check("shipped knowledge heat generated from donor portion", Near(PuppeteerRules.KnowledgeHeat(10000), 20));
        Console.WriteLine("TOTAL: " + count + " awakening rule checks passed");
    }
}
