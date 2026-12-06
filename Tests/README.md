# Regression checks — v1.7.4

## Running

From the repository root, with Python 3 and .NET SDK 10:

```sh
bash Tests/run-regressions.sh
dotnet build Source/Awakening/HostileEntropyDump.Awakening.csproj -c Release
dotnet build Source/UltraHealBalance/HostileEntropyDump.UltraBalance.csproj -c Release
game=$(find ~/.nuget/packages/krafs.rimworld.ref -name Assembly-CSharp.dll | head -1)
dotnet run --project Tests/MetadataChecks -c Release -- "$game" "$PWD"
```

Build before running regressions if you changed the sources. The GitHub Actions
workflow does exactly that, compiles against **real RimWorld 1.7.5028-unstable reference API**,
tests the new modules before publishing them, and saves its output in
`Tests/LastBuild.txt`. `Lib.Harmony 2.4.2` is a build dependency; the installable
mod depends on the user's Harmony mod, not a bundled second Harmony copy.
All four modules are rebuilt for .NET 10. The previous main/collar binary hashes
are no longer meaningful: executable/definition regressions protect behavior.

## What is checked

- Python: XML patches, add/replace/idempotence of EntropyDump, collars and optional
  Ideology requirement, 150 generated ultra heat / 50% focus / 5-day cooldown,
  unchanged other healing mechanics, module presence, new definitions,
  unique names, temporary blade, anima interaction and Harmony dependency. Also
  checks level guards before gizmo construction and the dedicated RGBA Radiance
  icon. These are source/asset checks, not a rendering test.
- `EntropyDumpTargetingTests.cs`: 24 checks against the shipped original DLL with
  minimal game doubles. Inputs such as `IsColonist`/`IsShambler` are supplied by
  the fixture, not computed by real faction/mutant systems.
- `ShockCollarTests.cs`: 46 checks against the shipped collar DLL with separate
  game/Unity doubles: button availability, fixed 2500-tick psychic coma, existing
  coma protection, 1800-tick cooldown, stale-button guards and Scribe calls.
- `UltraBalanceTests.cs`: the shipped compatibility subclass delegates all
  caster/target restrictions and Apply to the old implementation, including at
  zero heat. It no longer has a preheat override. The fixture does not charge
  vanilla ability cost or simulate full healing.
- `AwakeningRulesTests.cs`: runs pure formulas **from the shipped awakening DLL**:
  first/repeat 1-day delay, cooldown boundaries counted from return, unique
  holder, inverse-sensitivity absorption and overflow, burst reduction/focus
  boundary, Radiance formulas and timing constants.
- `ChampionAllocationTests.cs`: drives the **shipped native allocator without
  Harmony or the Awakening DLL**, using isolated faction/skills/ability/Scribe
  doubles. Covers the first/only psycaster, repeated sync, manual designation,
  level5/6 tiers, distinct roles even with a sole healer, existing dual-class
  repair, preservation of legacy healer-only holders, slavery, Berserker
  exclusion, and the saved migration revision. Also covers the reported 0/0
  tree healer through reentrant psylink creation/level-up, a recorded healer
  with accidental warrior spells, keeping ordinary psycasts/psylink, and
  recovery at the tree after the old repair. It does not simulate a real
  RimWorld save file or an actual anima-tree job.
- `ResurrectionStateChecks`: source-links the production `OriginState.cs` and
  `Rules.cs` with separate game/Scribe/vanilla resurrection doubles. Crucially,
  the dead pawn is **Destroyed=true while its corpse remains valid**. Exercises
  schedule → autosave → reload → tick at 60000, multiple autosaves, destroyed
  corpses, missing reference repair, legacy archived-letter recovery, late/rot
  handling by the mod (not real vanilla rot), cooldown protection, false/throwing
  resurrection calls and persisted hourly retry. Also checks repeated returns
  after cooldown and saved last-melee ownership. This is a test of production
  component logic, **not** execution of the actual RimWorld serializer or
  resurrection implementation. Run alone with
  `dotnet run --project Tests/ResurrectionStateChecks -c Release`.
- `MetadataChecks`: uses Mono.Cecil to inspect **real game reference metadata**,
  verifying runtime Harmony targets/signatures/field names, XML classes in
  shipped DLLs, and serialization keys in the compiled ExposeData methods.
  It does not apply Harmony patches or run the game's Scribe loader.

These are not an in-game test. Never package fixtures, test executables, game
reference DLLs, .NET framework DLLs or Mono.Cecil in `Assemblies` or the mod ZIP.
This build targets 1.7 only; 1.5/1.6 are not advertised or supported.
NuGet has no stable 1.7 reference package yet: compiling against 1.7.5028-unstable
does NOT establish a successful in-game test on the released game.

## In-game smoke checklist (not yet executed here)

