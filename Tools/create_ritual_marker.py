"""Generate the original, deterministic Image Target used by PC and Android (Pillow)."""
from pathlib import Path
import math
import random
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "Assets/Resources/RitualSeal.png"

def create():
    rng = random.Random(78219)
    size = 1024
    image = Image.new("RGB", (size, size), (224, 211, 170))
    draw = ImageDraw.Draw(image)
    # Unique stone engravings around each edge provide non-repeating tracking features.
    for _ in range(4200):
        x, y = rng.randrange(size), rng.randrange(size)
        shade = rng.randrange(155, 233)
        draw.point((x, y), fill=(shade, int(shade * .94), int(shade * .77)))
    ink, gold, jade = (23, 39, 45), (130, 85, 28), (34, 100, 82)
    draw.rectangle((25,25,998,998), outline=ink, width=12)
    draw.rectangle((45,45,978,978), outline=gold, width=3)
    for i in range(32):
        angle = i * math.tau / 32
        cx, cy = 512 + math.cos(angle)*412, 512 + math.sin(angle)*412
        for j in range(rng.randrange(2,6)):
            x, y = cx+rng.randrange(-21,22), cy+rng.randrange(-21,22)
            draw.line((x-14,y-12,x+10,y+16,x+19,y-15), fill=ink, width=rng.randrange(3,7))
    # Broken rings and rays; intentionally asymmetric so orientation is unambiguous.
    for radius, width in [(345,7),(330,2),(300,4)]:
        draw.arc((512-radius,512-radius,512+radius,512+radius), 14, 333, fill=gold, width=width)
    for i in range(19):
        angle = i*math.tau/19 + .15
        a, b = 350, rng.randrange(365,395)
        draw.line((512+math.cos(angle)*a,512+math.sin(angle)*a,512+math.cos(angle)*b,512+math.sin(angle)*b), fill=ink,width=5)
    shield = [(355,340),(512,285),(669,340),(640,565),(512,735),(384,565)]
    draw.polygon(shield, fill=ink, outline=gold, width=12)
    draw.line((512,309,512,530,397,567),fill=gold,width=6)
    draw.line((512,530,629,567),fill=gold,width=6)
    # Three distinct symbols, mirrored in the ritual UI: sun, crescent and echo.
    draw.ellipse((452,355,505,408),fill=(222,180,81))
    for a in range(8):
        t=a*math.tau/8
        draw.line((478+math.cos(t)*33,382+math.sin(t)*33,478+math.cos(t)*45,382+math.sin(t)*45),fill=(222,180,81),width=4)
    draw.ellipse((540,440,594,494),fill=(203,223,203))
    draw.ellipse((555,427,603,481),fill=ink)
    for r in [16,29,42]:
        draw.arc((490-r,582-r,490+r,582+r),225,495,fill=(75,197,151),width=5)
    # Constellations and cracks add larger irregular features rather than uniform noise.
    for bounds, count in [((75,240,210,790),13),((815,210,950,820),17)]:
        x0,y0,x1,y1=bounds
        points=[(rng.randrange(x0,x1),rng.randrange(y0,y1)) for _ in range(count)]
        for a,b in zip(points, points[1:]): draw.line((*a,*b),fill=gold,width=2)
        for x,y in points: draw.ellipse((x-5,y-5,x+5,y+5),fill=ink)
    for x,y in [(150,160),(865,165),(145,865),(863,865)]:
        points=[]
        for j in range(9):
            x+=rng.randrange(-22,23); y+=rng.randrange(7,19)
            points.append((x,y))
        draw.line(points,fill=ink,width=4)
    def font(px):
        for path in ["C:/Windows/Fonts/cambriab.ttf","/usr/share/fonts/truetype/dejavu/DejaVuSerif-Bold.ttf"]:
            if Path(path).exists(): return ImageFont.truetype(path,px)
        return ImageFont.load_default()
    for text,y,px in [("ECOS DE LA CRIPTA",90,43),("EL PACTO DEL GUARDIAN",820,32),("SOL   /   LUNA   /   ECO",885,25)]:
        box=draw.textbbox((0,0),text,font=font(px))
        width=box[2]-box[0]
        draw.rectangle((512-width/2-15,y-8,512+width/2+15,y+px+12),fill=(224,211,170))
        draw.text((512-width/2,y),text,font=font(px),fill=ink)
    OUT.parent.mkdir(parents=True,exist_ok=True)
    image.save(OUT,optimize=True)
    print(OUT)

if __name__ == "__main__": create()
