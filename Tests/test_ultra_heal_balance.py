"""Ultra-only balance constants and scope regression checks."""
import hashlib
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]


class UltraHealBalanceTests(unittest.TestCase):
    def test_cost_and_cooldown(self):
        root = ET.parse(ROOT / "Defs/AbilityDefs/Abilities_PsychicHeal.xml").getroot()
        ultra = next(n for n in root if n.findtext("defName") == "Psycast_UltraPsychicHeal")
        self.assertEqual(str(5 * 60000), ultra.findtext("cooldownTicksRange"))
        self.assertEqual("0.50", ultra.findtext("statBases/Ability_PsyfocusCost"))
        # Vanilla charges this generated heat; no preheat requirement remains.
        self.assertEqual("150", ultra.findtext("statBases/Ability_EntropyGain"))
        self.assertEqual("14.9", ultra.findtext("verbProperties/range"))
        self.assertEqual("1.5", ultra.findtext("verbProperties/warmupTime"))
        comp = ultra.find("comps/li[@Class='HostileEntropyDump.CompProperties_AbilityUltraPsychicHeal']")
        self.assertEqual("HostileEntropyDump.CompAbilityEffect_BalancedUltraHeal", comp.findtext("compClass"))
        self.assertEqual("6", comp.findtext("requiredPsylinkLevel"))
        for tag in ("restoreMissingParts", "curePermanentScars", "cureChronicAndDiseases"):
            self.assertEqual("True", comp.findtext(tag))

    def test_other_healer_abilities_unchanged_from_v157(self):
        expected = {
            "Psycast_PsychicHeal": "1ac0089f3c1a95ab1a307bad80d9f2efb94c2fb22c7f8502dee5276c1de61260",
            "Psycast_VitalityPulse": "b03059d0454848e34e7f78a97ddad231a9b84f1ae9463730765ffa638aafcfce",
        }
        root = ET.parse(ROOT / "Defs/AbilityDefs/Abilities_PsychicHeal.xml").getroot()
        for n in root:
            name = n.findtext("defName")
            if name in expected:
                self.assertEqual(expected[name], hashlib.sha256(ET.tostring(n)).hexdigest(), name)

    def test_all_modules_present_for_17(self):
        for name in ("HostileEntropyDump", "HostileEntropyDump.Collars", "HostileEntropyDump.UltraBalance", "HostileEntropyDump.Awakening"):
            self.assertTrue((ROOT / "Assemblies" / (name + ".dll")).is_file())
        # Rebuilding for the new runtime necessarily changes binary hashes.
        # Balance/targeting are protected by definition and executable regressions.


if __name__ == "__main__":
    unittest.main()
