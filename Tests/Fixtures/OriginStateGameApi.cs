// Test doubles, NOT RimWorld. Source-linked OriginState lifecycle regression.
using System;
using System.Collections.Generic;
using System.Linq;
using HostileEntropyDump.Awakening;
namespace Verse
{
    public enum LoadSaveMode { Inactive, Saving, LoadingVars, PostLoadInit }
    public enum LookMode { Reference, Value }
    public enum WorkTags { Violent }
    public static class Scribe
    {
        public static LoadSaveMode mode;
        public static Dictionary<string, object> Data = new Dictionary<string, object>();
        public static Dictionary<string, bool> Flags = new Dictionary<string, bool>();
        public static void Reset() { mode = LoadSaveMode.Inactive; Data.Clear(); Flags.Clear(); }
    }
    public static class Scribe_Values
    {
        public static void Look<T>(ref T value, string label, T defaultValue = default(T))
        { if (Scribe.mode == LoadSaveMode.Saving) Scribe.Data[label] = value; else if (Scribe.mode == LoadSaveMode.LoadingVars) value = Scribe.Data.TryGetValue(label, out var obj) ? (T)obj : defaultValue; }
    }
    public static class Scribe_References
    {
        public static void Look<T>(ref T value, string label, bool saveDestroyedThings = false) where T : class
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                Scribe.Flags[label] = saveDestroyedThings;
                Scribe.Data[label] = value is Thing t && t.Destroyed && !saveDestroyedThings ? null : (object)value;
            }
            else if (Scribe.mode == LoadSaveMode.LoadingVars) value = Scribe.Data.TryGetValue(label, out var obj) ? (T)obj : null;
        }
    }
    public static class Scribe_Collections
    {
        public static void Look<T>(ref List<T> list, string label, LookMode mode) => Look(ref list, label, false, mode);
        public static void Look<T>(ref List<T> list, string label, bool saveDestroyedThings, LookMode mode)
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                Scribe.Flags[label] = saveDestroyedThings;
                Scribe.Data[label] = list?.Select(v => v is Thing t && t.Destroyed && !saveDestroyedThings ? default(T) : v).ToList();
            }
            else if (Scribe.mode == LoadSaveMode.LoadingVars) list = Scribe.Data.TryGetValue(label, out var obj) ? (obj as List<T>)?.ToList() : null;
        }
        public static void Look<K,V>(ref Dictionary<K,V> dict, string label, LookMode keysMode, LookMode valsMode, ref List<K> keys, ref List<V> vals)
        {
            if (Scribe.mode == LoadSaveMode.Saving) Scribe.Data[label] = new Dictionary<K,V>(dict);
            else if (Scribe.mode == LoadSaveMode.LoadingVars) dict = Scribe.Data.TryGetValue(label, out var obj) ? new Dictionary<K,V>((Dictionary<K,V>)obj) : new Dictionary<K,V>();
        }
    }
    public class Def { public string defName; }
    public class ThingDef : Def { public bool IsMeleeWeapon; }
    public class HediffDef : Def { }
    public static class DefDatabase<T> where T : Def, new()
    {
        static Dictionary<string,T> defs = new Dictionary<string,T>();
        public static T GetNamedSilentFail(string name) => GetNamed(name);
        public static T GetNamed(string name) { if (!defs.ContainsKey(name)) defs[name] = new T { defName = name }; return defs[name]; }
    }
    public class Map { }
    public struct IntVec3 { public int x, z; public float DistanceTo(IntVec3 other) => (float)Math.Sqrt((x-other.x)*(x-other.x)+(z-other.z)*(z-other.z)); }
    public class Thing
    {
        public bool Destroyed, Spawned = true;
        public ThingDef def = new ThingDef();
        public Map Map;
        public IntVec3 Position;
        public bool HostileTo(Pawn other) => true;
    }
    public class ThingWithComps : Thing { }
    public class Corpse : Thing { public Pawn InnerPawn; public int Age; public bool Rotten; }
    public class RaceProperties { public bool Humanlike = true; }
    public class Pawn : Thing
    {
        public RimWorld.Faction Faction = RimWorld.Faction.OfPlayer;
        public RaceProperties RaceProps = new RaceProperties();
        public bool Dead, Discarded, IsPrisoner, Quest, Slave, ViolentDisabled, InMentalState, ChosenHealer;
        public Corpse Corpse;
        public int thingIDNumber, Link;
        public string LabelShortCap = "Test pawn";
        public Pawn_HealthTracker health = new Pawn_HealthTracker();
        public RimWorld.Pawn_AbilityTracker abilities = new RimWorld.Pawn_AbilityTracker();
        public RimWorld.Pawn_SkillTracker skills = new RimWorld.Pawn_SkillTracker();
        public Pawn_EquipmentTracker equipment = new Pawn_EquipmentTracker();
        public bool WorkTagIsDisabled(WorkTags tags) => ViolentDisabled;
    }
    public class Pawn_EquipmentTracker { public ThingWithComps Primary; }
    public class Pawn_HealthTracker
    {
        public HediffSet hediffSet = new HediffSet();
        public void AddHediff(Hediff h) => hediffSet.hediffs.Add(h);
        public void RemoveHediff(Hediff h) => hediffSet.hediffs.Remove(h);
    }
    public class HediffSet { public List<Hediff> hediffs = new List<Hediff>(); }
    public class Hediff { public HediffDef def; public HediffComp_Disappears timer = new HediffComp_Disappears(); public T TryGetComp<T>() where T : class => timer as T; }
    public class HediffComp_Disappears { public int ticksToDisappear, disappearsAfterTicks; }
    public static class HediffMaker
    {
        public static Hediff MakeHediff(HediffDef def, Pawn p)
        { Hediff h = def.defName == "HED_BerserkerBody" ? new Hediff_BerserkerBody() : new Hediff(); h.def = def; return h; }
    }
    public class DamageDef { public bool harmsHealth = true; public bool ExternalViolenceFor(Pawn p) => true; }
    public struct DamageInfo { public Thing Instigator; public DamageDef Def; public float Amount; }
    public class Game { public OriginState state; public T GetComponent<T>() where T : class => state as T; }
    public static class Current { public static Game Game; }
    public class GameComponent { public virtual void ExposeData() { } public virtual void FinalizeInit() { } public virtual void GameComponentTick() { } }
    public static class ModsConfig { public static bool RoyaltyActive = true; }
    public class TickManager { public int TicksGame; }
    public static class Log
    {
        public static List<string> Warnings = new List<string>();
        public static void Message(string s) { }
        public static void Warning(string s) => Warnings.Add(s);
    }
    public interface IArchivable { }
    public class Letter : IArchivable { public string Label; public int arrivalTick; public LookTargets lookTargets; }
    public class LookTargets
    {
        public GlobalTargetInfo PrimaryTarget;
        public static implicit operator LookTargets(Thing t) => new LookTargets { PrimaryTarget = new GlobalTargetInfo { Thing = t } };
    }
    public struct GlobalTargetInfo { public Thing Thing; }
    public class LetterStack
    {
        public List<Letter> LettersListForReading = new List<Letter>();
        public void ReceiveLetter(string title, string text, RimWorld.LetterDef def, LookTargets targets)
        {
            var letter = new Letter { Label = title, arrivalTick = Find.TickManager.TicksGame, lookTargets = targets };
            LettersListForReading.Add(letter); Find.Archive.ArchivablesListForReading.Add(letter);
        }
    }
    public static class Find
    {
        public static TickManager TickManager = new TickManager();
        public static LetterStack LetterStack = new LetterStack();
        public static RimWorld.Archive Archive = new RimWorld.Archive();
    }
}
namespace RimWorld
{
    using Verse;
    public class Faction { public static Faction OfPlayer = new Faction(); }
    public class Archive { public List<IArchivable> ArchivablesListForReading = new List<IArchivable>(); }
    public class LetterDef : Def { }
    public static class LetterDefOf { public static LetterDef NeutralEvent = new LetterDef(); }
    public class AbilityDef : Def { public Type abilityClass; }
    public class Ability { public AbilityDef def; }
    public class Psycast : Ability { }
    public class Pawn_AbilityTracker
    {
        public List<Ability> abilities = new List<Ability>();
        public Ability GetAbility(AbilityDef def) => abilities.FirstOrDefault(a => a.def == def);
        public void GainAbility(AbilityDef def) { if (GetAbility(def) == null) abilities.Add(new Ability { def = def }); }
        public void RemoveAbility(AbilityDef def) => abilities.RemoveAll(a => a.def == def);
    }
    public class SkillDef { }
    public static class SkillDefOf { public static SkillDef Medicine = new SkillDef(); }
    public class SkillRecord { public bool TotallyDisabled; }
    public class Pawn_SkillTracker { public SkillRecord GetSkill(SkillDef d) => new SkillRecord(); }
    public static class PawnsFinder { public static List<Pawn> AllMapsCaravansAndTravellingTransporters_Alive_Colonists = new List<Pawn>(); }
    public static class PawnUtility
    {
        public static bool IsQuestLodger(this Pawn p) => p.Quest;
        public static int GetPsylinkLevel(this Pawn p) => p.Link;
        public static void ChangePsylinkLevel(this Pawn p, int level, bool sendLetter) => p.Link += level;
    }
    public static class HediffDefOf { public static HediffDef BloodLoss = new HediffDef(); }
    public static class ResurrectionUtility
    {
        public static int Calls;
        public static bool Reject, Throw;
        public static bool TryResurrect(Pawn p)
        {
            Calls++;
            if (Throw) throw new InvalidOperationException("simulated game failure");
            if (Reject) return false;
            p.Dead = false; p.Destroyed = false;
            p.Corpse.Destroyed = true; p.Corpse.InnerPawn = null; p.Corpse = null;
            return true;
        }
    }
}
namespace HostileEntropyDump
{
    public static class SlaveExclusionUtility { public static bool IsSlavePawn(Verse.Pawn p) => p.Slave; }
    public static class HediffComp_BestHealerPsycast { public static void SyncColonyChampions(bool log) { } }
    public static class HealerPathUtility
    {
        public static bool HasPuppeteerPath(Verse.Pawn p) => false;
        public static bool IsControlled(Verse.Pawn p) => false;
        public static bool IsChosen(Verse.Pawn p) => p.ChosenHealer;
        public static void RestoreRecordedHealer(Verse.Pawn p) { }
        public static bool HasCombatSkill(Verse.Pawn p) => false;
        public static void BeginHealerChoice(Verse.Pawn p) { p.ChosenHealer = true; }
    }
}
namespace HostileEntropyDump.Awakening
{
    public class Hediff_BerserkerBody : Verse.Hediff
    {
        public int exhaustedUntil;
        public void StopModes(bool fatigue) { }
        public void TickModes() { }
    }
}
