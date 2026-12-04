// Test doubles only. Runs the shipped native class allocator WITHOUT Harmony.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
[assembly: AssemblyVersion("99.0.0.0")]
namespace Verse
{
    public enum ProgramState { Entry, MapInitializing, Playing }
    public enum LoadSaveMode { Inactive, Saving, LoadingVars, PostLoadInit }
    [Flags] public enum WorkTags { None = 0, Violent = 1 }
    public static class Scribe { public static LoadSaveMode mode; }
    public static class Scribe_Values
    {
        public static Dictionary<string, object> Data = new Dictionary<string, object>();
        public static void Look<T>(ref T value, string label, T defaultValue = default(T), bool forceSave = false)
        { if (Scribe.mode == LoadSaveMode.Saving) Data[label] = value; else if (Scribe.mode == LoadSaveMode.LoadingVars) value = Data.TryGetValue(label, out var obj) ? (T)obj : defaultValue; }
    }
    public class Def { public string defName, label; }
    public class HediffDef : Def { }
    public static class DefDatabase<T> where T : Def
    {
        public static List<T> defs = new List<T>();
        public static T GetNamedSilentFail(string name) => defs.FirstOrDefault(d => d.defName == name);
        public static T GetNamed(string name, bool errorOnFail = true) => GetNamedSilentFail(name);
    }
    public class Hediff { public HediffDef def; public Pawn pawn; }
    public class HediffWithComps : Hediff { }
    public class Hediff_Level : HediffWithComps { public int level; }
    public class HediffCompProperties { public Type compClass; }
    public class HediffComp
    {
        public HediffWithComps parent;
        public Pawn Pawn => parent?.pawn;
        public virtual void CompExposeData() { }
        public virtual void CopyFrom(HediffComp other) { }
        public virtual void CompPostPostAdd(DamageInfo? dinfo) { }
        public virtual void CompPostTick(ref float severityAdjustment) { }
    }
    public struct DamageInfo { }
    public class BodyPartRecord { }
    public class DamageWorker { public class DamageResult { } }
    public class HediffSet
    {
        public List<Hediff> hediffs = new List<Hediff>();
        public bool HasHediff(HediffDef def, bool mustBeVisible = false) => hediffs.Any(h => h.def == def);
        public Hediff GetFirstHediffOfDef(HediffDef def, bool mustBeVisible = false) => hediffs.FirstOrDefault(h => h.def == def);
    }
    public class Pawn_HealthTracker
    {
        public HediffSet hediffSet = new HediffSet();
        public void AddHediff(Hediff h, BodyPartRecord part = null, DamageInfo? dinfo = null, DamageWorker.DamageResult result = null) => hediffSet.hediffs.Add(h);
        public void RemoveHediff(Hediff h) => hediffSet.hediffs.Remove(h);
    }
    public static class HediffMaker
    { public static Hediff MakeHediff(HediffDef def, Pawn pawn, BodyPartRecord partRecord = null) => new Hediff { def = def, pawn = pawn }; }
    public struct TaggedString
    {
        public string value;
        public static implicit operator string(TaggedString s) => s.value;
        public static implicit operator TaggedString(string s) => new TaggedString { value = s };
    }
    public class Entity { public string LabelShortCap => "pawn"; }
    public class Thing : Entity { public int thingIDNumber; public RimWorld.Faction Faction { get; set; } }
    public class Pawn : Thing
    {
        public bool Dead { get; set; }
        public bool IsColonist { get; set; } = true;
        public bool IsFreeColonist { get; set; } = true;
        public bool IsFreeNonSlaveColonist { get; set; } = true;
        public bool IsPrisoner { get; set; }
        public bool IsSlave { get; set; }
        public bool IsSlaveOfColony { get; set; }
        public RimWorld.Faction SlaveFaction { get; set; }
        public RimWorld.Pawn_GuestTracker guest;
        public RimWorld.Pawn_SkillTracker skills = new RimWorld.Pawn_SkillTracker();
        public RimWorld.Pawn_AbilityTracker abilities = new RimWorld.Pawn_AbilityTracker();
        public Pawn_HealthTracker health = new Pawn_HealthTracker();
        public bool violentDisabled;
        public int psylink;
        public bool WorkTagIsDisabled(WorkTags tag) => violentDisabled;
    }
    public class Map { public MapPawns mapPawns = new MapPawns(); }
    public class MapPawns { public List<Pawn> AllPawns { get; set; } = new List<Pawn>(); }
    public class Game
    {
        public List<Map> Maps { get; set; } = new List<Map>();
        public GameComponent component;
        public T GetComponent<T>() where T : GameComponent => component as T;
    }
    public class GameComponent
    {
        public GameComponent() { }
        public virtual void ExposeData() { }
        public virtual void FinalizeInit() { }
        public virtual void StartedNewGame() { }
        public virtual void LoadedGame() { }
        public virtual void GameComponentUpdate() { }
        public virtual void GameComponentTick() { }
    }
    public static class Current { public static Game Game { get; set; } public static ProgramState ProgramState { get; set; } = ProgramState.MapInitializing; }
    public static class Log { public static void Message(string text) { } }
    public class LookTargets { public static implicit operator LookTargets(Thing t) => new LookTargets(); }
    public static class Messages { public static void Message(string text, LookTargets targets, RimWorld.MessageTypeDef def, bool historical = true) { } }
}
namespace RimWorld
{
    public class Faction { public bool IsPlayer { get; set; } = true; }
    public class Pawn_GuestTracker { public bool IsSlave { get; set; } }
    public class AbilityDef : Verse.Def { public int level; }
    public class Ability { public AbilityDef def; }
    public class Pawn_AbilityTracker
    {
        public List<Ability> abilities = new List<Ability>();
        public Ability GetAbility(AbilityDef def, bool includeTemporary = false) => abilities.FirstOrDefault(a => a.def == def);
        public void GainAbility(AbilityDef def) { if (GetAbility(def) == null) abilities.Add(new Ability { def = def }); }
        public void RemoveAbility(AbilityDef def) => abilities.RemoveAll(a => a.def == def);
    }
    public class SkillDef : Verse.Def { }
    public static class SkillDefOf
    { public static SkillDef Medicine = new SkillDef(), Shooting = new SkillDef(), Melee = new SkillDef(); }
    public class SkillRecord { public int Level { get; set; } public bool TotallyDisabled { get; set; } }
    public class Pawn_SkillTracker
    {
        public Dictionary<SkillDef, SkillRecord> skills = new Dictionary<SkillDef, SkillRecord>();
        public SkillRecord GetSkill(SkillDef def) => skills.TryGetValue(def, out var sk) ? sk : null;
    }
    public static class PawnUtility { public static int GetPsylinkLevel(this Verse.Pawn p) => p.psylink; }
    public static class PawnsFinder
    {
        public static List<Verse.Pawn> AllMapsCaravansAndTravellingTransporters_Alive_Colonists { get; set; } = new List<Verse.Pawn>();
        public static List<Verse.Pawn> AllMapsCaravansAndTravellingTransporters_Alive_OfPlayerFaction { get; set; } = new List<Verse.Pawn>();
        public static List<Verse.Pawn> AllMapsCaravansAndTravellingTransporters_Alive_SlavesOfColony { get; set; } = new List<Verse.Pawn>();
    }
    public class MessageTypeDef : Verse.Def { }
    public static class MessageTypeDefOf { public static MessageTypeDef PositiveEvent = new MessageTypeDef(); }
}
