"""Optional XML patch checks on small synthetic defs, not game integration.
External race identity confirmed in RimWorldKorea/RMK translation for workshop
3415778517: ThingDef/21597.xml (ATP_Race_AnimaTree), ModList.tsv (packageId).
No third-party assets or executable code are included.
"""
from copy import deepcopy
from pathlib import Path
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]
COMP = 'HostileEntropyDump.Awakening.CompProperties_HealerAnima'


def apply(root, op):
    kind = op.get('Class')
    if kind == 'PatchOperationSequence':
        for child in op.find('operations'):
            apply(root, child)
        return
    matches = root.findall('./' + op.findtext('xpath').removeprefix('Defs/'))
    if kind == 'PatchOperationConditional':
        branch = op.find('match' if matches else 'nomatch')
        if branch is not None:
            apply(root, branch)
    elif kind == 'PatchOperationAdd':
        assert matches, 'Patch attempted to add to a missing node'
        for node in matches:
            node.extend(deepcopy(list(op.find('value'))))
    else:
        raise AssertionError(kind)


def patch(root):
    for op in ET.parse(ROOT / 'Patches/AnimaTreePetHealer.xml').getroot():
        apply(root, op)


class AnimaPetCompatTests(unittest.TestCase):
    def test_missing_pet_mod_is_a_noop(self):
        root = ET.fromstring('<Defs><ThingDef><defName>Plant_TreeAnima</defName><comps><li Class="ExistingTreeComp" /></comps></ThingDef></Defs>')
        before = ET.tostring(root)
        patch(root)
        self.assertEqual(before, ET.tostring(root))

    def test_pet_preserves_all_existing_comps_and_is_idempotent(self):
        for preexisting_comps in (False, True):
            with self.subTest(preexisting_comps=preexisting_comps):
                root = ET.fromstring('<Defs><ThingDef><defName>ATP_Race_AnimaTree</defName><race><animal>true</animal></race></ThingDef><ThingDef><defName>Muffalo</defName></ThingDef></Defs>')
                pet = root.find('ThingDef')
                race = ET.tostring(pet.find('race'))
                other = ET.tostring(root.findall('ThingDef')[1])
                if preexisting_comps:
                    comps = ET.SubElement(pet, 'comps')
                    ET.SubElement(comps, 'li', {'Class': 'ExistingPetComp'})
                patch(root)
                patch(root)
                self.assertEqual(1, len(pet.findall('comps')))
                self.assertEqual(1, len(pet.findall(f'comps/li[@Class="{COMP}"]')))
                if preexisting_comps:
                    self.assertEqual(1, len(pet.findall('comps/li[@Class="ExistingPetComp"]')))
                self.assertEqual(race, ET.tostring(pet.find('race')))
                self.assertEqual(other, ET.tostring(root.findall('ThingDef')[1]))

    def test_load_after_but_no_hard_dependency(self):
        about = ET.parse(ROOT / 'About/About.xml').getroot()
        self.assertIn('pisutatio.animatreepet', [n.text.lower() for n in about.findall('loadAfter/li')])
        self.assertNotIn('pisutatio.animatreepet', [n.text.lower() for n in about.findall('modDependencies/li/packageId')])
        project = (ROOT / 'Source/Awakening/HostileEntropyDump.Awakening.csproj').read_text()
        self.assertNotIn('AnimaTreePet', project)

    def test_same_validator_covers_menu_job_and_final_grant(self):
        source = (ROOT / 'Source/Awakening/AnimaHealer.cs').read_text()
        self.assertGreaterEqual(source.count('HealerAnimaSource.CanUse('), 3)
        self.assertIn('Toils_General.WaitWith(TargetIndex.A, 180, useProgressBar: true', source)
        self.assertIn('PathEndMode.Touch', source)
        state = (ROOT / 'Source/Awakening/OriginState.cs').read_text()
        grant = state[state.index('public bool AwakenHealer'):]
        self.assertLess(grant.index('HealerAnimaSource.CanUse(tree)'), grant.index('BeginHealerChoice(p)'))
