using System;
using System.Linq;
using HostileEntropyDump;
using HostileEntropyDump.Awakening;
using RimWorld;
using Verse;

// Production source-linked state/XP logic against isolated doubles.
// NOT an actual game, Harmony runtime or Scribe roundtrip.
public static class Program
{
    static int checks;
    static void Check(string label, bool yes) { if (!yes) throw new Exception("FAIL: "+label); Console.WriteLine("PASS: "+label); checks++; }
    static bool Near(float a,float b) => Math.Abs(a-b)<0.01f;
    static Pawn Owner()
    { var p=new Pawn(); PuppeteerState.AddMarker(p,"HED_PuppeteerPath"); return p; }
    static Pawn Enemy() => new Pawn { Faction=new Faction() };
    static PuppeteerState Reset()
    { Current.Game=new Game(); var s=new PuppeteerState(Current.Game); Current.Game.state=s; Scribe.mode=LoadSaveMode.Inactive; Scribe.Data.Clear(); return s; }
    public static void Main()
    {
        Check("level zero controls nobody",PuppeteerRules.ControlLimit(0)==0);
        foreach(int l in Enumerable.Range(1,6)) Check("control limit level "+l,PuppeteerRules.ControlLimit(l)==new[]{2,3,4,5,6,8}[l-1]);
        Check("level above cap stays eight",PuppeteerRules.ControlLimit(9)==8);
        Check("suppression lasts ten combat seconds",PuppeteerRules.SuppressionDuration==600);
        var s=Reset(); var owner=Owner(); var target=Enemy(); var faction=target.Faction; var kind=target.kindDef;
        Check("capture enemy",s.Capture(owner,target));
        Check("controlled belongs to player",target.Faction==Faction.OfPlayer && s.Controls(owner,target));
        Check("controlled marker blocks class ownership",HealerPathUtility.IsControlled(target) && !OriginState.Free(target));
        Check("owner and target cannot nest control",!s.Capture(target,Enemy()));
        Check("same target cannot be controlled twice",!s.Capture(owner,target));
        Check("second slot accepted",s.Capture(owner,Enemy()));
        Check("third slot rejected at level one",!s.Capture(owner,Enemy()));
        s.Release(s.controls.First(c=>c.target==target));
        Check("release restores faction and kind",target.Faction==faction && target.kindDef==kind);
        Check("release removes marker",!HealerPathUtility.IsControlled(target));
        Check("release frees slot",s.Count(owner)==1);
        owner.Downed=true; s.Validate();
        Check("owner downing releases all",s.Count(owner)==0);
        owner.Downed=false;
        target=Enemy(); target.guest.SetGuestStatus(Faction.OfPlayer,GuestStatus.Prisoner);
        Check("prisoner captured",s.Capture(owner,target));
        Check("prisoner no longer guest while controlled",!target.IsPrisoner);
        target.health.capacities.conscious=false; s.Validate();
        Check("target coma releases and restores prisoner",!s.Controls(owner,target) && target.IsPrisoner && target.guest.HostFaction==Faction.OfPlayer);
        Check("unconscious target cannot be captured",!s.Capture(owner,target));
        target=Enemy(); var slaveFaction=target.Faction; target.guest.SetGuestStatus(Faction.OfPlayer,GuestStatus.Slave); target.Slave=true;
        Check("slave capture accepted",s.Capture(owner,target));
        s.Release(s.controls.Single());
        Check("slave host and underlying faction restored",target.Faction==Faction.OfPlayer && target.guest.IsSlave && target.guest.SlaveFaction==slaveFaction);
        target=Enemy(); target.Quest=true; Check("quest guest rejected",!s.Capture(owner,target));
        target.Quest=false; target.RaceProps.Humanlike=false; Check("animal rejected",!s.Capture(owner,target));
        target.RaceProps.Humanlike=true; target.Sensitivity=0; Check("psychically deaf rejected",!s.Capture(owner,target));
        target.Sensitivity=1; PuppeteerState.AddMarker(target,"HED_BerserkerBody"); Check("other class rejected",!s.Capture(owner,target));
        Check("free colonist not captured",!s.Capture(owner,new Pawn()));
        target=Enemy(); s.Capture(owner,target); target.Dead=true; s.Validate();
        Check("target death releases its slot",s.Count(owner)==0 && target.Faction!=Faction.OfPlayer);
        owner.Psylink=6;
        for(int i=0;i<8;i++) Check("capture to level six limit "+i,s.Capture(owner,Enemy()));
        Check("ninth target rejected",!s.Capture(owner,Enemy()));
        var oldest=s.controls[0].target; owner.Psylink=1; s.Validate();
        Check("level loss trims latest to new limit",s.Count(owner)==2 && s.Controls(owner,oldest));
        var foreign=new Faction(); s.controls[0].target.SetFaction(foreign); s.Validate();
        Check("third party faction change respected",oldest.Faction==foreign && !s.Controls(owner,oldest));
        owner.health.hediffSet.hediffs.Clear(); s.Validate(); Check("lost class releases remaining",s.Count(owner)==0);

        s=Reset(); owner=Owner(); var primary=new Pawn(); var receiver=Enemy();
        Check("ordinary enemy cannot receive link",!s.Bind(owner,primary,receiver));
        receiver.guest.SetGuestStatus(Faction.OfPlayer,GuestStatus.Prisoner);
        Check("prisoner receiver accepted",s.Bind(owner,primary,receiver));
        Check("link burden applied",HealerPathUtility.Has(owner,"HED_LinkBurden"));
        Check("self link forbidden",!s.Bind(Owner(),primary,primary));
        Check("endpoint reuse/cycle forbidden",!s.Bind(Owner(),receiver,primary));
        var another=Enemy(); another.guest.SetGuestStatus(Faction.OfPlayer,GuestStatus.Prisoner);
        Check("owner cannot have second link",!s.Bind(owner,new Pawn(),another));
        var damage=new DamageInfo { Amount=17,Def=new DamageDef(),HitPart=new object() };
        object hitPart=new object(); receiver.OnDamage=d=>hitPart=d.HitPart;
        primary.TakeDamage(damage);
        Check("full incoming damage transferred",Near(primary.DamageTaken,0) && Near(receiver.DamageTaken,17));
        Check("foreign hit part cleared",hitPart==null);
        owner.Downed=true; s.Validate();
        Check("link survives owner unconsciousness",s.links.Count==1);
        owner.Dead=true; s.Validate(); Check("link survives owner death",s.links.Count==1);
        receiver.Dead=true; s.Validate(); Check("receiver death ends link",s.links.Count==0);
        Check("link markers and burden cleaned",!HealerPathUtility.Has(owner,"HED_LinkBurden") && !HealerPathUtility.Has(primary,"HED_LinkProtected"));
        primary.TakeDamage(damage); Check("no invulnerability after link ends",Near(primary.DamageTaken,17));
        s=Reset(); owner=Owner(); receiver=Enemy(); s.Capture(owner,receiver); primary=new Pawn();
        Check("controlled receiver accepted",s.Bind(owner,primary,receiver));
        s.Release(s.controls.Single()); s.Validate(); Check("release control keeps permanent link",s.links.Count==1);
        receiver.OnDamage=d=>throw new Exception("simulated damage failure");
        try { s.Redirect(primary,damage); } catch(Exception) { }
        receiver.OnDamage=null;
        Check("redirect recursion guard restored after exception",s.Redirect(primary,damage));
        primary.Destroyed=true; s.Validate(); Check("removed primary clears link",s.links.Count==0);
        s=Reset(); owner=Owner(); receiver=Enemy(); s.Capture(owner,receiver);
        Scribe.mode=LoadSaveMode.Saving; s.ExposeData(); var restored=new PuppeteerState(Current.Game);
        Scribe.mode=LoadSaveMode.LoadingVars; restored.ExposeData(); Scribe.mode=LoadSaveMode.PostLoadInit; restored.ExposeData(); Scribe.mode=LoadSaveMode.Inactive;
        Check("component saves control/link collection keys",Scribe.Data.ContainsKey("hedPuppetControls") && Scribe.Data.ContainsKey("hedPuppetLinks"));
        Check("component reload retains control references",restored.Controls(owner,receiver));
        var record=s.controls.Single(); Scribe.Data.Clear(); Scribe.mode=LoadSaveMode.Saving; record.ExposeData();
        var reloaded=new PuppetControl(); Scribe.mode=LoadSaveMode.LoadingVars; reloaded.ExposeData(); Scribe.mode=LoadSaveMode.Inactive;
        Check("control record serializes restoration data",reloaded.owner==owner && reloaded.target==receiver && reloaded.originalFaction==record.originalFaction && reloaded.originalKind==record.originalKind && Scribe.Data.ContainsKey("host") && Scribe.Data.ContainsKey("guest"));
        var lr=new PuppetLink { owner=owner,primary=primary,receiver=receiver }; Scribe.mode=LoadSaveMode.Saving; lr.ExposeData();
        var lr2=new PuppetLink(); Scribe.mode=LoadSaveMode.LoadingVars; lr2.ExposeData(); Scribe.mode=LoadSaveMode.Inactive;
        Check("link record serializes directed endpoints",lr2.owner==owner && lr2.primary==primary && lr2.receiver==receiver);

        var from=new SkillRecord { Level=3,xpSinceLastLevel=500,Aptitude=5 }; var to=new SkillRecord();
        float before=PuppeteerKnowledge.Total(from);
        Check("xp ignores genetic aptitude",Near(before,3800));
        Check("whole available skill can be transferred",Near(PuppeteerKnowledge.Amount(from,to),3800));
        Check("transfer succeeds",PuppeteerKnowledge.Transfer(from,to,1000));
        Check("donor loses exactly 1000",Near(PuppeteerKnowledge.Total(from),before-1000));
        Check("recipient gains exactly forty percent",Near(PuppeteerKnowledge.Total(to),400));
        Check("donor can lose base skill level",from.Level==2);
        Check("knowledge heat from original not received xp",Near(PuppeteerRules.KnowledgeHeat(10000),20));
        Check("cannot transfer to same skill object",PuppeteerKnowledge.Amount(from,from)==0);
        Check("nan transfer rejected",!PuppeteerKnowledge.Transfer(from,to,float.NaN));
        Check("negative transfer rejected",!PuppeteerKnowledge.Transfer(from,to,-1));
        Check("zero xp cannot create knowledge",PuppeteerKnowledge.Amount(new SkillRecord(),to)==0);
        from=new SkillRecord { xpSinceLastLevel=100 }; to=new SkillRecord();
        Check("partial batch at level zero",PuppeteerKnowledge.Transfer(from,to,100) && Near(PuppeteerKnowledge.Total(from),0) && Near(PuppeteerKnowledge.Total(to),40));
        from=new SkillRecord { Level=20,xpSinceLastLevel=2999 }; to=new SkillRecord { Level=20,xpSinceLastLevel=2990 };
        float amount=PuppeteerKnowledge.Amount(from,to);
        Check("recipient cap reduces amount",Near(amount,22.5f));
        Check("near-cap transfer succeeds without waste",PuppeteerKnowledge.Transfer(from,to,amount) && Near(PuppeteerKnowledge.Total(to),PuppeteerKnowledge.Maximum));
        Check("full recipient rejects more",PuppeteerKnowledge.Amount(from,to)==0);
        from.TotallyDisabled=true; Check("disabled donor rejected",PuppeteerKnowledge.Amount(from,new SkillRecord())==0);
        from.TotallyDisabled=false; to=new SkillRecord { TotallyDisabled=true }; Check("disabled recipient rejected",PuppeteerKnowledge.Amount(from,to)==0);
        from=new SkillRecord { Level=2 }; to=new SkillRecord(); float sum=PuppeteerKnowledge.Total(from)+PuppeteerKnowledge.Total(to);
        PuppeteerKnowledge.Transfer(from,to,1000); PuppeteerKnowledge.Transfer(to,from,400);
        Check("roundtrip always loses experience",PuppeteerKnowledge.Total(from)+PuppeteerKnowledge.Total(to)<sum);
        from=new SkillRecord { Level=10 }; to=new SkillRecord { Level=5,xpSinceLastLevel=-800 };
        float recipientBefore=PuppeteerKnowledge.Total(to);
        Check("negative-progress preview never lowers recipient",PuppeteerKnowledge.ReceivingLevel(to,400)==5);
        Check("recipient with decay debt gains exact XP",PuppeteerKnowledge.Transfer(from,to,1000) && Near(PuppeteerKnowledge.Total(to),recipientBefore+400));
        Check("receiving experience cannot lower recipient skill",to.Level==5 && Near(to.xpSinceLastLevel,-400));
        Check("heat limit on blocks overflow",!PuppeteerRules.CanPayHeat(true,99,100,40));
        Check("heat limit off permits overflow",PuppeteerRules.CanPayHeat(false,99,100,40));
        Check("heat limit off permits cast above bar",PuppeteerRules.CanPayHeat(false,200,100,40));
        Check("heat limit on rejects cast above bar",!PuppeteerRules.CanPayHeat(true,200,100,40));
        Check("heat limit on accepts exact capacity",PuppeteerRules.CanPayHeat(true,60,100,40));
        from=new SkillRecord { Level=15 }; to=new SkillRecord();
        float whole=PuppeteerKnowledge.Amount(from,to);
        Check("large skill has no old 1000 cap",whole>20000);
        Check("large batch transfers levels",PuppeteerKnowledge.Transfer(from,to,20000) && to.Level>5);
        Check("UI batch choices are 10000 and 50000",PuppeteerRules.KnowledgeSmallBatch==10000 && PuppeteerRules.KnowledgeLargeBatch==50000);
        Check("preview matches resulting level",PuppeteerKnowledge.LevelAt(PuppeteerKnowledge.Total(to))==to.Level);
        var normal=new Pawn(); var controlled=new Pawn(); PuppeteerState.AddMarker(controlled,"HED_MindControlled");
        foreach (string need in new[] { "Food", "Rest", "Joy", "Comfort", "Beauty", "Outdoors", "Indoors", "Mood" })
        {
            var n=new Need(normal) { def=new NeedDef { defName=need }, CurLevel=0.2f };
            float result=0; bool frozen=false;
            Check("normal "+need+" getter unchanged",PuppetNeedLevelPatch.Prefix(n,normal,ref result));
            Check("controlled "+need+" effectively full",!PuppetNeedLevelPatch.Prefix(n,controlled,ref result) && Near(result,n.MaxLevel));
            Check("real "+need+" value not refilled",Near(n.CurLevel,0.2f));
            PuppetNeedFrozenPatch.Postfix(n,controlled,ref frozen); Check("controlled "+need+" frozen",frozen);
        }
        var special=new Need(controlled) { def=new NeedDef { defName="Chemical_Alcohol" } }; float level=0;
        Check("chemical/biological special needs not overridden",PuppetNeedLevelPatch.Prefix(special,controlled,ref level));
        bool mental=true;
        Check("controlled pawn cannot enter mental state",!PuppetMentalStatePatch.Prefix(controlled,ref mental) && !mental);
        Check("normal pawn mental states unchanged",PuppetMentalStatePatch.Prefix(normal,ref mental));
        PuppeteerState.RemoveMarker(controlled,"HED_MindControlled");
        var food=new Need(controlled) { def=new NeedDef { defName="Food" },CurLevel=0.2f };
        Check("release restores effective needs immediately",PuppetNeedLevelPatch.Prefix(food,controlled,ref level) && Near(food.CurLevel,0.2f));
        Check("release restores mental-state entry",PuppetMentalStatePatch.Prefix(controlled,ref mental));
        Check("need getter patch targets are concrete",PuppetNeedLevelPatch.TargetMethods().All(m=>!m.IsAbstract));
        Console.WriteLine("TOTAL: "+checks+" source-linked Puppeteer control/link/knowledge checks passed");
    }
}
