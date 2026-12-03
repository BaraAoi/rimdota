#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
python3 -m unittest discover -s Tests -v
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
mkdir "$work/targeting" "$work/collars" "$work/ultra" "$work/awakening"
mcs -target:library -out:"$work/targeting/Assembly-CSharp.dll" Tests/Fixtures/EntropyDumpGameApi.cs
cp Assemblies/HostileEntropyDump.dll "$work/targeting/"
mcs -r:"$work/targeting/Assembly-CSharp.dll" -r:"$work/targeting/HostileEntropyDump.dll" -out:"$work/targeting/Checks.exe" Tests/EntropyDumpTargetingTests.cs
mono "$work/targeting/Checks.exe"
mcs -target:library -out:"$work/collars/UnityEngine.CoreModule.dll" Tests/Fixtures/CollarUnityApi.cs
mcs -target:library -r:"$work/collars/UnityEngine.CoreModule.dll" -out:"$work/collars/Assembly-CSharp.dll" Tests/Fixtures/CollarGameApi.cs
cp Assemblies/HostileEntropyDump.Collars.dll "$work/collars/"
mcs -r:"$work/collars/UnityEngine.CoreModule.dll" -r:"$work/collars/Assembly-CSharp.dll" -r:"$work/collars/HostileEntropyDump.Collars.dll" -out:"$work/collars/Checks.exe" Tests/ShockCollarTests.cs
mono "$work/collars/Checks.exe"
mcs -target:library -out:"$work/ultra/Assembly-CSharp.dll" Tests/Fixtures/UltraBalanceGameApi.cs
mcs -target:library -r:"$work/ultra/Assembly-CSharp.dll" -out:"$work/ultra/HostileEntropyDump.dll" Tests/Fixtures/UltraBalanceBaseApi.cs
cp Assemblies/HostileEntropyDump.UltraBalance.dll "$work/ultra/"
mcs -r:"$work/ultra/Assembly-CSharp.dll" -r:"$work/ultra/HostileEntropyDump.dll" -r:"$work/ultra/HostileEntropyDump.UltraBalance.dll" -out:"$work/ultra/Checks.exe" Tests/UltraBalanceTests.cs
mono "$work/ultra/Checks.exe"
cp Assemblies/HostileEntropyDump.Awakening.dll "$work/awakening/"
mcs -r:"$work/awakening/HostileEntropyDump.Awakening.dll" -out:"$work/awakening/Checks.exe" Tests/AwakeningRulesTests.cs
mono "$work/awakening/Checks.exe"
