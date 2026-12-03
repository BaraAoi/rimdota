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
