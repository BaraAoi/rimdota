using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace HostileEntropyDump.Awakening
{
    public sealed class CompProperties_HealerAnima : CompProperties
    {
        public CompProperties_HealerAnima() { compClass = typeof(CompHealerAnima); }
    }

    public sealed class CompHealerAnima : ThingComp
    {
        public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
        {
            OriginState state = OriginState.Current;
            if (state == null || !ModsConfig.RoyaltyActive || !HealerAnimaSource.CanUse(parent)) yield break;
            string puppetReject = PuppeteerPath.Reject(selPawn);
            if (puppetReject != null) yield return new FloatMenuOption("Принять путь Кукловода (тест): " + puppetReject, null);
            else yield return new FloatMenuOption("Принять путь Кукловода (тест)", () =>
            {
                if (!HealerAnimaSource.CanUse(parent) || PuppeteerPath.Reject(selPawn) != null) return;
                selPawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("HED_AwakenPuppeteer"), parent), JobTag.Misc);
            });
            string reject = state.HealerReject(selPawn);
            if (reject != null)
            {
                yield return new FloatMenuOption("Принять путь Лекаря: " + reject, null);
                yield break;
            }
            yield return new FloatMenuOption("Принять путь Лекаря", () =>
            {
                if (!HealerAnimaSource.CanUse(parent) || state.HealerReject(selPawn) != null) return;
                Job job = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("HED_AwakenHealer"), parent);
                selPawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            });
        }
    }

    public sealed class JobDriver_AwakenHealer : JobDriver
    {
        public override bool TryMakePreToilReservations(bool errorOnFailed)
        {
            return pawn.Reserve(job.targetA, job, 1, -1, null, errorOnFailed);
        }
        protected override IEnumerable<Toil> MakeNewToils()
        {
            this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
            this.FailOn(() => OriginState.Current == null || OriginState.Current.HealerReject(pawn) != null
                || !HealerAnimaSource.CanUse(job.targetA.Thing));
            yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
            yield return Toils_General.WaitWith(TargetIndex.A, 180, useProgressBar: true, face: TargetIndex.A);
            Toil awaken = ToilMaker.MakeToil("HED_AwakenHealer");
            awaken.initAction = () => OriginState.Current?.AwakenHealer(pawn, job.targetA.Thing);
            awaken.defaultCompleteMode = ToilCompleteMode.Instant;
            yield return awaken;
        }
    }
}