Use a **backup save** in released RimWorld 1.7 with Royalty and current Harmony enabled
before this mod. Add Ideology only for collar checks.

1. **Load/migration:** no XML/Harmony errors in Player.log. An existing healer-only
   holder stays assigned. A recorded tree healer keeps HEALING and loses warrior,
   including with positive combat skills. An unrecorded 0/0 dual-class pawn also
   keeps healing. Only an unmarked, unrecorded dual-class pawn with positive
   combat skills defaults to warrior. A new medic never gets healer by waiting.
   Test repeated sync/save/reload and level-ups of the sole tree healer at 0/0.
   Check that the same 0/0 pawn can retake the healer path if the previous repair
   already removed their healing. An unmarked 0/0 pawn must not get warrior.
2. **Anima healer:** select a free medically capable non-warrior, right-click an
   anima tree with **zero grass**, take the path. The pawn must walk to it and
   finish the short interaction; acquire psylink >=2 and basic heal. Check tiers
   5/6, a second pawn's rejection, canceling/path failure, and save/reload. Slaves
   and prisoners cannot take the path.
3. **Ultra:** at zero heat, >=150 free capacity, 50% focus and psylink 6 it should
   cast; gain 150 heat and start the 300000-tick cooldown. A default 100-capacity
   pawn cannot cast. Heat **already accumulated** is never a prerequisite.
4. **First death:** use a free non-class melee fighter, kill with a hostile hit
   (also check downed weapon drop and bleeding from recent enemy damage). Check
   the letter, save/reload halfway through the **60000-tick wait**, and return
   only at the deadline with psylink >=1, body, no ordinary psycasts, 180000-tick
   exhaustion and 900000-tick resurrection cooldown counted from return.
5. **Death edge cases:** friendly fire, surgery, disease and last ranged weapon
   should not awaken; destroy the pending corpse and confirm no return. Preserve
   it in a grave and check return. Existing/pending holder blocks another. Death
   before the 15-day deadline must **never** revive when the deadline later passes;
   a new qualifying death after cooldown waits a full day again.
   For the v1.7.2 regression, confirm `Pawn.Destroyed=true` does NOT cancel a
   surviving corpse ticket on autosave. Load a pre-fix save with an archived
   awakening letter and an overdue rotten corpse: confirm recovery uses the
   original deadline, and applies exhaustion/cooldown from the actual return.
   Missing/cut-off letters must not resurrect arbitrary bodies. Check a grave,
   corpse carried by a pawn and a caravan body. If another mod rejects the
   vanilla resurrection call, check the delay letter/log and one-hour retry.
6. **Skin:** compare sensitivities 100% and 200%, with/without burst. Check focus
   loss 5% per 2500 ticks and **no passive cooling**. Near max heat, only the
   available portion is absorbed, the remainder wounds, and skin switches off.
   Check a full cap and psychically deaf pawn. Repeat across save/reload.
7. **Radiance:** at level4 enable while unarmed: summoned 28/50%/1.8s. Disable and
   confirm no permanent blade. Equip a real melee weapon: test 28+half damage,
   50%+half AP, 1.8s; disable and confirm the **same original item** is retained.
   Check wear, focus loss10%/2500 ticks, no generated heat, ranged rejection,
   equipment switch/drop/death, save/reload with summon or real weapon.
8. **Aura:** enemy within4 behind wall takes4 burn damage every120 ticks (subject
   to normal damage processing); friendly/slave/neutral and farther pawns do not.
9. **Burst:** at level6 and **exactly30% focus**, activation should still last
   7500 ticks without further focus; skin/Radiance turn off at zero. Check +50%
   move/attack speed, +30% melee damage, ×0.05 pain, −30% skin heat, 180000-tick
   cooldown and 30000-tick post-burst ×0.8 moving/manipulation. Save/reload through
   active/expired burst and cooldown. No mental state or forced AI control.
10. **Regression:** warrior spell stats/targeting still behave as before, the
    ritual is unchanged, collars still cause psychic coma for one game hour
    (not a stun), and per-collar cooldown survives save/reload/equipment changes.


## Optional Anima Tree Pet integration (1.7.6)

- `test_anima_pet_compat.py` applies the optional XML operation to synthetic
  defs: absent mod is a no-op, an existing comp list is retained, a missing list
  is created and a repeat patch does not duplicate the healer comp. Also checks
  load-after only (no dependency/reference) and menu/job/final-grant validation.
- Source-linked `ResurrectionStateChecks` additionally runs the real
  `HealerAnimaSource` and `OriginState.AwakenHealer` against test doubles: vanilla
  tree/pet, living/dead/despawned/destroyed/wild/foreign/mental pet, other animal,
  distance/map, shared ownership, level 2, healer ability, and no pet promotion.
