"""도트 UI 조각 (9칸 늘이기용). 가운데는 늘어나고 모서리·테두리는 그대로 → 어떤 크기든 같은 도트 두께.
- ui_button / ui_button_down: 밝은 무채색 → Unity에서 색을 곱해 칠함(나무색, 주황 등). 아래 3px 두께로 눌리는 느낌
- ui_wood: 나무 테두리 패널(속은 종이색)  - ui_paper: 얇은 종이 칸
slice = 가장자리 두께(픽셀). GameGui의 PixelSkin.Nine에 같은 값을 쓴다.
사용: python3 ui_px.py <저장소 루트> [확인용 png]
"""
import os, sys
from PIL import Image

ROOT = sys.argv[1]
OUT = os.path.join(ROOT, "Assets/Resources/Sprites/UI"); os.makedirs(OUT, exist_ok=True)
hx = lambda h: tuple(int(h[i:i + 2], 16) for i in (1, 3, 5)) + (255,)
PAL = {
    "k": hx("#3B2A20"),                                   # 잉크
    "W": hx("#FFFFFF"), "w": hx("#F2F0EC"), "d": hx("#C9C2B8"), "D": hx("#A39A8E"),   # 버튼(색을 곱함)
    "1": hx("#E6C08E"), "2": hx("#C8925C"), "3": hx("#A8743F"), "4": hx("#7E5432"),   # 나무 밝음→어두움
    "p": hx("#FBF1E0"), "P": hx("#EAD8BC"), "b": hx("#9C7452"),                       # 종이, 종이 그림자, 연한 테두리
    ".": (0, 0, 0, 0),
}
PIECES = {
# 14×14, slice 5
"ui_button": """
..kkkkkkkkkk..
.kWWWWWWWWWWk.
kWwwwwwwwwwwWk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kddddddddddddk
kDDDDDDDDDDDDk
.kDDDDDDDDDDk.
..kkkkkkkkkk..
""",
"ui_button_down": """
..............
..............
..kkkkkkkkkk..
.kwwwwwwwwwwk.
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kwwwwwwwwwwwwk
kddddddddddddk
.kddddddddddk.
..kkkkkkkkkk..
""",
# 18×18, slice 6
"ui_wood": """
.kkkkkkkkkkkkkkkk.
k1111111111111111k
k1222222222222221k
k1233333333333342k
k123kkkkkkkkkk342k
k123kPPPPPPPPk342k
k123kPpppppppk342k
k123kPpppppppk342k
k123kPpppppppk342k
k123kPpppppppk342k
k123kPpppppppk342k
k123kPpppppppk342k
k123kPpppppppk342k
k123kkkkkkkkkk342k
k1244444444444442k
k2444444444444442k
k4444444444444444k
.kkkkkkkkkkkkkkkk.
""",
# 10×10, slice 3
"ui_paper": """
.bbbbbbbb.
bppppppppb
bppppppppb
bppppppppb
bppppppppb
bppppppppb
bppppppppb
bPPPPPPPPb
bPPPPPPPPb
.bbbbbbbb.
""",
}

# 알약 HUD 칸 (UI v4, 2026-11-06) 16×12, slice 5: 크림 + 진한 테두리 + 아래 그림자 줄
PIECES["ui_pill"] = """
...kkkkkkkkkk...
..kppppppppppk..
.kppppppppppppk.
kppppppppppppppk
kppppppppppppppk
kppppppppppppppk
kppppppppppppppk
kppppppppppppppk
kPPPPPPPPPPPPPPk
.kPPPPPPPPPPPPk.
..kkkkkkkkkkkk..
................
"""
# 둥근 버튼 (UI v4) 20×22: 밝은 무채색(색을 곱함) + 아래 3px 두께. 9칸 늘이기 없이 통째로 늘림
PIECES["ui_round"] = """
.......kkkkkk.......
.....kkWWWWWWkk.....
....kWWwwwwwwWWk....
...kWwwwwwwwwwwWk...
..kWwwwwwwwwwwwwWk..
.kWwwwwwwwwwwwwwwWk.
.kwwwwwwwwwwwwwwwwk.
kwwwwwwwwwwwwwwwwwwk
kwwwwwwwwwwwwwwwwwwk
kwwwwwwwwwwwwwwwwwwk
kwwwwwwwwwwwwwwwwwwk
kwwwwwwwwwwwwwwwwwwk
kwwwwwwwwwwwwwwwwwwk
kdwwwwwwwwwwwwwwwwdk
.kdwwwwwwwwwwwwwwdk.
.kDddwwwwwwwwwwddDk.
..kDDddddddddddDDk..
...kDDDDDDDDDDDDk...
....kkDDDDDDDDkk....
......kkkkkkkk......
....................
....................
"""

def draw(art):
    rows = art.strip("\n").split("\n"); w = len(rows[0])
    assert all(len(r) == w for r in rows), [len(r) for r in rows]
    im = Image.new("RGBA", (w, len(rows))); p = im.load()
    for y, r in enumerate(rows):
        for x, ch in enumerate(r): p[x, y] = PAL[ch]
    return im

ims = {}
for name, art in PIECES.items():
    ims[name] = draw(art); ims[name].save(os.path.join(OUT, name + ".png"))

if len(sys.argv) > 2:
    # 9칸 늘이기 확인: 각 조각을 큰 크기로 늘여 3배로
    SL = {"ui_button": 5, "ui_button_down": 5, "ui_wood": 6, "ui_paper": 3}
    def nine(im, s, w, h):
        out = Image.new("RGBA", (w, h)); W, H = im.size
        xs = [(0, s, 0, s), (s, W - s, s, w - s), (W - s, W, w - s, w)]
        ys = [(0, s, 0, s), (s, H - s, s, h - s), (H - s, H, h - s, h)]
        for sx0, sx1, dx0, dx1 in xs:
            for sy0, sy1, dy0, dy1 in ys:
                if dx1 > dx0 and dy1 > dy0: out.paste(im.crop((sx0, sy0, sx1, sy1)).resize((dx1 - dx0, dy1 - dy0), Image.NEAREST), (dx0, dy0))
        return out
    sheet = Image.new("RGBA", (260, 60), (250, 243, 232, 255))
    tint = lambda im, c: Image.composite(Image.new("RGBA", im.size, c + (255,)), im, im.split()[3]) if False else im
    x = 4
    for name, (w, h) in (("ui_button", (60, 20)), ("ui_button_down", (60, 20)), ("ui_wood", (70, 40)), ("ui_paper", (50, 30))):
        sheet.alpha_composite(nine(ims[name], SL[name], w, h), (x, 4)); x += w + 6
    sheet.resize((sheet.width * 4, sheet.height * 4), Image.NEAREST).save(sys.argv[2])
print("ok")
