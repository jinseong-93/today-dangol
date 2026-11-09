"""도트 그림 자동 검사 (2026-11-06) — 사람에게 보여 주기 전에 숫자로 잡을 수 있는 그림 문제를 걸러 낸다.

왜: 전체 지도 미리보기에 사용자가 "졸라구리다" — 실내 가구가 6px 복셀 블록이라 조잡했고, 의자(45px)가 앉은 손님(48px)만 해서
손님이 떠 보였음. 같은 문제가 다시 생기지 않게 그때 원인을 검사로 만듦 (같은 실수 → 검사 하나 추가).
통과해도 '보기 좋다'는 뜻은 아님 — 미술 승인은 렌더를 직접 보고, 처음 보는 검토자 채점을 거친 뒤 사용자가 함 (CLAUDE.md 그림 작업 규칙).

검사
- interior_all_hand_drawn : 카페 실내 가구·벽 장식이 전부 손그림(interior_px)으로 그려짐 — 복셀 방식으로 되돌아가지 않게
- interior_size_vs_guest  : 손님(48px) 기준 크기 — 바닥 장식 키 ≤ 56px, 한 칸 가구 폭 ≤ 52px, 의자·좌석 앉는 높이 ≤ 12px
- sprite_no_stray_pixels  : 혼자 떨어진 불투명 점(잡티) 없음 (실내·정원·마을·손님·사장님)
- sprite_has_outline      : 가장자리 픽셀 대부분이 안쪽보다 어두움(같은 계열 진한 외곽선) — 실내·벽 장식
- guest_canvas_48         : 손님 그림 48×48
사용: python3 tools/design/check_sprites.py   (실패하면 종료 코드 1 + 무엇이 왜 걸렸는지)
export_topdown.py가 끝에서 자동으로 부름.
"""
import json, os, sys
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..'))
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
R = os.path.join(ROOT, 'Assets/Resources')
FURN = os.path.join(R, 'Sprites/Furniture')

# 2026-11-07 v4 3단계: Gemini 가구(방·마을 그림체)는 손그림보다 큼 — 처음 보는 검토자 "가구가 1.3~1.5배 커야 손님·방과 맞음".
# 키 56 → 66(몬스테라 64 = 손님 1.33배), 한 칸 폭 52 → 58(크림 둥근 테이블 55). 앉는 높이 12는 그대로(목업에서 12가 자연스러웠음).
MAX_DECOR_H, MAX_ONE_CELL_W, MAX_SEAT_LIFT = 66, 58, 12
WIDE = {'table_wide', 'table_set2', 'table_set4'}       # 두 칸짜리 (폭 검사 제외)
FLAT_OK = {'check_rug', 'white_rug', 'skylight'}         # 바닥에 까는 것 (외곽선 검사 제외)


def load(path):
    return Image.open(path).convert('RGBA')


def opaque_bbox(im, thr=100):
    a = im.split()[3].point(lambda v: 255 if v > thr else 0)
    return a.getbbox()


def stray_pixels(im, thr=100):
    p = im.load(); w, h = im.size; n = 0
    for y in range(h):
        for x in range(w):
            if p[x, y][3] <= thr: continue
            if not any(0 <= x + dx < w and 0 <= y + dy < h and p[x + dx, y + dy][3] > thr
                       for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy):
                n += 1
    return n


def outline_ratio(im, thr=100):
    """바깥 가장자리 픽셀 중 바로 안쪽 이웃보다 어두운 비율."""
    p = im.load(); w, h = im.size
    lum = lambda c: 0.3 * c[0] + 0.59 * c[1] + 0.11 * c[2]
    edge = dark = 0
    for y in range(h):
        for x in range(w):
            if p[x, y][3] <= thr: continue
            outs = [(dx, dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))
                    if not (0 <= x + dx < w and 0 <= y + dy < h) or p[x + dx, y + dy][3] <= thr]
            if not outs: continue
            ins = [p[x - dx, y - dy] for dx, dy in outs if 0 <= x - dx < w and 0 <= y - dy < h and p[x - dx, y - dy][3] > thr]
            if not ins: continue
            edge += 1
            if lum(p[x, y]) <= min(lum(c) for c in ins) + 2: dark += 1
    return dark / edge if edge else 1.0


