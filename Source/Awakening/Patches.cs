using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace HostileEntropyDump.Awakening
{
    public sealed class AwakeningMod : Mod
    {
        public AwakeningMod(ModContentPack content) : base(content)
        {
            new Harmony("baraaoi.hostileentropydump.awakening").PatchAll(Assembly.GetExecutingAssembly());
            Log.Message("[HostileEntropyDump 1.6.0] Пробуждения у дерева анимы и Берсерк загружены.");
        }
    }

    [HarmonyPatch(typeof(HediffComp_BestHealerPsycast), "GetMedicineLevel")]
    public static class ManualHealerPatch
    {
        public static bool Prefix(Pawn p, ref int __result)
        {
            if (OriginState.Current?.HealerEligible(p) == true) return true;
            __result = -1; return false;
        }
    }

    [HarmonyPatch(typeof(HediffComp_BestHealerPsycast), nameof(HediffComp_BestHealerPsycast.IsTrueFreeColonist))]
    public static class SeparateBerserkerPatch
    {
        public static bool Prefix(Pawn p, ref bool __result)
        {
            if (OriginState.Body(p) == null) return true;
            __result = false; return false;
        }
    }

    [HarmonyPatch(typeof(Pawn_AbilityTracker), nameof(Pawn_AbilityTracker.GainAbility))]
    public static class NoBerserkerPsycastsPatch
    {
        public static bool Prefix(Pawn ___pawn, AbilityDef def)
        {
            return OriginState.Body(___pawn) == null || def.abilityClass == null || !typeof(Psycast).IsAssignableFrom(def.abilityClass);
        }
    }

    [HarmonyPatch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.Notify_EquipmentAdded))]
    public static class LastWeaponPatch
    {
        public static void Postfix(Pawn_EquipmentTracker __instance, ThingWithComps eq)
        {
            if (eq.def.equipmentType == EquipmentType.Primary) OriginState.Current?.RememberWeapon(__instance.pawn, eq);
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.Kill))]
    public static class DeathAwakeningPatch
    {
        public static void Prefix(Pawn __instance, DamageInfo? dinfo, Hediff exactCulprit, out bool __state)
        {
            __state = OriginState.Current?.QualifiesForDeath(__instance, dinfo, exactCulprit) == true;
        }
        public static void Postfix(Pawn __instance, bool __state)
        {
            if (__instance.Dead) OriginState.Body(__instance)?.StopModes(false);
            if (__state) OriginState.Current?.Schedule(__instance);
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.PreApplyDamage))]
    public static class SkinPatch
    {
        public static bool Prefix(Pawn __instance, ref DamageInfo dinfo, ref bool absorbed)
        {
            OriginState.Current?.RecordCombat(__instance, dinfo);
            if (OriginState.Body(__instance)?.Absorb(ref dinfo) != true) return true;
            absorbed = true; return false;
        }
    }

    [HarmonyPatch(typeof(Pawn), nameof(Pawn.GetGizmos))]
    public static class BodyGizmosPatch
    {
        public static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn __instance)
        {
            foreach (Gizmo g in __result) yield return g;
            Hediff_BerserkerBody body = OriginState.Body(__instance);
            if (body != null) foreach (Gizmo g in body.Commands()) yield return g;
        }
    }

    internal static class WeaponContext
    {
        [ThreadStatic] public static bool measuringPenetration;
        public static Hediff_BerserkerBody Active(Pawn attacker, Thing equipment)
        {
            Hediff_BerserkerBody b = OriginState.Body(attacker);
            return b != null && b.RadianceActive && equipment != null && equipment == attacker.equipment?.Primary && equipment.def.IsMeleeWeapon ? b : null;
        }
        public static bool Summoned(Thing t) => t.def.defName == "HED_RadianceBlade";
    }

    [HarmonyPatch]
    public static class RadianceDamagePatch
    {
        public static MethodBase TargetMethod() => AccessTools.Method(typeof(VerbProperties), "AdjustedMeleeDamageAmount",
            new[] { typeof(Tool), typeof(Pawn), typeof(Thing), typeof(HediffComp_VerbGiver) });
        public static void Postfix(Pawn attacker, Thing equipment, ref float __result)
        {
            if (WeaponContext.measuringPenetration) return;
            Hediff_BerserkerBody b = WeaponContext.Active(attacker, equipment);
            if (b != null) __result = Rules.RadianceDamage(__result, WeaponContext.Summoned(equipment), b.Burst);
        }
    }

    [HarmonyPatch]
    public static class RadiancePenetrationPatch
    {
        public static MethodBase TargetMethod() => AccessTools.Method(typeof(VerbProperties), "AdjustedArmorPenetration",
            new[] { typeof(Tool), typeof(Pawn), typeof(Thing), typeof(HediffComp_VerbGiver) });
        public static void Prefix(out bool __state)
        {
            __state = WeaponContext.measuringPenetration;
            WeaponContext.measuringPenetration = true;
        }
        public static void Postfix(Pawn attacker, Thing equipment, ref float __result)
        {
            if (WeaponContext.Active(attacker, equipment) != null)
                __result = Rules.RadiancePenetration(__result, WeaponContext.Summoned(equipment));
        }
        public static Exception Finalizer(Exception __exception, bool __state)
        {
            WeaponContext.measuringPenetration = __state;
            return __exception;
        }
    }

    [HarmonyPatch]
    public static class RadianceCooldownPatch
    {
        public static MethodBase TargetMethod() => AccessTools.Method(typeof(VerbProperties), "AdjustedCooldown", new[] { typeof(Tool), typeof(Pawn), typeof(Thing) });
        public static void Postfix(Pawn attacker, Thing equipment, ref float __result)
        {
            Hediff_BerserkerBody b = WeaponContext.Active(attacker, equipment);
            if (b != null) __result = 1.8f / (b.Burst ? 1.5f : 1f);
        }
    }
}
