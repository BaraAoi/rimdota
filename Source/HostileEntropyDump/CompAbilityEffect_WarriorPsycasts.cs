using System;
using System.Collections.Generic;
using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

namespace HostileEntropyDump
{
    internal static class CombatPsycastUtility
    {
        private static ConstructorInfo cachedDamageInfoCtor;
        private static ParameterInfo[] cachedDamageInfoParams;
        private static MethodInfo cachedStunForMethod;
        private static ParameterInfo[] cachedStunForParams;

        public static int GetBestCombatSkill(Pawn pawn)
        {
            if (pawn == null || pawn.skills == null)
            {
                return 0;
            }
            int shoot = 0;
            int melee = 0;
            SkillRecord sr = pawn.skills.GetSkill(SkillDefOf.Shooting);
            if (sr != null && !sr.TotallyDisabled)
            {
                shoot = sr.Level;
            }
            SkillRecord mr = pawn.skills.GetSkill(SkillDefOf.Melee);
            if (mr != null && !mr.TotallyDisabled)
            {
                melee = mr.Level;
            }
            return shoot >= melee ? shoot : melee;
        }

        public static float GetCasterCombatMultiplier(Pawn caster)
        {
            if (caster == null)
            {
                return 1f;
            }
            float sens = caster.GetStatValue(StatDefOf.PsychicSensitivity, true, -1);
            if (sens < 0.5f)
            {
                sens = 0.5f;
            }
            int combatLvl = GetBestCombatSkill(caster);
            float skillFactor = 0.85f + combatLvl * 0.03f;
            return sens * skillFactor;
        }

