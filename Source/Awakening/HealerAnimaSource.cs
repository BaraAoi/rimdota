using RimWorld;
using Verse;

namespace HostileEntropyDump.Awakening
{
    // Optional integration uses only vanilla types and the exact external defName.
    // No assembly reference, reflection, grass consumption or pet stat changes.
    public static class HealerAnimaSource
    {
        public const string PetDefName = "ATP_Race_AnimaTree";

        public static bool CanUse(Thing source)
        {
            if (source == null || source.Destroyed || !source.Spawned) return false;
            if (source.def?.defName == "Plant_TreeAnima") return true;
            return source.def?.defName == PetDefName && source is Pawn pet
                && !pet.Dead && !pet.InMentalState && pet.Faction == Faction.OfPlayer;
        }
    }
}