- External identity evidence (not bundled third-party source):
  `RimWorldKorea/RMK` at tree `674e62ac2a47eac10cb3f10e902bfb702e13fe0a`,
  `Languages/Korean (한국어)/DefInjected/ThingDef/21597.xml` contains
  `ATP_Race_AnimaTree`; `ModList.tsv` lists `Pisutatio.AnimaTreePet` for workshop
  3415778517. We have not executed the actual third-party DLL or RimWorld.
- **Manual test still required:** with a game-compatible Anima Tree Pet build,
  convert the tree, select a medically capable colonist, right-click the tame
  pet, choose the healer path. Verify the pet waits during the interaction,
  grass is not spent, one healer gets level >=2 and healing, and the second
  candidate is rejected. Save/load with an already-existing pet and repeat.
  Check an interrupted job, moving pet, lost ownership/death/mental state;
  ensure no remote grant. Repeat without Anima Tree Pet at a vanilla tree.
  Its original kiss/grass/meditation/harvest should remain unchanged. This
  compatibility does not itself port the external mod to RimWorld 1.7.


## Puppeteer test path (1.7.7)

`PuppeteerChecks` source-links the production saved state, link/control rules and
knowledge accounting against isolated game/Harmony/Scribe doubles. Exercises:
limits 2→8, downing/coma/death/class loss/level loss, faction/kind/prisoner/slave
restoration, third-party faction changes, no nesting, no cycles, directed damage
and hit-part reset, recursion-guard reset on exception, link survival after
release or owner death, endpoint deletion, save-key/reference reconstruction,
exact 40% XP, base levels vs aptitudes, level-0 donor, level loss, max-level
recipient, disabled skills and lossy roundtrip. These are **not** real Scribe
roundtrips, Harmony invocation, guest AI, game skill curves or in-game tests.

Native allocation fixture runs the shipped base DLL without Harmony to exclude
both class owner and controlled pawns. Shipped pure rules are independently
executed. XML checks cover permanent vs timed states, precise suppression
multipliers, burden, tree acquisition and four original RGBA icons. Metadata
checks cover compiled save fields, priority and native exclusion calls.

**Manual game checklist (not performed here):**
1. Separate save; choose an unassigned, no-psylink free pawn and right-click an
   anima tree/pet. Acquire test path; check >=1 psylink, four skills + release,
   no healer/warrior/berserker assignment. Verify a second owner is rejected.
2. Capture enemy/prisoner/slave; command the pawn; save/reload; release and
   verify faction, original kind and guest/slave identity. Sleep must keep
   control; down either participant or kill them to restore. Check caravan,
   changed faction by another mod and psylink reduction. Raid lord/current
   orders and all historical colonist assignments are not restored.
3. Bind a protected pawn to a controlled pawn or prisoner. Verify primary has
   no direct injury, receiver's armor/skin/shields apply, and fire/explosions/
   melee/ranged hit the receiver. Preserve bond after release, distance,
   unconsciousness and caster death. Kill either endpoint; check cleanup and
   no permanent invulnerability. Ensure chains/self-links are rejected.
4. Suppress during combat: movement/work ×0.5, melee/ranged intervals/aiming
   ×2 for 600 ticks; no stun; refresh instead of stack. Confirm heat, focus,
   visibility/range and shared cooldown. Check violence-disabled caster.
5. Transfer 1000 XP both ways: −1000 donor, +400 recipient, +20 caster heat,
   −5% focus; donor can lose levels. Check 0-XP donor, max recipient, genetic
   aptitudes, disabled skill and invalidation while a FloatMenu is open.

## Startup XML regression (1.7.8)

`checkOverrideOnExpire` is not a `JobDef` field in the user's RimWorld 1.7 log.
The field has been removed from both awakening jobs. Python checks prevent it
from returning; the real-reference metadata check now walks the JobDef base
classes and verifies every direct XML child field in our JobDefs. This catches
XML/schema mistakes that a successful C# build cannot detect. Core startup now
prints its assembly version instead of a stale hardcoded 1.5.5 label.

These checks do not reproduce or claim to fix an audio loader's native in-page
error (`0xC0000006` in `AudioClip.Open`). No user logs, crash dumps or system
reports are included in this repository or the installable archive.


## Puppeteer improvements (1.7.9)

Rules tests cover enabled/disabled vanilla heat limiter below/above capacity,
large XP transfers without the old 1000 cap, 40% accounting and level preview.
`PuppeteerChecks` additionally links the production condition hooks: temporary
full/frozen ordinary needs without backing-level refill, unchanged special
chemical needs, mental-state blocking only while controlled and restoration on
marker removal. These invoke hook methods directly, not a live Harmony runtime.
XML checks verify zero pain, UI portion selection/confirmation/feedback and no
race transformation. Real game metadata verifies the limiter and injected owner
fields and the Need/mental-state methods targeted by Harmony. Actual game needs,
AI and interactions with third-party need patches still require manual testing.
