using Mono.Cecil;
using Mono.Cecil.Cil;
using System.Xml.Linq;

// Real game reference metadata only: no game execution or Harmony patching.
int count = 0;
void Check(string label, bool condition)
{
    if (!condition) throw new Exception("FAIL: " + label);
    Console.WriteLine("PASS: " + label); count++;
}
using ModuleDefinition game = ModuleDefinition.ReadModule(args[0]);
string root = Path.GetFullPath(args[1]);
TypeDefinition Type(string fullName) => game.Types.Single(t => t.FullName == fullName);
void Method(string owner, string name, string result, params string[] parameters)
{
    var matches = Type(owner).Methods.Where(m => m.Name == name && m.Parameters.Select(p => p.ParameterType.FullName).SequenceEqual(parameters)).ToList();
    Check(owner + "." + name + " signature", matches.Count == 1 && matches[0].ReturnType.FullName == result);
}
Method("Verse.Pawn", "Kill", "System.Void", "System.Nullable`1<Verse.DamageInfo>", "Verse.Hediff");
Method("Verse.Pawn", "PreApplyDamage", "System.Void", "Verse.DamageInfo&", "System.Boolean&");
Method("Verse.Pawn", "GetGizmos", "System.Collections.Generic.IEnumerable`1<Verse.Gizmo>");
Method("Verse.Pawn_EquipmentTracker", "Notify_EquipmentAdded", "System.Void", "Verse.ThingWithComps");
Method("RimWorld.Pawn_AbilityTracker", "GainAbility", "System.Void", "RimWorld.AbilityDef");
Check("Harmony injected ability owner field", Type("RimWorld.Pawn_AbilityTracker").Fields.Any(f => f.Name == "pawn" && f.FieldType.FullName == "Verse.Pawn"));
Check("Kill prefix named culprit matches game", Type("Verse.Pawn").Methods.Single(m => m.Name == "Kill").Parameters[1].Name == "exactCulprit");
foreach (string name in new[] { "AdjustedMeleeDamageAmount", "AdjustedArmorPenetration" })
    Method("Verse.VerbProperties", name, "System.Single", "Verse.Tool", "Verse.Pawn", "Verse.Thing", "Verse.HediffComp_VerbGiver");
Method("Verse.VerbProperties", "AdjustedCooldown", "System.Single", "Verse.Tool", "Verse.Pawn", "Verse.Thing");
// Compile-time API checks do not validate XML field names. Walk the actual
// JobDef inheritance chain so unknown fields fail CI before reaching the game.
var jobType = game.Types.Single(t => t.Name == "JobDef");
var jobFields = new HashSet<string>();
for (TypeDefinition t = jobType; t != null; t = game.Types.FirstOrDefault(x => x.FullName == t.BaseType?.FullName))
    foreach (var field in t.Fields.Where(f => !f.IsStatic)) jobFields.Add(field.Name);
foreach (string file in Directory.GetFiles(Path.Combine(root, "Defs", "JobDefs"), "*.xml"))
    foreach (var job in XDocument.Load(file).Root.Elements("JobDef"))
        foreach (var field in job.Elements())
            Check("JobDef XML field exists: " + job.Element("defName")?.Value + "/" + field.Name.LocalName, jobFields.Contains(field.Name.LocalName));
