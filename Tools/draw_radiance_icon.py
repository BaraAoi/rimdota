"""Draw the original Radiance ability icon. Requires Pillow (asset tooling only)."""
from pathlib import Path
import math
from PIL import Image, ImageDraw, ImageFilter

SIZE = 128
SCALE = 4
canvas = Image.new("RGBA", (SIZE*SCALE, SIZE*SCALE))
draw = ImageDraw.Draw(canvas)

def ellipse(box, **kw):
    draw.ellipse(tuple(round(x*SCALE) for x in box), **kw)

def line(points, fill, width=1):
    draw.line([(round(x*SCALE), round(y*SCALE)) for x,y in points], fill=fill, width=round(width*SCALE))

def polygon(points, fill):
    draw.polygon([(round(x*SCALE), round(y*SCALE)) for x,y in points], fill=fill)

# Transparent outside; violet badge consistent with the other mod abilities.
ellipse((7,7,121,121), fill="#28135a")
ellipse((16,16,112,112), fill="#100c25")
ellipse((19,19,109,109), outline="#a98aff", width=2*SCALE)
# A glowing sun/aura behind a distinct cross-hilt sword (not the PsiLance arrow).
glow = Image.new("RGBA", canvas.size)
g = ImageDraw.Draw(glow)
g.ellipse((28*SCALE,28*SCALE,100*SCALE,100*SCALE), fill=(255,147,25,75))
canvas = Image.alpha_composite(canvas, glow.filter(ImageFilter.GaussianBlur(7*SCALE)))
draw = ImageDraw.Draw(canvas)
for i in range(12):
    angle = math.radians(i*30)
    r1, r2 = 33, (43 if i%2 == 0 else 39)
    line([(64+math.cos(angle)*r1,64+math.sin(angle)*r1),
          (64+math.cos(angle)*r2,64+math.sin(angle)*r2)], "#efad42", 2)
ellipse((36,36,92,92), outline="#b46b26", width=SCALE)
# Local coordinates: blade axis goes from lower left to upper right.
def p(t, w=0):
    return (64+(t+w)/math.sqrt(2), 64+(-t+w)/math.sqrt(2))

def blade(points, color):
    polygon([p(t,w) for t,w in points], color)

blade([(-36,-4),(-36,4),(-13,4),(-13,-4)], "#1b102b")
blade([(-34,-2.5),(-34,2.5),(-12,2.5),(-12,-2.5)], "#c17729")
for t in (-30,-25,-20):
    line([p(t,-2),p(t+2,2)], "#ffdf88", 1)
blade([(-8,-8),(28,-7),(46,0),(28,7),(-8,8)], "#66351e")
blade([(-7,-6.5),(28,-5.5),(43,0),(28,5.5),(-7,6.5)], "#ffe295")
blade([(-6,0),(43,0),(28,5.5),(-6,6.5)], "#edac38")
blade([(-6,-4),(28,-3.5),(43,0),(-6,0)], "#fffde4")
# Wide swept guard and a purple focus gem distinguish the blade from a lance.
blade([(-14,-17),(-9,-17),(-7,-7),(-7,7),(-9,17),(-14,17),(-12,6),(-12,-6)], "#241127")
blade([(-12.5,-15),(-10,-15),(-9,-5),(-9,5),(-10,15),(-12.5,15),(-10.5,5),(-10.5,-5)], "#ffd46a")
center = p(-10)
ellipse((center[0]-3.5,center[1]-3.5,center[0]+3.5,center[1]+3.5), fill="#ffe79a")
ellipse((center[0]-2,center[1]-2,center[0]+2,center[1]+2), fill="#a67bff")
pommel = p(-35)
ellipse((pommel[0]-3.5,pommel[1]-3.5,pommel[0]+3.5,pommel[1]+3.5), fill="#ffda7c")
# White-gold glint near the tip.
x,y = p(30)
line([(x-6,y),(x+6,y)], "#fffce0", 1)
line([(x,y-6),(x,y+6)], "#fffce0", 1)

output = Path(__file__).resolve().parents[1] / "Textures/UI/Abilities/Radiance.png"
canvas.resize((SIZE,SIZE), Image.Resampling.LANCZOS).save(output)
print(output)
