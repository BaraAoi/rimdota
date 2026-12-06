// Isolated test doubles, NOT game/Harmony execution or real serialization.
using System;
using System.Collections.Generic;
using System.Linq;
namespace HarmonyLib
{
    public class HarmonyPatch : Attribute { public HarmonyPatch() { } public HarmonyPatch(Type t, string method) { } }
    public class HarmonyPriority : Attribute { public HarmonyPriority(int p) { } }
    public static class Priority { public const int First = 800, Last = 0; }
}
namespace Verse
{
    public interface IExposable { void ExposeData(); }
    public enum LoadSaveMode { Inactive, Saving, LoadingVars, PostLoadInit }
    public enum LookMode { Deep }
    public static class Scribe { public static LoadSaveMode mode; public static Dictionary<string,object> Data = new(); }
    public static class Scribe_Values
    {
        public static void Look<T>(ref T x, string key, T defaultValue = default(T))
        { if (Scribe.mode == LoadSaveMode.Saving) Scribe.Data[key] = x; if (Scribe.mode == LoadSaveMode.LoadingVars) x = Scribe.Data.TryGetValue(key,out var v) ? (T)v : defaultValue; }
    }
    public static class Scribe_References
    {
        public static void Look<T>(ref T x, string key, bool saveDestroyedThings = false) where T : class
        { if (Scribe.mode == LoadSaveMode.Saving) Scribe.Data[key] = x; if (Scribe.mode == LoadSaveMode.LoadingVars) x = Scribe.Data.TryGetValue(key,out var v) ? v as T : null; }
    }
    public static class Scribe_Defs { public static void Look<T>(ref T x, string key) where T : class => Scribe_References.Look(ref x,key); }
    public static class Scribe_Collections
    {
        public static void Look<T>(ref List<T> x, string key, LookMode mode)
        { if (Scribe.mode == LoadSaveMode.Saving) Scribe.Data[key] = x?.ToList(); if (Scribe.mode == LoadSaveMode.LoadingVars) x = Scribe.Data.TryGetValue(key,out var v) ? (v as List<T>)?.ToList() : null; }
    }
    public class Game { public HostileEntropyDump.Awakening.PuppeteerState state; public T GetComponent<T>() where T : class => state as T; }
    public static class Current { public static Game Game; }
    public class GameComponent { public virtual void ExposeData() { } public virtual void GameComponentTick() { } }
    public class HediffDef { public string defName; }
    public static class DefDatabase<T> where T : HediffDef, new()
    { static Dictionary<string,T> defs = new(); public static T GetNamed(string name) { if (!defs.ContainsKey(name)) defs[name] = new T { defName=name }; return defs[name]; } }
    public class Hediff { public HediffDef def; }
    public class HediffSet
    {
        public List<Hediff> hediffs = new();
        public bool HasHediff(HediffDef d) => hediffs.Any(h=>h.def==d);
        public Hediff GetFirstHediffOfDef(HediffDef d) => hediffs.FirstOrDefault(h=>h.def==d);
    }
    public class PawnCapacityDef { }
    public class Pawn_HealthTracker
    {
        public HediffSet hediffSet = new(); public Capacities capacities = new();
        public void AddHediff(Hediff h) => hediffSet.hediffs.Add(h);
        public void RemoveHediff(Hediff h) => hediffSet.hediffs.Remove(h);
    }
    public class Capacities { public bool conscious = true; public bool CapableOf(PawnCapacityDef d) => conscious; }
    public static class HediffMaker
    { public static Hediff MakeHediff(HediffDef d, Pawn p) => d.defName=="HED_PuppeteerPath" ? new HostileEntropyDump.Awakening.Hediff_Puppeteer { def=d } : new Hediff { def=d }; }
    public class RaceProperties { public bool Humanlike = true; }
    public class PawnKindDef { }
    public class Pawn
    {
        public bool Dead, Discarded, Destroyed, Downed, Quest, Slave;
        public float Sensitivity = 1, DamageTaken;
        public int Psylink = 1;
        public RimWorld.Faction Faction = RimWorld.Faction.OfPlayer;
        public RaceProperties RaceProps = new(); public Pawn_HealthTracker health = new();
        public RimWorld.Pawn_GuestTracker guest; public PawnKindDef kindDef = new();
        public Pawn() { guest = new RimWorld.Pawn_GuestTracker(this); }
        public DraftTracker drafter = new(); public Verse.AI.JobTracker jobs = new();
        public bool IsPrisoner => guest.GuestStatus == RimWorld.GuestStatus.Prisoner && guest.HostFaction != null;
        public Verse.AI.MentalState MentalState;
        public Action<DamageInfo> OnDamage;
        public void SetFaction(RimWorld.Faction f) { Faction=f; guest.SetGuestStatus(null); kindDef = new PawnKindDef(); }
        public void ChangeKind(PawnKindDef k) => kindDef=k;
        public void Kill() => Dead=true;
        public void PreApplyDamage(DamageInfo damage, out bool absorbed) => absorbed=false;
        public void TakeDamage(DamageInfo damage)
        {
            if (HostileEntropyDump.Awakening.PuppeteerState.Current?.Redirect(this,damage)==true) return;
            DamageTaken += damage.Amount; OnDamage?.Invoke(damage);
        }
    }
    public class DraftTracker { public bool Drafted; }
    public class DamageDef { public bool harmsHealth = true; }
    public struct DamageInfo
    {
        public float Amount; public DamageDef Def; public object HitPart;
        public void SetHitPart(object part) => HitPart=part;
    }
}
namespace Verse.AI { public class MentalState { public void RecoverFromState() { } } public class MentalStateHandler { public bool TryStartMentalState() => true; } public class JobTracker { public int Stops; public void StopAll() { Stops++; } } }
namespace RimWorld
{
    using Verse;
    public enum GuestStatus { Guest, Prisoner, Slave }
    public class Faction { public static Faction OfPlayer = new(); }
    public class Pawn_GuestTracker
    {
        Pawn pawn; public Pawn_GuestTracker(Pawn p) { pawn=p; }
        public Faction HostFaction, SlaveFaction; public GuestStatus GuestStatus;
        public bool IsSlave => GuestStatus==GuestStatus.Slave;
        public void SetGuestStatus(Faction f, GuestStatus s=GuestStatus.Guest)
        {
            if (s==GuestStatus.Slave)
            {
                var original=pawn.Faction; if (pawn.Faction!=f) pawn.SetFaction(f);
                SlaveFaction=original; HostFaction=null;
            }
            else { HostFaction=f; if(f==null) SlaveFaction=null; }
            GuestStatus=s;
        }
    }
    public class StatDef { }
    public static class StatDefOf { public static StatDef PsychicSensitivity = new(); }
    public static class PawnCapacityDefOf { public static PawnCapacityDef Consciousness = new(); }
    public static class PawnUtility
    {
        public static int GetPsylinkLevel(this Pawn p) => p.Psylink;
        public static bool IsQuestLodger(this Pawn p) => p.Quest;
        public static float GetStatValue(this Pawn p, StatDef d) => p.Sensitivity;
    }
    public class NeedDef { public string defName; }
    public class Need
    {
        protected readonly Verse.Pawn pawn;
        public Need(Verse.Pawn p) { pawn=p; }
        public NeedDef def;
        public virtual float CurLevel { get; set; }
        public virtual float MaxLevel => 1f;
        protected virtual bool IsFrozen => false;
    }
    public class SkillRecord
    {
        public int Level, Aptitude; public float xpSinceLastLevel; public bool TotallyDisabled;
        public int GetLevel(bool includeAptitudes=true) => Level + (includeAptitudes ? Aptitude : 0);
        // Deliberately simple curve. Tests target accounting, not vanilla balance.
        public static float XpRequiredToLevelUpFrom(int level) => 1000 + level*100;
    }
}
namespace HostileEntropyDump
{
    public static class SlaveExclusionUtility { public static bool IsSlavePawn(Verse.Pawn p) => p.Slave; }
    public static class HealerPathUtility
    {
        public static bool Has(Verse.Pawn p,string name) => p.health.hediffSet.hediffs.Any(h=>h.def.defName==name);
        public static bool IsControlled(Verse.Pawn p) => Has(p,"HED_MindControlled");
        public static bool HasPuppeteerPath(Verse.Pawn p) => Has(p,"HED_PuppeteerPath");
        public static bool HasBerserkerBody(Verse.Pawn p) => Has(p,"HED_BerserkerBody");
        public static bool IsChosen(Verse.Pawn p) => Has(p,"HED_HealerPath");
        public static bool HasHealerSpells(Verse.Pawn p) => false;
        public static bool HasWarriorSpells(Verse.Pawn p) => false;
    }
}
namespace HostileEntropyDump.Awakening
{
    public class Hediff_Puppeteer : Verse.Hediff { }
    public static class OriginState
    { public static bool Free(Verse.Pawn p) => p!=null && p.Faction==RimWorld.Faction.OfPlayer && !p.Slave && !p.IsPrisoner && !HealerPathUtility.IsControlled(p); }
}