        public static bool IsValidOffensiveSingleTarget(Pawn caster, Pawn victim, bool throwMessages)
        {
            if (caster != null && SlaveExclusionUtility.IsSlavePawn(caster))
            {
                return false;
            }
            if (victim == null || victim.Dead)
            {
                return false;
            }
            if (caster != null && victim == caster)
            {
                return false;
            }
            if (SlaveExclusionUtility.IsSlavePawn(victim))
            {
                if (throwMessages)
                {
                    Messages.Message(SlaveExclusionUtility.SlaveTargetRejectMessage, victim, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            if (caster != null && victim.IsColonist && !victim.HostileTo(caster))
            {
                if (throwMessages)
                {
                    Messages.Message("Боевые пси-способности нельзя направлять на собственных союзников.", victim, MessageTypeDefOf.RejectInput, false);
                }
                return false;
            }
            return true;
        }

        public static bool IsHostileEnemy(Pawn caster, Pawn candidate)
        {
            if (candidate == null || candidate.Dead || candidate.Destroyed)
            {
                return false;
            }
            if (SlaveExclusionUtility.IsSlavePawn(candidate))
            {
                return false;
            }
            if (caster == null || candidate == caster || SlaveExclusionUtility.IsSlavePawn(caster))
            {
                return false;
            }
            return candidate.HostileTo(caster);
        }

        public static void ApplyDamageSafe(Thing target, DamageDef damageDef, float amount, float armorPenetration, Thing instigator, bool ignoreArmor)
        {
            ApplyDamageToPartSafe(target, damageDef, amount, armorPenetration, instigator, null, ignoreArmor);
        }

        public static void ApplyDamageToPartSafe(Thing target, DamageDef damageDef, float amount, float armorPenetration, Thing instigator, BodyPartRecord hitPart, bool ignoreArmor)
        {
            if (target == null || target.Destroyed || damageDef == null || amount <= 0.01f)
            {
                return;
            }
            Pawn tp = target as Pawn;
            if (tp != null && tp.Dead)
            {
                return;
            }

            EnsureDamageCtor();
            if (cachedDamageInfoCtor == null)
            {
                return;
            }

            object[] args = new object[cachedDamageInfoParams.Length];
            for (int i = 0; i < args.Length; i++)
            {
                if (i == 0)
                {
                    args[i] = damageDef;
                }
                else if (i == 1)
                {
                    args[i] = amount;
                }
                else if (i == 2)
                {
                    args[i] = armorPenetration;
                }
                else if (i == 3)
                {
                    args[i] = -1f;
                }
                else if (i == 4)
                {
                    args[i] = instigator;
                }
                else
                {
                    ParameterInfo pi = cachedDamageInfoParams[i];
                    if (pi.HasDefaultValue && pi.DefaultValue != DBNull.Value)
                    {
                        args[i] = pi.DefaultValue;
                    }
                    else
                    {
                        Type pt = pi.ParameterType;
                        args[i] = pt.IsValueType ? Activator.CreateInstance(pt) : null;
                    }
                }
            }

            DamageInfo dinfo = (DamageInfo)cachedDamageInfoCtor.Invoke(args);
            if (hitPart != null)
            {
                dinfo.SetHitPart(hitPart);
            }
            if (ignoreArmor)
            {
                dinfo.SetIgnoreArmor(true);
            }
            target.TakeDamage(dinfo);
        }

        public static void ApplyStunSafe(Pawn target, int ticks, Thing instigator)
        {
            if (target == null || target.Dead || target.Destroyed || ticks <= 0)
            {
                return;
            }
            if (target.stances == null || target.stances.stunner == null)
            {
                return;
            }

            EnsureStunMethod();
            if (cachedStunForMethod == null)
            {
                return;
            }

            object[] args = new object[cachedStunForParams.Length];
            for (int i = 0; i < args.Length; i++)
            {
                if (i == 0)
                {
                    args[i] = ticks;
                }
                else if (i == 1)
                {
                    args[i] = instigator;
                }
                else if (i == 2)
                {
                    args[i] = false; // addBattleLog
                }
                else if (i == 3)
                {
                    args[i] = true; // showMote
                }
                else
                {
                    ParameterInfo pi = cachedStunForParams[i];
                    if (pi.HasDefaultValue && pi.DefaultValue != DBNull.Value)
                    {
                        args[i] = pi.DefaultValue;
                    }
                    else
                    {
                        Type pt = pi.ParameterType;
                        args[i] = pt.IsValueType ? Activator.CreateInstance(pt) : null;
                    }
                }
            }

            cachedStunForMethod.Invoke(target.stances.stunner, args);
        }

        public static void KnockbackPawn(Pawn victim, IntVec3 origin, int maxDistance)
        {
            if (victim == null || victim.Dead || victim.Destroyed || !victim.Spawned || maxDistance <= 0)
            {
                return;
            }
            Map map = victim.Map;
            if (map == null)
            {
                return;
            }

            IntVec3 startPos = victim.Position;
            int dx = startPos.x - origin.x;
            int dz = startPos.z - origin.z;
            if (dx == 0 && dz == 0)
            {
                dx = 1;
            }

            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            float ux = dx / len;
            float uz = dz / len;

            IntVec3 bestCell = startPos;
            for (int step = 1; step <= maxDistance; step++)
            {
                int nx = startPos.x + (int)Math.Round(ux * step);
                int nz = startPos.z + (int)Math.Round(uz * step);
                IntVec3 cand = new IntVec3(nx, 0, nz);
                if (!cand.InBounds(map) || !cand.Standable(map))
                {
                    break;
                }
                bestCell = cand;
            }

            if (bestCell != startPos)
            {
                if (FleckDefOf.DustPuffThick != null)
                {
                    FleckMaker.Static(startPos, map, FleckDefOf.DustPuffThick, 1.2f);
                }
                victim.Position = bestCell;
                victim.Notify_Teleported(true, true);
                if (FleckDefOf.DustPuffThick != null)
                {
                    FleckMaker.Static(bestCell, map, FleckDefOf.DustPuffThick, 1.2f);
                }
            }
        }

        public static void SetDisappearsTicks(Hediff hediff, int ticks)
        {
            HediffWithComps hwc = hediff as HediffWithComps;
            if (hwc == null || hwc.comps == null)
            {
                return;
            }
            for (int i = 0; i < hwc.comps.Count; i++)
            {
                HediffComp_Disappears disp = hwc.comps[i] as HediffComp_Disappears;
                if (disp != null)
                {
                    disp.ticksToDisappear = ticks;
                    disp.disappearsAfterTicks = ticks;
                }
            }
        }

        private static void EnsureDamageCtor()
        {
            if (cachedDamageInfoCtor != null)
            {
                return;
            }
            ConstructorInfo[] ctors = typeof(DamageInfo).GetConstructors();
            for (int i = 0; i < ctors.Length; i++)
            {
                ParameterInfo[] ps = ctors[i].GetParameters();
                if (ps.Length >= 2 && ps[0].ParameterType == typeof(DamageDef) && ps[1].ParameterType == typeof(float))
                {
                    cachedDamageInfoCtor = ctors[i];
                    cachedDamageInfoParams = ps;
                    return;
                }
            }
        }

        private static void EnsureStunMethod()
        {
            if (cachedStunForMethod != null)
            {
                return;
            }
            MethodInfo[] methods = typeof(StunHandler).GetMethods(BindingFlags.Public | BindingFlags.Instance);
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].Name == "StunFor")
                {
                    ParameterInfo[] ps = methods[i].GetParameters();
                    if (ps.Length >= 2 && ps[0].ParameterType == typeof(int) && ps[1].ParameterType == typeof(Thing))
                    {
                        cachedStunForMethod = methods[i];
                        cachedStunForParams = ps;
                        return;
                    }
                }
            }
        }
    }

