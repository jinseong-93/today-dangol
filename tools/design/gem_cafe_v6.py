"""v6 '마을 속 카페' 배경 가져오기 (2026-11-09, 사용자 "그렇게 진행하자").

Gemini 시안(같은 구도 낮 · 해 질 녘)을 게임 배경으로: 위 UI 띠를 잘라 내고, 원본 해상도 그대로 저장(+ 그림 px ↔ 월드 px 배율 ppu),
바닥 칸·카운터 기구 칸·텃밭 자리를 Data/cafe_v6.json에 적음. 게임 칸은 48×24(월드) — 그림에서 바닥 7칸 폭 = FLOOR_R − FLOOR_L.

숫자(MEASURE)는 그림마다 재서 고침: 빈 배경판을 받으면 이 파일의 MEASURE만 다시 재고 돌림.
  - FLOOR_L/R: 바닥 안쪽 왼쪽·오른쪽 끝 x (양옆 벽 선 안쪽)
  - FLOOR_T: 바닥 첫 줄 위 끝 y (뒷벽 걸레받이 아래) · FLOOR_B: 바닥 마지막 줄 아래 끝 y (앞 가장자리 위)
  - UI_CUT: 위 비워 둔 UI 띠 높이 (잘라 냄)
  - stations: 배경에 그려진 카운터 위 기구 → 영업 기구 칸 (x = 칸, y = 0줄)
  - plots: 텃밭 상자 가운데 (그림 px) → 월드
사용: python3 tools/design/gem_cafe_v6.py [--preview]
"""
import json, os, sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
SRC = os.path.join(ROOT, 'docs/design/gem_refs/interior/results')
OUT_SPR = os.path.join(ROOT, 'Assets/Resources/Sprites/Room')
OUT_DATA = os.path.join(ROOT, 'Assets/Resources/Data/cafe_v6.json')
CW, CD, COLS = 48, 24, 7

# 지금은 2차 시안(가구·손님이 그려진 그림)을 자리표로 씀 — 빈 배경판이 오면 파일 이름과 숫자를 바꿈
MEASURE = {
    'day': 'bg_day_try1.webp', 'dusk': 'bg_dusk_try1.webp', 'placeholder': False,
    # 낮 빈 배경 손보기 (2026-11-09): Gemini가 크림·민트 시안을 바탕으로 그려 바닥 밝기 230 → 흰 손님이 묻힘.
    #   바닥만 꿀색으로 (곱하기) · 남은 고양이 한 마리는 같은 판자 줄의 2칸 오른쪽을 복사해 덮음
    'day_floor_mul': (0.97, 0.88, 0.74),
    'day_patches': [((375, 850, 470, 985), 252)],     # (덮을 상자, 오른쪽으로 몇 px 떨어진 곳을 복사)
    'UI_CUT': 125,
    'FLOOR_L': 116, 'FLOOR_R': 998, 'FLOOR_T': 712, 'FLOOR_B': 1405,
    # 카운터: 커피 머신(그림 x 230~385) · 커피 기계(395~440) · 오븐(565~670) · 카운터 끝(~690)
    # 2026-11-11 (사용자 스크린샷 "게이지가 오븐 위치랑 안 맞는다 · 픽업대처럼 안 생겼다"): 칸만으로는 그림과 안 맞음 —
    # 오븐은 3·4칸 경계에 걸쳐 있고(가운데 3.98칸), 예전 픽업대 칸(2)에는 커피 포트가 그려져 있었음.
    # 픽업대 = 포트와 오븐 사이 빈 카운터(3칸), 오븐 = 4칸. ax = 그림에서 잰 가운데(월드 x px), top = 칸 가운데에서 그림 윗끝까지(px), hw = 누르는 반폭.
    'stations': [{'role': 'machine', 'x': 1, 'ax': 72, 'top': 56, 'hw': 28}, {'role': 'counter', 'x': 2}, {'role': 'pickup', 'x': 3, 'ax': 148, 'top': 10, 'hw': 22}, {'role': 'kitchen', 'x': 4, 'ax': 191, 'top': 48, 'hw': 22}, {'role': 'counter', 'x': 0}],
    # 카운터 앞판이 1줄까지 내려옴(그림 y 810) → 그 칸들도 못 걸음
    'blocked': [(x, 1) for x in range(0, 5)],
    # 텃밭 상자 가운데 (그림 px): 딸기 · 커피나무 · 찻잎
    # 셋째(커피나무) 상자는 흙 가운데가 그림 y 1803 (2026-11-20: 1785면 작물이 흙보다 7px 위로 떠 위쪽 테두리를 넘었음)
    'plots': [(208, 1650), (885, 1645), (782, 1803)],
}


