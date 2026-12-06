"""Puppeteer data/wiring regressions; not real game execution."""
from pathlib import Path
import struct
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]


class PuppeteerDefsTests(unittest.TestCase):
    def test_class_and_suppression_parameters(self):
        defs = {d.findtext('defName'): d for d in ET.parse(ROOT/'Defs/HediffDefs/Hediffs_Puppeteer.xml').getroot()}
        self.assertEqual('HostileEntropyDump.Awakening.Hediff_Puppeteer', defs['HED_PuppeteerPath'].findtext('hediffClass'))
        suppression = defs['HED_PsychicSuppression']
        self.assertEqual('600', suppression.findtext('comps/li/disappearsAfterTicks'))
        for name in ('MoveSpeed','WorkSpeedGlobal'):
            self.assertEqual('0.5', suppression.findtext('stages/li/statFactors/'+name))
        for name in ('MeleeCooldownFactor','RangedCooldownFactor','AimingDelayFactor'):
            self.assertEqual('2', suppression.findtext('stages/li/statFactors/'+name))
        self.assertEqual('-0.2', defs['HED_LinkBurden'].findtext('stages/li/capMods/li/offset'))
        # Permanent links/controls have no disappearing timers or finite duration.
        for name in ('HED_LinkProtected','HED_LinkReceiver','HED_LinkBurden','HED_MindControlled'):
            self.assertIsNone(defs[name].find('comps'))
            self.assertEqual('false', defs[name].findtext('everCurableByItem'))

    def test_tree_job_and_ownership_commit(self):
        jobs = {d.findtext('defName'): d for d in ET.parse(ROOT/'Defs/JobDefs/Jobs_Awakening.xml').getroot()}
        self.assertEqual('HostileEntropyDump.Awakening.JobDriver_AwakenPuppeteer', jobs['HED_AwakenPuppeteer'].findtext('driverClass'))
        tree = (ROOT/'Source/Awakening/AnimaHealer.cs').read_text()
        self.assertIn('PuppeteerPath.Reject(selPawn)', tree)
        self.assertIn('HED_AwakenPuppeteer', tree)
        source = (ROOT/'Source/Awakening/Puppeteer.cs').read_text()
        choice = source[source.index('public static bool Awaken'):source.index('public sealed class JobDriver')]
        self.assertLess(choice.index('AddMarker(p, "HED_PuppeteerPath")'), choice.index('EnsurePsylink(p, 1)'))
        self.assertIn('HealerAnimaSource.CanUse(tree)', choice)
        self.assertIn('WorkTagIsDisabled(WorkTags.Violent)', source)
        self.assertIn('PuppeteerKnowledge.Amount(from, to) + 0.001f < amount', source)
        self.assertIn('Current.Validate()', source)

    def test_custom_icons_are_rgba(self):
        source = (ROOT/'Source/Awakening/Puppeteer.cs').read_text()
        for name in ('PuppetLink','PuppetSuppress','PuppetControl','PuppetKnowledge'):
            png = (ROOT/'Textures/UI/Abilities'/(name+'.png')).read_bytes()
            self.assertEqual(b'\x89PNG\r\n\x1a\n', png[:8])
            self.assertEqual((128,128), struct.unpack('>II',png[16:24]))
            self.assertEqual(6,png[25])
            self.assertIn('"'+name+'"',source)

    def test_damage_priority_and_persistence_wiring(self):
        source = (ROOT/'Source/Awakening/PuppeteerState.cs').read_text()
        self.assertIn('[HarmonyPriority(Priority.First)]',source)
        self.assertIn('damage.SetHitPart(null)',source)
        self.assertIn('finally { redirecting = false; }',source)
        self.assertIn('LookMode.Deep',source)
        for name in ('hedPuppetControls','hedPuppetLinks','slaveFaction','faction','host','kind','guest'):
            self.assertIn('"'+name+'"',source)
        validate = source[source.index('public void Validate'):source.index('public string CanControl')]
        # No timer, owner focus or distance may end a permanent link.
        link_cleanup = validate[validate.index('foreach (PuppetLink'):]
        self.assertIn('!Alive(l.primary) || !Alive(l.receiver)',link_cleanup)
        self.assertNotIn('Conscious',link_cleanup)
        self.assertNotIn('owner',link_cleanup)

    def test_control_blocks_pain_without_changing_race_or_health(self):
        defs = {d.findtext('defName'): d for d in ET.parse(ROOT/'Defs/HediffDefs/Hediffs_Puppeteer.xml').getroot()}
        controlled = defs['HED_MindControlled']
        self.assertEqual('0',controlled.findtext('stages/li/painFactor'))
        self.assertIsNone(controlled.find('stages/li/makeImmuneTo'))
        source = (ROOT/'Source/Awakening/PuppeteerCondition.cs').read_text()
        self.assertIn('HealerPathUtility.IsControlled(p)',source)
        self.assertNotIn('CurLevel =',source)  # no real need refill
        self.assertNotIn('ChangeKind',source)

    def test_heat_limiter_and_meaningful_knowledge_menu(self):
        source = (ROOT/'Source/Awakening/Puppeteer.cs').read_text()
        self.assertIn('PuppeteerRules.CanPayHeat(pawn.psychicEntropy.limitEntropyAmount',source)
        self.assertIn('TryAddEntropy(heat, null, false, !pawn.psychicEntropy.limitEntropyAmount)',source)
        self.assertIn('KnowledgeSmallBatch',source)
        self.assertIn('KnowledgeLargeBatch',source)
        self.assertIn('Dialog_MessageBox.CreateConfirmation',source)
        self.assertIn('KnowledgePreview',source)
        self.assertIn('Messages.Message("Знания переданы:',source)
