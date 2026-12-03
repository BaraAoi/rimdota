# EntropyDump regression checks

`python3 -m unittest discover -s Tests -v` checks XML patch behavior against a
minimal vanilla-shaped definition, including add/replace branches and repeated
application. No third-party Python packages are needed.

`EntropyDumpTargetingTests.cs` exercises the `Valid` method in the shipped DLL
against minimal game API test doubles (24 cases). It does **not** run RimWorld
or simulate its targeting UI, psychic sensitivity, entropy transfer or coma.
`IsColonist`, `IsShambler` and race properties are supplied as inputs, not computed
by the real game's faction/mutant systems.

Example with Mono installed (run from the repository root):

```sh
mkdir -p /tmp/entropy-tests
mcs -target:library -out:/tmp/entropy-tests/Assembly-CSharp.dll Tests/Fixtures/EntropyDumpGameApi.cs
cp Assemblies/HostileEntropyDump.dll /tmp/entropy-tests/
mcs -r:/tmp/entropy-tests/Assembly-CSharp.dll -r:/tmp/entropy-tests/HostileEntropyDump.dll -out:/tmp/entropy-tests/Checks.exe Tests/EntropyDumpTargetingTests.cs
mono /tmp/entropy-tests/Checks.exe
```

Keep the test doubles out of the mod's `Assemblies` directory and out of the
installation archive. A normal mod build still uses the real reference package
in `Source/HostileEntropyDump/HostileEntropyDump.csproj`.

## Shock collars (v1.5.7)

`ShockCollarTests.cs` checks the shipped `HostileEntropyDump.Collars.dll` against
separate game/Unity test doubles: button availability, vanilla PsychicComa with
a 2500-tick timer (one game hour), protection of existing coma durations,
1800-tick cooldown, stale-button guards, independent collars and serialized
cooldown. The fake Scribe checks the component's serialization calls, not actual
RimWorld save-file loading or the ticking/removal of vanilla hediffs.
Actual rendering, crafting and coma recovery in-game
still need a RimWorld smoke test.

With Mono, compile these separately from the entropy tests (the API doubles are
intentionally different):

```sh
mkdir -p /tmp/collar-tests
mcs -target:library -out:/tmp/collar-tests/UnityEngine.CoreModule.dll Tests/Fixtures/CollarUnityApi.cs
mcs -target:library -r:/tmp/collar-tests/UnityEngine.CoreModule.dll -out:/tmp/collar-tests/Assembly-CSharp.dll Tests/Fixtures/CollarGameApi.cs
cp Assemblies/HostileEntropyDump.Collars.dll /tmp/collar-tests/
mcs -r:/tmp/collar-tests/UnityEngine.CoreModule.dll -r:/tmp/collar-tests/Assembly-CSharp.dll -r:/tmp/collar-tests/HostileEntropyDump.Collars.dll -out:/tmp/collar-tests/Checks.exe Tests/ShockCollarTests.cs
mono /tmp/collar-tests/Checks.exe
```

To build the actual collar module with .NET SDK + the real reference package:

```sh
dotnet build Source/ShockCollars/HostileEntropyDump.Collars.csproj -c Release
```

The collar module is a separate assembly (v1.5.7.0); the existing psycast/ritual
assembly is intentionally unchanged from v1.5.5. Do not put either of the mock
`Assembly-CSharp.dll` or `UnityEngine.CoreModule.dll` files in the mod archive.

## Ultra-heal balance (v1.5.8)

The new `HostileEntropyDump.UltraBalance.dll` contains only a subclass of the
original ultra-heal component. Both original DLLs are retained byte-for-byte.
Build it against the normal game reference package and the shipped base DLL:

```sh
dotnet build Source/UltraHealBalance/HostileEntropyDump.UltraBalance.csproj -c Release
```

`UltraBalanceTests.cs` checks the shipped subclass using the separate test-only
`UltraBalanceGameApi.cs` and `UltraBalanceBaseApi.cs` assemblies. These verify
heat thresholds at 0/60/79/79.99/80/85/100, the UI reason, target and AI checks,
null trackers, delegation to original restrictions, and rechecking after cooling
during warmup. They do not simulate the original full-healing implementation,
real cooldown persistence, psyfocus charging or RimWorld 1.7 compatibility.

Example with Mono (separate directory from the collar tests):

```sh
mkdir -p /tmp/ultra-tests
mcs -target:library -out:/tmp/ultra-tests/Assembly-CSharp.dll Tests/Fixtures/UltraBalanceGameApi.cs
mcs -target:library -r:/tmp/ultra-tests/Assembly-CSharp.dll -out:/tmp/ultra-tests/HostileEntropyDump.dll Tests/Fixtures/UltraBalanceBaseApi.cs
cp Assemblies/HostileEntropyDump.UltraBalance.dll /tmp/ultra-tests/
mcs -r:/tmp/ultra-tests/Assembly-CSharp.dll -r:/tmp/ultra-tests/HostileEntropyDump.dll -r:/tmp/ultra-tests/HostileEntropyDump.UltraBalance.dll -out:/tmp/ultra-tests/Checks.exe Tests/UltraBalanceTests.cs
mono /tmp/ultra-tests/Checks.exe
```

As with all other test doubles, never include the fake game/base assemblies in
the mod installation archive. Python tests pin the unchanged binaries and the
two other healer definitions to their v1.5.7 values.