def main():
    import interior_px as ip
    fails = []
    furn = json.load(open(os.path.join(R, 'Data/furniture.json')))['furniture']
    layout = {p['id']: p for p in json.load(open(os.path.join(R, 'Data/sprite_layout.json')))['furniture']}

    # interior_all_hand_drawn — v4 새 가구 27개는 임시로 손그림 가구를 색만 돌려 씀(복셀 아님, new_furniture_v4.py) → 이 검사에서 뺌
    import new_furniture_v4 as nfv
    for f in furn:
        k = f['kind']
        if f['id'] in nfv.IDS: continue
        if k in ('decor', 'seat', 'tabletop') and f['id'] not in ip.DRAW:
            fails.append(f"interior_all_hand_drawn: {f['id']} ({k})가 interior_px.DRAW에 없음 → 복셀로 그려짐")
        if k == 'wall' and f['id'] not in ip.WALL_DRAW:
            fails.append(f"interior_all_hand_drawn: 벽 장식 {f['id']}가 interior_px.WALL_DRAW에 없음")

    interior = [f for f in furn if f['kind'] in ('decor', 'seat', 'table', 'tabletop')]
    ids = sorted({('table_wide' if f['id'] in ('table_set2', 'table_set4') else f['id']) for f in interior} |
                 {'basic_chair_px', 'basic_chair_py', 'basic_chair_mx', 'basic_chair_my'})
    walls = [f['id'] + '_W' for f in furn if f['kind'] == 'wall']
    for i in ids + walls:
        path = os.path.join(FURN, i + '.png')
        if not os.path.exists(path): fails.append(f'missing: {i}.png'); continue
        im = load(path); bb = opaque_bbox(im)
        if not bb: fails.append(f'empty: {i}'); continue
        w, h = bb[2] - bb[0], bb[3] - bb[1]
        if not i.endswith('_W'):
            if h > MAX_DECOR_H: fails.append(f'interior_size_vs_guest: {i} 키 {h}px > {MAX_DECOR_H} (손님 48px보다 너무 큼)')
            if i not in WIDE and w > MAX_ONE_CELL_W: fails.append(f'interior_size_vs_guest: {i} 폭 {w}px > {MAX_ONE_CELL_W} (한 칸 48px)')
        lift = layout.get(i, {}).get('seatLift', 0)
        if lift > MAX_SEAT_LIFT: fails.append(f'interior_size_vs_guest: {i} 앉는 높이 {lift}px > {MAX_SEAT_LIFT} (손님이 떠 보임)')
        n = stray_pixels(im)
        if n: fails.append(f'sprite_no_stray_pixels: {i} 잡티 {n}개')
        if i not in FLAT_OK:
            r = outline_ratio(im)
            if r < 0.7: fails.append(f'sprite_has_outline: {i} 외곽선 비율 {r:.2f} < 0.70')

    for sub in ('Guests', 'Owner'):
        d = os.path.join(R, 'Sprites', sub)
        for fn in sorted(os.listdir(d)):
            if not fn.endswith('.png'): continue
            im = load(os.path.join(d, fn))
            if sub == 'Guests' and im.size != (48, 48): fails.append(f'guest_canvas_48: {fn} {im.size}')
            n = stray_pixels(im)
            if n > 2: fails.append(f'sprite_no_stray_pixels: {sub}/{fn} 잡티 {n}개')
    # 마을 크기 손님 (2026-11-08): 마을 키 34 근처(카페 키 × 34/48), 세 모습 키가 비슷해야 돌아설 때 커졌다 작아지지 않음, 외곽선·잡티
    td = os.path.join(R, 'Sprites', 'TownGuests')
    if os.path.isdir(td):
        heights = {}
        for fn in sorted(os.listdir(td)):
            if not fn.endswith('.png'): continue
            im = load(os.path.join(td, fn)); bb = opaque_bbox(im)
            if not bb: fails.append(f'empty: TownGuests/{fn}'); continue
            h = bb[3] - bb[1]; base = fn[:-4].replace('_side', '').replace('_back', '')
            heights.setdefault(base, []).append(h)
            if not 22 <= h <= 36: fails.append(f'town_guest_height: {fn} 키 {h}px (22~36)')
            if stray_pixels(im) > 2: fails.append(f'sprite_no_stray_pixels: TownGuests/{fn}')
            if outline_ratio(im) < 0.7: fails.append(f'sprite_has_outline: TownGuests/{fn} {outline_ratio(im):.2f} < 0.70')
        for base, hs in heights.items():
            if max(hs) - min(hs) > 3: fails.append(f'town_guest_views_same_height: {base} 모습마다 키 {hs}')
    for fn in sorted(os.listdir(FURN)):
        if fn.startswith(('v_', 'f_')) and fn.endswith('.png') and 'ghost' not in fn:
            n = stray_pixels(load(os.path.join(FURN, fn)))
            if n > 3: fails.append(f'sprite_no_stray_pixels: {fn} 잡티 {n}개')

    # v6 카운터 (2026-11-09, counter_px.py): 칸 폭 48(이어 붙임), 키는 손님 정도, 외곽선·잡티
    cd = os.path.join(R, 'Sprites', 'Counter')
    if os.path.isdir(cd):
        for fn in sorted(os.listdir(cd)):
            if not fn.endswith('.png'): continue
            im = load(os.path.join(cd, fn)); bb = opaque_bbox(im)
            if not bb: fails.append(f'empty: Counter/{fn}'); continue
            w, h = bb[2] - bb[0], bb[3] - bb[1]
            if w > MAX_ONE_CELL_W: fails.append(f'counter_size: {fn} 폭 {w}px > {MAX_ONE_CELL_W}')
            if h > MAX_DECOR_H: fails.append(f'counter_size: {fn} 키 {h}px > {MAX_DECOR_H}')
            if stray_pixels(im): fails.append(f'sprite_no_stray_pixels: Counter/{fn} 잡티 {stray_pixels(im)}개')
            r = outline_ratio(im)
            if r < 0.7: fails.append(f'sprite_has_outline: Counter/{fn} 외곽선 비율 {r:.2f} < 0.70')

    if fails:
        print('그림 검사 실패 %d건' % len(fails)); [print(' -', f) for f in fails]
        sys.exit(1)
    print('그림 검사 통과 (실내 %d · 벽 %d · 손님/사장님/마을/시설)' % (len(ids), len(walls)))


if __name__ == '__main__':
    main()
