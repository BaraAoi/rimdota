"""Static checks for the optional Ideology apparel definition."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]


class ShockCollarDefTests(unittest.TestCase):
    def setUp(self):
        self.definition = ET.parse(ROOT / "Defs/ThingDefs/Apparel_ShockCollar.xml").getroot().find("ThingDef")

    def test_optional_dlc_and_normal_apparel(self):
        d = self.definition
        self.assertEqual("Ludeon.RimWorld.Ideology", d.get("MayRequire"))
        self.assertEqual("ArmorMachineableBase", d.get("ParentName"))
        self.assertEqual("HED_Apparel_ShockCollar", d.findtext("defName"))
        self.assertEqual("true", d.findtext("apparel/slaveApparel"))
        self.assertEqual("Neck", d.findtext("apparel/bodyPartGroups/li"))
        self.assertEqual("Overhead", d.findtext("apparel/layers/li"))
        self.assertEqual("0.15", d.findtext("equippedStatOffsets/SlaveSuppressionOffset"))

    def test_recipe_and_effect_parameters(self):
        d = self.definition
        self.assertEqual("30", d.findtext("costList/Steel"))
        self.assertEqual("2", d.findtext("costList/ComponentIndustrial"))
        self.assertEqual("Machining", d.findtext("recipeMaker/researchPrerequisite"))
        self.assertEqual("4", d.findtext("recipeMaker/skillRequirements/Crafting"))
        comp = d.find("comps/li")
        self.assertEqual("HostileEntropyDump.CompProperties_ShockCollar", comp.get("Class"))
        self.assertEqual("2500", comp.findtext("comaTicks"))
        self.assertEqual("1800", comp.findtext("cooldownTicks"))
        source = (ROOT / "Source/ShockCollars/CompShockCollar.cs").read_text()
        self.assertIn("public int comaTicks = 2500;", source)
        self.assertIn("public int cooldownTicks = 1800;", source)
        self.assertNotIn("GainAbility", source)
        self.assertNotIn("TakeDamage", source)
        self.assertNotIn("StunFor", source)
        self.assertIn('GetNamedSilentFail("PsychicComa")', source)

    def test_no_collision_with_vanilla_def_or_other_mod_defs(self):
        names = [n.text for f in (ROOT / "Defs").rglob("*.xml") for n in ET.parse(f).getroot().iter("defName")]
        self.assertEqual(1, names.count("HED_Apparel_ShockCollar"))
        self.assertNotIn("Apparel_Collar", names)
        self.assertTrue((ROOT / "Textures/UI/Abilities/ChainLightning.png").is_file())
        self.assertTrue((ROOT / "Assemblies/HostileEntropyDump.Collars.dll").is_file())


if __name__ == "__main__":
    unittest.main()
