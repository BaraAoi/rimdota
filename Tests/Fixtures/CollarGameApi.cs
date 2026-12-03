// Test doubles only, not a simulation of RimWorld. Never ship with the mod.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
[assembly: AssemblyVersion("1.6.9676.17735")]
namespace Verse
{
    public class Thing { public bool Destroyed { get; set; } public bool Spawned { get; set; } }
    public class ThingWithComps : Thing { }
    public class Pawn : ThingWithComps
    {
        public bool IsSlaveOfColony { get; set; }
        public bool Dead { get; set; }
        public bool Downed { get; set; }
        public Pawn_StanceTracker stances = new Pawn_StanceTracker();
    }
    public class Pawn_StanceTracker { public RimWorld.StunHandler stunner = new RimWorld.StunHandler(); }
    public class CompProperties { public Type compClass; }
    public abstract class ThingComp
    {
        public ThingWithComps parent;
        public CompProperties props;
        public virtual void PostExposeData() { }
        public virtual IEnumerable<Gizmo> CompGetWornGizmosExtra() { yield break; }
    }
    public abstract class Gizmo
    {
        public bool Disabled;
        public string disabledReason;
        public void Disable(string reason = null) { Disabled = true; disabledReason = reason; }
    }
    public abstract class Command : Gizmo
    {
        public string defaultLabel, defaultDesc;
        public Texture icon;
        public bool groupable;
    }
    public class Command_Action : Command { public Action action; }
    public static class ContentFinder<T> where T : class
    {
        public static T Get(string path, bool reportFailure = true) { return null; }
    }
    public class TickManager { public int TicksGame { get; set; } }
    public static class Find { public static TickManager TickManager { get; set; } = new TickManager(); }
    public static class Scribe_Values
    {
        public static bool Loading;
        public static readonly Dictionary<string, object> Data = new Dictionary<string, object>();
        public static void Look<T>(ref T value, string label, T defaultValue = default(T), bool forceSave = false)
        {
            if (Loading) value = Data.ContainsKey(label) ? (T)Data[label] : defaultValue;
            else Data[label] = value;
        }
    }
}
namespace RimWorld
{
    public class Apparel : Verse.ThingWithComps { public Verse.Pawn Wearer { get; set; } }
    public class StunHandler
    {
        public int LastTicks, Calls;
        public Verse.Thing LastInstigator;
        public void StunFor(int ticks, Verse.Thing instigator, bool addBattleLog = true, bool showMote = true, bool disableRotation = false)
        { LastTicks = ticks; LastInstigator = instigator; Calls++; }
    }
}
