using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace HostileEntropyDump.Awakening
{
    public sealed class Hediff_BerserkerBody : HediffWithComps
    {
        public bool skin;
        public bool radiance;
        public int burstUntil;
        public int burstReadyAt;
        public int exhaustedUntil;
        public ThingWithComps summonedBlade;
        private HediffStage cached;
        private int cachedAt = -1;
        public int Level => Mathf.Clamp(pawn.GetPsylinkLevel(), 0, 6);
        public bool Burst => burstUntil > OriginState.Now;
        public bool Operational => OriginState.Free(pawn) && !pawn.Dead && !pawn.Downed && pawn.Spawned &&
            pawn.psychicEntropy != null && OriginState.Now >= exhaustedUntil;
        public bool HasFocus => pawn.psychicEntropy != null && pawn.psychicEntropy.CurrentPsyfocus > 0f;
        public bool SkinActive => skin && Level >= 1 && Operational && HasFocus;
        public bool RadianceActive => radiance && Level >= 4 && Operational && HasFocus;

        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref skin, "hedSkin");
            Scribe_Values.Look(ref radiance, "hedRadiance");
            Scribe_Values.Look(ref burstUntil, "hedBurstUntil");
            Scribe_Values.Look(ref burstReadyAt, "hedBurstReadyAt");
            Scribe_Values.Look(ref exhaustedUntil, "hedExhaustedUntil");
            Scribe_References.Look(ref summonedBlade, "hedSummonedBlade");
        }

        public override HediffStage CurStage
        {
            get
            {
                if (cached != null && cachedAt == OriginState.Now) return cached;
                cachedAt = OriginState.Now;
                cached = new HediffStage
                {
                    statOffsets = new List<StatModifier>
                    {
                        new StatModifier { stat = StatDefOf.PsychicSensitivity, value = Level * 0.10f },
                        new StatModifier { stat = StatDefOf.PsychicEntropyMax, value = Level * 15f }
                    },
                    statFactors = new List<StatModifier>()
                };
                if (SkinActive) cached.statFactors.Add(new StatModifier { stat = StatDefOf.PsychicEntropyRecoveryRate, value = 0f });
                if (Burst)
                {
                    cached.painFactor = 0.05f;
                    cached.statFactors.Add(new StatModifier { stat = StatDefOf.MoveSpeed, value = 1.5f });
                    cached.statFactors.Add(new StatModifier { stat = StatDefOf.MeleeDamageFactor, value = 1.3f });
                    cached.statFactors.Add(new StatModifier { stat = StatDefOf.MeleeCooldownFactor, value = 1f / 1.5f });
                }
                return cached;
            }
        }

        private void Dirty()
        {
            cachedAt = -1;
            pawn.health.Notify_HediffChanged(this);
        }

        public void StopModes(bool fatigue)
        {
            skin = false; radiance = false;
            if (burstUntil > 0)
            {
                burstUntil = 0;
                if (fatigue && !pawn.Dead) OriginState.AddTimed(pawn, "HED_BurstExhaustion", Rules.BurstExhaustion);
            }
            RemoveSummonedBlade();
            Dirty();
        }

        private void RemoveSummonedBlade()
        {
            if (summonedBlade != null && !summonedBlade.Destroyed)
            {
                if (pawn.equipment?.AllEquipmentListForReading.Contains(summonedBlade) == true) pawn.equipment.Remove(summonedBlade);
                summonedBlade.Destroy(DestroyMode.Vanish);
            }
            summonedBlade = null;
        }

        private bool EnsureBlade()
        {
            ThingWithComps primary = pawn.equipment?.Primary;
            if (primary != null)
            {
                if (summonedBlade != null && primary != summonedBlade) RemoveSummonedBlade();
                return primary.def.IsMeleeWeapon;
            }
            if (pawn.equipment == null) return false;
            RemoveSummonedBlade();
            summonedBlade = (ThingWithComps)ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("HED_RadianceBlade"));
            pawn.equipment.AddEquipment(summonedBlade);
            return true;
        }

        public void TickModes()
        {
            if (burstUntil > 0 && (OriginState.Now >= burstUntil || Level < 6))
            {
                burstUntil = 0;
                OriginState.AddTimed(pawn, "HED_BurstExhaustion", Rules.BurstExhaustion);
                Dirty();
            }
            if (!Operational)
            {
                if (skin || radiance || burstUntil > 0 || summonedBlade != null) StopModes(true);
                return;
            }
            if (skin && (Level < 1 || pawn.GetStatValue(StatDefOf.PsychicSensitivity) <= 0f)) { skin = false; Dirty(); }
            if (radiance && (Level < 4 || !EnsureBlade())) { radiance = false; RemoveSummonedBlade(); Dirty(); }
            float focus = (skin ? Rules.SkinFocusPerHour : 0f) + (radiance ? Rules.RadianceFocusPerHour : 0f);
            if (focus > 0f) pawn.psychicEntropy.OffsetPsyfocusDirectly(-focus / Rules.Hour);
            if (OriginState.Now % 60 == 0) OriginState.StripPsycasts(pawn);
            if (!HasFocus)
            {
                // Burst has an activation price only. At exactly 30% focus it
                // must still last its three hours; only upkeep toggles stop.
                if (skin || radiance || summonedBlade != null)
                {
                    skin = false; radiance = false; RemoveSummonedBlade(); Dirty();
                }
                return;
            }
            if (radiance && OriginState.Now % 250 == 0)
            {
                ThingWithComps primary = pawn.equipment.Primary;
                if (primary != null && primary != summonedBlade && primary.def.useHitPoints)
                {
                    if (primary.HitPoints <= 1) { primary.Destroy(DestroyMode.Vanish); radiance = false; Dirty(); }
                    else primary.HitPoints--;
                }
            }
            if (radiance && OriginState.Now % 120 == 0)
            {
                // Snapshot first: applying damage can despawn/kill pawns during enumeration.
                List<Pawn> targets = GenRadial.RadialDistinctThingsAround(pawn.Position, pawn.Map, 4f, true)
                    .OfType<Pawn>().Where(p => p != pawn && !p.Dead && p.HostileTo(pawn)).ToList();
                foreach (Pawn target in targets)
                    target.TakeDamage(new DamageInfo(DamageDefOf.Burn, 4f, 0f, -1f, pawn));
            }
        }

        public bool Absorb(ref DamageInfo damage)
        {
            if (!SkinActive || !damage.Def.ExternalViolenceFor(pawn) || damage.Amount <= 0f) return false;
            float sensitivity = pawn.GetStatValue(StatDefOf.PsychicSensitivity);
            float absorbed = Rules.AbsorbableDamage(damage.Amount, pawn.psychicEntropy.EntropyValue,
                pawn.psychicEntropy.MaxEntropy, sensitivity, Burst);
            float heat = absorbed * Rules.HeatPerDamage(sensitivity, Burst);
            if (heat > 0f) pawn.psychicEntropy.TryAddEntropy(heat, damage.Instigator, false, true);
            float remaining = Mathf.Max(0f, damage.Amount - absorbed);
            damage.SetAmount(remaining);
            if (remaining > 0f || pawn.psychicEntropy.EntropyValue >= pawn.psychicEntropy.MaxEntropy - 0.001f)
            { skin = false; Dirty(); }
            return remaining <= 0f;
        }

        private bool StartBurst()
        {
            if (!Rules.CanStartBurst(Operational, Level, Burst, OriginState.Now, burstReadyAt, pawn.psychicEntropy?.CurrentPsyfocus ?? 0f)) return false;
            pawn.psychicEntropy.OffsetPsyfocusDirectly(-Rules.BurstActivationFocus);
            burstUntil = OriginState.Now + Rules.BurstDuration;
            burstReadyAt = OriginState.Now + Rules.BurstCooldown;
            Dirty();
            return true;
        }

        public IEnumerable<Gizmo> Commands()
        {
            if (pawn.Dead || !OriginState.Free(pawn)) yield break;
            // Locked modes must not appear as disabled buttons. Temporary
            // restrictions (focus, exhaustion, cooldown) still disable unlocked ones.
            if (Level < 1) yield break;
            Command_Toggle shield = new Command_Toggle
            {
                defaultLabel = "Непробиваемая кожа",
                defaultDesc = "Урон атак становится перегревом: 1 урона / психочувствительность. При переполнении остаток проходит. Фокус: 5% за игровой час. Остывание при включённой коже остановлено.",
                icon = ContentFinder<Texture2D>.Get("UI/Abilities/UltraPsychicHeal"),
                isActive = () => skin,
                toggleAction = () => { if (skin) { skin = false; Dirty(); } else if (Operational && HasFocus && Level >= 1) { skin = true; Dirty(); } }
            };
            if ((!Operational || !HasFocus) && !skin) shield.Disable("Нужны сознание, карта, пси-фокус и окончание истощения.");
            yield return shield;
            if (Level < 4) yield break;
            Command_Toggle rad = new Command_Toggle
            {
                defaultLabel = "Radiance",
                defaultDesc = "Уровень 4. Без оружия: пси-меч 28 урона / 50% пробития / 1.8 сек. С обычным оружием ближнего боя: + половина его урона и пробития. Аура: 4 урона каждые 2 сек., радиус 4, сквозь стены, только врагам. Фокус 10%/игр. час; настоящее оружие теряет 10 прочности/игр. час.",
                icon = ContentFinder<Texture2D>.Get("UI/Abilities/Radiance"),
                isActive = () => radiance,
                toggleAction = () =>
                {
                    if (radiance) { radiance = false; RemoveSummonedBlade(); Dirty(); }
                    else if (Operational && HasFocus && Level >= 4 && EnsureBlade()) { radiance = true; Dirty(); }
                }
            };
            if ((!Operational || !HasFocus || Level < 4) && !radiance) rad.Disable("Нужны пси-связь 4, пси-фокус и окончание истощения.");
            else if (!radiance && pawn.equipment?.Primary != null && !pawn.equipment.Primary.def.IsMeleeWeapon) rad.Disable("Уберите дальнобойное оружие или возьмите оружие ближнего боя.");
            yield return rad;
            if (Level < 6) yield break;
            Command_Action burst = new Command_Action
            {
                defaultLabel = "Берсерк",
                defaultDesc = "Уровень 6. На 3 игровых часа: движение ×1.5, скорость атак ×1.5, урон ближнего боя ×1.3, боль ×0.05 и −30% нагрева от поглощённого урона. Цена 30% фокуса, КД 3 дня. После — 12 ч. истощения. Воскрешение: " +
                    Math.Max(0f, (OriginState.Current.nextResurrection - OriginState.Now) / (float)Rules.Day).ToString("0.#") + " дней до готовности.",
                icon = ContentFinder<Texture2D>.Get("UI/Abilities/PsiStorm"),
                action = () => StartBurst()
            };
            if (!Rules.CanStartBurst(Operational, Level, Burst, OriginState.Now, burstReadyAt, pawn.psychicEntropy?.CurrentPsyfocus ?? 0f))
                burst.Disable("Нужны пси-связь 6, 30% фокуса и завершение перезарядки/истощения.");
            yield return burst;
        }
    }

    public class CompProperties_EphemeralBlade : CompProperties
    {
        public CompProperties_EphemeralBlade() { compClass = typeof(CompEphemeralBlade); }
    }
    public class CompEphemeralBlade : ThingComp
    {
        public override void CompTick()
        {
            Pawn owner = (parent.ParentHolder as Pawn_EquipmentTracker)?.pawn;
            if (owner == null || OriginState.Body(owner)?.RadianceActive != true) parent.Destroy(DestroyMode.Vanish);
        }
    }
}
