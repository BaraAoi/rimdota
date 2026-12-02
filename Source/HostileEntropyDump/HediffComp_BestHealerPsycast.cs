using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace HostileEntropyDump
{
    public class HostileEntropyDumpMod : Mod
    {
        public HostileEntropyDumpMod(ModContentPack content) : base(content)
        {
            Log.Message("[HostileEntropyDump v1.5.3] Мод инициализирован (ветки Лекаря и Бойца, ритуал поглощения жизненной силы и полное исключение рабов активны).");
        }
    }

    [StaticConstructorOnStartup]
    public static class SlaveExclusionStartup
    {
        static SlaveExclusionStartup()
        {
            SlaveExclusionUtility.EnsureStartupExclusionsApplied();
        }
    }

    public static class SlaveExclusionUtility
    {
        public const string SlaveTargetRejectMessage = "Способности не действуют на рабов.";
        public const string SlaveCasterRejectMessage = "Рабы не считаются за пешек поселения и не могут владеть новыми способностями.";

        public static readonly string[] ModClassAbilityDefNames = new string[]
        {
            "Psycast_PsychicHeal",
            "Psycast_VitalityPulse",
            "Psycast_UltraPsychicHeal",
            "Psycast_PsiLance",
            "Psycast_ChainLightning",
            "Psycast_PsychicWave",
            "Psycast_PsiStorm"
        };

        public static readonly string[] AllSlaveExcludedAbilityDefNames = new string[]
        {
            "EntropyDump",
            "Psycast_PsychicHeal",
            "Psycast_VitalityPulse",
            "Psycast_UltraPsychicHeal",
            "Psycast_PsiLance",
            "Psycast_ChainLightning",
            "Psycast_PsychicWave",
            "Psycast_PsiStorm"
        };

        private static readonly List<TargetingParameters> patchedTargetParams = new List<TargetingParameters>(16);

        public static bool IsSlavePawn(Pawn p)
        {
            if (p == null)
            {
                return false;
            }
            if (p.IsSlave || p.IsSlaveOfColony || p.SlaveFaction != null)
            {
                return true;
            }
            if (p.guest != null && p.guest.IsSlave)
            {
                return true;
            }
            if (p.health != null && p.health.hediffSet != null && p.health.hediffSet.hediffs != null)
            {
                List<Hediff> hediffs = p.health.hediffSet.hediffs;
                for (int i = 0; i < hediffs.Count; i++)
                {
                    Hediff h = hediffs[i];
                    if (h != null && h.def != null && !string.IsNullOrEmpty(h.def.defName))
                    {
                        string dn = h.def.defName;
                        if (dn == "Enslaved" ||
                            dn == "SlaveCollar" ||
                            dn.StartsWith("SimpleSlavery_", StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public static bool IsNonSlaveTarget(TargetInfo targ)
        {
            Pawn p = targ.Thing as Pawn;
            if (p != null && IsSlavePawn(p))
            {
                return false;
            }
            return true;
        }

        public static bool StripAllModAbilities(Pawn p)
        {
            if (p == null || p.abilities == null)
            {
                return false;
            }
            bool strippedAny = false;
            for (int i = 0; i < ModClassAbilityDefNames.Length; i++)
            {
                AbilityDef def = DefDatabase<AbilityDef>.GetNamedSilentFail(ModClassAbilityDefNames[i]);
                if (def != null && p.abilities.GetAbility(def, false) != null)
                {
                    p.abilities.RemoveAbility(def);
                    strippedAny = true;
                }
            }
            return strippedAny;
        }

        private static void PatchAbilityTargetParams(AbilityDef abDef)
        {
            if (abDef == null || abDef.verbProperties == null || abDef.verbProperties.targetParams == null)
            {
                return;
            }
            TargetingParameters tp = abDef.verbProperties.targetParams;
            if (patchedTargetParams.Contains(tp))
            {
                return;
            }
            patchedTargetParams.Add(tp);
            Predicate<TargetInfo> prevValidator = tp.validator;
            if (prevValidator == null)
            {
                tp.validator = IsNonSlaveTarget;
            }
            else
            {
                tp.validator = delegate(TargetInfo targ)
                {
                    return IsNonSlaveTarget(targ) && prevValidator(targ);
                };
            }
        }

        public static void EnsureStartupExclusionsApplied()
        {
            // 1. Для всех пси-способностей и способностей мода (включая «Перенос перегрева») рабы буквально
            //    не считаются за пешек при наведении курсора и поиске целей (TargetingParameters.validator).
            for (int i = 0; i < AllSlaveExcludedAbilityDefNames.Length; i++)
            {
                PatchAbilityTargetParams(DefDatabase<AbilityDef>.GetNamedSilentFail(AllSlaveExcludedAbilityDefNames[i]));
            }
            List<AbilityDef> allAbilities = DefDatabase<AbilityDef>.AllDefsListForReading;
            if (allAbilities != null)
            {
                for (int i = 0; i < allAbilities.Count; i++)
                {
                    AbilityDef abDef = allAbilities[i];
                    if (abDef != null && abDef.IsPsycast)
                    {
                        PatchAbilityTargetParams(abDef);
                    }
                }
            }

            // 2. Автоматически сгенерированные движком пси-тренеры уникальных способностей мода (Psytrainer_Psycast_*)
            //    скрываются из торговли/наград и блокируются для рабов и не-чемпионов.
            for (int i = 0; i < ModClassAbilityDefNames.Length; i++)
            {
                string trainerDefName = "Psytrainer_" + ModClassAbilityDefNames[i];
                ThingDef trainerDef = DefDatabase<ThingDef>.GetNamedSilentFail(trainerDefName);
                if (trainerDef == null)
                {
                    continue;
                }
                trainerDef.tradeability = Tradeability.None;
                if (trainerDef.tradeTags != null)
                {
                    trainerDef.tradeTags.Clear();
                }
                if (trainerDef.thingSetMakerTags != null)
                {
                    trainerDef.thingSetMakerTags.Clear();
                }
                if (trainerDef.comps != null)
                {
                    for (int c = 0; c < trainerDef.comps.Count; c++)
                    {
                        CompProperties_UseEffect_GainAbility gainProps = trainerDef.comps[c] as CompProperties_UseEffect_GainAbility;
                        if (gainProps != null)
                        {
                            gainProps.compClass = typeof(CompUseEffect_GainModPsycast);
                        }
                    }
                }
            }

            // 3. Все остальные пси-тренеры и нейроформер пси-связи (PsychicAmplifier) блокируются для рабов,
            //    чтобы рабы ни при каких обстоятельствах не могли получить новые способности.
            List<ThingDef> allThings = DefDatabase<ThingDef>.AllDefsListForReading;
            if (allThings != null)
            {
                for (int i = 0; i < allThings.Count; i++)
                {
                    ThingDef td = allThings[i];
                    if (td == null || td.comps == null)
                    {
                        continue;
                    }
                    for (int c = 0; c < td.comps.Count; c++)
                    {
                        CompProperties cp = td.comps[c];
                        if (cp == null)
                        {
                            continue;
                        }
                        if (cp is CompProperties_UseEffect_GainAbility && cp.compClass == typeof(CompUseEffect_GainAbility))
                        {
                            cp.compClass = typeof(CompUseEffect_NoSlaveGainAbility);
                        }
                        else if (td.defName == "PsychicAmplifier" && cp.compClass == typeof(CompUseEffect_InstallImplant))
                        {
                            cp.compClass = typeof(CompUseEffect_NoSlaveInstallPsylink);
                        }
                    }
                }
            }
        }
    }

    public class CompUseEffect_GainModPsycast : CompUseEffect_GainAbility
    {
        public override AcceptanceReport CanBeUsedBy(Pawn p)
        {
            if (p == null || SlaveExclusionUtility.IsSlavePawn(p))
            {
                return SlaveExclusionUtility.SlaveCasterRejectMessage;
            }
            return "Уникальные пси-способности Лекаря и Бойца колонии выдаются автоматически только свободным поселенцам-чемпионам.";
        }

        public override void DoEffect(Pawn user)
        {
            if (user == null || SlaveExclusionUtility.IsSlavePawn(user) || !HediffComp_BestHealerPsycast.IsTrueFreeColonist(user))
            {
                return;
            }
            HediffComp_BestHealerPsycast.SyncColonyChampions(false);
        }
    }

    public class CompUseEffect_NoSlaveGainAbility : CompUseEffect_GainAbility
    {
        public override AcceptanceReport CanBeUsedBy(Pawn p)
        {
            if (p == null || SlaveExclusionUtility.IsSlavePawn(p))
            {
                return SlaveExclusionUtility.SlaveCasterRejectMessage;
            }
            return base.CanBeUsedBy(p);
        }

        public override void DoEffect(Pawn user)
        {
            if (user == null || SlaveExclusionUtility.IsSlavePawn(user))
            {
                return;
            }
            base.DoEffect(user);
        }
    }

    public class CompUseEffect_NoSlaveInstallPsylink : CompUseEffect_InstallImplant
    {
        public override AcceptanceReport CanBeUsedBy(Pawn p)
        {
            if (p == null || SlaveExclusionUtility.IsSlavePawn(p))
            {
                return SlaveExclusionUtility.SlaveCasterRejectMessage;
            }
            return base.CanBeUsedBy(p);
        }

        public override void DoEffect(Pawn user)
        {
            if (user == null || SlaveExclusionUtility.IsSlavePawn(user))
            {
                return;
            }
            base.DoEffect(user);
        }
    }

    public class GameComponent_ColonyPsycastChampions : GameComponent
    {
        private bool syncedOnFirstPlayFrame = false;
        private int tickCounter = 0;

        public GameComponent_ColonyPsycastChampions(Game game)
        {
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            syncedOnFirstPlayFrame = false;
            SlaveExclusionUtility.EnsureStartupExclusionsApplied();
            HediffComp_BestHealerPsycast.SyncColonyChampions(false);
        }

        public override void StartedNewGame()
        {
            base.StartedNewGame();
            SlaveExclusionUtility.EnsureStartupExclusionsApplied();
            HediffComp_BestHealerPsycast.SyncColonyChampions(true);
        }

        public override void LoadedGame()
        {
            base.LoadedGame();
            SlaveExclusionUtility.EnsureStartupExclusionsApplied();
            HediffComp_BestHealerPsycast.SyncColonyChampions(true);
        }

        public override void GameComponentUpdate()
        {
            base.GameComponentUpdate();
            if (!syncedOnFirstPlayFrame && Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
            {
                syncedOnFirstPlayFrame = true;
                SlaveExclusionUtility.EnsureStartupExclusionsApplied();
                HediffComp_BestHealerPsycast.SyncColonyChampions(false);
            }
        }

        public override void GameComponentTick()
        {
            base.GameComponentTick();
            tickCounter++;
            if (tickCounter >= 60)
            {
                tickCounter = 0;
                if (Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
                {
                    HediffComp_BestHealerPsycast.SyncColonyChampions(false);
                }
            }
        }
    }

    public class HediffCompProperties_BestHealerPsycast : HediffCompProperties
    {
        // Ветка Лекаря (3 способности: 2 -> 5 -> 6 ур.)
        public string abilityDefName = "Psycast_PsychicHeal";
        public int usablePsylinkLevel = 2;
        public string level5AbilityDefName = "Psycast_VitalityPulse";
        public int level5PsylinkLevel = 5;
        public string ultraAbilityDefName = "Psycast_UltraPsychicHeal";
        public int ultraPsylinkLevel = 6;

        // Ветка Бойца (4 способности: 2 -> 4 -> 5 -> 6 ур.)
        public string warriorBaseDefName = "Psycast_PsiLance";
        public int warriorBaseLevel = 2;
        public string warriorLvl4DefName = "Psycast_ChainLightning";
        public int warriorLvl4Level = 4;
        public string warriorLvl5DefName = "Psycast_PsychicWave";
        public int warriorLvl5Level = 5;
        public string warriorUltDefName = "Psycast_PsiStorm";
        public int warriorUltLevel = 6;

        public HediffCompProperties_BestHealerPsycast()
        {
            compClass = typeof(HediffComp_BestHealerPsycast);
        }
    }

    public class HediffComp_BestHealerPsycast : HediffComp
    {
        private int lastRecordedLevel = -1;
        private int tickCounter = 0;
        private bool slaveSnapshotTaken = false;
        private string knownSlaveAbilitiesCsv = "";

        public HediffCompProperties_BestHealerPsycast Props
        {
            get { return (HediffCompProperties_BestHealerPsycast)props; }
        }

        public override void CompExposeData()
        {
            base.CompExposeData();
            Scribe_Values.Look(ref lastRecordedLevel, "lastRecordedLevel", -1, false);
            Scribe_Values.Look(ref slaveSnapshotTaken, "slaveSnapshotTaken", false, false);
            Scribe_Values.Look(ref knownSlaveAbilitiesCsv, "knownSlaveAbilitiesCsv", "", false);
        }

        public override void CopyFrom(HediffComp other)
        {
            base.CopyFrom(other);
            HediffComp_BestHealerPsycast otherComp = other as HediffComp_BestHealerPsycast;
            if (otherComp != null)
            {
                lastRecordedLevel = otherComp.lastRecordedLevel;
                slaveSnapshotTaken = otherComp.slaveSnapshotTaken;
                knownSlaveAbilitiesCsv = otherComp.knownSlaveAbilitiesCsv;
            }
        }

        private void SnapshotOrStripNewSlaveAbilities(Pawn p)
        {
            if (p == null || p.abilities == null || p.abilities.abilities == null)
            {
                return;
            }
            if (!slaveSnapshotTaken)
            {
                string csv = "|";
                List<Ability> list = p.abilities.abilities;
                for (int i = 0; i < list.Count; i++)
                {
                    Ability ab = list[i];
                    if (ab != null && ab.def != null && !string.IsNullOrEmpty(ab.def.defName))
                    {
                        csv = csv + ab.def.defName + "|";
                    }
                }
                knownSlaveAbilitiesCsv = csv;
                slaveSnapshotTaken = true;
                return;
            }

            string allowed = knownSlaveAbilitiesCsv ?? "|";
            List<Ability> cur = p.abilities.abilities;
            for (int i = cur.Count - 1; i >= 0; i--)
            {
                Ability ab = cur[i];
                if (ab == null || ab.def == null || string.IsNullOrEmpty(ab.def.defName))
                {
                    continue;
                }
                string token = "|" + ab.def.defName + "|";
                if (allowed.IndexOf(token, StringComparison.Ordinal) < 0)
                {
                    p.abilities.RemoveAbility(ab.def);
                }
            }
        }

        public override void CompPostPostAdd(DamageInfo? dinfo)
        {
            base.CompPostPostAdd(dinfo);
            if (parent != null && Pawn != null)
            {
                if (SlaveExclusionUtility.IsSlavePawn(Pawn))
                {
                    SlaveExclusionUtility.StripAllModAbilities(Pawn);
                    SnapshotOrStripNewSlaveAbilities(Pawn);
                    Hediff_Psylink psylink = parent as Hediff_Psylink;
                    if (psylink != null)
                    {
                        psylink.suppressPostAddLetter = true;
                    }
                }
                else if (!IsTrueFreeColonist(Pawn))
                {
                    SlaveExclusionUtility.StripAllModAbilities(Pawn);
                }
            }
            Hediff_Level hl = parent as Hediff_Level;
            lastRecordedLevel = hl != null ? hl.level : 1;
            if (Current.ProgramState != ProgramState.Entry && Scribe.mode == LoadSaveMode.Inactive)
            {
                SyncColonyChampions(false);
            }
        }

        public override void CompPostTick(ref float severityAdjustment)
        {
            base.CompPostTick(ref severityAdjustment);
            if (parent != null && Pawn != null && !IsTrueFreeColonist(Pawn))
            {
                bool strippedMod = SlaveExclusionUtility.StripAllModAbilities(Pawn);
                if (SlaveExclusionUtility.IsSlavePawn(Pawn))
                {
                    SnapshotOrStripNewSlaveAbilities(Pawn);
                }
                if (strippedMod && Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
                {
                    SyncColonyChampions(false);
                }
                return;
            }

            if (slaveSnapshotTaken)
            {
                slaveSnapshotTaken = false;
                knownSlaveAbilitiesCsv = "";
            }

            Hediff_Level hl = parent as Hediff_Level;
            if (hl == null)
            {
                return;
            }

            if (lastRecordedLevel < 0 || hl.level != lastRecordedLevel)
            {
                lastRecordedLevel = hl.level;
                if (Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
                {
                    SyncColonyChampions(false);
                }
                return;
            }

            tickCounter++;
            if (tickCounter >= 60)
            {
                tickCounter = 0;
                if (Current.ProgramState == ProgramState.Playing && Scribe.mode == LoadSaveMode.Inactive)
                {
                    SyncColonyChampions(false);
                }
            }
        }

        public static bool IsTrueFreeColonist(Pawn p)
        {
            return p != null
                && !p.Dead
                && p.IsColonist
                && p.IsFreeColonist
                && p.IsFreeNonSlaveColonist
                && !p.IsPrisoner
                && !SlaveExclusionUtility.IsSlavePawn(p);
        }

        public static int GetEffectivePsylinkLevel(Pawn p)
        {
            if (p == null || SlaveExclusionUtility.IsSlavePawn(p))
            {
                return 0;
            }

            int best = p.GetPsylinkLevel();

            if (p.health != null && p.health.hediffSet != null && p.health.hediffSet.hediffs != null)
            {
                List<Hediff> hediffs = p.health.hediffSet.hediffs;
                for (int i = 0; i < hediffs.Count; i++)
                {
                    Hediff_Level hl = hediffs[i] as Hediff_Level;
                    if (hl != null && hl.def != null && hl.def.defName != null)
                    {
                        string dn = hl.def.defName;
                        if (dn == "PsychicAmplifier" ||
                            dn.IndexOf("Psylink", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            dn.IndexOf("Psycast", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            if (hl.level > best)
                            {
                                best = hl.level;
                            }
                        }
                    }
                }
            }

            if (p.abilities != null && p.abilities.abilities != null)
            {
                List<Ability> abList = p.abilities.abilities;
                for (int i = 0; i < abList.Count; i++)
                {
                    Ability ab = abList[i];
                    if (ab != null && ab.def != null && ab.def.level > best)
                    {
                        best = ab.def.level;
                    }
                }
            }

            return best;
        }

        public static void SyncColonyChampions(bool logSummary)
        {
            if (Scribe.mode != LoadSaveMode.Inactive || Current.Game == null || Current.ProgramState == ProgramState.Entry)
            {
                return;
            }

            AbilityDef healBase = DefDatabase<AbilityDef>.GetNamedSilentFail("Psycast_PsychicHeal");
            AbilityDef healLvl5 = DefDatabase<AbilityDef>.GetNamedSilentFail("Psycast_VitalityPulse");
            AbilityDef healUlt = DefDatabase<AbilityDef>.GetNamedSilentFail("Psycast_UltraPsychicHeal");

            AbilityDef warBase = DefDatabase<AbilityDef>.GetNamedSilentFail("Psycast_PsiLance");
            AbilityDef warLvl4 = DefDatabase<AbilityDef>.GetNamedSilentFail("Psycast_ChainLightning");
            AbilityDef warLvl5 = DefDatabase<AbilityDef>.GetNamedSilentFail("Psycast_PsychicWave");
            AbilityDef warUlt = DefDatabase<AbilityDef>.GetNamedSilentFail("Psycast_PsiStorm");

            if (healBase == null && warBase == null)
            {
                return;
            }

            List<Pawn> allPlayerPawns = CollectAllPlayerPawns();

            // 1. Рабы и не-колонисты НИКОГДА не считаются за пешек поселения и мгновенно теряют любые новые способности.
            //    Пацифисты теряют боевую ветку, неспособные к медицине теряют ветку лекаря.
            List<Pawn> freePsycasters = new List<Pawn>();
            for (int i = 0; i < allPlayerPawns.Count; i++)
            {
                Pawn p = allPlayerPawns[i];
                if (p == null || p.abilities == null)
                {
                    continue;
                }

                if (!IsTrueFreeColonist(p))
                {
                    RemoveHealerAbilities(p, healBase, healLvl5, healUlt);
                    RemoveWarriorAbilities(p, warBase, warLvl4, warLvl5, warUlt);
                    continue;
                }

                if (p.WorkTagIsDisabled(WorkTags.Violent))
                {
                    RemoveWarriorAbilities(p, warBase, warLvl4, warLvl5, warUlt);
                }

                if (GetMedicineLevel(p) < 0)
                {
                    RemoveHealerAbilities(p, healBase, healLvl5, healUlt);
                }

                if (GetEffectivePsylinkLevel(p) >= 1)
                {
                    freePsycasters.Add(p);
                }
                else
                {
                    // Пешки без пси-связи не могут удерживать слоты уникальных пси-веток
                    RemoveHealerAbilities(p, healBase, healLvl5, healUlt);
                    RemoveWarriorAbilities(p, warBase, warLvl4, warLvl5, warUlt);
                }
            }

            if (freePsycasters.Count == 0)
            {
                if (logSummary)
                {
                    Log.Message("[HostileEntropyDump v1.5.3] Мир загружен: активных свободных псиоников пока нет (рабы не учитываются; ветки Лекаря и Бойца пробудятся автоматически у свободных поселенцев).");
                }
                return;
            }

            // 2. Проверяем текущих живых владельцев (строго не более 1 на каждую ветку)
            List<Pawn> healerHolders = new List<Pawn>();
            List<Pawn> warriorHolders = new List<Pawn>();

            for (int i = 0; i < freePsycasters.Count; i++)
            {
                Pawn p = freePsycasters[i];
                if (GetMedicineLevel(p) >= 0 && HasAnyHealerAbility(p, healBase, healLvl5, healUlt))
                {
                    healerHolders.Add(p);
                }
                if (GetCombatLevel(p) >= 0 && HasAnyWarriorAbility(p, warBase, warLvl4, warLvl5, warUlt))
                {
                    warriorHolders.Add(p);
                }
            }

            Pawn healerChampion = null;
            if (healerHolders.Count > 1)
            {
                healerChampion = PickCanonicalHealerHolder(healerHolders, healLvl5, healUlt);
                for (int i = 0; i < healerHolders.Count; i++)
                {
                    if (healerHolders[i] != healerChampion)
                    {
                        RemoveHealerAbilities(healerHolders[i], healBase, healLvl5, healUlt);
                    }
                }
            }
            else if (healerHolders.Count == 1)
            {
                healerChampion = healerHolders[0];
            }

            Pawn warriorChampion = null;
            if (warriorHolders.Count > 1)
            {
                warriorChampion = PickCanonicalWarriorHolder(warriorHolders, warLvl4, warLvl5, warUlt);
                for (int i = 0; i < warriorHolders.Count; i++)
                {
                    if (warriorHolders[i] != warriorChampion)
                    {
                        RemoveWarriorAbilities(warriorHolders[i], warBase, warLvl4, warLvl5, warUlt);
                    }
                }
            }
            else if (warriorHolders.Count == 1)
            {
                warriorChampion = warriorHolders[0];
            }

            // Если ранее в поселении был всего 1 свободный псионик (и держал обе ветки), а теперь появился второй свободный псионик —
            // разделяем роли между двумя разными свободными псиониками (рабы не учитываются).
            if (healerChampion != null && healerChampion == warriorChampion && freePsycasters.Count >= 2)
            {
                Pawn altHealer = FindBestHealerCandidate(freePsycasters, warriorChampion);
                Pawn altWarrior = FindBestWarriorCandidate(freePsycasters, healerChampion);
                if (altHealer != null && altWarrior != null)
                {
                    int splitKeepWarriorScore = GetCombatLevel(warriorChampion) + GetMedicineLevel(altHealer);
                    int splitKeepHealerScore = GetMedicineLevel(healerChampion) + GetCombatLevel(altWarrior);
                    if (splitKeepWarriorScore > splitKeepHealerScore)
                    {
                        RemoveHealerAbilities(healerChampion, healBase, healLvl5, healUlt);
                        healerChampion = altHealer;
                    }
                    else
                    {
                        RemoveWarriorAbilities(warriorChampion, warBase, warLvl4, warLvl5, warUlt);
                        warriorChampion = altWarrior;
                    }
                }
                else if (altWarrior != null)
                {
                    RemoveWarriorAbilities(warriorChampion, warBase, warLvl4, warLvl5, warUlt);
                    warriorChampion = altWarrior;
                }
                else if (altHealer != null)
                {
                    RemoveHealerAbilities(healerChampion, healBase, healLvl5, healUlt);
                    healerChampion = altHealer;
                }
            }

            // 3. Назначаем свободные роли ретроспективно (сразу при входе в сохранение и при получении пси-связи)
            if (healerChampion == null && warriorChampion == null)
            {
                Pawn pairHealer;
                Pawn pairWarrior;
                FindOptimalDistinctPair(freePsycasters, out pairHealer, out pairWarrior);
                if (pairHealer != null && pairWarrior != null)
                {
                    healerChampion = pairHealer;
                    warriorChampion = pairWarrior;
                }
                else
                {
                    healerChampion = FindBestHealerCandidate(freePsycasters, null);
                    warriorChampion = FindBestWarriorCandidate(freePsycasters, healerChampion);
                    if (warriorChampion == null)
                    {
                        // Если в колонии всего 1 способный к бою свободный псионик — выдаём ветку ему
                        warriorChampion = FindBestWarriorCandidate(freePsycasters, null);
                    }
                }
            }
            else if (healerChampion == null)
            {
                healerChampion = FindBestHealerCandidate(freePsycasters, warriorChampion);
                if (healerChampion == null)
                {
                    healerChampion = FindBestHealerCandidate(freePsycasters, null);
                }
            }
            else if (warriorChampion == null)
            {
                warriorChampion = FindBestWarriorCandidate(freePsycasters, healerChampion);
                if (warriorChampion == null)
                {
                    warriorChampion = FindBestWarriorCandidate(freePsycasters, null);
                }
            }

            // 4. Выдаём базовую способность и 100% все открытые ступени по текущему уровню пси-связи
            if (healerChampion != null && healBase != null)
            {
                SyncHealerAbilitiesOnChampion(healerChampion, healBase, healLvl5, healUlt);
            }

            if (warriorChampion != null && warBase != null)
            {
                SyncWarriorAbilitiesOnChampion(warriorChampion, warBase, warLvl4, warLvl5, warUlt);
            }

            if (logSummary)
            {
                string hName = healerChampion != null ? (healerChampion.LabelShortCap + " [пси " + GetEffectivePsylinkLevel(healerChampion) + "]") : "нет";
                string wName = warriorChampion != null ? (warriorChampion.LabelShortCap + " [пси " + GetEffectivePsylinkLevel(warriorChampion) + "]") : "нет";
                Log.Message("[HostileEntropyDump v1.5.3] Чемпионы колонии синхронизированы: Лекарь = " + hName + ", Боец = " + wName + ".");
            }
        }

        private static void SyncHealerAbilitiesOnChampion(Pawn pawn, AbilityDef healBase, AbilityDef healLvl5, AbilityDef healUlt)
        {
            if (!IsTrueFreeColonist(pawn))
            {
                return;
            }
            int curLvl = GetEffectivePsylinkLevel(pawn);
            if (pawn.abilities.GetAbility(healBase, false) == null)
            {
                pawn.abilities.GainAbility(healBase);
                if (Current.ProgramState == ProgramState.Playing)
                {
                    string msg = curLvl >= 2
                        ? (pawn.LabelShortCap + " (лучший лекарь поселения) пробудил(а) пси-способность «" + healBase.label + "»!")
                        : (pawn.LabelShortCap + " (лучший лекарь поселения) получил(а) пси-способность «" + healBase.label + "» (применение со 2-го уровня пси-связи).");
                    Messages.Message(msg, pawn, MessageTypeDefOf.PositiveEvent, true);
                }
            }
            GrantHigherTierIfEligible(pawn, curLvl, healLvl5, 5);
            GrantHigherTierIfEligible(pawn, curLvl, healUlt, 6);
        }

        private static void SyncWarriorAbilitiesOnChampion(Pawn pawn, AbilityDef warBase, AbilityDef warLvl4, AbilityDef warLvl5, AbilityDef warUlt)
        {
            if (!IsTrueFreeColonist(pawn))
            {
                return;
            }
            int curLvl = GetEffectivePsylinkLevel(pawn);
            if (pawn.abilities.GetAbility(warBase, false) == null)
            {
                pawn.abilities.GainAbility(warBase);
                if (Current.ProgramState == ProgramState.Playing)
                {
                    string msg = curLvl >= 2
                        ? (pawn.LabelShortCap + " (лучший боец поселения) пробудил(а) боевую пси-способность «" + warBase.label + "»!")
                        : (pawn.LabelShortCap + " (лучший боец поселения) получил(а) боевую пси-способность «" + warBase.label + "» (применение со 2-го уровня пси-связи).");
                    Messages.Message(msg, pawn, MessageTypeDefOf.PositiveEvent, true);
                }
            }
            GrantHigherTierIfEligible(pawn, curLvl, warLvl4, 4);
            GrantHigherTierIfEligible(pawn, curLvl, warLvl5, 5);
            GrantHigherTierIfEligible(pawn, curLvl, warUlt, 6);
        }

        private static void GrantHigherTierIfEligible(Pawn pawn, int curPsylinkLevel, AbilityDef tierDef, int reqLevel)
        {
            if (tierDef == null || curPsylinkLevel < reqLevel || !IsTrueFreeColonist(pawn))
            {
                return;
            }
            if (pawn.abilities.GetAbility(tierDef, false) == null)
            {
                pawn.abilities.GainAbility(tierDef);
                if (Current.ProgramState == ProgramState.Playing)
                {
                    Messages.Message(
                        pawn.LabelShortCap + " достиг(ла) " + reqLevel + "-го уровня пси-связи и со 100% шансом пробудил(а) пси-способность «" + tierDef.label + "»!",
                        pawn,
                        MessageTypeDefOf.PositiveEvent,
                        true
                    );
                }
            }
        }

        private static void FindOptimalDistinctPair(List<Pawn> psycasters, out Pawn bestHealer, out Pawn bestWarrior)
        {
            bestHealer = null;
            bestWarrior = null;
            int bestCombinedScore = -1;
            int bestCombinedPsylink = -1;
            int bestSecondaryCombat = -1;

            for (int i = 0; i < psycasters.Count; i++)
            {
                Pawn h = psycasters[i];
                int med = GetMedicineLevel(h);
                if (med < 0)
                {
                    continue;
                }

                for (int j = 0; j < psycasters.Count; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }
                    Pawn w = psycasters[j];
                    int comb = GetCombatLevel(w);
                    if (comb < 0)
                    {
                        continue;
                    }

                    int combined = med + comb;
                    int psiSum = GetEffectivePsylinkLevel(h) + GetEffectivePsylinkLevel(w);
                    int secComb = GetSecondaryCombatSum(w);

                    bool better = false;
                    if (combined > bestCombinedScore)
                    {
                        better = true;
                    }
                    else if (combined == bestCombinedScore)
                    {
                        if (psiSum > bestCombinedPsylink)
                        {
                            better = true;
                        }
                        else if (psiSum == bestCombinedPsylink && secComb > bestSecondaryCombat)
                        {
                            better = true;
                        }
                    }

                    if (better)
                    {
                        bestCombinedScore = combined;
                        bestCombinedPsylink = psiSum;
                        bestSecondaryCombat = secComb;
                        bestHealer = h;
                        bestWarrior = w;
                    }
                }
            }
        }

        private static Pawn FindBestHealerCandidate(List<Pawn> psycasters, Pawn excludePawn)
        {
            Pawn best = null;
            int bestMed = -1;
            int bestPsi = -1;

            for (int i = 0; i < psycasters.Count; i++)
            {
                Pawn cand = psycasters[i];
                if (cand == null || cand == excludePawn || !IsTrueFreeColonist(cand))
                {
                    continue;
                }
                int med = GetMedicineLevel(cand);
                if (med < 0)
                {
                    continue;
                }
                int psi = GetEffectivePsylinkLevel(cand);
                if (best == null ||
                    med > bestMed ||
                    (med == bestMed && psi > bestPsi) ||
                    (med == bestMed && psi == bestPsi && cand.thingIDNumber < best.thingIDNumber))
                {
                    best = cand;
                    bestMed = med;
                    bestPsi = psi;
                }
            }
            return best;
        }

        private static Pawn FindBestWarriorCandidate(List<Pawn> psycasters, Pawn excludePawn)
        {
            Pawn best = null;
            int bestCombat = -1;
            int bestSum = -1;
            int bestPsi = -1;

            for (int i = 0; i < psycasters.Count; i++)
            {
                Pawn cand = psycasters[i];
                if (cand == null || cand == excludePawn || !IsTrueFreeColonist(cand))
                {
                    continue;
                }
                int comb = GetCombatLevel(cand);
                if (comb < 0)
                {
                    continue;
                }
                int sum = GetSecondaryCombatSum(cand);
                int psi = GetEffectivePsylinkLevel(cand);
                if (best == null ||
                    comb > bestCombat ||
                    (comb == bestCombat && sum > bestSum) ||
                    (comb == bestCombat && sum == bestSum && psi > bestPsi) ||
                    (comb == bestCombat && sum == bestSum && psi == bestPsi && cand.thingIDNumber < best.thingIDNumber))
                {
                    best = cand;
                    bestCombat = comb;
                    bestSum = sum;
                    bestPsi = psi;
                }
            }
            return best;
        }

        private static List<Pawn> CollectAllPlayerPawns()
        {
            List<Pawn> result = new List<Pawn>();
            AddUniquePawns(result, PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists);
            AddUniquePawns(result, PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction);
            AddUniquePawns(result, PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_SlavesOfColony);

            if (Current.Game != null && Current.Game.Maps != null)
            {
                List<Map> maps = Current.Game.Maps;
                for (int m = 0; m < maps.Count; m++)
                {
                    Map map = maps[m];
                    if (map == null || map.mapPawns == null)
                    {
                        continue;
                    }
                    List<Pawn> allPawns = map.mapPawns.AllPawns;
                    if (allPawns != null)
                    {
                        for (int i = 0; i < allPawns.Count; i++)
                        {
                            Pawn p = allPawns[i];
                            if (p != null && ((p.Faction != null && p.Faction.IsPlayer) || SlaveExclusionUtility.IsSlavePawn(p)) && !result.Contains(p))
                            {
                                result.Add(p);
                            }
                        }
                    }
                }
            }

            return result;
        }

        private static void AddUniquePawns(List<Pawn> target, List<Pawn> source)
        {
            if (source == null)
            {
                return;
            }
            for (int i = 0; i < source.Count; i++)
            {
                Pawn p = source[i];
                if (p != null && !target.Contains(p))
                {
                    target.Add(p);
                }
            }
        }

        private static bool HasAnyHealerAbility(Pawn pawn, AbilityDef healDef, AbilityDef lvl5Def, AbilityDef ultraDef)
        {
            if (pawn == null || pawn.abilities == null)
            {
                return false;
            }
            if (healDef != null && pawn.abilities.GetAbility(healDef, false) != null)
            {
                return true;
            }
            if (lvl5Def != null && pawn.abilities.GetAbility(lvl5Def, false) != null)
            {
                return true;
            }
            if (ultraDef != null && pawn.abilities.GetAbility(ultraDef, false) != null)
            {
                return true;
            }
            return false;
        }

        private static bool HasAnyWarriorAbility(Pawn pawn, AbilityDef warBase, AbilityDef warLvl4, AbilityDef warLvl5, AbilityDef warUlt)
        {
            if (pawn == null || pawn.abilities == null)
            {
                return false;
            }
            if (warBase != null && pawn.abilities.GetAbility(warBase, false) != null)
            {
                return true;
            }
            if (warLvl4 != null && pawn.abilities.GetAbility(warLvl4, false) != null)
            {
                return true;
            }
            if (warLvl5 != null && pawn.abilities.GetAbility(warLvl5, false) != null)
            {
                return true;
            }
            if (warUlt != null && pawn.abilities.GetAbility(warUlt, false) != null)
            {
                return true;
            }
            return false;
        }

        private static void RemoveHealerAbilities(Pawn pawn, AbilityDef healDef, AbilityDef lvl5Def, AbilityDef ultraDef)
        {
            if (pawn == null || pawn.abilities == null)
            {
                return;
            }
            if (healDef != null && pawn.abilities.GetAbility(healDef, false) != null)
            {
                pawn.abilities.RemoveAbility(healDef);
            }
            if (lvl5Def != null && pawn.abilities.GetAbility(lvl5Def, false) != null)
            {
                pawn.abilities.RemoveAbility(lvl5Def);
            }
            if (ultraDef != null && pawn.abilities.GetAbility(ultraDef, false) != null)
            {
                pawn.abilities.RemoveAbility(ultraDef);
            }
        }

        private static void RemoveWarriorAbilities(Pawn pawn, AbilityDef warBase, AbilityDef warLvl4, AbilityDef warLvl5, AbilityDef warUlt)
        {
            if (pawn == null || pawn.abilities == null)
            {
                return;
            }
            if (warBase != null && pawn.abilities.GetAbility(warBase, false) != null)
            {
                pawn.abilities.RemoveAbility(warBase);
            }
            if (warLvl4 != null && pawn.abilities.GetAbility(warLvl4, false) != null)
            {
                pawn.abilities.RemoveAbility(warLvl4);
            }
            if (warLvl5 != null && pawn.abilities.GetAbility(warLvl5, false) != null)
            {
                pawn.abilities.RemoveAbility(warLvl5);
            }
            if (warUlt != null && pawn.abilities.GetAbility(warUlt, false) != null)
            {
                pawn.abilities.RemoveAbility(warUlt);
            }
        }

        private static Pawn PickCanonicalHealerHolder(List<Pawn> holders, AbilityDef lvl5Def, AbilityDef ultraDef)
        {
            Pawn best = holders[0];
            for (int i = 1; i < holders.Count; i++)
            {
                Pawn cand = holders[i];
                int aTier = GetHealerTierScore(cand, lvl5Def, ultraDef);
                int bTier = GetHealerTierScore(best, lvl5Def, ultraDef);
                int aPsi = GetEffectivePsylinkLevel(cand);
                int bPsi = GetEffectivePsylinkLevel(best);
                if (aTier != bTier ? aTier > bTier :
                    (GetMedicineLevel(cand) != GetMedicineLevel(best) ? GetMedicineLevel(cand) > GetMedicineLevel(best) :
                    (aPsi != bPsi ? aPsi > bPsi :
                    cand.thingIDNumber < best.thingIDNumber)))
                {
                    best = cand;
                }
            }
            return best;
        }

        private static Pawn PickCanonicalWarriorHolder(List<Pawn> holders, AbilityDef warLvl4, AbilityDef warLvl5, AbilityDef warUlt)
        {
            Pawn best = holders[0];
            for (int i = 1; i < holders.Count; i++)
            {
                Pawn cand = holders[i];
                int aTier = GetWarriorTierScore(cand, warLvl4, warLvl5, warUlt);
                int bTier = GetWarriorTierScore(best, warLvl4, warLvl5, warUlt);
                int aPsi = GetEffectivePsylinkLevel(cand);
                int bPsi = GetEffectivePsylinkLevel(best);
                if (aTier != bTier ? aTier > bTier :
                    (GetCombatLevel(cand) != GetCombatLevel(best) ? GetCombatLevel(cand) > GetCombatLevel(best) :
                    (aPsi != bPsi ? aPsi > bPsi :
                    cand.thingIDNumber < best.thingIDNumber)))
                {
                    best = cand;
                }
            }
            return best;
        }

        private static int GetHealerTierScore(Pawn p, AbilityDef lvl5Def, AbilityDef ultraDef)
        {
            if (p == null || p.abilities == null)
            {
                return 0;
            }
            if (ultraDef != null && p.abilities.GetAbility(ultraDef, false) != null)
            {
                return 2;
            }
            if (lvl5Def != null && pawnHasAbility(p, lvl5Def))
            {
                return 1;
            }
            return 0;
        }

        private static bool pawnHasAbility(Pawn p, AbilityDef def)
        {
            return p != null && p.abilities != null && def != null && p.abilities.GetAbility(def, false) != null;
        }

        private static int GetWarriorTierScore(Pawn p, AbilityDef warLvl4, AbilityDef warLvl5, AbilityDef warUlt)
        {
            if (p == null || p.abilities == null)
            {
                return 0;
            }
            if (warUlt != null && p.abilities.GetAbility(warUlt, false) != null)
            {
                return 3;
            }
            if (warLvl5 != null && p.abilities.GetAbility(warLvl5, false) != null)
            {
                return 2;
            }
            if (warLvl4 != null && p.abilities.GetAbility(warLvl4, false) != null)
            {
                return 1;
            }
            return 0;
        }

        private static int GetMedicineLevel(Pawn p)
        {
            if (p == null || p.skills == null || SlaveExclusionUtility.IsSlavePawn(p))
            {
                return -1;
            }
            SkillRecord sk = p.skills.GetSkill(SkillDefOf.Medicine);
            if (sk == null || sk.TotallyDisabled)
            {
                return -1;
            }
            return sk.Level;
        }

        private static int GetCombatLevel(Pawn p)
        {
            if (p == null || p.skills == null || SlaveExclusionUtility.IsSlavePawn(p) || p.WorkTagIsDisabled(WorkTags.Violent))
            {
                return -1;
            }
            int best = -1;
            SkillRecord shoot = p.skills.GetSkill(SkillDefOf.Shooting);
            if (shoot != null && !shoot.TotallyDisabled && shoot.Level > best)
            {
                best = shoot.Level;
            }
            SkillRecord melee = p.skills.GetSkill(SkillDefOf.Melee);
            if (melee != null && !melee.TotallyDisabled && melee.Level > best)
            {
                best = melee.Level;
            }
            return best;
        }

        private static int GetSecondaryCombatSum(Pawn p)
        {
            if (p == null || p.skills == null || SlaveExclusionUtility.IsSlavePawn(p))
            {
                return 0;
            }
            int sum = 0;
            SkillRecord shoot = p.skills.GetSkill(SkillDefOf.Shooting);
            if (shoot != null && !shoot.TotallyDisabled)
            {
                sum += shoot.Level;
            }
            SkillRecord melee = p.skills.GetSkill(SkillDefOf.Melee);
            if (melee != null && !melee.TotallyDisabled)
            {
                sum += melee.Level;
            }
            return sum;
        }
    }
}
