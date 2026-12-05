"""Run shipped .NET 10 modules against isolated test doubles, never game code.
Temporary projects/assemblies are not put in the mod or its installable ZIP.
"""
from pathlib import Path
import subprocess
import tempfile
from xml.sax.saxutils import escape

ROOT = Path(__file__).resolve().parents[1]


def run(*args):
    result = subprocess.run(args, cwd=ROOT, text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
    print(result.stdout, end="", flush=True)
    if result.returncode != 0:
        raise SystemExit(result.returncode)


run("python3", "-m", "unittest", "discover", "-s", "Tests", "-v")
with tempfile.TemporaryDirectory(prefix="rimdota-tests-") as temp:
    work = Path(temp)

    def build(folder, name, source, refs=(), exe=False):
        directory = work / folder / name
        directory.mkdir(parents=True)
        items = '<Compile Include="' + escape(str(ROOT / source)) + '" />'
        for ref in refs:
            items += '<Reference Include="' + escape(ref.stem) + '"><HintPath>' + escape(str(ref)) + '</HintPath></Reference>'
        project = directory / "Checks.csproj"
        project.write_text('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>'
                           '<TargetFramework>net10.0</TargetFramework><GenerateAssemblyInfo>false</GenerateAssemblyInfo>'
                           '<EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
                           '<OutputType>' + ("Exe" if exe else "Library") + '</OutputType>'
                           '<AssemblyName>' + name + '</AssemblyName>'
                           '</PropertyGroup><ItemGroup>' + items + '</ItemGroup></Project>')
        run("dotnet", "build", str(project), "-c", "Release", "--nologo", "-v:q")
        return directory / "bin/Release/net10.0" / (name + ".dll")

    modules = ROOT / "Assemblies"
    game = build("targeting", "Assembly-CSharp", "Tests/Fixtures/EntropyDumpGameApi.cs")
    test = build("targeting", "TargetingChecks", "Tests/EntropyDumpTargetingTests.cs", [game, modules / "HostileEntropyDump.dll"], True)
    run("dotnet", str(test))
    unity = build("collars", "UnityStubs", "Tests/Fixtures/CollarUnityApi.cs")
    game = build("collars", "Assembly-CSharp", "Tests/Fixtures/CollarGameApi.cs", [unity])
    test = build("collars", "CollarChecks", "Tests/ShockCollarTests.cs", [unity, game, modules / "HostileEntropyDump.Collars.dll"], True)
    run("dotnet", str(test))
    game = build("ultra", "Assembly-CSharp", "Tests/Fixtures/UltraBalanceGameApi.cs")
    base = build("ultra", "HostileEntropyDump", "Tests/Fixtures/UltraBalanceBaseApi.cs", [game])
    test = build("ultra", "UltraChecks", "Tests/UltraBalanceTests.cs", [game, base, modules / "HostileEntropyDump.UltraBalance.dll"], True)
    run("dotnet", str(test))
    test = build("awakening", "AwakeningChecks", "Tests/AwakeningRulesTests.cs", [modules / "HostileEntropyDump.Awakening.dll"], True)
    run("dotnet", str(test))

    game = build("classes", "Assembly-CSharp", "Tests/Fixtures/ChampionGameApi.cs")
    test = build("classes", "ChampionChecks", "Tests/ChampionAllocationTests.cs", [game, modules / "HostileEntropyDump.dll"], True)
    run("dotnet", str(test))

run("dotnet", "run", "--project", str(ROOT / "Tests/ResurrectionStateChecks"), "-c", "Release")
run("dotnet", "run", "--project", str(ROOT / "Tests/PuppeteerChecks"), "-c", "Release")
