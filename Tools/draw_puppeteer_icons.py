"""Original transparent 128px UI emblems; requires Pillow. No external art."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFilter
ROOT = Path(__file__).resolve().parents[1] / 'Textures/UI/Abilities'
S=4
for name in ('PuppetLink','PuppetSuppress','PuppetControl','PuppetKnowledge'):
    im=Image.new('RGBA',(128*S,128*S)); d=ImageDraw.Draw(im)
    def line(points, color='#dfa1ff', width=4):
        d.line([(x*S,y*S) for x,y in points],fill=color,width=width*S,joint='curve')
    def ellipse(box, fill, outline=None, width=1):
        d.ellipse(tuple(v*S for v in box), fill=fill, outline=outline,width=width*S)
    ellipse((8,8,120,120),'#15132be8','#7460a5',2)
    if name=='PuppetLink':
        for x in (38,90):
            ellipse((x-12,31,x+12,55),'#c6a2e8')
            line([(x-19,96),(x-14,69),(x+14,69),(x+19,96)],width=6)
        line([(43,61),(55,51),(73,76),(86,63)],'#ff8eb3',6)
        line([(50,81),(61,90),(74,48),(83,52)],'#ff8eb3',3)
    elif name=='PuppetSuppress':
        ellipse((45,39,83,77),'#a7a4e2')
        for y in (28,89,102): line([(29,y),(99,y)],'#ab8dff',5)
        line([(25,43),(25,74),(18,66)],width=4)
        line([(103,43),(103,74),(110,66)],width=4)
        line([(54,54),(74,66)],'#332c56',3)
        line([(74,54),(54,66)],'#332c56',3)
    elif name=='PuppetControl':
        line([(31,28),(64,18),(97,28)],'#d5b3ff',6)
        ellipse((53,53,75,75),'#ead1ff')
        for x,y in ((35,88),(64,80),(93,88)):
            line([(x,30),(x,y)],'#8bcbe9',2)
        line([(35,88),(64,80),(93,88)],width=5)
        line([(64,81),(64,98),(48,111)],width=5)
        line([(64,98),(80,111)],width=5)
    else:
        line([(23,39),(46,34),(64,42),(82,34),(105,39),(105,94),(82,89),(64,97),(46,89),(23,94),(23,39)],width=4)
        line([(64,43),(64,95)],'#8bcbe9',3)
        for y in (52,64,76):
            line([(32,y),(51,y-3)],'#c3c0ef',2)
            line([(77,y-3),(96,y)],'#c3c0ef',2)
        line([(46,21),(82,21),(75,14)],'#8bcbe9',4)
    glow=im.filter(ImageFilter.GaussianBlur(3*S))
    Image.alpha_composite(glow,im).resize((128,128),Image.Resampling.LANCZOS).save(ROOT/(name+'.png'))