    // =========================================================================
    // 1. ПСИ-КОПЬЁ (2-й уровень Бойца)
    // =========================================================================
    public class CompProperties_AbilityPsiLance : CompProperties_AbilityEffect
    {
        public int requiredPsylinkLevel = 2;
        public float baseDamage = 22f;
        public float empDamage = 12f;
        public int stunTicks = 150;

        public CompProperties_AbilityPsiLance()
        {
            compClass = typeof(CompAbilityEffect_PsiLance);
        }

        public override IEnumerable<string> ExtraStatSummary()
        {
            List<string> list = new List<string>(3);
            list.Add("Требуемый уровень пси-связи: " + requiredPsylinkLevel);
            list.Add("Базовый бронебойный урон: ~" + ((int)(baseDamage + 0.5f)) + " + ЭМИ " + ((int)(empDamage + 0.5f)));
            list.Add("Оглушение цели: " + (stunTicks / 60f).ToString("0.0") + " сек.");
            return list;
        }
    }

    public class CompAbilityEffect_PsiLance : CompAbilityEffect
    {
        public new CompProperties_AbilityPsiLance Props
        {
            get { return (CompProperties_AbilityPsiLance)props; }
        }

        public override bool ShouldHideGizmo
        {
            get
            {
                return parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn);
            }
        }