Check("vanilla heat limiter field exists", Type("RimWorld.Pawn_PsychicEntropyTracker").Fields.Any(f => f.Name == "limitEntropyAmount" && f.FieldType.FullName == "System.Boolean"));
Check("Need injected owner field exists", Type("RimWorld.Need").Fields.Any(f => f.Name == "pawn" && f.FieldType.FullName == "Verse.Pawn"));
Check("Need freeze getter is patchable", Type("RimWorld.Need").Methods.Any(m => m.Name == "get_IsFrozen" && m.HasBody));
Check("Need level getter is patchable", Type("RimWorld.Need").Methods.Any(m => m.Name == "get_CurLevel" && m.HasBody));
Check("mental-state owner field exists", Type("Verse.AI.MentalStateHandler").Fields.Any(f => f.Name == "pawn" && f.FieldType.FullName == "Verse.Pawn"));
Check("mental-state entry method exists", Type("Verse.AI.MentalStateHandler").Methods.Count(m => m.Name == "TryStartMentalState") == 1);
var modules = Directory.GetFiles(Path.Combine(root, "Assemblies"), "HostileEntropyDump*.dll").Select(ModuleDefinition.ReadModule).ToList();
try
{
    foreach (var module in modules)
    {
        Check(module.Name + " .NET 10 target", module.Assembly.CustomAttributes.Any(a =>
            a.AttributeType.FullName == "System.Runtime.Versioning.TargetFrameworkAttribute" &&
            (string)a.ConstructorArguments[0].Value == ".NETCoreApp,Version=v10.0"));
        Check(module.Name + " version 1.7", module.Assembly.Name.Version == new Version(1, 7, 9, 0));
        Check(module.Name + " no legacy framework/Unity reference", !module.AssemblyReferences.Any(a =>
            a.Name == "mscorlib" || a.Name == "UnityEngine.CoreModule"));
    }
    Check("no dependencies accidentally bundled", Directory.GetFiles(Path.Combine(root, "Assemblies"), "*.dll").Length == 4);
    var types = modules.SelectMany(m => m.Types).Where(t => t.Namespace.StartsWith("HostileEntropyDump")).ToDictionary(t => t.FullName);
    var allocator = types["HostileEntropyDump.HediffComp_BestHealerPsycast"];
    Check("no automatic healer candidate finder remains", !allocator.Methods.Any(m => m.Name == "FindBestHealerCandidate" || m.Name == "FindOptimalDistinctPair"));
    Check("no Harmony medicine eligibility hook remains", !types.ContainsKey("HostileEntropyDump.Awakening.ManualHealerPatch"));
    foreach (string file in Directory.GetFiles(Path.Combine(root, "Defs"), "*.xml", SearchOption.AllDirectories)
        .Concat(Directory.GetFiles(Path.Combine(root, "Patches"), "*.xml", SearchOption.AllDirectories)))
    {
        var xml = XDocument.Load(file);
        var names = xml.Descendants().Attributes("Class").Select(a => a.Value)
            .Concat(xml.Descendants().Where(e => e.Name.LocalName == "hediffClass" || e.Name.LocalName == "compClass" || e.Name.LocalName == "driverClass").Select(e => e.Value))
            .Where(n => n.StartsWith("HostileEntropyDump.")).Distinct();
        foreach (string name in names) Check("XML class exists: " + name, types.ContainsKey(name));
    }
    var state = types["HostileEntropyDump.Awakening.OriginState"];
    var body = types["HostileEntropyDump.Awakening.Hediff_BerserkerBody"];
    var commands = body.NestedTypes.Single(t => t.Name.StartsWith("<Commands>d__"));
    var commandTextures = commands.Methods.Single(m => m.Name == "MoveNext").Body.Instructions
        .Where(i => i.OpCode == OpCodes.Ldstr).Select(i => (string)i.Operand).ToList();
    Check("compiled Radiance uses dedicated icon", commandTextures.Contains("UI/Abilities/Radiance") && !commandTextures.Contains("UI/Abilities/PsiLance"));
    bool Calls(TypeDefinition type, string method, string called) => type.Methods.Single(m => m.Name == method).Body.Instructions
        .Any(i => i.Operand is MethodReference r && r.DeclaringType.FullName == "HostileEntropyDump.HealerPathUtility" && r.Name == called);
    Check("restore old recorded healer during PostLoadInit", Calls(state, "ExposeData", "RestoreRecordedHealer"));
    Check("tree job commits explicit healer ownership", Calls(state, "AwakenHealer", "BeginHealerChoice"));
    var awakening = state.Methods.Single(m => m.Name == "AwakenHealer").Body.Instructions;
    int CallAt(string n) => awakening.Select((i, idx) => (i, idx)).First(x => x.i.Operand is MethodReference r && r.Name == n).idx;
    Check("final healer grant uses shared anima source validation", awakening.Any(i => i.Operand is MethodReference r
        && r.DeclaringType.FullName == "HostileEntropyDump.Awakening.HealerAnimaSource" && r.Name == "CanUse"));
    var sourceValidator = types["HostileEntropyDump.Awakening.HealerAnimaSource"];
    Check("compiled anima pet def is exact", sourceValidator.Fields.Any(f => f.Name == "PetDefName" && (string)f.Constant == "ATP_Race_AnimaTree"));
    Check("optional pet assembly not referenced", !body.Module.AssemblyReferences.Any(r => r.Name == "AnimaTreePet"));
    Check("ownership committed before psylink hooks", CallAt("BeginHealerChoice") < CallAt("EnsurePsylink"));
    void Saved(TypeDefinition type, params string[] keys)
    {
        var literals = type.Methods.Single(m => m.Name == "ExposeData").Body.Instructions
            .Where(i => i.OpCode == OpCodes.Ldstr).Select(i => (string)i.Operand).ToHashSet();
        foreach (string key in keys) Check("saved timer/state " + key, literals.Contains(key));
    }
    Saved(types["HostileEntropyDump.GameComponent_ColonyPsycastChampions"], "hedManualHealerPolicyApplied", "hedHealerPolicyRevision");
    var exposed = state.Methods.Single(m => m.Name == "ExposeData").Body.Instructions;
    foreach (string key in new[] { "hedBerserker", "hedPendingPawn", "hedLastWeaponPawns" })
    {
        int label = exposed.Select((i, idx) => (i, idx)).Single(x => x.i.OpCode == OpCodes.Ldstr && (string)x.i.Operand == key).idx;
        Check("corpse-contained destroyed pawn reference saved: " + key, exposed[label + 1].OpCode == OpCodes.Ldc_I4_1);
    }
    Saved(state, "hedResurrectionRecovery173", "hedResurrectionRetryAt", "hedResurrectionFailureReported");
    Saved(state, "hedTreeHealer", "hedBerserker", "hedPendingPawn", "hedPendingCorpse", "hedResurrectionAt", "hedNextResurrection", "hedLastWeaponPawns", "hedLastWeaponMelee", "hedLastCombatAt");
    Saved(body, "hedSkin", "hedRadiance", "hedBurstUntil", "hedBurstReadyAt", "hedExhaustedUntil", "hedSummonedBlade");
    var puppetState = types["HostileEntropyDump.Awakening.PuppeteerState"];
    Saved(puppetState, "hedPuppetControls", "hedPuppetLinks");
    Saved(types["HostileEntropyDump.Awakening.PuppetControl"], "owner", "target", "faction", "host", "kind", "guest", "slaveFaction");
    Saved(types["HostileEntropyDump.Awakening.PuppetLink"], "owner", "primary", "receiver");
    Saved(types["HostileEntropyDump.Awakening.Hediff_Puppeteer"], "hedPuppeteerReadyAt");
    var damagePrefix = types["HostileEntropyDump.Awakening.PuppetDamagePatch"].Methods.Single(m => m.Name == "Prefix");
    Check("damage transfer runs at Harmony first priority", damagePrefix.CustomAttributes.Any(a => a.AttributeType.Name == "HarmonyPriority" && (int)a.ConstructorArguments[0].Value == 800));
    Check("native allocator excludes puppeteer and puppets", allocator.Methods.Single(m => m.Name == "IsTrueFreeColonist").Body.Instructions
        .Count(i => i.Operand is MethodReference r && (r.Name == "HasPuppeteerPath" || r.Name == "IsControlled")) == 2);
    var ultra = types["HostileEntropyDump.CompAbilityEffect_BalancedUltraHeal"];
    Check("old preheat override removed from shipped DLL", ultra.Methods.All(m => m.IsConstructor));
    Check("awakening assembly version", body.Module.Assembly.Name.Version == new Version(1, 7, 9, 0));
}
finally { foreach (var module in modules) module.Dispose(); }
Console.WriteLine("TOTAL: " + count + " real-reference/XML/serialization metadata checks passed");
