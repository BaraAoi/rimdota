"""Definition/packaging checks, not an in-game simulation."""
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]


class AwakeningDefsTests(unittest.TestCase):
    def test_body_and_exhaustion(self):
        defs = {d.findtext("defName"): d for d in ET.parse(ROOT / "Defs/HediffDefs/Hediffs_Berserker.xml").getroot()}
        body = defs["HED_BerserkerBody"]
        self.assertEqual("HostileEntropyDump.Awakening.Hediff_BerserkerBody", body.findtext("hediffClass"))
        self.assertEqual("false", body.findtext("isBad"))
        for name, ticks in (("HED_ResurrectionExhaustion", 180000), ("HED_BurstExhaustion", 30000)):
            d = defs[name]
            self.assertEqual("false", d.findtext("everCurableByItem"))
            self.assertEqual("1", d.findtext("initialSeverity"))
            self.assertEqual(str(ticks), d.findtext("comps/li/disappearsAfterTicks"))
        fatigue = defs["HED_BurstExhaustion"]
        self.assertEqual(["0.8", "0.8"], [n.text for n in fatigue.findall("stages/li/capMods/li/postFactor")])

    def test_anima_interaction_is_added_without_grass_edits(self):
        patch = ET.parse(ROOT / "Patches/AnimaHealer.xml").getroot()
        self.assertEqual('Defs/ThingDef[defName="Plant_TreeAnima"]/comps', patch.findtext("Operation/match/xpath"))
        self.assertEqual("HostileEntropyDump.Awakening.CompProperties_HealerAnima", patch.find("Operation/match/value/li").get("Class"))
        job = ET.parse(ROOT / "Defs/JobDefs/Jobs_Awakening.xml").getroot().find("JobDef")
        self.assertEqual("HostileEntropyDump.Awakening.JobDriver_AwakenHealer", job.findtext("driverClass"))
        source = (ROOT / "Source/Awakening/AnimaHealer.cs").read_text()
        self.assertIn("PathEndMode.Touch", source)
        self.assertIn("TryMakePreToilReservations", source)
        self.assertNotIn("animaGrass", source)
        self.assertNotIn("RemoveGrass", source)

    def test_blade_not_a_permanent_free_item(self):
        d = ET.parse(ROOT / "Defs/ThingDefs_Weapons/Weapon_Radiance.xml").getroot().find("ThingDef")
        self.assertEqual("HED_RadianceBlade", d.findtext("defName"))
        self.assertEqual("true", d.findtext("destroyOnDrop"))
        self.assertEqual("None", d.findtext("tradeability"))
        self.assertEqual("28", d.findtext("tools/li/power"))
        self.assertEqual("0.50", d.findtext("tools/li/armorPenetration"))
        self.assertEqual("1.8", d.findtext("tools/li/cooldownTime"))
        self.assertEqual("Normal", d.findtext("tickerType"))

    def test_required_dependency_and_dll(self):
        about = ET.parse(ROOT / "About/About.xml").getroot()
        self.assertEqual("1.7.3", about.findtext("modVersion"))
        self.assertEqual(["1.7"], [n.text for n in about.findall("supportedVersions/li")])
        self.assertIn("brrainz.harmony", [n.text for n in about.findall("modDependencies/li/packageId")])
        self.assertIn("brrainz.harmony", [n.text for n in about.findall("loadAfter/li")])
        self.assertTrue((ROOT / "Assemblies/HostileEntropyDump.Awakening.dll").is_file())

    def test_unique_def_names_and_well_formed_xml(self):
        names = []
        for f in ROOT.rglob("*.xml"):
            if "Source" in f.parts:
                continue
            tree = ET.parse(f)
            if f.is_relative_to(ROOT / "Defs"):
                names.extend(n.text for n in tree.getroot().iter("defName"))
        self.assertEqual(len(names), len(set(names)))


if __name__ == "__main__":
    unittest.main()