        public override bool CanCast
        {
            get
            {
                if (!base.CanCast || parent == null || parent.pawn == null)
                {
                    return false;
                }
                if (SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    return false;
                }
                int req = Props != null ? Props.requiredPsylinkLevel : 2;
                return HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn) >= req;
            }
        }

        public override bool GizmoDisabled(out string reason)
        {
            if (parent != null && parent.pawn != null)
            {
                if (SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    reason = SlaveExclusionUtility.SlaveCasterRejectMessage;
                    return true;
                }
                int req = Props != null ? Props.requiredPsylinkLevel : 2;
                int cur = HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn);
                if (cur < req)
                {
                    reason = "Требуется " + req + "-й уровень пси-связи (сейчас " + cur + ").";
                    return true;
                }
            }
            return base.GizmoDisabled(out reason);
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            if (!base.Valid(target, throwMessages))
            {
                return false;
            }
            Pawn caster = parent != null ? parent.pawn : null;
            return CombatPsycastUtility.IsValidOffensiveSingleTarget(caster, target.Pawn, throwMessages);
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent != null ? parent.pawn : null;
            if (!CombatPsycastUtility.IsValidOffensiveSingleTarget(caster, target.Pawn, false))
            {
                return false;
            }
            return base.CanApplyOn(target, dest);
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            Pawn caster = parent != null ? parent.pawn : null;
            if (!CombatPsycastUtility.IsValidOffensiveSingleTarget(caster, target.Pawn, false))
            {
                return false;
            }
            return base.AICanTargetNow(target);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Pawn caster = parent != null ? parent.pawn : null;
            if (caster != null && SlaveExclusionUtility.IsSlavePawn(caster))
            {
                SlaveExclusionUtility.StripAllModAbilities(caster);
                return;
            }
            Pawn victim = target.Pawn;
            if (!CombatPsycastUtility.IsValidOffensiveSingleTarget(caster, victim, false))
            {
                return;
            }

            Map map = victim.MapHeld != null ? victim.MapHeld : (caster != null ? caster.MapHeld : null);
            Vector3 victimDrawPos = victim.DrawPos;
            if (map != null)
            {
                if (caster != null && caster.Map == map && FleckDefOf.LineEMP != null)
                {
                    FleckMaker.ConnectingLine(caster.DrawPos, victimDrawPos, FleckDefOf.LineEMP, map, 1.35f);
                }
                FleckMaker.ThrowLightningGlow(victimDrawPos, map, 1.4f);
                FleckMaker.ThrowMicroSparks(victimDrawPos, map);
            }

            float mult = CombatPsycastUtility.GetCasterCombatMultiplier(caster);
            float dmg = (Props != null ? Props.baseDamage : 22f) * mult;
            float emp = Props != null ? Props.empDamage : 12f;
            int stun = Props != null ? Props.stunTicks : 150;

            CombatPsycastUtility.ApplyDamageSafe(victim, DamageDefOf.EMP, emp, 2f, caster, true);
            CombatPsycastUtility.ApplyDamageSafe(victim, DamageDefOf.Stab, dmg, 2f, caster, true);
            CombatPsycastUtility.ApplyStunSafe(victim, stun, caster);

            if (map != null)
            {
                MoteMaker.ThrowText(victimDrawPos, map, "-" + ((int)(dmg + 0.5f)) + " Пси-копьё", new Color(0.65f, 0.55f, 1f), 2.6f);
            }
        }
    }

    // =========================================================================
    // 2. ЦЕПНАЯ МОЛНИЯ (4-й уровень Бойца, 100% у владельца боевой ветки)
    // =========================================================================
    public class CompProperties_AbilityChainLightning : CompProperties_AbilityEffect
    {
        public int requiredPsylinkLevel = 4;
        public float baseDamage = 28f;
        public float empDamage = 18f;
        public int maxTargets = 5;
        public float bounceRadius = 6.9f;
        public float damageFalloffPerHop = 0.85f;
        public int stunTicks = 120;

        public CompProperties_AbilityChainLightning()
        {
            compClass = typeof(CompAbilityEffect_ChainLightning);
        }

        public override IEnumerable<string> ExtraStatSummary()
        {
            List<string> list = new List<string>(4);
            list.Add("Требуемый уровень пси-связи: " + requiredPsylinkLevel);
            list.Add("Максимум целей в цепи: до " + maxTargets + " врагов (скачок " + bounceRadius.ToString("0.0") + " кл.)");
            list.Add("Базовый урон 1-й цели: ~" + ((int)(baseDamage + 0.5f)) + " + ЭМИ " + ((int)(empDamage + 0.5f)));
            list.Add("Оглушение: " + (stunTicks / 60f).ToString("0.0") + " сек. (союзников и рабов не задевает)");
            return list;
        }
    }

    public class CompAbilityEffect_ChainLightning : CompAbilityEffect
    {
        public new CompProperties_AbilityChainLightning Props
        {
            get { return (CompProperties_AbilityChainLightning)props; }
        }

        public override bool ShouldHideGizmo
        {
            get
            {
                return parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn);
            }
        }

        public override bool CanCast
        {
            get
            {
                if (!base.CanCast || parent == null || parent.pawn == null)
                {
                    return false;
                }
                if (SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    return false;
                }
                int req = Props != null ? Props.requiredPsylinkLevel : 4;
                return HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn) >= req;
            }
        }

        public override bool GizmoDisabled(out string reason)
        {
            if (parent != null && parent.pawn != null)
            {
                if (SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    reason = SlaveExclusionUtility.SlaveCasterRejectMessage;
                    return true;
                }
                int req = Props != null ? Props.requiredPsylinkLevel : 4;
                int cur = HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn);
                if (cur < req)
                {
                    reason = "Требуется " + req + "-й уровень пси-связи (сейчас " + cur + ").";
                    return true;
                }
            }
            return base.GizmoDisabled(out reason);
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            if (!base.Valid(target, throwMessages))
            {
                return false;
            }
            Pawn caster = parent != null ? parent.pawn : null;
            return CombatPsycastUtility.IsValidOffensiveSingleTarget(caster, target.Pawn, throwMessages);
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            Pawn caster = parent != null ? parent.pawn : null;
            if (!CombatPsycastUtility.IsValidOffensiveSingleTarget(caster, target.Pawn, false))
            {
                return false;
            }
            return base.CanApplyOn(target, dest);
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            Pawn caster = parent != null ? parent.pawn : null;
            if (!CombatPsycastUtility.IsValidOffensiveSingleTarget(caster, target.Pawn, false))
            {
                return false;
            }
            return base.AICanTargetNow(target);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Pawn caster = parent != null ? parent.pawn : null;
            if (caster != null && SlaveExclusionUtility.IsSlavePawn(caster))
            {
                SlaveExclusionUtility.StripAllModAbilities(caster);
                return;
            }
            Pawn firstVictim = target.Pawn;
            if (!CombatPsycastUtility.IsValidOffensiveSingleTarget(caster, firstVictim, false))
            {
                return;
            }

            Map map = firstVictim.MapHeld != null ? firstVictim.MapHeld : (caster != null ? caster.MapHeld : null);
            int maxHops = Props != null ? Props.maxTargets : 5;
            if (maxHops < 1)
            {
                maxHops = 1;
            }
            float bounceRad = Props != null ? Props.bounceRadius : 6.9f;
            float falloff = Props != null ? Props.damageFalloffPerHop : 0.85f;
            float mult = CombatPsycastUtility.GetCasterCombatMultiplier(caster);
            float baseDmg = (Props != null ? Props.baseDamage : 28f) * mult;
            float empDmg = Props != null ? Props.empDamage : 18f;
            int stun = Props != null ? Props.stunTicks : 120;

            List<Pawn> hitPawns = new List<Pawn>(maxHops);
            Pawn current = firstVictim;
            Vector3 prevDrawPos = (caster != null && caster.Map == map) ? caster.DrawPos : firstVictim.DrawPos;
            float hopFactor = 1f;

            for (int hop = 0; hop < maxHops && current != null; hop++)
            {
                if (SlaveExclusionUtility.IsSlavePawn(current))
                {
                    break;
                }
                hitPawns.Add(current);
                IntVec3 curCell = current.PositionHeld;
                Vector3 curDrawPos = current.DrawPos;

                if (map != null)
                {
                    if (FleckDefOf.LineEMP != null && (hop > 0 || (caster != null && caster.Map == map)))
                    {
                        FleckMaker.ConnectingLine(prevDrawPos, curDrawPos, FleckDefOf.LineEMP, map, hop == 0 ? 1.6f : 1.25f);
                    }
                    FleckMaker.ThrowLightningGlow(curDrawPos, map, hop == 0 ? 1.8f : 1.35f);
                    FleckMaker.ThrowMicroSparks(curDrawPos, map);
                }

                float hitDamage = baseDmg * hopFactor;
                CombatPsycastUtility.ApplyDamageSafe(current, DamageDefOf.EMP, empDmg * hopFactor, 2f, caster, true);
                CombatPsycastUtility.ApplyDamageSafe(current, DamageDefOf.Burn, hitDamage, 1.25f, caster, false);
                CombatPsycastUtility.ApplyStunSafe(current, stun, caster);

                if (map != null)
                {
                    MoteMaker.ThrowText(curDrawPos, map, "⚡ -" + ((int)(hitDamage + 0.5f)), new Color(0.38f, 0.88f, 1f), 2.3f);
                }

                prevDrawPos = curDrawPos;
                hopFactor *= falloff;

                if (hop + 1 >= maxHops || map == null)
                {
                    break;
                }
                current = FindNextChainTarget(caster, curCell, map, bounceRad, hitPawns);
            }
        }

        private static Pawn FindNextChainTarget(Pawn caster, IntVec3 fromCell, Map map, float radius, List<Pawn> alreadyHit)
        {
            Pawn bestActive = null;
            float bestActiveDistSq = float.MaxValue;
            Pawn bestDowned = null;
            float bestDownedDistSq = float.MaxValue;

            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(fromCell, map, radius, true))
            {
                Pawn cand = thing as Pawn;
                if (cand == null || alreadyHit.Contains(cand))
                {
                    continue;
                }
                if (!CombatPsycastUtility.IsHostileEnemy(caster, cand))
                {
                    continue;
                }

                int dx = cand.Position.x - fromCell.x;
                int dz = cand.Position.z - fromCell.z;
                float distSq = dx * dx + dz * dz;

                if (!cand.Downed)
                {
                    if (distSq < bestActiveDistSq)
                    {
                        bestActiveDistSq = distSq;
                        bestActive = cand;
                    }
                }
                else
                {
                    if (distSq < bestDownedDistSq)
                    {
                        bestDownedDistSq = distSq;
                        bestDowned = cand;
                    }
                }
            }

            return bestActive != null ? bestActive : bestDowned;
        }
    }

    // =========================================================================
    // 3. ПСИ-ВОЛНА (5-й уровень Бойца — AoE урон + отбрасывание + стан врагов)
    // =========================================================================
    public class CompProperties_AbilityPsychicWave : CompProperties_AbilityEffect
    {
        public int requiredPsylinkLevel = 5;
        public float baseDamage = 26f;
        public int knockbackDistance = 4;
        public int stunTicks = 210;

        public CompProperties_AbilityPsychicWave()
        {
            compClass = typeof(CompAbilityEffect_PsychicWave);
        }

        public override IEnumerable<string> ExtraStatSummary()
        {
            List<string> list = new List<string>(4);
            list.Add("Требуемый уровень пси-связи: " + requiredPsylinkLevel);
            list.Add("Кинетический урон по врагам: ~" + ((int)(baseDamage + 0.5f)) + " (союзников и рабов не задевает)");
            list.Add("Отбрасывание от эпицентра: до " + knockbackDistance + " клеток");
            list.Add("Оглушение врагов: " + (stunTicks / 60f).ToString("0.0") + " сек.");
            return list;
        }
    }

    public class CompAbilityEffect_PsychicWave : CompAbilityEffect
    {
        public new CompProperties_AbilityPsychicWave Props
        {
            get { return (CompProperties_AbilityPsychicWave)props; }
        }

        public override bool ShouldHideGizmo
        {
            get
            {
                return parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn);
            }
        }

        public override bool CanCast
        {
            get
            {
                if (!base.CanCast || parent == null || parent.pawn == null)
                {
                    return false;
                }
                if (SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    return false;
                }
                int req = Props != null ? Props.requiredPsylinkLevel : 5;
                return HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn) >= req;
            }
        }

        public override bool GizmoDisabled(out string reason)
        {
            if (parent != null && parent.pawn != null)
            {
                if (SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    reason = SlaveExclusionUtility.SlaveCasterRejectMessage;
                    return true;
                }
                int req = Props != null ? Props.requiredPsylinkLevel : 5;
                int cur = HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn);
                if (cur < req)
                {
                    reason = "Требуется " + req + "-й уровень пси-связи (сейчас " + cur + ").";
                    return true;
                }
            }
            return base.GizmoDisabled(out reason);
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            if (!target.IsValid)
            {
                return false;
            }
            if (target.HasThing)
            {
                Pawn tp = target.Pawn;
                if (tp != null && SlaveExclusionUtility.IsSlavePawn(tp))
                {
                    if (throwMessages)
                    {
                        Messages.Message(SlaveExclusionUtility.SlaveTargetRejectMessage, tp, MessageTypeDefOf.RejectInput, false);
                    }
                    return false;
                }
            }
            return true;
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            if (!target.IsValid)
            {
                return false;
            }
            if (target.HasThing)
            {
                Pawn tp = target.Pawn;
                if (tp != null && SlaveExclusionUtility.IsSlavePawn(tp))
                {
                    return false;
                }
                return base.CanApplyOn(target, dest);
            }
            return true;
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            if (target.HasThing && target.Pawn != null && SlaveExclusionUtility.IsSlavePawn(target.Pawn))
            {
                return false;
            }
            return base.AICanTargetNow(target);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Pawn caster = parent != null ? parent.pawn : null;
            if (caster != null && SlaveExclusionUtility.IsSlavePawn(caster))
            {
                SlaveExclusionUtility.StripAllModAbilities(caster);
                return;
            }
            if (caster == null || caster.Map == null || !target.IsValid)
            {
                return;
            }
            if (target.HasThing && target.Pawn != null && SlaveExclusionUtility.IsSlavePawn(target.Pawn))
            {
                return;
            }

            Map map = caster.Map;
            IntVec3 center = target.Cell;
            float radius = (parent.def != null && parent.def.EffectRadius > 0.1f) ? parent.def.EffectRadius : 5.9f;

            if (FleckDefOf.PsycastAreaEffect != null)
            {
                FleckMaker.Static(center, map, FleckDefOf.PsycastAreaEffect, radius);
            }
            if (FleckDefOf.ExplosionFlash != null)
            {
                FleckMaker.Static(center, map, FleckDefOf.ExplosionFlash, radius * 1.1f);
            }

            List<Pawn> hostiles = new List<Pawn>();
            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(center, map, radius, true))
            {
                Pawn p = thing as Pawn;
                if (p != null && CombatPsycastUtility.IsHostileEnemy(caster, p) && !hostiles.Contains(p))
                {
                    hostiles.Add(p);
                }
            }

            float mult = CombatPsycastUtility.GetCasterCombatMultiplier(caster);
            float dmg = (Props != null ? Props.baseDamage : 26f) * mult;
            int knockDist = Props != null ? Props.knockbackDistance : 4;
            int stun = Props != null ? Props.stunTicks : 210;

            for (int i = 0; i < hostiles.Count; i++)
            {
                Pawn enemy = hostiles[i];
                if (enemy == null || enemy.Dead || enemy.Destroyed || SlaveExclusionUtility.IsSlavePawn(enemy))
                {
                    continue;
                }

                IntVec3 pushOrigin = (enemy.Position == center && caster.Position != center) ? caster.Position : center;
                CombatPsycastUtility.ApplyDamageSafe(enemy, DamageDefOf.Blunt, dmg, 0.9f, caster, false);
                if (!enemy.Dead && !enemy.Destroyed)
                {
                    CombatPsycastUtility.KnockbackPawn(enemy, pushOrigin, knockDist);
                    CombatPsycastUtility.ApplyStunSafe(enemy, stun, caster);
                    if (enemy.Map != null)
                    {
                        MoteMaker.ThrowText(enemy.DrawPos, enemy.Map, "Пси-волна!", new Color(1f, 0.45f, 0.72f), 2.4f);
                    }
                }
            }
        }
    }

    // =========================================================================
    // 4. ПСИ-ШТОРМ (6-й уровень — Ульта Бойца: AoE молнии + ЭМИ + выгорание синапсов)
    // =========================================================================
    public class CompProperties_AbilityPsiStorm : CompProperties_AbilityEffect
    {
        public int requiredPsylinkLevel = 6;
        public float baseDamage = 42f;
        public float empDamage = 35f;
        public int stunTicks = 240;
        public int debuffDurationTicks = 7500;
        public string debuffHediffDefName = "Hediff_SynapticBurn";

        public CompProperties_AbilityPsiStorm()
        {
            compClass = typeof(CompAbilityEffect_PsiStorm);
        }

        public override IEnumerable<string> ExtraStatSummary()
        {
            List<string> list = new List<string>(4);
            list.Add("Требуемый уровень пси-связи: " + requiredPsylinkLevel);
            list.Add("Урон шторма по врагам: ~" + ((int)(baseDamage + 0.5f)) + " + ЭМИ " + ((int)(empDamage + 0.5f)));
            list.Add("Оглушение: " + (stunTicks / 60f).ToString("0.0") + " сек. (союзники и рабы не затрагиваются)");
            list.Add("Дебафф «Пси-выгорание синапсов»: -30% сознания, -45% движения, +25% боли");
            return list;
        }
    }

    public class CompAbilityEffect_PsiStorm : CompAbilityEffect
    {
        public new CompProperties_AbilityPsiStorm Props
        {
            get { return (CompProperties_AbilityPsiStorm)props; }
        }

        public override bool ShouldHideGizmo
        {
            get
            {
                return parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn);
            }
        }

        public override bool CanCast
        {
            get
            {
                if (!base.CanCast || parent == null || parent.pawn == null)
                {
                    return false;
                }
                if (SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    return false;
                }
                int req = Props != null ? Props.requiredPsylinkLevel : 6;
                return HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn) >= req;
            }
        }

        public override bool GizmoDisabled(out string reason)
        {
            if (parent != null && parent.pawn != null)
            {
                if (SlaveExclusionUtility.IsSlavePawn(parent.pawn))
                {
                    reason = SlaveExclusionUtility.SlaveCasterRejectMessage;
                    return true;
                }
                int req = Props != null ? Props.requiredPsylinkLevel : 6;
                int cur = HediffComp_BestHealerPsycast.GetEffectivePsylinkLevel(parent.pawn);
                if (cur < req)
                {
                    reason = "Требуется " + req + "-й (максимальный) уровень пси-связи (сейчас " + cur + ").";
                    return true;
                }
            }
            return base.GizmoDisabled(out reason);
        }

        public override bool Valid(LocalTargetInfo target, bool throwMessages = false)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            if (!target.IsValid)
            {
                return false;
            }
            if (target.HasThing)
            {
                Pawn tp = target.Pawn;
                if (tp != null && SlaveExclusionUtility.IsSlavePawn(tp))
                {
                    if (throwMessages)
                    {
                        Messages.Message(SlaveExclusionUtility.SlaveTargetRejectMessage, tp, MessageTypeDefOf.RejectInput, false);
                    }
                    return false;
                }
            }
            return true;
        }

        public override bool CanApplyOn(LocalTargetInfo target, LocalTargetInfo dest)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            if (!target.IsValid)
            {
                return false;
            }
            if (target.HasThing)
            {
                Pawn tp = target.Pawn;
                if (tp != null && SlaveExclusionUtility.IsSlavePawn(tp))
                {
                    return false;
                }
                return base.CanApplyOn(target, dest);
            }
            return true;
        }

        public override bool AICanTargetNow(LocalTargetInfo target)
        {
            if (parent != null && parent.pawn != null && SlaveExclusionUtility.IsSlavePawn(parent.pawn))
            {
                return false;
            }
            if (target.HasThing && target.Pawn != null && SlaveExclusionUtility.IsSlavePawn(target.Pawn))
            {
                return false;
            }
            return base.AICanTargetNow(target);
        }

        public override void Apply(LocalTargetInfo target, LocalTargetInfo dest)
        {
            base.Apply(target, dest);
            Pawn caster = parent != null ? parent.pawn : null;
            if (caster != null && SlaveExclusionUtility.IsSlavePawn(caster))
            {
                SlaveExclusionUtility.StripAllModAbilities(caster);
                return;
            }
            if (caster == null || caster.Map == null || !target.IsValid)
            {
                return;
            }
            if (target.HasThing && target.Pawn != null && SlaveExclusionUtility.IsSlavePawn(target.Pawn))
            {
                return;
            }

            Map map = caster.Map;
            IntVec3 center = target.Cell;
            Vector3 centerDrawPos = center.ToVector3Shifted();
            float radius = (parent.def != null && parent.def.EffectRadius > 0.1f) ? parent.def.EffectRadius : 4.9f;

            if (FleckDefOf.PsycastAreaEffect != null)
            {
                FleckMaker.Static(center, map, FleckDefOf.PsycastAreaEffect, radius * 1.15f);
            }
            if (FleckDefOf.ExplosionFlash != null)
            {
                FleckMaker.Static(center, map, FleckDefOf.ExplosionFlash, radius * 1.3f);
            }
            FleckMaker.ThrowLightningGlow(centerDrawPos, map, 3.0f);

            List<Pawn> hostiles = new List<Pawn>();
            foreach (Thing thing in GenRadial.RadialDistinctThingsAround(center, map, radius, true))
            {
                Pawn p = thing as Pawn;
                if (p != null && CombatPsycastUtility.IsHostileEnemy(caster, p) && !hostiles.Contains(p))
                {
                    hostiles.Add(p);
                }
            }

            float mult = CombatPsycastUtility.GetCasterCombatMultiplier(caster);
            float dmg = (Props != null ? Props.baseDamage : 42f) * mult;
            float emp = Props != null ? Props.empDamage : 35f;
            int stun = Props != null ? Props.stunTicks : 240;
            int debuffTicks = Props != null ? Props.debuffDurationTicks : 7500;
            string debuffName = (Props != null && Props.debuffHediffDefName != null) ? Props.debuffHediffDefName : "Hediff_SynapticBurn";
            HediffDef debuffDef = DefDatabase<HediffDef>.GetNamedSilentFail(debuffName);

            for (int i = 0; i < hostiles.Count; i++)
            {
                Pawn enemy = hostiles[i];
                if (enemy == null || enemy.Dead || enemy.Destroyed || SlaveExclusionUtility.IsSlavePawn(enemy))
                {
                    continue;
                }

                Vector3 ePos = enemy.DrawPos;
                if (FleckDefOf.LineEMP != null)
                {
                    FleckMaker.ConnectingLine(centerDrawPos, ePos, FleckDefOf.LineEMP, map, 1.5f);
                }
                FleckMaker.ThrowLightningGlow(ePos, map, 1.9f);
                FleckMaker.ThrowMicroSparks(ePos, map);

                CombatPsycastUtility.ApplyDamageSafe(enemy, DamageDefOf.EMP, emp, 2f, caster, true);
                CombatPsycastUtility.ApplyDamageSafe(enemy, DamageDefOf.Burn, dmg, 1.5f, caster, true);

                if (!enemy.Dead && !enemy.Destroyed)
                {
                    CombatPsycastUtility.ApplyStunSafe(enemy, stun, caster);

                    if (debuffDef != null && enemy.health != null && enemy.health.hediffSet != null)
                    {
                        Hediff existing = enemy.health.hediffSet.GetFirstHediffOfDef(debuffDef, false);
                        if (existing != null)
                        {
                            CombatPsycastUtility.SetDisappearsTicks(existing, debuffTicks);
                        }
                        else
                        {
                            Hediff created = HediffMaker.MakeHediff(debuffDef, enemy, null);
                            if (created != null)
                            {
                                CombatPsycastUtility.SetDisappearsTicks(created, debuffTicks);
                                enemy.health.AddHediff(created, null, null, null);
                            }
                        }
                    }

                    if (enemy.Map != null)
                    {
                        MoteMaker.ThrowText(ePos, enemy.Map, "Пси-шторм! -" + ((int)(dmg + 0.5f)), new Color(1f, 0.78f, 0.30f), 2.8f);
                    }
                }
            }
        }
    }
}
