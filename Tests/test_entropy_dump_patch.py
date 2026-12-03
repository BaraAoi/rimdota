"""Focused regression tests; not a RimWorld integration test."""
from copy import deepcopy
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
PATCH = ROOT / "Patches/Patch_HostileEntropyDump.xml"
VANILLA = """<Defs>
<AbilityDef><defName>EntropyDump</defName><label>neural heat dump</label>
<level>2</level><iconPath>UI/Abilities/EntropyDump</iconPath>
<statBases><Ability_EntropyGain>0</Ability_EntropyGain><Ability_Duration>1000</Ability_Duration></statBases>
<verbProperties><warmupTime>1</warmupTime><range>24.9</range><targetParams>
<onlyTargetColonists>True</onlyTargetColonists><neverTargetIncapacitated>True</neverTargetIncapacitated>
</targetParams></verbProperties><comps>
<li Class="CompProperties_AbilityGiveHediff"><compClass>CompAbilityEffect_GiveHediff</compClass><hediffDef>PsychicComa</hediffDef></li>
<li Class="CompProperties_AbilityTransferEntropy"><psychic>True</psychic><targetReceivesEntropy>False</targetReceivesEntropy><goodwillImpact>-15</goodwillImpact></li>
</comps></AbilityDef><HediffDef><defName>PsychicAmplifier</defName></HediffDef>
</Defs>"""


def apply(root, operation):
    """Emulate only the four patch operations used by this patch."""
    xpath = operation.findtext("xpath")
    assert xpath.startswith("/Defs/")
    matches = root.findall("./" + xpath.removeprefix("/Defs/"))
    kind = operation.get("Class")
    if kind == "PatchOperationConditional":
        branch = operation.find("match" if matches else "nomatch")
        if branch is not None:
            apply(root, branch)
        return
    assert matches, f"Patch has no matching node: {xpath}"
    for node in matches:
        if kind == "PatchOperationAdd":
            node.extend(deepcopy(list(operation.find("value"))))
        elif kind in ("PatchOperationReplace", "PatchOperationRemove"):
            parent = next(p for p in root.iter() if node in list(p))
            index = list(parent).index(node)
            parent.remove(node)
            if kind == "PatchOperationReplace":
                for new in reversed(list(operation.find("value"))):
                    parent.insert(index, deepcopy(new))
        else:
            raise AssertionError(f"Unexpected operation: {kind}")


def patched(root):
    for operation in ET.parse(PATCH).getroot():
        apply(root, operation)
    return root


class EntropyDumpPatchTests(unittest.TestCase):
    def test_all_mod_xml_parses(self):
        for folder in ("About", "Defs", "Patches"):
            for path in (ROOT / folder).rglob("*.xml"):
                with self.subTest(path=path):
                    ET.parse(path)

    def test_vanilla_mechanics_unchanged(self):
        root = ET.fromstring(VANILLA)
        ability = root.find("AbilityDef")
        paths = ("label", "level", "iconPath", "statBases",
                 "verbProperties/warmupTime", "verbProperties/range",
                 "comps/li[@Class='CompProperties_AbilityGiveHediff']")
        snapshots = {p: ET.tostring(ability.find(p)) for p in paths}
        patched(root)
        for path, original in snapshots.items():
            self.assertEqual(original, ET.tostring(ability.find(path)), path)
        self.assertEqual("True", ability.findtext("verbProperties/targetParams/neverTargetIncapacitated"))
        for tag in ("casterMustBeCapableOfViolence", "displayGizmoWhileUndrafted", "disableGizmoWhileUndrafted"):
            self.assertIsNone(ability.find(tag))
        transfer = ability.find("comps/li[@Class='CompProperties_AbilityTransferEntropy']")
        for tag, value in (("psychic", "True"), ("targetReceivesEntropy", "False"), ("goodwillImpact", "-15")):
            self.assertEqual(value, transfer.findtext(tag))

    def test_targeting_add_replace_and_repeat(self):
        for preexisting in (False, True):
            with self.subTest(preexisting=preexisting):
                root = ET.fromstring(VANILLA)
                ability = root.find("AbilityDef")
                targets = ability.find("verbProperties/targetParams")
                transfer = ability.find("comps/li[@Class='CompProperties_AbilityTransferEntropy']")
                expected = dict(canTargetAnimals="True", canTargetHumans="True", canTargetEntities="True",
                                canTargetSubhumans="True", canTargetMechs="False", neverTargetHostileFaction="False")
                if preexisting:
                    for tag, value in expected.items():
                        ET.SubElement(targets, tag).text = "False" if value == "True" else "True"
                    for tag, value in dict(compClass="OldClass", applicableToMechs="True", canTargetBosses="True").items():
                        ET.SubElement(transfer, tag).text = value
                    ET.SubElement(root.find("HediffDef"), "comps")
                patched(root)
                self.assertIsNone(targets.find("onlyTargetColonists"))
                for tag, value in expected.items():
                    self.assertEqual([value], [n.text for n in targets.findall(tag)])
                for tag, value in dict(compClass="HostileEntropyDump.CompAbilityEffect_HostileTransferEntropy",
                                       applicableToMechs="False", canTargetBosses="False").items():
                    self.assertEqual([value], [n.text for n in transfer.findall(tag)])
                first = ET.tostring(root)
                patched(root)
                self.assertEqual(first, ET.tostring(root))
                self.assertEqual(1, len(root.findall("HediffDef/comps/li")))


if __name__ == "__main__":
    unittest.main()
