"""Compose Psy Awakening cover and original three-path emblem (Pillow required).
The cover background is AI-generated artwork; title/emblem are drawn locally.
No game definitions, save IDs or assemblies are changed by this script.
"""
from pathlib import Path
import math
from PIL import Image, ImageDraw, ImageFont, ImageOps, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
FONT = Path('/usr/share/fonts/truetype/dejavu')

def font(size, bold=False):
    return ImageFont.truetype(str(FONT / ('DejaVuSans-Bold.ttf' if bold else 'DejaVuSans.ttf')), size)

cover = ImageOps.fit(Image.open(ROOT/'Tools/Art/psy-awakening-background.png').convert('RGBA'), (1280,720))
shade = Image.new('RGBA', cover.size)
d = ImageDraw.Draw(shade)
for x in range(730):
    alpha = round(95 * max(0, 1-x/730))
    d.line((x,0,x,720), fill=(5,9,22,alpha))
cover = Image.alpha_composite(cover,shade)
d = ImageDraw.Draw(cover)
d.text((62,74), 'BARAAOI  /  RIMWORLD 1.7', font=font(14,True), fill='#b4b6d0', spacing=2)
d.text((57,165), 'ПСИ-', font=font(86,True), fill='#f3efff', stroke_width=1)
d.text((60,268), 'ПРОБУЖДЕНИЕ', font=font(48,True), fill='#f3efff')
for x,color in [(64,'#60deed'),(130,'#ae8cff'),(196,'#ffcf75')]:
    d.rounded_rectangle((x,344,x+52,347), radius=1, fill=color)
d.multiline_text((63,375), 'Три пути силы.\nОдна колония.', font=font(26), fill='#d8dbea', spacing=9)
x = 64
for text,color in [('ЛЕКАРЬ','#71e1ef'),('БОЕЦ','#b99aff'),('БЕРСЕРК','#ffcf75')]:
    d.text((x,486),text,font=font(16,True),fill=color)
    x += round(d.textlength(text,font=font(16,True)))+25
d.text((64,624),'Пси-классы · Воскрешение · Ритуалы', font=font(16), fill='#ced3e6')
d.text((64,655),'ROYALTY + HARMONY',font=font(12,True),fill='#8b95b5')
cover.convert('RGB').save(ROOT/'About/Preview.png',optimize=True)

# A clean three-branch psychic crest, readable even at 64 px in the mod list.
S = 4
im = Image.new('RGBA',(256*S,256*S))
d = ImageDraw.Draw(im)
def ellipse(box,**kw):
    d.ellipse(tuple(round(n*S) for n in box),**kw)
def line(points,fill,width=1):
    d.line([(round(x*S),round(y*S)) for x,y in points],fill=fill,width=round(width*S),joint='curve')
def poly(points,fill):
    d.polygon([(round(x*S),round(y*S)) for x,y in points],fill=fill)
ellipse((8,8,248,248),fill='#0c142c',outline='#32355f',width=5*S)
ellipse((22,22,234,234),outline='#7a68b2',width=2*S)
# Three halo arcs, one for each class, not a heat transfer diagram.
for a,b,color in [(205,313,'#b091f1'),(325,433,'#f4c36d'),(85,193,'#5bd5e5')]:
    d.arc((35*S,35*S,221*S,221*S),start=a,end=b,fill=color,width=5*S)
# Energy roots and upward branches.
line([(128,199),(128,133),(88,97),(68,97)],'#5bd5e5',8)
line([(128,199),(128,132),(128,70)],'#b091f1',8)
line([(128,199),(128,132),(168,97),(190,97)],'#f4c36d',8)
line([(109,210),(128,190),(147,210)],'#a4b6ec',5)
line([(98,196),(128,176),(158,196)],'#657ea9',3)
# Healer cross.
poly([(50,79),(64,79),(64,65),(78,65),(78,79),(92,79),(92,93),(78,93),(78,107),(64,107),(64,93),(50,93)],'#8ce8ef')
# Fighter lightning.
poly([(131,36),(109,69),(124,69),(115,96),(146,57),(130,57)],'#cbb7ff')
# Berserker's radiant blade and guard.
poly([(187,46),(197,69),(193,102),(182,102),(178,69)],'#ffe2a1')
poly([(187,51),(187,99),(182,99),(182,69)],'#fff6cf')
line([(171,109),(201,109)],'#eeb558',6)
line([(186,110),(186,125)],'#eeb558',6)
# Central psychic crystal binds the paths together.
poly([(128,117),(142,139),(128,163),(114,139)],'#101b34')
poly([(128,123),(136,139),(128,155),(120,139)],'#d9dcff')
poly([(128,123),(128,155),(120,139)],'#88baf3')
icon = im.resize((256,256),Image.Resampling.LANCZOS)
icon.save(ROOT/'About/ModIcon.png',optimize=True)
icon.save(ROOT/'Textures/UI/HostileEntropyDumpIcon.png',optimize=True)
print('Wrote About/Preview.png, About/ModIcon.png and in-game mod icon.')
