"""Presentation-only 1.7.5: identity, asset wiring and unchanged runtime modules."""
import hashlib
from pathlib import Path
import struct
import unittest
import zipfile
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]


class ModPresentationTests(unittest.TestCase):
    def test_new_name_keeps_save_identity_and_dependencies(self):
        about = ET.parse(ROOT / 'About/About.xml').getroot()
        self.assertEqual('Пси-пробуждение: Лекарь, Боец и Берсерк', about.findtext('name'))
        self.assertEqual('baraaoi.hostileentropydump', about.findtext('packageId'))
        self.assertEqual('1.7.5', about.findtext('modVersion'))
        self.assertEqual(['1.7'], [n.text for n in about.findall('supportedVersions/li')])
        deps = {n.text for n in about.findall('modDependencies/li/packageId')}
        self.assertEqual({'brrainz.harmony', 'Ludeon.RimWorld.Royalty'}, deps)
        description = about.findtext('description')
        self.assertTrue(description.startswith('ПСИ-ПРОБУЖДЕНИЕ'))
        self.assertLess(description.index('ЛЕКАРЬ —'), description.index('ДОПОЛНИТЕЛЬНЫЕ ВОЗМОЖНОСТИ'))

    def test_new_cover_and_both_icon_entrypoints(self):
        about = ET.parse(ROOT / 'About/About.xml').getroot()
        def png_size(p):
            data = p.read_bytes()
            self.assertEqual(b'\x89PNG\r\n\x1a\n', data[:8])
            return struct.unpack('>II', data[16:24])
        self.assertEqual((1280, 720), png_size(ROOT / 'About/Preview.png'))
        self.assertEqual((256, 256), png_size(ROOT / 'About/ModIcon.png'))
        texture = ROOT / 'Textures' / (about.findtext('modIconPath') + '.png')
        self.assertEqual((ROOT / 'About/ModIcon.png').read_bytes(), texture.read_bytes())

    def test_readme_leads_with_classes_not_heat_dump(self):
        text = (ROOT / 'README.md').read_text()
        self.assertTrue(text.startswith('# Пси-пробуждение:'))
        self.assertIn('(About/Preview.png)', text)
        self.assertLess(text.index('### 1. Уникальная ветка Пси-Лекаря'), text.index('### 7. Унаследованная функция:'))
        self.assertIn('packageId', text)

    def test_packaged_runtime_bytes_unchanged_from_174(self):
        # The cosmetic deliverable keeps 1.7.4 binaries, independently of CI
        # rebuilding the source for validation (build paths affect DLL bytes).
        # Update/remove these pins when a future gameplay release changes them.
        expected = {
            'HostileEntropyDump.Awakening.dll': '1c211d9b6482d16b5cc8c2079dd36f8e0e6d84815ce3994d72a15a2489ce4dbe',
            'HostileEntropyDump.Collars.dll': '20fa695e47123bee8e4902d3ba3c0b3f5af7cace7f29fb43044a058251644d7d',
            'HostileEntropyDump.UltraBalance.dll': '36de8a8143b36d3232d45fd747179a53e7af1c01989ec21f0c8b41524127e151',
            'HostileEntropyDump.dll': 'e6884dac32046e9f88cd3ecca545e50e0b32ba3803a37bf25958d40fa9cfd0f6',
        }
        with zipfile.ZipFile(ROOT / 'HostileEntropyDump.zip') as archive:
            for name, digest in expected.items():
                data = archive.read('HostileEntropyDump/Assemblies/' + name)
                self.assertEqual(digest, hashlib.sha256(data).hexdigest(), name)


if __name__ == '__main__':
    unittest.main()
