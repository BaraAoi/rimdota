using System.Reflection;
[assembly: AssemblyVersion("1.6.9676.17735")]
namespace Verse {
 public struct LocalTargetInfo {public Pawn Pawn {get;set;}}
 public class Pawn {public bool Dead {get;set;} public PawnKindDef kindDef; public RaceProperties RaceProps {get;set;} public bool IsShambler {get;set;} public bool IsColonist {get;set;} public bool InMentalState {get;set;}}
 public class PawnKindDef {public bool isBoss;}
 public class RaceProperties {public bool IsMechanoid {get;set;} public bool IsDrone {get;set;} public bool Humanlike {get;set;}}
}
namespace RimWorld {
 public class Ability {}
 public class CompProperties_AbilityEffect {public bool canTargetBosses;}
 public class CompProperties_AbilityTransferEntropy:CompProperties_AbilityEffect {}
 public class AbilityComp {public Ability parent;}
 public class CompAbilityEffect:AbilityComp { public virtual bool Valid(Verse.LocalTargetInfo target,bool throwMessages=false){return true;}}
 public class CompAbilityEffect_TransferEntropy:CompAbilityEffect {public CompProperties_AbilityTransferEntropy Props {get;set;}}
 public class CompAbilityEffect_GiveHediff:CompAbilityEffect {}
 public static class AbilityUtility {public static bool ValidateNoMentalState(Verse.Pawn pawn,bool showMessages,Ability ability){return !pawn.InMentalState;}}
}
