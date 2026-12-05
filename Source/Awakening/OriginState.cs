using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace HostileEntropyDump.Awakening
{
    public sealed class OriginState : GameComponent
    {
        public Pawn healer;
        public Pawn berserker;
        public Pawn pendingPawn;
        public Corpse pendingCorpse;
        public int resurrectionAt = -1;
        public int nextResurrection;
        private bool migrated;
        private bool legacyResurrectionRecoveryDone;
        private int resurrectionRetryAt;
        private bool resurrectionFailureReported;
        private readonly Dictionary<Pawn, bool> lastWeapon = new Dictionary<Pawn, bool>();
        private Dictionary<Pawn, int> lastCombatAt = new Dictionary<Pawn, int>();
        private List<Pawn> combatKeys;
        private List<int> combatValues;
        private List<Pawn> weaponKeys;
        private List<bool> weaponValues;

        public OriginState(Game game) { }
        public static OriginState Current => Verse.Current.Game?.GetComponent<OriginState>();
        public static int Now => Find.TickManager.TicksGame;
        public static Hediff_BerserkerBody Body(Pawn p) => p?.health?.hediffSet?.hediffs.OfType<Hediff_BerserkerBody>().FirstOrDefault();
        public static bool Free(Pawn p) => p != null && p.Faction == Faction.OfPlayer && p.RaceProps.Humanlike &&
            !SlaveExclusionUtility.IsSlavePawn(p) && !HealerPathUtility.IsControlled(p) && !p.IsPrisoner && !p.IsQuestLodger();
        public static List<Pawn> Colonists() => PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.ToList();
        public static bool IsMelee(Thing weapon) => weapon != null && weapon.def.IsMeleeWeapon;
        public static bool HasAbility(Pawn p, string name)
        {
            AbilityDef def = DefDatabase<AbilityDef>.GetNamedSilentFail(name);
            return def != null && p?.abilities?.GetAbility(def) != null;
        }
        public static bool HasWarrior(Pawn p) => new[] { "Psycast_PsiLance", "Psycast_ChainLightning", "Psycast_PsychicWave", "Psycast_PsiStorm" }.Any(n => HasAbility(p, n));
        private static bool HasHealer(Pawn p) => new[] { "Psycast_PsychicHeal", "Psycast_VitalityPulse", "Psycast_UltraPsychicHeal" }.Any(n => HasAbility(p, n));

        public override void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                // A corpse can be destroyed while paused, immediately before
                // saving: do not write dangling cross-references until next tick.
                RepairPendingReferences();
                if (pendingPawn != null && (!pendingPawn.Dead || !HasPendingBody)) CancelPending();
                if (healer?.Destroyed == true) healer = null;
                // A killed Pawn is normally Destroyed, while its Corpse is
                // still valid and deep-saves it. Only loss of that body matters.
                if (berserker?.Destroyed == true && !HasCorpse(berserker)) berserker = null;
                foreach (Pawn p in lastCombatAt.Keys.Where(p => p == null || p.Destroyed || Now - lastCombatAt[p] > Rules.Day).ToList())
                    lastCombatAt.Remove(p);
            }
            Scribe_References.Look(ref healer, "hedTreeHealer");
            Scribe_References.Look(ref berserker, "hedBerserker", true);
            Scribe_References.Look(ref pendingPawn, "hedPendingPawn", true);
            Scribe_References.Look(ref pendingCorpse, "hedPendingCorpse");
            Scribe_Values.Look(ref resurrectionAt, "hedResurrectionAt", -1);
            Scribe_Values.Look(ref nextResurrection, "hedNextResurrection");
            Scribe_Values.Look(ref migrated, "hedOriginsMigrated");
            Scribe_Values.Look(ref legacyResurrectionRecoveryDone, "hedResurrectionRecovery173");
            Scribe_Values.Look(ref resurrectionRetryAt, "hedResurrectionRetryAt");
            Scribe_Values.Look(ref resurrectionFailureReported, "hedResurrectionFailureReported");
            Scribe_Collections.Look(ref lastCombatAt, "hedLastCombatAt", LookMode.Reference, LookMode.Value, ref combatKeys, ref combatValues);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && lastCombatAt == null) lastCombatAt = new Dictionary<Pawn, int>();
            // Dictionary cannot be readonly when passed by ref. Serialize parallel lists instead.
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                weaponKeys = lastWeapon.Keys.Where(p => p != null && (!p.Destroyed || HasCorpse(p))).ToList();
                weaponValues = weaponKeys.Select(p => lastWeapon[p]).ToList();
            }
            Scribe_Collections.Look(ref weaponKeys, "hedLastWeaponPawns", true, LookMode.Reference);
            Scribe_Collections.Look(ref weaponValues, "hedLastWeaponMelee", LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                // Restore the saved healer selection before either game
                // component's FinalizeInit can run the legacy class allocator.
                HealerPathUtility.RestoreRecordedHealer(healer);
                lastWeapon.Clear();
                if (weaponKeys != null && weaponValues != null)
                    for (int i = 0; i < Math.Min(weaponKeys.Count, weaponValues.Count); i++)
                        if (weaponKeys[i] != null) lastWeapon[weaponKeys[i]] = weaponValues[i];
            }
        }

        public override void FinalizeInit()
        {
            base.FinalizeInit();
            HediffComp_BestHealerPsycast.SyncColonyChampions(false);
            RefreshHealer();
            migrated = true; // Old save key retained, policy migration lives in the base module.
            foreach (Pawn p in Colonists()) RememberWeapon(p, p.equipment?.Primary);
        }

        private void RefreshHealer()
        {
            healer = Colonists().Where(p => Free(p) && !p.Dead && HealerPathUtility.IsChosen(p))
                .OrderBy(p => p.thingIDNumber).FirstOrDefault();
        }

        public void RememberWeapon(Pawn pawn, Thing weapon)
        {
            if (Free(pawn) && weapon != null) lastWeapon[pawn] = IsMelee(weapon);
        }

        public void RecordCombat(Pawn pawn, DamageInfo damage)
        {
            if (Free(pawn) && damage.Amount > 0f && damage.Def.harmsHealth && damage.Def.ExternalViolenceFor(pawn) &&
                damage.Instigator != null && damage.Instigator != pawn && damage.Instigator.HostileTo(pawn))
                lastCombatAt[pawn] = Now;
        }

        public bool QualifiesForDeath(Pawn pawn, DamageInfo? damage, Hediff culprit)
        {
            if (!ModsConfig.RoyaltyActive || !Free(pawn) || HealerPathUtility.HasPuppeteerPath(pawn) || pawn.Dead || pawn.WorkTagIsDisabled(WorkTags.Violent)) return false;
            Thing attacker = damage?.Instigator;
            bool hostileHit = damage.HasValue && attacker != null && attacker != pawn && attacker.HostileTo(pawn) && damage.Value.Def.ExternalViolenceFor(pawn);
            // Bleeding from a recent enemy attack is a combat death too, not
            // an invitation to awaken from starvation, surgery or old illness.
            bool combatBleeding = !damage.HasValue && culprit?.def == HediffDefOf.BloodLoss &&
                lastCombatAt.TryGetValue(pawn, out int hitAt) && Now - hitAt <= Rules.Day;
            if (!hostileHit && !combatBleeding) return false;
            RememberWeapon(pawn, pawn.equipment?.Primary);
            if (!lastWeapon.TryGetValue(pawn, out bool melee) || !melee) return false;
            if (pendingPawn != null) return false;
            bool awakened = Body(pawn) != null;
            bool otherHolder = berserker != null && berserker != pawn && (!berserker.Dead || (berserker.Corpse != null && !berserker.Corpse.Destroyed));
            if (!awakened && (healer == pawn || HasHealer(pawn) || HasWarrior(pawn))) return false;
            return Rules.CanSchedule(true, otherHolder, awakened, Now, nextResurrection);
        }

        public void Schedule(Pawn pawn)
        {
            if (!pawn.Dead || pawn.Corpse == null || pawn.Corpse.Destroyed || pendingPawn != null) return;
            // Release an irrecoverably lost former holder, never a preserved body.
            if (berserker != null && berserker != pawn && Body(berserker) != null)
                berserker.health.RemoveHediff(Body(berserker));
            berserker = pawn; pendingPawn = pawn; pendingCorpse = pawn.Corpse;
            resurrectionAt = Now + Rules.ResurrectionDelay;
            resurrectionRetryAt = 0; resurrectionFailureReported = false;
            Body(pawn)?.StopModes(false);
            Notify("Пробуждение Берсерка", pawn.LabelShortCap + " вернётся через одни игровые сутки, если тело сохранится.", pawn.Corpse);
        }

        public static bool HasCorpse(Pawn pawn) => pawn?.Corpse != null && !pawn.Corpse.Destroyed && pawn.Corpse.InnerPawn == pawn;
        private bool HasPendingBody => pendingCorpse != null && !pendingCorpse.Destroyed && pendingCorpse.InnerPawn == pendingPawn;

        public override void GameComponentTick()
        {
            RecoverLegacyResurrection();
            if (pendingPawn != null)
            {
                if (!pendingPawn.Dead || !HasPendingBody)
                    CancelPending();
                else if (Now >= resurrectionAt && Now >= resurrectionRetryAt)
                    Resurrect();
            }
            // Modes are ticked globally, including caravans, so off-map travel cannot freeze costs.
            if (berserker != null && !berserker.Dead)
            {
                Hediff_BerserkerBody body = Body(berserker);
                body?.TickModes();
            }
            if (Now % 60 != 0) return;
            foreach (Pawn p in Colonists()) RememberWeapon(p, p.equipment?.Primary);
        }

        private void RepairPendingReferences()
        {
            if (pendingPawn == null && pendingCorpse != null && !pendingCorpse.Destroyed)
                pendingPawn = pendingCorpse.InnerPawn;
            if (pendingCorpse == null && HasCorpse(pendingPawn)) pendingCorpse = pendingPawn.Corpse;
        }

        private void RecoverLegacyResurrection()
        {
            if (legacyResurrectionRecoveryDone) return;
            legacyResurrectionRecoveryDone = true;
            // Repair a missing reference only from the surviving corpse, never
            // manufacture a body or resurrect a random dead colonist.
            RepairPendingReferences();
            if (pendingPawn != null && HasPendingBody)
            {
                if (resurrectionAt < 0) resurrectionAt = Now - pendingCorpse.Age + Rules.ResurrectionDelay;
                return;
            }
            if (pendingPawn != null || nextResurrection > Now || (berserker != null && !berserker.Dead)) return;

            // v1.6.0–1.7.2 could erase ALL ticket fields on an autosave. The
            // original, archived letter still identifies the EXACT corpse and
            // original deadline. An ordinary death letter is not sufficient.
            var letters = (Find.Archive?.ArchivablesListForReading?.OfType<Letter>() ?? Enumerable.Empty<Letter>())
                .Concat(Find.LetterStack?.LettersListForReading ?? new List<Letter>())
                .Distinct().OrderByDescending(l => l.arrivalTick);
            foreach (Letter letter in letters)
            {
                if ((string)letter.Label != "Пробуждение Берсерка") continue;
                Corpse corpse = letter.lookTargets?.PrimaryTarget.Thing as Corpse;
                Pawn p = corpse?.InnerPawn;
                if (corpse == null || corpse.Destroyed || p == null || !p.Dead || !Free(p) || p.Discarded) continue;
                if (berserker != null && berserker != p && HasCorpse(berserker)) continue;
                berserker = p; pendingPawn = p; pendingCorpse = corpse;
                resurrectionAt = letter.arrivalTick + Rules.ResurrectionDelay;
                resurrectionRetryAt = 0; resurrectionFailureReported = false;
                Log.Message("[HostileEntropyDump 1.7.3] Восстановлено ожидание Берсерка из уведомления: " + p.LabelShortCap + ", срок " + resurrectionAt + ", сейчас " + Now);
                return;
            }
        }

        private void CancelPending()
        {
            if (berserker == pendingPawn && Body(berserker) == null) berserker = null;
            pendingPawn = null; pendingCorpse = null; resurrectionAt = -1;
            resurrectionRetryAt = 0; resurrectionFailureReported = false;
        }

        private void Resurrect()
        {
            Pawn p = pendingPawn;
            // Never use Pawn.Destroyed here: that is normal for a dead pawn.
            if (!Free(p)) { CancelPending(); return; }
            try
            {
                // Vanilla handles rot and graves/holders. A false result or
                // exception must NOT silently erase a valid pending ticket.
                bool returned = ResurrectionUtility.TryResurrect(p);
                if (p.Dead)
                { DeferResurrection(returned ? "пешка всё ещё мертва после попытки" : "игра отклонила попытку"); return; }
            }
            catch (Exception error)
            {
                if (p.Dead) { DeferResurrection(error.ToString()); return; }
                Log.Warning("[HostileEntropyDump] Ошибка после возвращения пешки: " + error);
            }
            if (Body(p) == null) p.health.AddHediff(HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed("HED_BerserkerBody"), p));
            berserker = p;
            Hediff_BerserkerBody body = Body(p);
            body.StopModes(false);
            body.exhaustedUntil = Now + Rules.ResurrectionExhaustion;
            EnsurePsylink(p, 1);
            StripPsycasts(p);
            AddTimed(p, "HED_ResurrectionExhaustion", Rules.ResurrectionExhaustion);
            nextResurrection = Now + Rules.ResurrectionCooldown;
            pendingPawn = null; pendingCorpse = null; resurrectionAt = -1;
            resurrectionRetryAt = 0; resurrectionFailureReported = false;
            Notify("Берсерк вернулся", p.LabelShortCap + ": сильное истощение на 3 дня. Новое воскрешение доступно через 15 дней; смерть до окончания КД окончательна для этого дара.", p);
        }

        private void DeferResurrection(string reason)
        {
            resurrectionRetryAt = Now + Rules.Hour;
            if (resurrectionFailureReported) return;
            resurrectionFailureReported = true;
            Log.Warning("[HostileEntropyDump 1.7.3] Не удалось вернуть Берсерка " + pendingPawn?.LabelShortCap + ": " + reason);
            Notify("Возвращение Берсерка задержано", "Игра не смогла воскресить " + pendingPawn.LabelShortCap +
                ". Ожидание сохранено; новая попытка через игровой час. Подробности — в Player.log.", pendingCorpse);
        }

        public static void EnsurePsylink(Pawn p, int target)
        {
            for (int guard = 0; guard < 6 && p.GetPsylinkLevel() < target; guard++) p.ChangePsylinkLevel(1, false);
        }

        public static void StripPsycasts(Pawn p)
        {
            if (p.abilities == null) return;
            foreach (Ability a in p.abilities.abilities.ToList())
                if (a.def.abilityClass != null && typeof(Psycast).IsAssignableFrom(a.def.abilityClass)) p.abilities.RemoveAbility(a.def);
        }

        public static void AddTimed(Pawn p, string name, int ticks)
        {
            Hediff h = HediffMaker.MakeHediff(DefDatabase<HediffDef>.GetNamed(name), p);
            HediffComp_Disappears timer = h.TryGetComp<HediffComp_Disappears>();
            timer.ticksToDisappear = ticks; timer.disappearsAfterTicks = ticks;
            p.health.AddHediff(h);
        }

        public string HealerReject(Pawn p)
        {
            RefreshHealer();
            if (!Free(p) || p.Dead || Body(p) != null || p.skills?.GetSkill(SkillDefOf.Medicine) == null || p.skills.GetSkill(SkillDefOf.Medicine).TotallyDisabled)
                return "Нужен свободный поселенец, способный к медицине, без дара Берсерка.";
            if (HealerPathUtility.HasPuppeteerPath(p)) return "Этот поселенец уже владеет путём Кукловода.";
            // Permit recovery at the tree if an earlier version wrongly made
            // a 0/0 pawn a warrior. A genuinely qualified warrior stays blocked.
            if (HasWarrior(p) && HealerPathUtility.HasCombatSkill(p) && !HealerPathUtility.IsChosen(p))
                return "Этот поселенец уже владеет веткой Бойца.";
            if (healer != null && healer != p && !healer.Dead && Free(healer)) return "В колонии уже есть живой Лекарь.";
            if (healer == p && HasHealer(p)) return "Путь Лекаря уже принят.";
            return null;
        }

        public bool AwakenHealer(Pawn p, Thing tree)
        {
            if (HealerReject(p) != null || !HealerAnimaSource.CanUse(tree) || !p.Spawned || p.Map != tree.Map || p.Position.DistanceTo(tree.Position) > 2f) return false;
            // Persist designation BEFORE psylink hooks can run class selection.
            HealerPathUtility.BeginHealerChoice(p);
            healer = p;
            EnsurePsylink(p, 2);
            AbilityDef heal = DefDatabase<AbilityDef>.GetNamed("Psycast_PsychicHeal");
            p.abilities.GainAbility(heal);
            HediffComp_BestHealerPsycast.SyncColonyChampions(false);
            Notify("Путь Лекаря", p.LabelShortCap + " принял путь Лекаря у дерева анимы. Пси-связь не ниже 2-го уровня; старшие ступени — на уровнях 5 и 6.", p);
            return true;
        }

        public static void Notify(string title, string text, LookTargets target)
        {
            Find.LetterStack.ReceiveLetter(title, text, LetterDefOf.NeutralEvent, target);
        }
    }
}
