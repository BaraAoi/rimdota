using System;
using System.Linq;
using HostileEntropyDump;
using RimWorld;
using Verse;

// Drives the shipped native allocator, with NO Harmony and no Awakening DLL.
// Faction/skills/ability tracking and Scribe are test doubles, not the game.
public static class Program
{
    static int checks;
    static void Check(string name, bool result)
    { if (!result) throw new Exception("FAIL: " + name); Console.WriteLine("PASS: " + name); checks++; }
    static AbilityDef Def(string n) => DefDatabase<AbilityDef>.GetNamed(n);
    static Pawn NewPawn(int id, int medicine = 5, int combat = 5, int level = 2)
    {
        var p = new Pawn { thingIDNumber = id, psylink = level, Faction = new Faction() };
        p.skills.skills[SkillDefOf.Medicine] = new SkillRecord { Level = medicine };
        p.skills.skills[SkillDefOf.Shooting] = new SkillRecord { Level = combat };
        p.skills.skills[SkillDefOf.Melee] = new SkillRecord { Level = combat };
        PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.Add(p);
        return p;
    }
    static GameComponent_ColonyPsycastChampions Reset()
    {
        Scribe.mode = LoadSaveMode.Inactive;
        Scribe_Values.Data.Clear();
        Current.Game = new Game();
        var comp = new GameComponent_ColonyPsycastChampions(Current.Game);
        Current.Game.component = comp;
        PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.Clear();
        return comp;
    }
    static void Sync() => HediffComp_BestHealerPsycast.SyncColonyChampions(false);
    static bool Heal(Pawn p) => HealerPathUtility.HasHealerSpells(p);
    static bool War(Pawn p) => HealerPathUtility.HasWarriorSpells(p);
    public static void Main()
    {
        foreach (var name in SlaveExclusionUtility.ModClassAbilityDefNames)
            DefDatabase<AbilityDef>.defs.Add(new AbilityDef { defName = name, label = name });
        DefDatabase<HediffDef>.defs.Add(new HediffDef { defName = HealerPathUtility.Marker });
        DefDatabase<HediffDef>.defs.Add(new HediffDef { defName = "HED_BerserkerBody" });

        DefDatabase<HediffDef>.defs.Add(new HediffDef { defName = "HED_PuppeteerPath" });
        DefDatabase<HediffDef>.defs.Add(new HediffDef { defName = "HED_MindControlled" });
        Reset();
        var first = NewPawn(1, 20, 10);
        Sync();
        Check("first psycaster never auto receives healer", !Heal(first));
        Check("first combat-capable psycaster still receives warrior", War(first));
        for (int i = 0; i < 120; i++) Sync();
        Check("repeated sync cannot assign healer", !Heal(first));
        var second = NewPawn(2, 20, 20, 6);
        Sync();
        Check("second strong medic also not automatically chosen", !Heal(second));
        Check("existing warrior retained", War(first) && !War(second));
        HealerPathUtility.AddDesignation(second);
        Sync();
        Check("tree designation grants healer", Heal(second));
        Check("designated healer cannot become warrior", !War(second));
        Check("healer gets level five tier", second.abilities.GetAbility(Def("Psycast_VitalityPulse")) != null);
        Check("healer gets level six tier", second.abilities.GetAbility(Def("Psycast_UltraPsychicHeal")) != null);

        Reset();
        var doctor = NewPawn(3, 20, 20);
        HealerPathUtility.AddDesignation(doctor);
        Sync();
        Check("only marked psycaster does not get warrior fallback", Heal(doctor) && !War(doctor));
        Sync();
        Check("single healer remains separate on next sync", !War(doctor));
        var fighter = NewPawn(4, 0, 10);
        Sync();
        Check("warrior assigned to other eligible pawn", War(fighter) && !Heal(fighter));

        Reset();
        var broken = NewPawn(5, 20, 20, 6);
        foreach (var name in SlaveExclusionUtility.ModClassAbilityDefNames) broken.abilities.GainAbility(Def(name));
        Sync();
        Check("old dual-class save keeps warrior", War(broken));
        Check("old dual-class save loses all healer tiers", !Heal(broken));
        Check("dual-class save not silently marked as tree chosen", !HealerPathUtility.IsChosen(broken));
        for (int i = 0; i < 60; i++) Sync();
        Check("old fallback cannot regrant heal after repair", !Heal(broken));

        Reset();
        var legacy = NewPawn(6, 10, 10, 6);
        legacy.abilities.GainAbility(Def("Psycast_PsychicHeal"));
        Sync();
        Check("old healer-only holder preserved", Heal(legacy) && HealerPathUtility.IsChosen(legacy));
        Check("old healer-only holder not given warrior", !War(legacy));
        var newcomer = NewPawn(7, 20, 20);
        newcomer.abilities.GainAbility(Def("Psycast_PsychicHeal"));
        Sync();
        Check("migration does not adopt later unmarked spells", !Heal(newcomer));

        Reset();
        var protectedDoctor = NewPawn(8, 20, 20);
        HealerPathUtility.AddDesignation(protectedDoctor);
        protectedDoctor.abilities.GainAbility(Def("Psycast_PsychicHeal"));
        protectedDoctor.abilities.GainAbility(Def("Psycast_PsiLance"));
        Sync();
        Check("explicit designation takes precedence over stray warrior spell", Heal(protectedDoctor) && !War(protectedDoctor));
        protectedDoctor.IsSlave = true;
        Sync();
        Check("enslaved healer loses spells and designation", !Heal(protectedDoctor) && !HealerPathUtility.IsChosen(protectedDoctor));
        protectedDoctor.IsSlave = false;
        Sync();
        Check("freed former healer is not automatically redesignated", !Heal(protectedDoctor));

        Reset();
        var body = NewPawn(9, 20, 20);
        body.health.AddHediff(HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("HED_BerserkerBody"), body));
        Sync();
        Check("berserker excluded without Harmony", !Heal(body) && !War(body));

