using System;
using Verse;
using RimWorld;
using HostileEntropyDump;
public class Program {
 static int count;
 static void Check(string name,bool expected,Pawn pawn, bool messages=false){
 var comp=new CompAbilityEffect_HostileTransferEntropy { Props=new CompProperties_AbilityTransferEntropy{canTargetBosses=false},parent=new Ability()};
 var actual=comp.Valid(new LocalTargetInfo{Pawn=pawn},messages);
 if(actual!=expected)throw new Exception(name+": expected "+expected+" got "+actual);
 Console.WriteLine("PASS "+name);count++;
 }
 static Pawn P(bool human=false,bool colonist=false,bool mental=false,bool shambler=false,bool mech=false,bool drone=false,bool boss=false,bool dead=false){return new Pawn{RaceProps=new RaceProperties{Humanlike=human,IsMechanoid=mech,IsDrone=drone},IsColonist=colonist,InMentalState=mental,IsShambler=shambler,kindDef=new PawnKindDef{isBoss=boss},Dead=dead};}
 public static void Main(){
 Check("null",false,null);
 Check("dead animal",false,P(dead:true));
 Check("wild animal",true,P());Check("tame animal",true,P());
 Check("manhunter animal",true,P(mental:true));
 Check("hostile fleshbeast",true,P());
 Check("shambler humanlike",true,P(human:true,shambler:true));
 Check("shambler mental state",true,P(human:true,shambler:true,mental:true));
 Check("colonist",true,P(human:true,colonist:true));
 Check("secure slave colonist",true,P(human:true,colonist:true));
 Check("colonist mental break",false,P(human:true,colonist:true,mental:true));
 Check("mental state with messages",false,P(human:true,colonist:true,mental:true),true);
 foreach(var name in new[]{"hostile raider","prisoner","neutral human","allied visitor","rebel slave","ghoul excluded from colonists"})Check(name,false,P(human:true));
 Check("mechanoid",false,P(mech:true));Check("player mechanoid",false,P(mech:true,colonist:true));Check("drone",false,P(drone:true));
 Check("non-sapient boss",false,P(boss:true));Check("humanlike boss",false,P(human:true,colonist:true,boss:true));
 Check("null kind def",true,new Pawn{RaceProps=new RaceProperties()});
 Console.WriteLine("TOTAL "+count+" checks against packaged DLL");
 }
}