def fix_day(im):
    m = MEASURE
    for (x0, y0, x1, y1), dx in m.get('day_patches', []):
        im.paste(im.crop((x0 + dx, y0, x1 + dx, y1)), (x0, y0))
    mul = m.get('day_floor_mul')
    if mul:
        px = im.load()
        # 바닥: 카운터 앞(808)~바닥 끝, 그리고 카운터 오른쪽 빈 바닥(카운터 끝 690~, 걸레받이 아래 700~)
        boxes = [(m['FLOOR_L'], 808, m['FLOOR_R'], m['FLOOR_B']), (692, 700, m['FLOOR_R'], 808)]
        for (x0, y0, x1, y1) in boxes:
            for y in range(y0, y1):
                for x in range(x0, x1):
                    r, g, b, a = px[x, y]
                    px[x, y] = (int(r * mul[0]), int(g * mul[1]), int(b * mul[2]), a)
    return im


DEPTHS = (11, 14, 18)          # 넓히기 단계별 바닥 줄 수 (기획 v6: 1단계 7×11 → 14 → 18)


def deepen(im, ft, row, extra):
    """바닥 가운데(7줄 아래)에서 잘라 판자 두 줄 띠(무늬 한 주기)를 extra줄만큼 끼움 → 카페만 아래로 깊어지고 정원은 밀려남."""
    if extra <= 0: return im
    cut = int(round(ft + 7 * row))
    band = im.crop((0, int(round(ft + 5 * row)), im.width, cut))
    add = int(round(extra * row))
    out = Image.new('RGBA', (im.width, im.height + add))
    out.alpha_composite(im.crop((0, 0, im.width, cut)), (0, 0))
    y, left = cut, add
    while left > 0:
        piece = band.crop((0, 0, im.width, min(band.height, left)))
        out.alpha_composite(piece, (0, y)); y += piece.height; left -= piece.height
    out.alpha_composite(im.crop((0, cut, im.width, im.height)), (0, cut + add))
    return out


def build(preview=False):
    m = MEASURE
    ppu = (m['FLOOR_R'] - m['FLOOR_L']) / (COLS * CW)            # 그림 px / 월드 px
    rows0 = round((m['FLOOR_B'] - m['FLOOR_T']) / (CD * ppu))
    row = CD * ppu
    ft = m['FLOOR_T'] - m['UI_CUT']
    out = {'_note': '자동 생성 (tools/design/gem_cafe_v6.py). 그림은 원본 해상도, ppu = 그림 px / 월드 px. 월드 (0,0) = 바닥 뒤-왼쪽 모서리',
           'ppu': round(ppu, 4), 'cols': COLS, 'baseRows': rows0, 'depths': []}
    base = {}
    for tag in ('day', 'dusk'):
        im = Image.open(os.path.join(SRC, m[tag])).convert('RGBA')
        if tag == 'day': im = fix_day(im)
        base[tag] = im.crop((0, m['UI_CUT'], im.width, im.height))
    for rows in DEPTHS:
        extra = rows - rows0
        d = {'rows': rows}
        for tag in ('day', 'dusk'):
            im = deepen(base[tag], ft, row, extra)
            key = f'cafe_v6_{tag}_{rows}'
            if not preview: im.save(os.path.join(OUT_SPR, key + '.png'), optimize=True)
            d[tag] = key
            d['imgW'], d['imgH'] = im.width, im.height
        d['pivotX'] = m['FLOOR_L']; d['pivotY'] = d['imgH'] - ft          # 아래에서부터 (Unity 스프라이트 기준점)
        d['viewW'] = round(d['imgW'] / ppu, 1)
        shift_y = extra * row
        # 텃밭·길: 바닥 아래쪽은 extra줄만큼 내려감 (월드 y는 아래가 음수)
        d['plots'] = [{'x': round((x - m['FLOOR_L']) / ppu, 1), 'y': round(-(y - m['FLOOR_T'] + shift_y) / ppu, 1)} for x, y in m['plots']]
        d['walkBottom'] = round(-(d['imgH'] - ft) / ppu + 8, 1)            # 그림 아래 끝 바로 위 (손님이 나타나는 곳)
        out['depths'].append(d)
    out['stations'] = [dict(s, y=0) for s in m['stations']]
    out['blocked'] = [{'x': x, 'y': y} for x, y in m['blocked']]
    if not preview:
        for f in os.listdir(OUT_SPR):                                     # 예전 이름(깊이 없는) 지움
            if f in ('cafe_v6_day.png', 'cafe_v6_dusk.png'): os.remove(os.path.join(OUT_SPR, f))
        json.dump(out, open(OUT_DATA, 'w'), ensure_ascii=False, indent=2)
    return out


if __name__ == '__main__':
    o = build('--preview' in sys.argv)
    print(json.dumps({k: v for k, v in o.items() if k != '_note'}, ensure_ascii=False))
