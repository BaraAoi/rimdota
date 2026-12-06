"""Class-first identity, asset wiring and optional integration metadata."""
from pathlib import Path
import struct
import unittest
import xml.etree.ElementTree as ET

ROOT = Path(__file__).resolve().parents[1]


class ModPresentationTests(unittest.TestCase):
    def test_new_name_keeps_save_identity_and_dependencies(self):
        about = ET.parse(ROOT / 'About/About.xml').getroot()
        self.assertEqual('Пси-пробуждение: Лекарь, Боец и Берсерк', about.findtext('name'))
        self.assertEqual('baraaoi.hostileentropydump', about.findtext('packageId'))
        self.assertEqual('1.7.8', about.findtext('modVersion'))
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


if __name__ == '__main__':
    unittest.main()
