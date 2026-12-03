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
