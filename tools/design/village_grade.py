"""마을 색으로 맞추기 (2026-11-07, v4 1단계 '카페 안이 다른 게임 같다').

왜: 마을(Gemini 한 장 그림)은 채도 0.22의 바랜 크림·올리브 색에 디더링 없는 부드러운 음영인데,
카페 안(interior_px 손그림)은 채도 0.36의 진한 초록·주황에 베이어 바둑판 디더링이라 처음 보는 검토자가 '같은 게임 3/10'.
여기서 하는 것 (그림을 다시 그리지 않고 결과 그림에 덧씌움 — 1단계는 빠르게, 3단계에서 Gemini 가구로 바꿀 예정):
- dedither : 바둑판 디더링(점 하나가 위·아래·좌·우 이웃과 다르고 이웃끼리는 비슷)을 둘의 중간색으로 → 부드러운 음영
- grade    : 채도 낮춤(SAT) · 초록을 마을의 노란 올리브 쪽으로(GREEN_TO) · 그림자를 살짝 들어 대비를 부드럽게(LIFT) · 따뜻한 빛(WARM)
외곽선 순서(안쪽보다 어두움)는 밝기에 단조라 유지됨 — check_sprites.sprite_has_outline이 확인.
사용: from village_grade import village_look;  im = village_look(im)
"""
import colorsys
from PIL import Image

SAT = 0.62          # 채도 배율. 3회차(Unity 측정): 바닥 0.35 vs 마을 길 0.19, 의자 0.48 vs 마을 의자 0.23 → 더 낮춤 (1회차가 바래 보인 건 LIFT 탓)
GREEN_TO = 78 / 360  # 초록(색상 90~170°)을 이 색상(노란 올리브) 쪽으로
GREEN_PULL = 0.45
LIFT = 0.02         # 어두운 쪽을 이만큼 들어 올림 (1회차 0.07은 대비가 죽어 흐렸음)
WARM = (1.0, 1.0, 0.98)    # 마지막에 RGB 배율 (2회차 1.03/0.93은 따뜻한 색 채도를 다시 올려 효과를 지웠음)
RED_TO = 31 / 360   # 붉은 나무(체리색 의자 23°)를 마을 나무색(31°) 쪽으로
RED_PULL = 0.5


def _close(a, b, t=28):
    return abs(a[0] - b[0]) + abs(a[1] - b[1]) + abs(a[2] - b[2]) <= t


def dedither(im):
    """바둑판 디더링 → 중간색. 외곽선(투명과 맞닿은 점)은 건드리지 않음."""
    im = im.convert('RGBA'); src = im.load(); out = im.copy(); dst = out.load()
    w, h = im.size
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            p = src[x, y]
            if p[3] < 200: continue
            nb = [src[x + 1, y], src[x - 1, y], src[x, y + 1], src[x, y - 1]]
            if any(n[3] < 200 for n in nb): continue
            if any(_close(p, n, 18) for n in nb): continue          # 이웃과 같은 색이면 디더링 아님
            if not all(_close(nb[0], n) for n in nb[1:]): continue  # 이웃끼리 비슷해야 바둑판
            m = [sum(n[i] for n in nb) / 4 for i in range(3)]
            # 너무 다르면(외곽선·하이라이트 한 점) 그대로 — 디더링은 두 이웃 색 사이 차이가 작음
            if sum(abs(p[i] - m[i]) for i in range(3)) > 120: continue
            dst[x, y] = tuple(int(round((p[i] + m[i]) / 2)) for i in range(3)) + (p[3],)
    return out


def _grade_px(r, g, b):
    hh, s, v = colorsys.rgb_to_hsv(r / 255, g / 255, b / 255)
    if 90 / 360 <= hh <= 170 / 360 and s > 0.15:
        hh = hh + (GREEN_TO - hh) * GREEN_PULL
    elif hh < 28 / 360 and s > 0.2:
        hh = hh + (RED_TO - hh) * RED_PULL
    s *= SAT
    v = v * (1 - LIFT) + LIFT
    r2, g2, b2 = colorsys.hsv_to_rgb(hh, s, v)
    return tuple(max(0, min(255, int(round(c * 255 * k)))) for c, k in zip((r2, g2, b2), WARM))


def grade(im):
    im = im.convert('RGBA'); px = im.load(); cache = {}
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a == 0: continue
            key = (r, g, b)
            if key not in cache: cache[key] = _grade_px(r, g, b)
            px[x, y] = cache[key] + (a,)
    return im


def village_look(im):
    return grade(dedither(im))
