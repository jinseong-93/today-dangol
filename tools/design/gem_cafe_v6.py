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
    'stations': [{'role': 'machine', 'x': 1}, {'role': 'pickup', 'x': 2}, {'role': 'kitchen', 'x': 3}, {'role': 'counter', 'x': 4}, {'role': 'counter', 'x': 0}],
    # 카운터 앞판이 1줄까지 내려옴(그림 y 810) → 그 칸들도 못 걸음
    'blocked': [(x, 1) for x in range(0, 5)],
    # 텃밭 상자 가운데 (그림 px): 딸기 · 커피나무 · 찻잎
    'plots': [(208, 1650), (885, 1645), (782, 1785)],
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


def build(preview=False):
    m = MEASURE
    ppu = (m['FLOOR_R'] - m['FLOOR_L']) / (COLS * CW)            # 그림 px / 월드 px
    rows = round((m['FLOOR_B'] - m['FLOOR_T']) / (CD * ppu))
    out = {'_note': '자동 생성 (tools/design/gem_cafe_v6.py). 그림은 원본 해상도, ppu = 그림 px / 월드 px',
           'placeholder': m['placeholder'], 'ppu': round(ppu, 4), 'cols': COLS, 'rows': rows, 'keys': {}}
    for tag in ('day', 'dusk'):
        im = Image.open(os.path.join(SRC, m[tag])).convert('RGBA')
        if tag == 'day': im = fix_day(im)
        im = im.crop((0, m['UI_CUT'], im.width, im.height))
        key = 'cafe_v6_' + tag
        if not preview: im.save(os.path.join(OUT_SPR, key + '.png'))
        out['keys'][tag] = key
        out['imgW'], out['imgH'] = im.width, im.height
    ft = m['FLOOR_T'] - m['UI_CUT']
    # 기준점 = 바닥 뒤-왼쪽 모서리 (월드 (0,0)) — Unity 스프라이트 기준점은 아래에서부터
    out['pivotX'] = m['FLOOR_L']; out['pivotY'] = out['imgH'] - ft
    out['viewW'] = round(out['imgW'] / ppu, 1)                    # 화면 폭에 맞출 월드 폭 = 그림 전체 폭
    out['stations'] = [dict(s, y=0) for s in m['stations']]
    out['blocked'] = [{'x': x, 'y': y} for x, y in m['blocked']]
    out['plots'] = [{'x': round((x - m['FLOOR_L']) / ppu, 1), 'y': round(-(y - m['FLOOR_T']) / ppu, 1)} for x, y in m['plots']]
    out['floorPxPerCell'] = round(CW * ppu, 1)
    if not preview:
        json.dump(out, open(OUT_DATA, 'w'), ensure_ascii=False, indent=2)
    return out


if __name__ == '__main__':
    o = build('--preview' in sys.argv)
    print(json.dumps({k: v for k, v in o.items() if k != '_note'}, ensure_ascii=False))
