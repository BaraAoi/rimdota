using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace HostileEntropyDump.Awakening
{
    public static class PuppeteerPath
    {
        public static string Reject(Pawn p)
        {
            if (!OriginState.Free(p) || !PuppeteerState.Conscious(p)) return "Нужен свободный поселенец в сознании.";
            if (HealerPathUtility.HasPuppeteerPath(p)) return "Путь уже принят.";
            if (HealerPathUtility.IsChosen(p) || HealerPathUtility.HasHealerSpells(p) || OriginState.HasWarrior(p) || OriginState.Body(p) != null)
                return "Пешка уже владеет другим пси-классом.";
            if (PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.Any(x => OriginState.Free(x) && HealerPathUtility.HasPuppeteerPath(x)))
                return "В колонии уже есть живой Кукловод.";
            return null;
        }
        public static bool Awaken(Pawn p, Thing tree)
        {
            if (Reject(p) != null || !HealerAnimaSource.CanUse(tree) || !p.Spawned || p.Map != tree.Map || p.Position.DistanceTo(tree.Position) > 2f) return false;
            // Marker must precede psylink hooks and automatic warrior selection.
            PuppeteerState.AddMarker(p, "HED_PuppeteerPath");
            OriginState.EnsurePsylink(p, 1);
            OriginState.Notify("Путь Кукловода", p.LabelShortCap + " принял тестовый путь Кукловода. Все новые команды доступны с пси-связи 1; лимит контроля растёт от 2 до 8.", p);
            return true;
        }
    }

    public sealed class JobDriver_AwakenPuppeteer : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed) => pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => PuppeteerPath.Reject(pawn) != null || !HealerAnimaSource.CanUse(job.targetA.Thing));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.WaitWith(TargetIndex.A, 180, useProgressBar: true, face: TargetIndex.A);
            Toil finish = ToilMaker.MakeToil("HED_AwakenPuppeteer");
            finish.initAction = () => PuppeteerPath.Awaken(pawn, job.targetA.Thing);
            finish.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return finish;
        }
    }

    public sealed class Hediff_Puppeteer : HediffWithComps
    {
        private int readyAt;
        public override void ExposeData()
        {
            base.ExposeData();
            Scribe_Values.Look(ref readyAt, "hedPuppeteerReadyAt");
        }
        private bool Operational => PuppeteerState.Current != null && OriginState.Free(pawn) && PuppeteerState.Conscious(pawn) && pawn.Spawned && pawn.GetPsylinkLevel() >= 1;
        private static void Reject(string why) => Messages.Message(why, MessageTypeDefOf.RejectInput, false);
        private bool InRange(Pawn target) => target != null && target.Spawned && target.Map == pawn.Map &&
            pawn.Position.DistanceTo(target.Position) <= PuppeteerRules.Range && GenSight.LineOfSight(pawn.Position, target.Position, pawn.Map);
        private bool Pay(float heat, float focus)
        {
            if (!Operational || OriginState.Now < readyAt || pawn.psychicEntropy == null ||
                pawn.psychicEntropy.CurrentPsyfocus + 0.00001f < focus || !PuppeteerRules.CanPayHeat(pawn.psychicEntropy.limitEntropyAmount, pawn.psychicEntropy.EntropyValue, pawn.psychicEntropy.MaxEntropy, heat))
            { Reject("Нужны сознание, окончание КД, достаточно пси-фокуса и свободной ёмкости перегрева (либо выключенный ванильный ограничитель)."); return false; }
            if (!pawn.psychicEntropy.TryAddEntropy(heat, null, false, !pawn.psychicEntropy.limitEntropyAmount)) return false;
            pawn.psychicEntropy.OffsetPsyfocusDirectly(-focus);
            readyAt = OriginState.Now + PuppeteerRules.CastCooldown;
            return true;
        }
        private void Target(Action<Pawn> action, Predicate<Pawn> valid = null)
        {
            Find.Targeter.BeginTargeting(new TargetingParameters
            {
                canTargetPawns = true, canTargetHumans = true, canTargetAnimals = true,
                canTargetMechs = true, canTargetBuildings = false, canTargetSelf = true,
                validator = t => t.Thing is Pawn p && (valid == null || valid(p))
            }, t =>
            {
                if (!Operational) { Reject("Кукловод сейчас не может применять способности."); return; }
                if (!(t.Thing is Pawn p) || !InRange(p)) { Reject("Нужна видимая пешка в радиусе 19.9 клетки на той же карте."); return; }
                action(p);
            });
        }
        private Command_Action Command(string label, string desc, string icon, Action action)
        {
            var cmd = new Command_Action { defaultLabel = label, defaultDesc = desc,
                icon = ContentFinder<Texture2D>.Get("UI/Abilities/" + icon), action = action };
            if (!Operational || OriginState.Now < readyAt) cmd.Disable("Нужны сознание, карта и окончание общего КД (10 секунд).");
            return cmd;
        }
        public IEnumerable<Gizmo> Commands()
        {
            if (!OriginState.Free(pawn) || pawn.Dead || pawn.GetPsylinkLevel() < 1) yield break;
            yield return Command("Связь боли", "Выберите защищаемую пешку, затем приёмника: вашу подконтрольную пешку или заключённого колонии. Весь входящий урон передаётся приёмнику, чья броня/защита работает как обычно. До смерти одного из участников, без ограничения расстояния после создания. Одна связь, без цепочек. Кукловоду −20 п.п. сознания. Цена: 30 перегрева, 10% фокуса.", "PuppetLink", () =>
            {
                Messages.Message("Выберите защищаемую пешку.", MessageTypeDefOf.NeutralEvent, false);
                Target(primary =>
                {
                    Messages.Message("Выберите приёмника урона: подконтрольную пешку или заключённого.", MessageTypeDefOf.NeutralEvent, false);
                    Target(receiver =>
                    {
                        if (!InRange(primary)) { Reject("Первая пешка ушла из области действия."); return; }
                        string why = PuppeteerState.Current.CanLink(pawn, primary, receiver);
                        if (why != null) { Reject(why); return; }
                        if (Pay(30f, 0.10f)) PuppeteerState.Current.Bind(pawn, primary, receiver);
                    });
                });
            });
            yield return Command("Пси-подавление", "Боевое умение: на 10 секунд движение и общая скорость работы ×0.5, интервалы атак и прицеливание ×2. Не оглушает и не меняет фракцию. 20 перегрева, 5% фокуса; общий КД 10 секунд.", "PuppetSuppress", () => Target(target =>
            {
                if (pawn.WorkTagIsDisabled(WorkTags.Violent)) { Reject("Кукловод не способен к насилию."); return; }
                if (target == pawn || !PuppeteerState.Alive(target) || target.GetStatValue(StatDefOf.PsychicSensitivity) <= 0f) { Reject("Нужна живая пси-чувствительная цель, кроме самого Кукловода."); return; }
                if (!Pay(20f, 0.05f)) return;
                HediffDef def = DefDatabase<HediffDef>.GetNamed("HED_PsychicSuppression");
                Hediff h = target.health.hediffSet.GetFirstHediffOfDef(def);
                if (h == null) OriginState.AddTimed(target, def.defName, PuppeteerRules.SuppressionDuration);
                else
                {
                    var timer = h.TryGetComp<HediffComp_Disappears>();
                    timer.ticksToDisappear = PuppeteerRules.SuppressionDuration;
                    timer.disappearsAfterTicks = PuppeteerRules.SuppressionDuration;
                }
            }));
            int count = PuppeteerState.Current?.Count(pawn) ?? 0;
            yield return Command("Контроль " + count + "/" + PuppeteerRules.ControlLimit(pawn.GetPsylinkLevel()), "Контроль человекоподобной пешки до смерти или потери сознания участником. Лимиты по пси-связи 1–6: 2/3/4/5/6/8. Возвращает прежние фракцию, тип пешки и статус пленника при освобождении. Квестовые гости, владельцы классов и пси-глухие исключены. 40 перегрева, 15% фокуса; без регулярного расхода. Подконтрольная пешка не чувствует боли, не отвлекается на голод, отдых и обычные эмоциональные потребности, не входит в ментальные состояния. Раны и смерть остаются возможными. Для теста — без сопротивления цели.", "PuppetControl", () => Target(target =>
            {
                string why = PuppeteerState.Current.CanControl(pawn, target);
                if (why != null) { Reject(why); return; }
                if (Pay(40f, 0.15f)) PuppeteerState.Current.Capture(pawn, target);
            }));
            yield return Command("Изъять знания", "Выберите подконтрольную пешку, затем навык. Выберите порцию: 10 000, 50 000 или весь доступный опыт навыка. Донор теряет опыт и уровни, Кукловод получает 40%. Предпросмотр уровней до подтверждения. 20 перегрева за 10 000 исходного опыта, 5% фокуса.", "PuppetKnowledge", () => KnowledgeMenu(true));
            yield return Command("Передать знания", "Выберите подконтрольную пешку, затем навык. Выберите порцию: 10 000, 50 000 или весь доступный опыт навыка. Кукловод теряет опыт и уровни, цель получает 40%. Предпросмотр уровней до подтверждения. Кукловод платит 20 перегрева за 10 000 исходного опыта и 5% фокуса.", "PuppetKnowledge", () => KnowledgeMenu(false));
            // Releasing must remain possible without focus, heat space or cooldown.
            var release = new Command_Action { defaultLabel = "Отпустить пешку", defaultDesc = "Немедленно вернуть выбранной подконтрольной пешке прежнюю фракцию. Бесплатно; связь боли, если есть, остаётся до смерти её участника.",
                icon = ContentFinder<Texture2D>.Get("UI/Abilities/PuppetControl"), action = () =>
                {
                    var options = PuppeteerState.Current.controls.Where(c => c.owner == pawn).Select(c =>
                        new FloatMenuOption(c.target.LabelShortCap, () => PuppeteerState.Current.Release(c))).ToList();
                    if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
                } };
            if (count == 0) release.Disable("Нет подконтрольных пешек.");
            yield return release;
        }
        private void KnowledgeMenu(bool take)
        {
            Target(target =>
            {
                PuppeteerState.Current.Validate();
                if (!PuppeteerState.Current.Controls(pawn, target)) { Reject("Цель должна быть под вашим контролем."); return; }
                Pawn donor = take ? target : pawn, recipient = take ? pawn : target;
                var options = new List<FloatMenuOption>();
                foreach (SkillDef def in DefDatabase<SkillDef>.AllDefsListForReading)
                {
                    SkillRecord from = donor.skills?.GetSkill(def), to = recipient.skills?.GetSkill(def);
                    float available = PuppeteerKnowledge.Amount(from, to);
                    if (available < 1f) continue;
                    options.Add(new FloatMenuOption(def.LabelCap + ": доступно " + available.ToString("N0") + " опыта", () =>
                        KnowledgePortions(target, donor, recipient, def, from, to)));
                }
                if (options.Count == 0) { Reject("Нет доступного опыта или подходящих навыков."); return; }
                Find.WindowStack.Add(new FloatMenu(options));
            });
        }
        private string KnowledgePreview(Pawn donor, Pawn recipient, SkillRecord from, SkillRecord to, float amount)
        {
            float gained = amount * PuppeteerRules.KnowledgeEfficiency;
            return donor.LabelShortCap + ": " + from.GetLevel(false) + " → " + PuppeteerKnowledge.LevelAt(PuppeteerKnowledge.Total(from) - amount) +
                " ур. (−" + amount.ToString("N0") + " опыта); " + recipient.LabelShortCap + ": " + to.GetLevel(false) + " → " +
                PuppeteerKnowledge.LevelAt(PuppeteerKnowledge.Total(to) + gained) + " ур. (+" + gained.ToString("N0") + " опыта). Перегрев: +" +
                PuppeteerRules.KnowledgeHeat(amount).ToString("0.#") + ", фокус: −5%.";
        }
        private void KnowledgePortions(Pawn target, Pawn donor, Pawn recipient, SkillDef def, SkillRecord from, SkillRecord to)
        {
            float available = PuppeteerKnowledge.Amount(from, to);
            var options = new List<FloatMenuOption>();
            var portions = new[]
            {
                new KeyValuePair<float, string>(Math.Min(PuppeteerRules.KnowledgeSmallBatch, available), "10 000 опыта"),
                new KeyValuePair<float, string>(Math.Min(PuppeteerRules.KnowledgeLargeBatch, available), "50 000 опыта"),
                new KeyValuePair<float, string>(available, "Весь доступный опыт")
            }.GroupBy(p => p.Key).Select(g => g.Last());
            foreach (var portion in portions)
            {
                float amount = portion.Key;
                if (amount < 1f) continue;
                options.Add(new FloatMenuOption(portion.Value + " — " + KnowledgePreview(donor, recipient, from, to, amount), () =>
                {
                    Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("Передача: " + def.LabelCap + "\n" +
                        KnowledgePreview(donor, recipient, from, to, amount) + "\n60% опыта исчезнут безвозвратно. Продолжить?", () =>
                    {
                        // Both menus and confirmation may outlive a change.
                        PuppeteerState.Current.Validate();
                        if (!Operational || !InRange(target) || !PuppeteerState.Current.Controls(pawn, target) ||
                            PuppeteerKnowledge.Amount(from, to) + 0.001f < amount) { Reject("Условия передачи знаний изменились."); return; }
                        string preview = KnowledgePreview(donor, recipient, from, to, amount);
                        if (!Pay(PuppeteerRules.KnowledgeHeat(amount), 0.05f)) return;
                        if (PuppeteerKnowledge.Transfer(from, to, amount)) Messages.Message("Знания переданы: " + def.LabelCap + "\n" + preview, MessageTypeDefOf.PositiveEvent, false);
                    }));
                }));
            }
            if (options.Count == 0) { Reject("Доступный опыт закончился."); return; }
            Find.WindowStack.Add(new FloatMenu(options));
        }
    }
}