        var saved = Reset();
        NewPawn(10);
        Sync();
        Scribe.mode = LoadSaveMode.Saving;
        saved.ExposeData();
        Check("migration flag serialized", Scribe_Values.Data.ContainsKey("hedManualHealerPolicyApplied"));
        var restored = new GameComponent_ColonyPsycastChampions(Current.Game);
        Scribe.mode = LoadSaveMode.LoadingVars;
        restored.ExposeData();
        Scribe.mode = LoadSaveMode.Inactive;
        Current.Game.component = restored;
        var unexpected = NewPawn(11);
        unexpected.abilities.GainAbility(Def("Psycast_PsychicHeal"));
        Sync();
        Check("loaded migration flag prevents accidental spell adoption", !Heal(unexpected));
        Reset();
        var zeroMedic = NewPawn(12, 15, 0, 0);
        Check("zero shooting and melee not warrior-qualified", !HealerPathUtility.HasCombatSkill(zeroMedic));
        // Simulate the exact reentrant sequence of choosing a healer at a
        // tree, then creating/levelling psylink (which calls Sync itself).
        HealerPathUtility.BeginHealerChoice(zeroMedic);
        zeroMedic.psylink = 1;
        Sync();
        Check("tree healer 0/0 gets no warrior during first psylink hook", Heal(zeroMedic) && !War(zeroMedic));
        zeroMedic.psylink = 2;
        Sync();
        Check("tree healer 0/0 keeps healing at completed awakening", Heal(zeroMedic) && !War(zeroMedic));
        zeroMedic.psylink = 6;
        for (int i = 0; i < 120; i++) Sync();
        Check("tree healer 0/0 remains healer on later level-ups", Heal(zeroMedic) && !War(zeroMedic));
        Check("tree healer 0/0 gets ultra heal", zeroMedic.abilities.GetAbility(Def("Psycast_UltraPsychicHeal")) != null);
        var realFighter = NewPawn(13, 0, 5);
        Sync();
        Check("other positive-skill pawn gets warrior instead", War(realFighter) && !War(zeroMedic));

        Reset();
        var unskilled = NewPawn(14, 0, 0);
        Sync();
        Check("sole unmarked 0/0 pawn is not assigned warrior", !War(unskilled) && !Heal(unskilled));
        unskilled.abilities.GainAbility(Def("Psycast_PsiLance"));
        Sync();
        Check("stray warrior branch stripped from 0/0 pawn", !War(unskilled));
        HealerPathUtility.BeginHealerChoice(unskilled);
        Sync();
        Check("same wrongly assigned 0/0 pawn can recover as healer", Heal(unskilled) && !War(unskilled));

        Reset();
        var zeroDual = NewPawn(15, 10, 0, 6);
        foreach (var name in SlaveExclusionUtility.ModClassAbilityDefNames) zeroDual.abilities.GainAbility(Def(name));
        Sync();
        Check("old 0/0 dual-class case keeps HEALER not warrior", Heal(zeroDual) && !War(zeroDual));
        Check("old 0/0 healer preserved by designation", HealerPathUtility.IsChosen(zeroDual));

        Reset();
        var savedTreeHealer = NewPawn(16, 15, 20, 6);
        foreach (var name in SlaveExclusionUtility.ModClassAbilityDefNames) savedTreeHealer.abilities.GainAbility(Def(name));
        var ordinary = new AbilityDef { defName = "VanillaPsycast", level = 1 };
        savedTreeHealer.abilities.GainAbility(ordinary);
        // OriginState calls this with its saved hedTreeHealer reference at
        // PostLoadInit, BEFORE either component can run FinalizeInit/Sync.
        HealerPathUtility.RestoreRecordedHealer(savedTreeHealer);
        Sync();
        Check("recorded tree choice wins even with positive combat skills", Heal(savedTreeHealer) && !War(savedTreeHealer));
        Check("recorded tree healer keeps psylink", savedTreeHealer.psylink == 6);
        Check("recorded tree healer keeps ordinary psycasts", savedTreeHealer.abilities.GetAbility(ordinary) != null);
        Check("recorded tree healer retains all healing tiers", savedTreeHealer.abilities.GetAbility(Def("Psycast_UltraPsychicHeal")) != null);
        HealerPathUtility.RestoreRecordedHealer(savedTreeHealer);
        Sync();
        Check("restoring recorded healer is idempotent", Heal(savedTreeHealer) && !War(savedTreeHealer));
        Reset();
        var puppeteer = NewPawn(17, 20, 20, 6);
        puppeteer.health.AddHediff(HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("HED_PuppeteerPath"), puppeteer));
        var puppet = NewPawn(18, 20, 20, 6);
        puppet.health.AddHediff(HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("HED_MindControlled"), puppet));
        var eligible = NewPawn(19, 0, 5, 2);
        for (int i = 0; i < 120; i++) Sync();
        Check("puppeteer never receives auto warrior or healer", !War(puppeteer) && !Heal(puppeteer));
        Check("controlled pawn never receives auto warrior or healer", !War(puppet) && !Heal(puppet));
        Check("other eligible warrior still receives unchanged branch", War(eligible));
        Check("puppeteer excluded natively from class candidates", !HediffComp_BestHealerPsycast.IsTrueFreeColonist(puppeteer));
        Check("controlled pawn excluded natively from class candidates", !HediffComp_BestHealerPsycast.IsTrueFreeColonist(puppet));
        Console.WriteLine("TOTAL: " + checks + " native allocation checks passed WITHOUT Harmony");
    }
}
