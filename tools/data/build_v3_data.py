"""기획 v3-M1 데이터 생성: guests.json(24명) · furniture.json(30개 + 테이블) · menus.json · stations.json · config.json · texts_ko.json 보충.
원본: docs/design/guests_v1.json(손님 설계), tools/design/furniture_px.py(가구 이름·태그). 수치는 docs/game-design-v3.md 8장 초안.
사용: 저장소 루트에서 python3 tools/data/build_v3_data.py
"""
import json, os, re, sys
sys.path.insert(0, 'tools/design')
import furniture_px as fp

D = 'Assets/Resources/Data/'
dump = lambda name, obj: json.dump(obj, open(D + name, 'w'), ensure_ascii=False, indent=2)
SRC = '기획 v3 초안 (docs/game-design-v3.md 8장). 경제 모델 엑셀은 v3-M1 플레이 후 다시 만듦'

# ---------------- 손님 24명: 테마·좋아하는 소품만 남김
gv1 = json.load(open('docs/design/guests_v1.json'))
# 손님 단계적 등장 (2026-11-04): 무리마다 8종 동물이 한 마리씩, 테마는 3·3·2 정도로. 친구 수(config.guestStages)로 다음 무리가 옴
GUEST_STAGE = {
    'dog_a': 0, 'squirrel_b': 0, 'bear_b': 0, 'rabbit_a': 0, 'cat_a': 0, 'owl_c': 0, 'penguin_a': 0, 'hedgehog_c': 0,
    'dog_c': 1, 'squirrel_a': 1, 'rabbit_b': 1, 'owl_a': 1, 'cat_c': 1, 'bear_c': 1, 'penguin_b': 1, 'hedgehog_a': 1,
    'dog_b': 2, 'squirrel_c': 2, 'rabbit_c': 2, 'owl_b': 2, 'cat_b': 2, 'bear_a': 2, 'penguin_c': 2, 'hedgehog_b': 2,
}
guests = [{'id': g['id'], 'species': g['species'], 'nameKey': 'guest.' + g['id'], 'theme': g['theme'],
           'favorite': g['prop'], 'unlockStage': GUEST_STAGE[g['id']]} for g in gv1]
dump('guests.json', {'_source': SRC, 'guests': guests})

# ---------------- 가구 30개 + 테이블
TAG = {'식물': 'plant', '책': 'book', '쿠션': 'cushion', '꽃': 'flower', '음악': 'music', '간식': 'snack'}
THEME = {'숲속': 'forest', '바다': 'ocean', '레트로': 'retro'}
SEATS = {'basic_chair': 40, 'mushroom_stool': 70, 'beanbag': 90, 'shell_cushion': 90}
furniture, names = [], {}
for fid, name, tags, _ in fp.MODELS:
    parts = re.split(r'[·]', tags)
    tag = next((TAG[p] for p in parts if p in TAG), '')
    theme = next((THEME[p] for p in parts if p in THEME), '')
    seat = fid in SEATS
    price = SEATS.get(fid) or (60 if not tag and not theme else 90 if not theme or not tag else 140)
    # 분위기 점수(M2): 장식은 가격에 비례(60→3, 90→4, 140→6), 좌석은 1(쿠션류 2)
    atmos = (2 if fid in ('beanbag', 'shell_cushion') else 1) if seat else round(price / 22)
    furniture.append({'id': fid, 'nameKey': 'furn.' + fid, 'kind': 'seat' if seat else 'decor',
                      'tag': tag, 'theme': theme, 'price': price, 'atmosphere': atmos, 'unlockStage': 0})
    names['furn.' + fid] = name
# 상위 가구(v3-M3): 코인 + 그 테마 재화(큰 것 30, 작은 것 20 — 처음 12/8은 재화가 넘쳐 4.5분에 첫 구매). 분위기 크게 + 특수 효과 하나씩 (game-design-v3.md 7장)
PREMIUM = {   # id: (코인, 재화, 분위기, 효과, 값)
    'fireplace':      (300, 30, 14, 'eat_seconds', 1),          # 따뜻해서 금방 먹고 일어남 → 회전
    'sailboat_model': (300, 30, 14, 'fast_serve_seconds', 3),   # 빠른 서빙 시간 +3초
    'neon_sign':      (300, 30, 14, 'eat_seconds', 1),
    'log_deco':       (200, 20, 10, 'dish_tip', 1),              # 그릇 팁 +1
    'lifebuoy_deco':  (200, 20, 10, 'dish_tip', 1),
    'retro_clock':    (200, 20, 10, 'fast_serve_seconds', 3),
}
for f in furniture:
    if f['id'] in PREMIUM:
        c, t, a, e, v = PREMIUM[f['id']]
        f.update({'price': c, 'tokenCost': t, 'atmosphere': a, 'effect': e, 'effectValue': v})
    else:
        f.update({'tokenCost': 0, 'effect': '', 'effectValue': 0})
# 벽 장식·테이블 소품(v3-M5, tools/design/decor_px.py): 바닥을 차지하지 않음, 분위기는 바닥 장식보다 작게(1~3)
import decor_px as dpx
for fid, name, kind, tag, theme, price, atmos, _ in dpx.DECOR:
    furniture.append({'id': fid, 'nameKey': 'furn.' + fid, 'kind': kind, 'tag': tag, 'theme': theme, 'price': price,
                      'atmosphere': atmos, 'tokenCost': 0, 'effect': '', 'effectValue': 0, 'unlockStage': 0})
    names['furn.' + fid] = name
# v4 새 가구 27개 (2026-11-07, tools/design/new_furniture_v4.py — 임시 그림은 비슷한 가구 색 돌린 것, Gemini 묶음 7~9로 바꿈)
import new_furniture_v4 as nfv
for fid, name, kind, tag, theme, price, tok, atmos, *_ in nfv.NEW:
    furniture.append({'id': fid, 'nameKey': 'furn.' + fid, 'kind': kind, 'tag': tag, 'theme': theme, 'price': price,
                      'atmosphere': atmos, 'tokenCost': tok, 'effect': '', 'effectValue': 0, 'unlockStage': 0})
    names['furn.' + fid] = name
furniture.insert(0, {'id': 'table', 'nameKey': 'furn.table', 'kind': 'table', 'tag': '', 'theme': '', 'price': 120, 'atmosphere': 1, 'tokenCost': 0, 'effect': '', 'effectValue': 0, 'unlockStage': 0})
names['furn.table'] = '카페 테이블'
# 테이블 세트 (2026-11-04, 사용자 제안): 테이블 + 의자를 한 덩어리로. 2인 = 뒤쪽 의자 2개(테이블·화면 쪽을 봄 → 앞을 보는 손님 그림과 맞음),
# 4인 = + 앞쪽 등받이 없는 스툴 2개(등받이가 손님을 가리지 않게). 놓기·옮기기·보관이 세트째. 세트 의자는 테이블을 바라보는 그림으로.
# (탑다운, 2026-11-04) 긴 테이블(가로 두 칸) + 테이블 뒤(벽 쪽) 의자 2개 = 손님이 테이블 뒤에서 화면을 보고 앉음.
# 4인 = + 양옆 의자 2개(테이블 쪽을 봄). 예전 쿼터뷰 세트(왼쪽·뒤 의자, 앞 스툴)는 git 기록에.
SETS = [
    {'id': 'table_set2', 'name': '2인 테이블 세트', 'price': 180, 'extraTables': [{'id': '', 'dx': 1, 'dy': 0}],
     'chairs': [{'id': 'basic_chair', 'dx': 0, 'dy': -1}, {'id': 'basic_chair', 'dx': 1, 'dy': -1}]},
    {'id': 'table_set4', 'name': '4인 테이블 세트', 'price': 250, 'extraTables': [{'id': '', 'dx': 1, 'dy': 0}],
     'chairs': [{'id': 'basic_chair', 'dx': 0, 'dy': -1}, {'id': 'basic_chair', 'dx': 1, 'dy': -1},
                {'id': 'basic_chair', 'dx': -1, 'dy': 0}, {'id': 'basic_chair', 'dx': 2, 'dy': 0}]},
]
for i, st in enumerate(SETS):
    furniture.insert(1 + i, {'id': st['id'], 'nameKey': 'furn.' + st['id'], 'kind': 'table', 'tag': '', 'theme': '', 'price': st['price'],
                             'atmosphere': 1, 'tokenCost': 0, 'effect': '', 'effectValue': 0, 'chairs': st['chairs'], 'extraTables': st['extraTables'], 'unlockStage': 0})
    names['furn.' + st['id']] = st['name']
# 정원 가구 (C안, 2026-11-05): 정원 빈터에만 놓음. 분위기·테마에 더해짐(좌석·좋아하는 것과는 무관). 그림은 tools/design/outdoor_px.py GARDEN_DRAW
# (id, 이름, 테마, 코인, 재화, 분위기) — 바닥 장식(2~5)과 비슷한 분위기, 칸을 안 먹는 대신 빈터 수(6)로 제한. 재화 가구 3종은 테마 마지막 목표.
GARDEN = [
    ('flower_patch', '꽃밭', 'forest', 300, 0, 3), ('veggie_patch', '텃밭', 'forest', 250, 0, 2),
    ('camp_tent', '캠핑 텐트', 'forest', 700, 0, 4), ('swing_tree', '그네 나무', 'forest', 900, 20, 6),
    ('birdbath', '새 물그릇', '', 200, 0, 2),
    ('shell_fountain', '조개 분수', 'ocean', 650, 0, 4), ('surf_rack', '서핑보드 거치대', 'ocean', 450, 0, 3),
    ('beach_chairs', '비치 의자', 'ocean', 400, 0, 3), ('lighthouse', '작은 등대', 'ocean', 1000, 20, 6),
    ('fruit_stall', '과일 노점', 'retro', 600, 0, 4), ('vintage_bike', '빈티지 자전거', 'retro', 450, 0, 3),
    ('campfire', '모닥불', 'retro', 500, 0, 3), ('food_truck', '레트로 푸드트럭', 'retro', 1200, 20, 7),
]
for gid, name, theme, price, tok, atm in GARDEN:
    furniture.append({'id': gid, 'nameKey': 'furn.' + gid, 'kind': 'garden', 'tag': '', 'theme': theme, 'price': price,
                      'atmosphere': atm, 'tokenCost': tok, 'effect': '', 'effectValue': 0, 'unlockStage': 0})
    names['furn.' + gid] = name
# 텃밭 (2026-11-05, 사용자 "재배·수확으로 재화 쓸 곳"): 정원 빈터에 놓는 재배 밭. 밭은 코인으로 한 번 사고, 심을 때마다 씨앗(테마 재화, 밀은 코인)
# (id, 이름, 테마, 밭 코인, 분위기, 재료, 자라는 초, 씨앗 값, 씨앗이 재화인지)
CROPS = [
    ('strawberry_patch', '딸기밭', 'forest', 400, 2, 'strawberry', 180, 8, True),
    ('tea_field', '찻잎 밭', 'ocean', 400, 2, 'tea_leaf', 150, 8, True),
    ('coffee_tree', '커피나무', 'retro', 500, 2, 'coffee_bean', 210, 8, True),
    ('wheat_field', '밀밭', '', 300, 1, 'flour', 120, 30, False),
]
for gid, name, theme, price, atm, crop, grow, seed, tok in CROPS:
    furniture.append({'id': gid, 'nameKey': 'furn.' + gid, 'kind': 'garden', 'tag': '', 'theme': theme, 'price': price,
                      'atmosphere': atm, 'tokenCost': 0, 'effect': '', 'effectValue': 0, 'unlockStage': 0,
                      'crop': crop, 'growSeconds': grow, 'seedCost': seed, 'seedTokens': tok})
    names['furn.' + gid] = name
dump('furniture.json', {'_source': SRC, '_kinds': 'table = 테이블(상하좌우에 붙은 좌석을 살림) / seat = 손님이 앉는 자리(테이블 옆에 있어야 함) / decor = 장식 / wall = 벽 장식 / tabletop = 테이블 소품 / garden = 정원 빈터 가구(C안)', 'furniture': furniture})

# ---------------- 메뉴·조리 기구
dump('menus.json', {'_source': SRC, 'menus': [
    {'id': 'coffee', 'nameKey': 'menu.coffee', 'price': 10, 'station': 'coffee_machine', 'cookSeconds': 4, 'unlockStage': 0},
    {'id': 'tea', 'nameKey': 'menu.tea', 'price': 12, 'station': 'teapot', 'cookSeconds': 5, 'unlockStage': 0},
    # v6 영업 새 메뉴 (2026-11-11): unlockStage 99 = 예전 모드(v3 주문표·v4 주방)에는 안 나옴. 영업에서 여는 소문은 config.shift.menus의 unlockHearts
    {'id': 'muffin', 'nameKey': 'menu.muffin', 'price': 16, 'station': 'oven', 'cookSeconds': 6, 'unlockStage': 99},
    {'id': 'hot_choco', 'nameKey': 'menu.hot_choco', 'price': 18, 'station': 'coffee_machine', 'cookSeconds': 4, 'unlockStage': 99},
    {'id': 'pie', 'nameKey': 'menu.pie', 'price': 20, 'station': 'oven', 'cookSeconds': 6, 'unlockStage': 99},
    # 둘째 주 후반 (2026-11-20): 2주 봇에서 11일째 뒤로 새로 열리는 게 거의 없었음
    {'id': 'waffle', 'nameKey': 'menu.waffle', 'price': 22, 'station': 'oven', 'cookSeconds': 6, 'unlockStage': 99},
    {'id': 'matcha_latte', 'nameKey': 'menu.matcha_latte', 'price': 21, 'station': 'coffee_machine', 'cookSeconds': 4, 'unlockStage': 99},
    {'id': 'cookie', 'nameKey': 'menu.cookie', 'price': 15, 'station': 'oven', 'cookSeconds': 6, 'unlockStage': 0},
    # 레시피(v3-M3): 첫 기구 → 토핑대. 토핑대를 들이면 주문에 나옴. 단계마다 +3초 (8장)
    {'id': 'latte', 'nameKey': 'menu.latte', 'price': 28, 'station': 'coffee_machine', 'cookSeconds': 4,
     'steps': [{'station': 'topping', 'seconds': 3}], 'unlockStage': 0, 'ingredient': 'coffee_bean'},
    {'id': 'fruit_tea', 'nameKey': 'menu.fruit_tea', 'price': 30, 'station': 'teapot', 'cookSeconds': 5,
     'steps': [{'station': 'topping', 'seconds': 3}], 'unlockStage': 0, 'ingredient': 'tea_leaf'},
    {'id': 'strawberry_cake', 'nameKey': 'menu.strawberry_cake', 'price': 40, 'station': 'oven', 'cookSeconds': 6,
     'steps': [{'station': 'topping', 'seconds': 3}], 'unlockStage': 0, 'ingredient': 'strawberry'},
    # ingredient(v4 레시피 재료, 2026-11-08 사용자 '윗단계 메뉴만'): 마을 주방이 하나 만들기 시작할 때 창고 재료 1개를 씀. 기본 메뉴는 재료 없이.
]})
dump('stations.json', {'_source': SRC, 'stations': [
    {'id': 'coffee_machine', 'nameKey': 'station.coffee_machine', 'icon': 'station_coffee', 'slots': 1},
    {'id': 'teapot', 'nameKey': 'station.teapot', 'icon': 'station_teapot', 'slots': 1},
    {'id': 'oven', 'nameKey': 'station.oven', 'icon': 'station_oven', 'slots': 1},
    # 토핑대(v3-M3): 우유 거품·과일·크림을 올리는 마지막 단계. 세 레시피가 함께 써서 붐빔 = 순서 판단
    {'id': 'topping', 'nameKey': 'station.topping', 'icon': 'station_topping', 'slots': 1, 'price': 300},
]})
if os.path.exists(D + 'upgrades.json'): os.remove(D + 'upgrades.json')   # v1 도구 업그레이드 표 — v3-M4에서 새로

# ---------------- 설정
cfg = {
    '_source': SRC,
    'grid': {'width': 8, 'height': 8},
    'expansion': {'_note': '바닥 확장(v3-M4, 2026-11-04 8×8 시작으로): 8×8에서 시작해 10×10, 12×12로 (6×6은 너무 좁아 보여 없앰). 화면은 높이에 맞게 확대하고 넘친 좌우는 끌어서 봄. 앞쪽(입구 쪽)으로 넓어지고 카메라가 물러남. 코인이 넘치던 문제(sim-report)의 큰 목표',
                  'sizes': [8, 10, 12], 'costs': [0, 1500, 5000],
                  '_costNote': 'v6 영업(2026-11-10): 4,000 · 15,000 → 1,500 · 5,000. 한 판 400~700코인이라 40판 봇이 한 번도 못 넓혔고, 직원이 다 모인 뒤 처음 크기에선 놓침 0이 이어져 심심했음. 넓히면 손님이 더 와서(shift.floorArrival) 다시 바빠짐',
                  '_tdNote': '탑다운(2026-11-04, 사용자 결정): 가로 7칸 고정, 깊이 10 → 14 → 18 (입구 쪽으로 깊어짐). 화면 폭에 맞추고 위아래로 끌어 봄',
                  'widths': [7, 7, 7], 'depths': [10, 14, 18]},
    'sideWalls': False,
    'stationUpgrade': {'_note': '조리 기구 레벨 1~10 (긴 성장 곡선, 2026-11-04 — 처음 1~5는 35분에 끝남): 비용 150 × 2^(L-1), 레벨마다 제조 7% 빨리·첫 기구 메뉴 가격 +15%, 3·7레벨에 한 칸씩',
                       'costs': [round(150 * 2.0 ** i / 10) * 10 for i in range(9)], 'cookSpeedPerLevel': 0.07, 'priceBonusPerLevel': 0.15,
                       'extraSlotLevel': 3, 'secondExtraSlotLevel': 7},
    'staff': [
        {'id': 'busser', 'nameKey': 'staff.busser', 'icon': 'staff_busser', 'job': 'dish', 'hireCost': 500, 'requires': '',
         'intervals': [2.5, 2.1, 1.8, 1.5, 1.25, 1.05, 0.9, 0.75], 'levelCosts': [round(300 * 2.0 ** i / 10) * 10 for i in range(7)]},
        {'id': 'server', 'nameKey': 'staff.server', 'icon': 'staff_server', 'job': 'serve', 'hireCost': 800, 'requires': '',
         'intervals': [2.2, 1.8, 1.5, 1.3, 1.1, 0.95, 0.85, 0.75], 'levelCosts': [round(600 * 2.0 ** i / 10) * 10 for i in range(7)]},
        {'id': 'cook', 'nameKey': 'staff.cook', 'icon': 'staff_cook', 'job': 'start', 'hireCost': 2000, 'requires': 'server',
         'intervals': [2.2, 1.8, 1.5, 1.3, 1.1, 0.95, 0.85, 0.75], 'levelCosts': [round(1200 * 2.0 ** i / 10) * 10 for i in range(7)]},
    ],
    '_staffNote': '직원(v3-M4): 그릇 알바(빈 그릇만, 싸고 언제든) · 서빙 알바(선반 완성품 서빙 + 할 일 없으면 빈 그릇) → 주방 알바(주문표를 기구에 넣기, 고용하면 오프라인 수익). 후반 손 부담(LateGameLoadSim): 서빙·주방 간격을 3.0→0.85에서 2.2→0.75로 초반 레벨부터 빠르게 — 중반에 분당 30번만 눌러도 수입 67%→84%, 안 눌러도 35%→50%',
    'favoriteRadius': 1,
    'guest': {'arrivalIntervalSeconds': 4.0, 'walkInSeconds': 2.5, 'eatSeconds': 10, 'maxWaitingOrders': 6,
              'patienceSeconds': 90, 'patienceWarnRatio': 0.7},   # 2026-11-06 사용자: 서빙 못 받으면 돌아감 (벌점 없음, 그 손님 코인만 없음)   # 분위기 0일 때. 6초는 좌석이 놀아서 줄임 (PacingSimTests)
    'atmosphere': {'_note': '분위기 점수 = 놓인 가구·테이블의 atmosphere 합. 점점 덜 오르는 곡선: 도착 간격 = 하한 + (기본−하한)×half/(half+점수), 팁 = 최대×점수/(half+점수). 처음 직선식은 5분 만에 상한(PacingSim)이라 바꿈',
                   'minIntervalSeconds': 2.2, 'intervalHalfPoints': 60, 'maxTip': 0.4, 'tipHalfPoints': 100},
    'seatScaling': {'_note': '좌석 4개 넘으면 도착 간격 × (4/좌석)^0.35 (하한 0.6초), 기구에 안 넣은 주문 6개면 새 손님 안 옴(guest.maxWaitingOrders). 지수 0.5는 후반 밀린 주문 평균 12라 줄임. 없을 땐 30분 시뮬에서 17석 중 6석만 차서 의자가 쓸모없었음 (v3-M4)',
                    'refSeats': 4, 'exponent': 0.35, 'minIntervalSeconds': 0.6},
    'themeWeightPerItem': 0.6,
    '_themeNote': '손님 등장 가중치 = 1 + (그 손님 테마 가구 수 × themeWeightPerItem)',
    'service': {'fastServeSeconds': 15, 'fastServeTipRate': 0.2, 'shelfSlots': 3,
                'dishTipCoins': 2, 'dishAutoClearSeconds': 12},
    'affection': {'_note': '호감도(v3-M3): 누적 하트 0/20/120 → 처음 보는 손님/친구/단짝. 방문(서빙)마다 하트 = 기본 1 + 빠른 서빙 1 + 좋아하는 소품 근처 1. 친구부터 방문마다 그 손님 테마 재화 1(단짝 2). 0/5/20은 30분 플레이 시뮬에서 1.4분 만에 첫 친구·단짝 23명이라 늘림(첫 친구 5분, 첫 상위 가구 9.5분, 첫 단짝 약 30분). 손님 단계적 등장으로 한 명당 방문이 잦아져 15/80 → 20/180 (단짝이 부지런 봇 40~100분에 나눠 생김)',
                  'levelHearts': [0, 20, 180], 'tokensPerVisit': [0, 1, 1], 'tokenEveryVisits': 2, '_tokenNote': '재화는 친구·단짝 방문 2번에 1개(2026-11-06, 시뮬: 매번 주면 240분에 3,500개 남고 계속 쌓임, 3번마다는 재화 정원 가구 하나를 못 삼 → 2번)', 'heartBase': 1, 'heartFast': 1, 'heartFavorite': 1},
    'minEatSeconds': 4, 'maxFastServeSeconds': 30,
    'guestStages': {'_note': '손님 단계적 등장: 처음 8명 → 카페 소문(누적 하트) 1800이면 +8명 → 3300이면 +8명 (guests.json unlockStage). 친구 수 4/10으로는 3분·8분 만에 열려서 누적 하트로. 2026-11-07 v4 봇 시뮬: 600/2000은 2일째·5일째(소문 하루 약 480) → 2주 템포로 4일째·7일째', 'heartsNeeded': [0, 600, 2400]},
    'rush': {'_note': '러시 타임: 2분 30초부터 4분마다 45초 동안 손님이 몰림(도착 간격 ×0.4, 하한 0.8초), 결제 팁 +20%. 5초 전 예고. 부지런한 플레이어의 바쁜 정점(손맛 시뮬 제안 4)',
             'firstAtSeconds': 150, 'everySeconds': 240, 'durationSeconds': 45, 'warnSeconds': 5,
             'arrivalMultiplier': 0.4, 'minIntervalSeconds': 0.8, 'tipBonus': 0.2},
    'shift': {'_note': 'v6 영업 1분 확인판(docs/game-design-v6.md 10장, 2026-11-09): 손님은 알아서 앉아 바로 주문 · 사장님은 나르기 + 음료 내리기(머신 앞 꾹 → 선에 맞춰 떼기, 주문이 있을 때만) · 쿠키는 주방이 만들어 픽업대에 · 그릇은 지나가며 치움. 인내심 초록에 주면 콤보 +1, 빨강이면 끊기고 팁 없음. 수치는 초안 — 진성이 3판 해 보고 맞춤',
              'enabled': True, 'shiftSeconds': 90,
              '_wavesNote': '4-5 템포 표를 1분 확인판 길이로: 열기 1명씩 → 보통 1~2명 → 1분 뒤 몰림(자리가 다 차게) → 마무리(새 손님 없음)',
              'waves': [
                  {'id': 'open', 'from': 0, 'to': 15, 'every': 7, 'firstAfter': 1.5, 'groupMin': 1, 'groupMax': 1},
                  {'id': 'normal', 'from': 15, 'to': 58, 'every': 8, 'firstAfter': 3, 'groupMin': 1, 'groupMax': 2},
                  {'id': 'rush', 'from': 58, 'to': 74, 'every': 7, 'firstAfter': 0.5, 'groupMin': 2, 'groupMax': 3, 'rush': True},
              ],
              'doorSlots': 3, 'guestCellsPerSecond': 3, 'walkInGrace': 12,
              'patienceSeconds': 30, 'patienceGreen': 0.55, 'patienceRed': 0.25, 'favoritePatience': 1.3,
              'eatSeconds': 8, 'ownerCellsPerSecond': 3.4, 'actionSeconds': 0.25, 'hands': 2,
              'pourPerSecond': 0.5, 'pourLine': 0.75, 'pourPerfectBand': 0.05, 'pourGoodBand': 0.2, 'pourOverflow': 1.0, 'pourSpillSeconds': 0.6,
              '_levelNote': '기구 레벨이 영업에 닿음(2026-11-10, 기획 v6 6장): 머신 레벨마다 완벽 폭 +1%p(±5% → 상한 ±12%, Lv8) · 오븐 레벨마다 주방 7% 빨리(stationUpgrade.cookSpeedPerLevel) · 값 +15%는 예전 그대로. coinsOnly = 테마 재화 안 씀(8장 "재화는 코인 하나")',
              'pourBandPerLevel': 0.01, 'pourPerfectBandMax': 0.12, 'machineStation': 'coffee_machine', 'kitchenStation': 'oven', 'coinsOnly': True,
              'kitchenSlots': 2, 'pickupSlots': 4,
              'tipRate': 0.5, 'perfectAccuracy': 1.5, 'goodAccuracy': 1.0, 'yellowTip': 0.5, 'comboTipStep': 0.1, 'comboTipMax': 1.0,
              'comboFx': [5, 10, 20], 'starCoins': [150, 260, 380],
              '_starNote': '별 = 목표 3개(2026-11-10, 사용자 "추천하는 방식으로"): 코인 기준(150·260·380)은 3판부터 늘 별 3 → 놓친 손님 1명 이하 · 최고 콤보 6 이상 · 완벽 4잔 이상. 사람 어림 봇 첫 판 평균: 놓침 1.1 · 콤보 5.7 · 완벽 3.2 → 별 1~2에서 시작',
              'starGoals': {'enabled': True, 'maxMissed': 1, 'combo': 6, 'perfects': 4},
              '_staffNote': '영업 직원(2026-11-10, 기획 5장): 치우기 = 그릇 · 서빙 = 픽업대 음식만(음료는 사장님). 고용·레벨 값은 config.staff(busser 500 · server 800). look = 직원 그림이 올 때까지 쓰는 손님 그림. floorArrival = 넓힌 카페일수록 손님이 자주 옴(간격 배수) — 직원 없이 넓히면 손이 모자람',
              'staff': [{'id': 'busser', 'job': 'clean', 'look': 'hedgehog_b'}, {'id': 'server', 'job': 'serve', 'look': 'squirrel_b'},
                        {'id': 'cook', 'job': 'pour', 'look': 'owl_b', 'nameKey': 'staff.barista'}],
              '_baristaNote': '바리스타 보조(2026-11-10, 기획 5장 세 번째 직원 — 예전 주방 알바 자리·값 2,000·서빙 알바 다음): 머신 옆에서 음료를 baristaSeconds초에 한 잔, 늘 좋음. 음료를 사장님만 내려서 넓혀도 벌이가 319 → 336 → 350에서 막혔음',
              'baristaSeconds': 6,
              'staffSpeedRatio': 0.6, 'staffSpeedPerLevel': 0.05, 'staffSpeedMax': 0.9, 'staffActionSeconds': 0.5, 'staffTipRate': 0.5,
              'floorArrival': [1.0, 0.78, 0.7],
              '_repNote': '영업 모드 소문 목표(2026-11-11 2주 봇: 소문이 하루 약 340 — 4일 900 · 7일 1,950 · 10일 3,100 · 14일 4,800). 예전 값은 마을 모드 기준(가구 묶음 3,300·5,600·8,000 · 모자 10,000~)이라 가구 18종·모자가 2주 안에 안 열렸음. 이틀에 하나쯤 열리게: 모자 400 → 손님 무리 600 → 숲+ 1,100 → 모자 1,500 → 바다+ 2,000 → 손님 무리 2,400 → 모자 2,800 → 레트로+ 3,300 → 모자 3,900 → 그 뒤 1,200마다 코인 선물',
              'tierHearts': [1100, 2000, 3300], 'celebrationHearts': [400, 1500, 2800, 3900], 'celebrationEvery': 1200, 'celebrationCoins': 500,
              '_menuUnlockNote': '새 메뉴 해금(2026-11-11, 사용자 "새 메뉴 해금 추천대로"): 2주 봇에서 5일째 뒤로 영업이 같은 판 → 소문으로 기본 메뉴가 늘어남. 머핀 250(2일) · 홍차 850(4일) · 애플파이 1,800(6~7일) · 핫초코 3,000(10일) · 와플 3,600(11~12일) · 말차 라떼 4,300(13일, 2026-11-20 둘째 주 후반). 음식 → 음료 번갈아: 음료는 사장님 손이라 음료 비율이 절반을 넘으면(홍차·핫초코를 먼저 열었더니 7~10일째 놓침 4.5 · 별 1.3) 너무 벅참. 값은 뒤로 갈수록 조금씩 높게',
              'menus': [{'id': 'coffee', 'pour': True, 'cupColor': '#6B4226'}, {'id': 'cookie', 'pour': False, 'kitchenSeconds': 6},
                        {'id': 'muffin', 'pour': False, 'kitchenSeconds': 6, 'unlockHearts': 250}, {'id': 'tea', 'pour': True, 'unlockHearts': 850, 'cupColor': '#C98A2E'},
                        {'id': 'pie', 'pour': False, 'kitchenSeconds': 8, 'unlockHearts': 1800}, {'id': 'hot_choco', 'pour': True, 'unlockHearts': 3000, 'cupColor': '#4A2C18'},
                        {'id': 'waffle', 'pour': False, 'kitchenSeconds': 8, 'unlockHearts': 3600}, {'id': 'matcha_latte', 'pour': True, 'unlockHearts': 4300, 'cupColor': '#7FA65A'},
                        {'id': 'latte', 'pour': True, 'ingredient': 'coffee_bean', 'cupColor': '#B98A5E'}, {'id': 'fruit_tea', 'pour': True, 'ingredient': 'tea_leaf', 'cupColor': '#E58A7A'},
                        {'id': 'strawberry_cake', 'pour': False, 'kitchenSeconds': 8, 'ingredient': 'strawberry'}],
              '_gardenNote': '정원(2026-11-09, 사용자 "1, 2 같이 진행하는 건? 그래야 게임성이 있을 것 같은데"): 영업 사이에 밭 3칸에 심음(코인) → 영업 판 수로 자람 → 수확 = 재료(재료마다 최대 9) → 오늘의 특별 메뉴(주문 하나에 재료 하나, 손님 35%가 시킴). 실제 시간으로 안 자람',
              '_gardenTuneNote': '2026-11-09 봇 8판(느긋 봇): 상한 5·씨앗 25/40/50이면 판당 순이익이 정원 없을 때와 같았음(273 vs 274) — 수확의 절반이 상한에 버려지고 씨앗 값이 나머지를 먹음 → 상한 9(밭 3칸 한 번 수확), 씨앗 10/20/25',
              'specialChance': 0.35, 'plots': 3, 'ingredientCap': 9,
              'crops': [{'id': 'tea_field', 'nameKey': 'crop.tea_field', 'ingredient': 'tea_leaf', 'shifts': 1, 'yield': 2, 'seedCost': 10},
                        {'id': 'strawberry_patch', 'nameKey': 'crop.strawberry_patch', 'ingredient': 'strawberry', 'shifts': 2, 'yield': 3, 'seedCost': 20},
                        {'id': 'coffee_tree', 'nameKey': 'crop.coffee_tree', 'ingredient': 'coffee_bean', 'shifts': 3, 'yield': 4, 'seedCost': 25}],
              'stations': [{'station': 'coffee_machine', 'role': 'machine', 'x': 2, 'y': 0},
                           {'station': 'counter', 'role': 'counter', 'x': 3, 'y': 0},
                           {'station': 'pickup', 'role': 'pickup', 'x': 4, 'y': 0},
                           {'station': 'oven', 'role': 'kitchen', 'x': 5, 'y': 0}]},
    'cafeV6': (lambda c: {'_note': "v6 '마을 속 카페'(2026-11-09, 사용자 \"그렇게 진행하자\"): Gemini 배경 그림 기준 바닥·카운터 기구 칸. 숫자는 tools/design/gem_cafe_v6.py가 만든 Data/cafe_v6.json에서 옮김. 끄면 예전 v4 카페 방",
                          'enabled': True, 'depths': [d['rows'] for d in c['depths']], 'stations': c['stations'], 'blocked': c['blocked'],
                          'duskFrom': 50, 'duskFull': 72})(json.load(open(D + 'cafe_v6.json', encoding='utf-8'))),
    'shop': {'_note': '운영 모드 가게 값 배수(2026-11-08, 사용자 "응, 맞춰줘"): OpsPlaySim 14일 봇이 번 175만 중 가구에 6,400 — 장식이 30~1,200코인이라 꾸미기가 코인 목표가 못 됨. 의자·테이블·테이블 세트(좌석 → 손님·소문)는 그대로 두어 소문 템포를 안 건드리고 장식·벽·테이블 소품·정원·벽지만 곱함. 마을 모드(v4)는 공방 값을 씀',
             'decorMultiplier': 70, 'premiumMultiplier': 50, 'interiorMultiplier': 15,
             '_shiftNote': 'v6 영업 모드 값(2026-11-10 전체 점검): 한 판 300~500코인인데 ×70이면 가장 싼 장식이 2,100(6판) — 봇 40판에서 3판부터 넓히기(4,000)까지 살 게 없고 코인만 쌓였음. ×6이면 장식 180~840(한두 판에 하나), 상위 가구는 재화 없이 코인만 ×12 = 2,400~3,600(대여섯 판 목표)',
             'shiftDecorMultiplier': 6, 'shiftPremiumMultiplier': 20,
             '_sellNote': '되팔기(2026-11-08, 사용자 "자리 문제 고쳐줘"): 카페 바닥이 장식 42종쯤에서 꽉 차 상위 가구를 들일 자리가 없었음 → [회수] 후 보관함에서 [팔기] = 가게 값 × sellRatio, 재화는 안 돌려줌', 'sellRatio': 0.5},
    'start': {
        'coins': 30,
        '_note': '시작 카페(8×8): 2인 테이블 세트 2개(좌석 4) + 장식 2개. 좌표 = 바닥 칸 (x, y) = 테이블 칸',
        'tables': [],
        '_tableSetsNote': 'v6(2026-11-09): 테이블을 내려(y 3 → 4, 마을 속 카페는 카운터가 1줄까지 덮어 → 6) 카운터 앞 통로 2줄 — 사장님 길 바로 앞에 의자 줄이 있으면 손님 머리와 사장님이 겹쳤음 (사용자 "사장 엉덩이랑 손님 얼굴이 겹치네")',
        'tableSets': [{'id': 'table_set2', 'x': 1, 'y': 6}, {'id': 'table_set2', 'x': 4, 'y': 6}],
        'furniture': [{'id': 'monstera', 'x': 0, 'y': 0}, {'id': 'wildflower', 'x': 6, 'y': 0}],
        '_wallsNote': '시작 벽 장식: 뒷벽 x번째 칸 (y = -1). 탑다운은 뒷벽 한 면만',
        'walls': [{'id': 'menu_board', 'x': 1, 'y': -1}, {'id': 'small_window', 'x': 3, 'y': -1},
                  {'id': 'wall_clock', 'x': 5, 'y': -1}, {'id': 'mug_shelf', 'x': 6, 'y': -1}],
    },
    # ---- v3-M5 하우징 (game-design-v3.md 11장)
    '_interiorNote': '인테리어 = 벽지 + 바닥 한 벌. 그림은 export_room.py가 만듦(카페 room_bg_{크기}[_{id}], 집 home_bg_{id}). 테마 인테리어는 그 테마 가구 2개만큼 손님 가중치',
    'interiors': [
        {'id': 'basic', 'nameKey': 'interior.basic', 'theme': '', 'price': 0, 'tokenCost': 0, 'atmosphere': 0, 'bonusThemeItems': 0},
        {'id': 'forest', 'nameKey': 'interior.forest', 'theme': 'forest', 'price': 800, 'tokenCost': 15, 'atmosphere': 8, 'bonusThemeItems': 2},
        {'id': 'ocean', 'nameKey': 'interior.ocean', 'theme': 'ocean', 'price': 800, 'tokenCost': 15, 'atmosphere': 8, 'bonusThemeItems': 2},
        {'id': 'retro', 'nameKey': 'interior.retro', 'theme': 'retro', 'price': 800, 'tokenCost': 15, 'atmosphere': 8, 'bonusThemeItems': 2},
    ],
    '_setNote': '테마 세트: 같은 공간(카페 또는 집)에 5개를 모두 놓으면 완성. 카페 = 그 테마 손님 가중치 +1.5, 집 = 아늑함 +30. 처음 완성하면 도감에 기록',
    'sets': [
        {'id': 'forest_cabin', 'nameKey': 'set.forest_cabin', 'theme': 'forest',
         'items': ['bookshelf', 'wildflower', 'fruit_basket', 'mushroom_stool', 'log_deco'], 'guestWeightBonus': 1.5, 'cozyBonus': 30},
        {'id': 'ocean_villa', 'nameKey': 'set.ocean_villa', 'theme': 'ocean',
         'items': ['seaweed_tank', 'shell_cushion', 'conch_music_box', 'shell_lamp', 'sailboat_model'], 'guestWeightBonus': 1.5, 'cozyBonus': 30},
        {'id': 'retro_dabang', 'nameKey': 'set.retro_dabang', 'theme': 'retro',
         'items': ['magazine_rack', 'rose_vase', 'gramophone', 'cookie_stand', 'neon_sign'], 'guestWeightBonus': 1.5, 'cozyBonus': 30},
    ],
    'home': {'_note': '사장님 집(6×6, 첫 확장 뒤 열림). 아늑함 60마다 오프라인 상한 +1시간(최대 1). 집을 볼 때 40초마다 단짝이 25초 놀러 옴 → 누르면 사진',
             'size': 7, 'unlockFloorLevel': 1, 'cozyPerBonusHour': 60, 'maxBonusHours': 1, 'visitIntervalSeconds': 40, 'visitSeconds': 25,
             'startWalls': [{'id': 'small_window', 'x': 2, 'y': -1}, {'id': 'wall_clock', 'x': 5, 'y': -1}]},
    'garden': {'_note': '정원 가꾸기(C안, 2026-11-05): 단계마다 정원 빈터가 열림 → 정원 가구를 놓으면 카페 분위기·테마 수에 더해짐. 비용은 바닥 확장(4,000/15,000) 사이사이의 중간 목표',
               'plotsPerLevel': [2, 4, 6], 'costs': [600, 2500, 8000],
               '_plotNote': '빈터 다듬기(2026-11-05, 시뮬: 후반 코인 41만·재화가 남아돎 → 쓸 곳). Lv2~5 = 코인 + 놓인 정원 가구 테마의 재화(테마 없으면 가장 많은 재화). 처음엔 재화 3종 각각이었으나 시뮬에서 세 가지를 동시에 모으기 어려워 막힘 → 한 테마로. 레벨은 빈터에 붙음. 레벨마다 정원 가구 분위기 +50%·테마 수 +1, 정원 선물 확률(같은 테마 손님이 떠날 때 하트 +1) 레벨당 5%(최대 50%)',
               'plotLevelCoins': [500, 1500, 4000, 10000], 'plotLevelTokens': [50, 150, 400, 900],
               'atmosPerLevel': 0.5, 'giftChancePerLevel': 0.05, 'giftChanceMax': 0.5, 'giftHearts': 1,
               '_cropNote': '텃밭(2026-11-05): 수확 = harvestBase + (빈터 레벨 − 1). 재료가 들어간 메뉴를 서빙하면 재료 1개를 자동으로 써서 가격 +50%·하트 +1. 재료가 없어도 주문은 그대로(실패 없음). 자라는 건 플레이 중에만',
               'harvestBase': 2, 'ingredientPriceBonus': 0.5, 'ingredientHearts': 1,
               'ingredients': [
                   {'id': 'strawberry', 'nameKey': 'ing.strawberry', 'icon': 'ing_strawberry', 'menus': ['strawberry_cake', 'fruit_tea']},
                   {'id': 'tea_leaf', 'nameKey': 'ing.tea_leaf', 'icon': 'ing_tea_leaf', 'menus': ['tea', 'fruit_tea']},
                   {'id': 'coffee_bean', 'nameKey': 'ing.coffee_bean', 'icon': 'ing_coffee_bean', 'menus': ['coffee', 'latte']},
                   {'id': 'flour', 'nameKey': 'ing.flour', 'icon': 'ing_flour', 'menus': ['cookie', 'strawberry_cake']}]},
    'town': {'_guestsInTownNote': 'v5(2026-11-08, 사용자 "일반적인 카페 운영 + 하우징"): guestsInTown=false = 운영 모드 — 손님은 v3처럼 카페로 와서 주문(주문표·기구·직원·러시), 마을은 밭·장터·소문 목표·사장님 모자. true = v4 마을 손님 흐름. 디버그 창에서 바꿔 비교',
             '_note': 'v4 마을(2026-11-06, docs/game-design-v4.md): 손님이 마을 바람 자리에 와서 메뉴·재료 하나를 바람 → 건네면 코인·하트. 메뉴는 주방이 알아서 만들어 둠(메뉴마다 kitchenCap개, 레시피 시간 × kitchenSecondsFactor). enabled=true면 v3 카페 손님(주문표 흐름)은 오지 않음 — 마을이 기본 화면(2026-11-06). 수치는 초안 — v4 봇 시뮬로 다시 맞춤',
             'enabled': True, 'guestsInTown': False, 'spots': 6, 'arriveSeconds': 8, 'staySeconds': 150, 'ingredientWishChance': 0.3,
             'ingredientWishCoins': 18, 'kitchenCap': 3, 'kitchenSecondsFactor': 6, 'stationPriceBonusScale': 0, 'recipeServings': 2, 'harvest': 3,
             '_recipeNote': '레시피 재료(2026-11-08): 라떼·과일차·딸기 케이크는 재료 1개로 recipeServings개. 1개=1잔은 v4 봇 시뮬에서 올 때 바로 건넬 수 있음 91%→62%·못 받고 간 손님 40→318·소문 6337→5037(레트로 묶음 못 닿음). 2잔으로도 69%·230·5594라 마을 밭 수확도 2 → 3(harvest, v3 정원 harvestBase와 따로)',
             '_kitchenNote': '2026-11-07 v4 봇 시뮬: 기구 레벨이 메뉴 값을 올리면(+15%/레벨) 남는 코인 60%가 기구 올리기 → 수입↑ 순환 → v4는 값 보너스 0(stationPriceBonusScale), 기구 레벨은 주방 속도로(레벨마다 7% 빨리). 주방이 2.5배수면 늘 넉넉해(올 때 바로 건넬 수 있음 96%) 속도가 의미 없어 6배수로',
             '_bedsNote': '거두기(v4 2단계, 2026-11-07): 마을 밭 2칸·과수원 2칸. 작물은 v3 텃밭 가구(crop·growSeconds 120~210초)를 그대로, 씨앗은 코인(재화 씨앗은 초반에 못 심어서). 수확 = garden.harvestBase(2). 재료 바람 18코인 × 2 > 씨앗 값. 과수원을 소문으로 여는 건 마을 넓히기 단계에서',
             'beds': [{'crop': c, 'area': a, 'seedCoins': n, 'stage': st} for c, a, n, st in (
                 ('wheat_field', 'field', 10, 0), ('strawberry_patch', 'field', 15, 0), ('coffee_tree', 'orchard', 20, 1), ('tea_field', 'orchard', 15, 1))],
             '_stagesNote': '마을 넓히기(v4 5단계, 2026-11-07): 소문(누적 하트)이 차면 마을 그림의 가려진 땅이 열림. 0 = 카페·밭·공방(손님 자리 3), 1 = 과수원(소문 600, 원두·찻잎 칸 → 바다·레트로 가구 재료, 자리 4), 2 = 다리·장터(소문 1800 — 두 번째 손님 무리와 같이, 자리 6). 300/600은 v4 봇 시뮬에서 25분·45분(2026-11-07) → 2일째·4일째로. 그림은 tools/design/town_stages.py. 수치는 초안 — v4 봇 시뮬로 다시 맞춤',
             'stages': [{'heartsNeeded': h, 'spots': n, 'background': bg, 'nameKey': 'town.stage' + str(i)} for i, (h, n, bg) in enumerate((
                 (0, 3, 'Sprites/Town/town_bg_s0'), (150, 4, 'Sprites/Town/town_bg_s1'), (1300, 6, 'Sprites/Town/town_bg')))],
             '_opsTempoNote': '2026-11-08 운영 모드 템포(사용자 "템포 맞춰줘"): OpsPlaySim 봇 소문은 3분 105·5분 173·15분 604·30분 1269·60분 3841·120분 9952(초반 분당 40, 뒤로 분당 100 — v4 마을 모드 하루 480보다 훨씬 빠름). 사람 = 봇 × 2.5, 하루 30분으로 과수원 150(사람 약 12분 = 첫 해금) · 손님 무리 2 600(2일째) · 장터 1300(3일째) · 손님 무리 3 2400(4일째) · 새 가구 3300·5600·8000(5·7·9일째) · 모자 10000~15500(11~14일째). 마을 모드(v4, 이제 디버그)는 이 수치로 빨라짐',
             'workshop': {'_note': '공방(v4 3단계, 2026-11-07): 가구 = 코인(가격 × coinMultiplier) + 재료(숲=딸기·바다=찻잎·레트로=원두·나머지=밀가루, 원래 가격 ingredientPerCoins마다 1개·최대 maxIngredients) + 상위 가구는 재화(× tokenMultiplier) + 시간(원래 가격 × secondsPerCoin초). 한 번에 하나, 꺼 둔 동안에도 진행. 2026-11-07 v4 봇 시뮬로 다시 맞춤: 가격 그대로(×1, 200마다 재료 1, ×0.25초)는 공방이 쓴 코인이 전체 4%, 가구 42종을 4일째에 다 만듦, 재화 1,250 벌고 150 씀',
                          'coinMultiplier': 7, 'tokenMultiplier': 5, 'premiumCoinMultiplier': 3, 'secondsPerCoin': 4, 'minSeconds': 60, 'maxSeconds': 3600, 'ingredientPerCoins': 35, 'maxIngredients': 8,
                          'themeIngredients': [{'theme': t, 'ingredient': i} for t, i in (('forest', 'strawberry'), ('ocean', 'tea_leaf'), ('retro', 'coffee_bean'))],
                          'defaultIngredient': 'flour'},
             'stay': {'_note': '머무는 손님(v4 4단계, 2026-11-07): 20초마다 자리(3)가 남으면, 마을에서 한 번이라도 건네받은 손님 중 카페에 좋아하는 소품(태그) 또는 같은 테마 가구가 놓인 손님이 와서 그 곁에서 90초 쉼, 30초마다 하트 +1(한 번에 3). 소품이 맞으면 3배 잘 옴. 꾸미기의 보상을 숫자보다 손님이 가구를 쓰는 모습으로',
                      'maxStayers': 3, 'checkSeconds': 20, 'staySeconds': 90, 'heartSeconds': 30, 'favoriteWeight': 3},
             '_builtInWallNote': 'v4 카페 안 배경(Gemini, 2026-11-07)에 이미 그려진 벽 장식 — 처음 놓인 같은 장식을 겹쳐 그리지 않음(창 안에 작은 창, 메뉴판 두 개였음)',
             'builtInWall': ['small_window'],
             '_wallAnchorsNote': '2026-11-07 사용자 "벽 장식 걸 자리 늘려 줘": 배경에 그려진 메뉴판·선반·화분을 떼고(gem_interior.strip_wall) 메뉴판·컵 선반은 잘라 낸 그림(_W4)으로 → builtInWall엔 작은 창만. 창 양옆 벽판마다 위·아래 두 자리(월드 x = 배경 x − 6, y = 바닥선 위). 벽판 높이 156이라 위 58·아래 −12로 띄워 큰 것 둘이 안 겹침',
             'wallAnchors': [{'slot': s_, 'x': x_, 'y': y_} for s_, x_, y_ in ((0, 52, 58), (1, 52, -12), (5, 284.5, 58), (6, 284.5, -12))],
             '_tiersNote': '소문으로 공방에 들어오는 새 가구 묶음(2026-11-07 둘러보기: 소문 목표가 8일째 손님 무리 3(3300)에서 끝남 → 새 가구 27개를 숲+·바다+·레트로+ 묶음으로 9·11·13일째쯤(소문 하루 약 480)). new_furniture_v4 순서 9개씩',
             'furnitureTiers': [{'heartsNeeded': h, 'nameKey': 'tier.' + k, 'items': [n[0] for n in nfv.NEW[i * 9:(i + 1) * 9]]} for i, (k, h) in enumerate((('forest', 3300), ('ocean', 5600), ('retro', 8000)))],
             '_windowNote': 'v4 카페 배경의 큰 창 앞 뒷벽 칸 x(방 폭 7) — 새 벽 장식을 못 걺. 2026-11-07 가구 2차 검토: 가운데 벽 칸에 건 액자가 창틀을 덮음',
             'windowWallSlots': [2, 3, 4],
             '_marketNote': '장터(2026-11-08, 사용자 "재료 사고팔기"): 마을 2단계(다리·장터)에 열림. 재료마다 팔기 6 · 사기 22 (고정). 재료 바람 18코인보다 팔기는 싸고, 씨앗(10~20코인에 2개)보다 사기는 비쌈 → 기르는 게 이득, 장터는 남을 때·모자랄 때',
             'market': {'stage': 2, 'items': [{'ingredient': i, 'buy': 22, 'sell': 6} for i in ('flour', 'strawberry', 'coffee_bean', 'tea_leaf')]},
             '_celebrationsNote': '단골 축하(2026-11-08, 사용자 "축하 가구·사장님 모자"): 레트로 묶음(5700, 13일째쯤) 뒤 소문 막대가 비지 않게. 6600·7800·9300·11000에 사장님 모자(소문 하루 약 480 → 15·17·20·23일째쯤), 그 뒤로는 1500마다 테마 재화 선물(숲·바다·레트로 각 celebrationTokens). 새 재화 없음',
             'celebrations': [{'heartsNeeded': h, 'hat': hat, 'nameKey': 'hat.' + hat} for h, hat in ((10000, 'beret'), (11800, 'cap'), (13600, 'straw'), (15500, 'flower'))],
             'celebrationEvery': 1500, 'celebrationTokens': 15},
    'village': {'_note': '마을 가꾸기(2026-11-05, 사용자 "후반 코인 쓸 곳" → 마을 가꾸기): 정원 아래 마을 공사터 10곳에 정해진 순서로 건물을 지음. 코인만. 시뮬(봇)에서 직원 최고 레벨(약 177분) 뒤 분당 약 5,000코인이 남아 쓸 곳이 없었음 → 합계 약 130만(봇 약 240분, 사람 어림 2주 이후 몇 주의 긴 목표). 효과는 분위기 조금(후반엔 이미 포화라 숫자보다 보이는 마을이 보상)',
                'unlockFloorLevel': 2,
                'projects': [{'id': i, 'nameKey': 'village.' + i, 'cost': c, 'atmosphere': a} for i, c, a in (
                    ('notice_board', 15000, 3), ('well', 25000, 4), ('bakery', 40000, 5), ('flower_shop', 60000, 6), ('market', 85000, 7),
                    ('fountain', 115000, 8), ('windmill', 150000, 9), ('library', 200000, 10), ('clock_tower', 260000, 11), ('station', 350000, 12))]},
    'map': {'_note': '지도 시설(2026-11-06, 사용자 "참고 게임처럼 단계가 되면 사장님 집·원두집·재료집이 열려서 누르면 들어감"): 카페 양옆 지도에 서 있고 조건이 되면 열림. 잠겨 있으면 회색 + 조건. 위 버튼(가게·꾸미기·집)도 그대로 둠(찾기 쉬움)',
            'facilities': [
                {'id': 'workshop', 'nameKey': 'facility.workshop', 'action': 'workshop', 'unlock': 'always', 'unlockValue': 0},
                {'id': 'staff_office', 'nameKey': 'facility.staff_office', 'action': 'staff', 'unlock': 'served', 'unlockValue': 30},
                {'id': 'owner_house', 'nameKey': 'facility.owner_house', 'action': 'home', 'unlock': 'floor', 'unlockValue': 1},
                {'id': 'farm_shed', 'nameKey': 'facility.farm_shed', 'action': 'farm', 'unlock': 'garden', 'unlockValue': 1},
                {'id': 'roastery', 'nameKey': 'facility.roastery', 'action': 'roastery', 'unlock': 'guestStage', 'unlockValue': 1}]},
    'beans': {'_note': '원두 가게(2026-11-06): 원두 등급마다 커피머신 메뉴(커피·라떼) 가격 +12%. 2등급부터 레트로 티켓도 듦(커피 = 레트로 테마, 재화 쓸 곳 — 시뮬 240분에 티켓 1,700개가 남아 50/250/600/1000으로). 값은 시뮬로 맞춤',
              'station': 'coffee_machine', 'costs': [3000, 10000, 30000, 80000, 200000], 'tokenCosts': [0, 50, 250, 600, 1000], 'tokenTheme': 'retro',
              'priceBonusPerGrade': 0.12, 'gradeNameKeys': ['bean.0', 'bean.1', 'bean.2', 'bean.3', 'bean.4', 'bean.5']},
    'offline': {'efficiency': 0.1, 'capHours': 4, 'requiresAutomation': True},
    'rewardedAd': {'offlineMultiplier': 2},
}
dump('config.json', cfg)

# ---------------- 문구
tp = D + 'texts_ko.json'; texts = json.load(open(tp)); have = {e['key']: e for e in texts['entries']}
def put(k, v):
    if k in have: have[k]['value'] = v
    else: e = {'key': k, 'value': v}; texts['entries'].append(e); have[k] = e
for g in gv1: put('guest.' + g['id'], f"{g['speciesKo']} {g['name']}")
# 손님 한마디 (v3-M3: 친구 = 좋아하는 소품 직접 힌트, 단짝 = 테마 비유 힌트). 이미 있는 문구는 그대로 둠
for g in gv1:
    for axis, lines in g.get('hints', {}).items():
        for kind, line in zip(('direct', 'metaphor'), lines):
            if f'hint.{g["id"]}.{axis}.{kind}' not in have: put(f'hint.{g["id"]}.{axis}.{kind}', line)
for k, v in names.items(): put(k, v)
# 마을 넓히기와 손님 무리가 같은 소문에서 열릴 때 (2026-11-07) — 위 한 줄이 너무 길어져 파이썬이 못 읽어 따로 둠
# v5 영업 (2026-11-08 재미 확인판)
put('ui.shift_start', '영업 시작 ▶ ({0}번째)')
put('ui.shift_time', '영업 {0}')
put('ui.shift_closing', '마감 중 · 남은 손님만 챙겨요')
put('ui.shift_rush', '손님이 몰려와요!')
put('ui.shift_combo', '콤보 ×{0}')
put('ui.shift_hint', '커피 머신을 누르고 가서 꾹 누르면 잔이 차요 · 선에서 떼면 완벽! · 쿠키는 픽업대에서 들고, 손님을 눌러 건네요 · 초록일 때 주면 콤보')
put('ui.shift_pour', '꾹 눌러 내리기')
put('ui.shift_pour_none', '주문이 들어오면 내려요')
put('ui.debug_rep', '소문 +200')
# 2026-11-13 "게임이 불친절하다 — 처음 켰을 때 · 영업 중 · 가게 안"
put('ui.howto1_order', '손님 머리 위에 주문이 떠요')
put('ui.howto1_make', '커피는 머신을 눌러 내리고, 쿠키는 픽업대에서 들어요')
put('ui.howto1_give', '주문한 손님을 눌러 건네요')
put('ui.howto1_more', '나머지는 하면서 하나씩 알려 드려요')
put('ui.goal_track', '{0} 놓침 {1}/{2}   {3} 콤보 {4}/{5}   {6} 완벽 {7}/{8}')
put('tip.red', '빨간 막대 손님은 곧 가요 · 먼저 챙겨 주세요')
put('tip.hands', '손은 두 개예요 · 두 개를 들고 한 번에 돌 수 있어요')
put('tip.combo', '초록 막대일 때 연달아 건네면 콤보! 팁이 커져요')
put('tip.special', '금색 띠 = 오늘의 특별 메뉴 · 값을 더 받아요')
put('tip.staff', '직원은 맡은 일 하나만 해요 · 급한 손님은 직접 가는 게 빨라요')
put('tip.left', '기다리다 간 손님은 벌점이 없어요 · 콤보만 끊겨요')
put('ui.shop_help_floor', '넓히면 가구 놓을 자리가 늘고 손님이 더 자주 와요. 직원이 없으면 바빠져요.')
put('ui.shop_help_stations', '레벨을 올리면 그 메뉴 값이 올라요. 머신은 완벽이 쉬워지고, 오븐은 빨리 구워요.')
put('ui.shop_help_staff', '고용하면 영업 때 나와 한 가지 일을 맡아요. 레벨을 올리면 빨라져요.')
put('ui.shop_help_furniture', '분위기가 오르면 팁이 늘어요. 좋아하는 소품 곁에 앉은 손님은 더 오래 기다려요. 산 가구는 꾸미기에서 놓아요.')
put('ui.sdesc_set', '자리 +{0} · 테이블과 의자를 한 번에')
put('ui.sdesc_table', '테이블 · 옆에 의자를 놓아요')
put('ui.sdesc_seat', '의자 · 테이블 옆에 놓으면 자리가 돼요')
put('ui.sdesc_seat_tag', '의자 · 쿠션 좋아하는 손님이 좋아해요')
put('ui.sdesc_top', '테이블 위에 올려요')
put('ui.sdesc_atmos', '분위기 +{0}')
put('ui.sdesc_tag', '{0} 좋아하는 손님용')
put('ui.sdesc_theme', '{0} 손님이 더 와요')
put('toast.bought', '{0} · 보관함에 넣었어요. 꾸미기에서 놓아요')
put('ui.reputation_next', '소문 {0}/{1} · 다음: {2}')
put('rep.guests', '새 손님들')
put('rep.gift', '단골 선물')
put('hint.harvest', '텃밭에 다 익은 게 있어요 · 눌러서 거두세요')
put('hint.buy_set', '가게 → 가구: {0} 놓으면 자리가 늘어요')
put('toast.leveled', '{0} 레벨 업! Lv {1}')
put('hint.place_set', '꾸미기: 보관함의 {0}를 놓으면 자리가 늘어요')
put('hint.hire', '가게 → 직원: {0} 고용할 수 있어요')
put('hint.expand', '가게 → 바닥: 카페를 넓힐 수 있어요')
put('hint.plant', '빈 밭에 씨앗을 심어 보세요 · 특별 메뉴가 돼요')
put('hint.station', '가게 → 기구: {0} 레벨을 올릴 수 있어요')
put('hint.save_expand', '넓히기까지 {0}코인 남았어요 · 모으는 중')
put('hint.staff_up', '가게 → 직원: {0} 레벨을 올리면 더 빨라져요')
put('ui.metrics_shift_line', '{0}판 | 손님 {1} · 놓침 {2} · 코인 {3} (팁 {4}) · 콤보 {5} · 완벽 {6} · 넘침 {7} · 별 {8} | 자리 {9} · 바닥 {10} · 직원 {11} (직원 서빙 {12}) · 소문 {13} · 메뉴 {14}')
put('ui.shift_pour_menu', '꾹 눌러 내리기 · {0}')
put('ui.shift_hands_full', '손이 꽉 찼어요')
put('ui.pour_perfect', '완벽!')
put('ui.pour_good', '좋아요')
put('ui.pour_spill', '넘쳤어요… 다시!')
put('ui.combo_break', '콤보 끊김')
put('ui.shift_result_title', '{0}번째 영업 끝!')
put('ui.shift_result_line', '손님 {0}명 · 코인 +{1} (팁 {2})')
put('ui.shift_result_more', '최고 콤보 ×{0} · 완벽 {1}잔 · 그냥 간 손님 {2}')
put('ui.shift_next', '꾸미기·가게')
put('ui.shift_best', '내 최고 기록 {0}코인')
put('ui.shift_best_new', '새 기록!  (지난 최고 {0})')
put('ui.star_missed', '그냥 간 손님 {0}명 이하  (이번 {1}명)')
put('ui.star_combo', '최고 콤보 {0} 이상  (이번 {1})')
put('ui.star_perfect', '완벽 {0}잔 이상  (이번 {1}잔)')
put('ui.expand_row_shift', '{0}×{1} → {2}×{3}')
put('ui.expand_hint_shift', '더 붐벼요 · 직원 추천')
put('ui.station_row_machine_next', '올리면 값 +{0}% · 완벽이 쉬워져요')
put('ui.station_row_oven_next', '올리면 값 +{0}% · {1}% 빨리 구움')
put('ui.staff_row_shift', 'Lv {0} · 빠르기 {1}%')
put('toast.celebrate_hat_shift', '단골 축하! 사장님이 {0}를 받았어요 · 영업 사이에 사장님을 누르면 모자를 바꿔요')
put('toast.celebrate_gift_coins', '단골들이 선물을 줬어요! 코인 +{0}')
put('toast.furniture_tier_shop', '소문이 나서 가게에 {0} 가구 {1}종이 들어왔어요')
put('menu.muffin', '블루베리 머핀')
put('menu.waffle', '꿀 와플')
put('menu.matcha_latte', '말차 라떼')
put('menu.hot_choco', '핫초코')
put('menu.pie', '애플파이')
put('toast.shift_menu', '소문이 나서 새 메뉴가 생겼어요: {0}')
put('staff.barista', '바리스타 보조')
put('staff_desc.shift_pour', '음료를 천천히 내려 날라요')
put('staff_desc.shift_clean', '다 먹은 그릇을 치워요')
put('staff_desc.shift_serve', '쿠키·케이크를 날라요')
put('ui.shift_blocked_seats', '가구에 길이 막힌 자리 {0}개 · 손님이 못 앉아요')
put('ui.station_row_machine', '음료 값 +{0}% · 완벽 폭 ±{1}%')
put('ui.station_row_oven', '음식 값 +{0}% · {1}% 빨리 구움')
put('ui.shift_again', '한 판 더 ▶')
put('station.pickup', '픽업대')
put('ui.sg', '정원')
put('ui.sg_title', '정원 · 영업 사이에 심고 거둬요')
put('ui.sg_empty', '빈 밭')
put('ui.sg_growing', '{0} · {1}/{2}판')
put('ui.sg_ripe', '{0} 다 익었어요!')
put('ui.sg_harvest_part', '{0} +{1} · 창고가 차서 {2}개는 밭에 남겨 뒀어요')
put('ui.sg_store_full', '{0} 창고가 꽉 찼어요 ({1}/{2}) · 특별 메뉴로 쓰면 거둘 수 있어요')
put('ui.sg_harvest', '수확')
put('ui.sg_plant', '{0} {1}')
put('ui.sg_storage', '재료 (하나에 최대 {0})')
put('ui.sg_ripe_hint', '정원에 다 익은 게 있어요')
put('ui.sg_grow_hint', '심은 건 영업을 하면 자라요')
put('ui.special_title', '오늘의 특별 메뉴')
put('ui.sg_coin_unit', '코인')
put('ui.guide_give', '{0} 들고 있어요 → 주문한 손님을 눌러 건네요')
put('ui.guide_pour', '[꾹 눌러 내리기]를 누르고 있다가, 잔이 금색 선에 닿으면 손을 떼요')
put('ui.guide_machine', '{0} 주문이에요 → 커피 머신을 눌러요')
put('ui.guide_pickup', '{0} 나왔어요 → 픽업대를 눌러 들어요')
put('ui.guide_kitchen', '{0} 굽는 중 → 다 되면 픽업대에 올라와요')
put('ui.guide_dish', '다 먹은 그릇 → 눌러서 치워요 (옆을 지나가도 치워져요)')
put('ui.guide_wait', '손님이 앉으면 머리 위에 주문이 떠요')
put('ui.howto_title', '영업 방법')
put('ui.howto_order', '손님이 앉으면 머리 위에 주문이 떠요. 아래 막대가 기다릴 수 있는 시간이에요 (초록 → 노랑 → 빨강)')
put('ui.howto_coffee', '커피·라떼·과일차: 커피 머신을 누르면 사장님이 가요 → 아래 [꾹 눌러 내리기]를 누르고 있다가 금색 선에서 떼면 완벽!')
put('ui.howto_cookie', '쿠키·케이크: 주문이 들어오면 오븐이 알아서 구워 픽업대에 올려요 → 픽업대를 눌러 들어요')
put('ui.howto_give', '손에 든 걸 주문한 손님을 눌러 건네요. 초록일 때 주면 콤보가 올라가고 팁이 커져요')
put('ui.howto_dish', '다 먹은 그릇은 눌러서(또는 옆을 지나가며) 치워요. 그릇이 있으면 다음 손님이 못 앉아요')
put('ui.howto_garden', '영업 사이: 정원 텃밭에 심고, 영업을 하면 자라요. 거둔 재료로 오늘의 특별 메뉴를 내요')
put('ui.howto_ok', '알겠어요')
put('ui.special_none', '없음')
put('ui.special_tag', '특별')
put('ui.special_served', '특별 메뉴!')
put('ui.shift_result_special', '특별 메뉴 {0}개')
put('crop.tea_field', '찻잎')
put('ui.debug_cafe_v6_off', '새 카페(마을 속) 끄기 → 예전 방')
put('ui.debug_cafe_v6_on', '새 카페(마을 속) 켜기')
put('ui.debug_cafe_v6_restart', '게임을 다시 켜면 바뀌어요')
put('crop.strawberry_patch', '딸기')
put('crop.coffee_tree', '커피나무')
put('ui.wall_swapped', '바꿔 걸었어요 · 걸려 있던 장식은 창고로')
put('toast.furniture_tier', '공방에 새 가구가 들어왔어요: {0} {1}종')   # '소문이 퍼져 …'는 길어 '9종'이 다음 줄로 넘어감
put('tier.forest', '숲 소품')
put('tier.ocean', '바다 소품')
put('tier.retro', '레트로 소품')
put('toast.town_stage_guests', '마을이 넓어졌어요! {0} · 새 손님 {1}명')   # 길면 알림이 '손/님'처럼 끊김 (Unity 확인)
for k, v in {
    'station.coffee_machine': '커피머신', 'station.teapot': '티포트', 'station.oven': '오븐',
    'ui.orders': '주문', 'ui.no_order': '주문 없음', 'ui.serve': '서빙', 'ui.cooking': '만드는 중', 'ui.shelf': '완성', 'ui.shelf_full': '선반 가득', 'ui.rush': '러시 타임!', 'ui.rush_left': '손님이 몰려와요 · {0}초 · 팁 +{1}%', 'ui.rush_soon': '곧 러시 타임! {0}초', 'ui.station_busy': '{0}가 쉬지 않고 일하는 중이에요',
    'ui.guests_now': '손님 {0}/{1}', 'ui.seat_kind': '좌석 · 테이블 옆(상하좌우)에 놓으면 손님이 앉아요',
    'ui.table_kind': '테이블 · 상하좌우에 놓인 의자가 좌석이 돼요 (최대 4)', 'ui.decor_kind': '장식',
    'ui.in_use': '손님이 쓰는 중이라 옮길 수 없어요', 'ui.bar_tip': '가구를 눌러 사고 바닥에 놓아요 · 테이블 옆 의자가 좌석이에요',
    'ui.tap_ticket': '주문표를 눌러 만들어요', 'ui.guest_tag': '{0} · {1} 주문', 'ui.guest_eating': '{0} · 맛있게 먹는 중',
    'ui.guest_walking': '{0} · 자리로 가는 중', 'toast.first_serve': '첫 서빙! 완성된 메뉴를 눌러 손님에게 가져다줘요',
    'toast.fast_tip': '빠른 서빙 팁!', 'ui.metrics_view': '<b>지표</b>  (플레이 {0})\n첫 서빙 {1} · 첫 구매 {2}\n손님 {3} · 빠른 서빙 {4} · 번 코인 {5}\n가구 구매 {6} · 배치 {7} · 이동 {8}',
    'ui.atmosphere_kind': '분위기 +{0}', 'ui.atmosphere_chip': '분위기 {0}', 'ui.atmos_effect': '손님 {0}초마다 · 팁 +{1}%',
    'station.topping': '토핑대', 'menu.latte': '라떼', 'menu.fruit_tea': '과일차', 'menu.strawberry_cake': '딸기 케이크',
    'aff.1': '처음 보는 손님', 'aff.2': '친구', 'aff.3': '단짝',
    'token.forest': '도토리', 'token.ocean': '조개', 'token.retro': '레트로 티켓',
    'toast.level_2': '{0}와(과) 친구가 됐어요! 수첩에 이야기가 생겼어요 · 이제 가끔 {1}을(를) 줘요',
    'toast.level_2_coin': '{0}와(과) 친구가 됐어요! 영업 사이에 수첩에서 이야기를 읽어 보세요',
    'toast.level_3_coin': '{0}와(과) 단짝이 됐어요! 수첩에 편지가 왔어요',
    'toast.level_3': '{0}와(과) 단짝이 됐어요! 수첩에 편지가 왔어요',
    'ui.hearts_progress': '♥ {0}/{1}', 'ui.hearts_max': '♥ {0}',
    'ui.guest_line': '{0} · {1}', 'ui.notebook': '손님', 'ui.notebook_title': '손님 수첩',
    'ui.notebook_unknown': '아직 오지 않은 손님', 'ui.notebook_likes': '좋아하는 것: {0}', 'ui.notebook_likes_unknown': '좋아하는 것: 친구가 되면 알려줘요',
    'ui.notebook_visits': '방문 {0}번', 'ui.premium_cost': '{0} + {1} {2}',
    'ui.station_locked': '{0} 들이기', 'ui.station_buy': '{0}을(를) 들였어요! 새 메뉴 주문이 들어와요',
    'ui.need_tokens': '{0}이(가) 모자라요', 'ui.recipe_next': '다음: {0}',
    'ui.shop': '가게', 'staff.server': '서빙 알바', 'staff.cook': '주방 알바', 'staff.busser': '그릇 알바', 'staff_desc.dish': '빈 그릇을 치우고 팁을 받아요',
    'ui.sec_floor': '바닥', 'ui.sec_stations': '조리 기구', 'ui.sec_staff': '직원', 'ui.sec_furniture': '가구',
    'ui.expand_row': '{0}×{1} → {2}×{3}  ·  자리가 넓어져요', 'ui.expand_max': '{0}×{1} · 가장 넓은 카페예요', 'ui.expand': '넓히기',
    'toast.expanded': '카페가 {0}×{1}으로 넓어졌어요!',
    'ui.station_row': '제조 {1}% 빨리 · 가격 +{2}% · {3}개씩', 'ui.upgrade': '올리기', 'ui.max_level': '최고 레벨', 'ui.buy_station': '들이기',
    'ui.hire': '고용', 'ui.staff_row': 'Lv {0} · {1}초', 'ui.staff_requires': '{0}부터 고용해요',
    'staff_desc.serve': '완성품 서빙 · 빈 그릇 치우기', 'staff_desc.start': '주문표를 기구에 넣어요 · 오프라인 수입',
    'toast.hired': '{0}을(를) 고용했어요!',
    'ui.debug_offline': '오프라인 1시간', 'ui.tableset_kind': '테이블 세트 · 손님 {0}명 · 테이블 뒤에 앉아요', 'toast.guest_stage': '카페 소문을 듣고 새 손님 {0}명이 찾아오기 시작했어요!', 'ui.notebook_locked': '소문 {0}이 되면 찾아와요', 'ui.reputation': '소문 {0}/{1}', 'ui.reputation_max': '소문 {0}', 'ui.wall_kind': '벽 장식 · 벽을 눌러 걸어요(걸린 자리면 바꿔 걸기)', 'ui.tabletop_kind': '테이블 소품 · 테이블을 눌러 올려요', 'ui.debug_visit': '단짝 방문', 
    'interior.basic': '크림 타일', 'interior.forest': '숲속 오두막', 'interior.ocean': '바닷가 별장', 'interior.retro': '레트로 다방',
    'set.forest_cabin': '숲속 오두막 세트', 'set.ocean_villa': '바닷가 별장 세트', 'set.retro_dabang': '레트로 다방 세트',
    'ui.decorate': '꾸미기', 'ui.decorate_done': '완료', 'ui.to_town': '마을로', 'ui.to_cafe': '카페 안', 'ui.kitchen': '주방', 'toast.town_wait': '{0}이(가) 아직 없어요', 'toast.town_thanks': '{0}: 고마워요!', 'ui.town_plant': '심기 {0}', 'toast.town_harvest': '{0} +{1}! 손님이 바라면 건네요', 'toast.town_planted': '{0}을(를) 심었어요', 'toast.town_need_coins': '코인이 모자라요', 'toast.stay_pet': '{0}: {1} 옆이 좋아요!', 'toast.stay_again': '{0}이(가) 쉬고 있어요', 'town.stage0': '숲속 카페', 'town.stage1': '과수원', 'town.stage2': '다리와 장터', 'toast.town_stage': '마을이 넓어졌어요! 새로 열린 곳: {0}', 'toast.town_stage_more': '마을이 넓어졌어요! 새로 열린 곳: {0} · 밭 칸 +{1}', 'ui.town_locked': '소문 {0}', 'toast.town_locked': '소문 {0}이 되면 열려요: {1}', 'ui.workshop': '공방', 'ui.workshop_title': '가구 공방', 'hat.beret': '베레모', 'hat.cap': '바리스타 모자', 'hat.straw': '밀짚모자', 'hat.flower': '꽃 화관', 'hat.none': '모자 없음', 'toast.celebrate_hat': '단골 축하! 사장님이 {0}를 받았어요 · 마을에서 사장님을 누르면 모자를 바꿔요', 'toast.celebrate_gift': '단골 축하! 손님들이 선물을 보냈어요 · 테마 재화 +{0}씩', 'toast.owner_hat': '사장님 모자: {0}', 'ui.market': '장터', 'ui.market_title': '재료 장터', 'ui.market_hint': '남는 재료는 팔고, 모자란 재료는 사요 · 밭에서 기르는 게 더 싸요', 'ui.market_buy': '사기 {0}', 'ui.market_sell': '팔기 {0}', 'ui.sell_furniture': '팔기 +{0}', 'toast.furniture_sold': '{0}을(를) 팔았어요 +{1}코인', 'ui.market_have': '{0}개 있어요', 'toast.market_bought': '{0} 1개를 샀어요', 'toast.market_sold': '{0} 1개를 팔았어요 +{1}', 'ui.craft': '만들기', 'ui.craft_collect': '받기', 'ui.craft_busy': '만드는 중', 'ui.craft_idle': '만들 가구를 골라요', 'ui.craft_now': '{0} 만드는 중 · {1}', 'ui.craft_done': '{0} 다 됐어요!', 'ui.craft_cost': '{0}코인 · {1} {2}개 · {3}', 'ui.craft_tokens': ' · {0} {1}', 'toast.craft_start': '{0} 만들기 시작!', 'toast.craft_got': '{0}을(를) 받았어요! 꾸미기에서 놓아요', 'ui.to_workshop': '공방에서 만들기', 'ui.flip': '뒤집기', 'ui.turn': '돌리기', 'ui.turn_fixed': '테이블 쪽을 보는 의자예요', 'ui.set_no_room': '의자 자리까지 비어 있어야 해요 · 빛나는 칸에 놓아요', 'ui.turn_table': '테이블 세트는 가로로만 놓여요 · 끌어서 옮겨요', 'ui.turn_none': '돌릴 수 없는 가구예요', 'ui.drag_hint': '끌어서 옮겨요', 'ui.drag_blocked': '여기엔 놓을 수 없어요', 'ui.undo': '되돌리기', 'ui.photo': '사진', 'ui.interior': '벽지·바닥',
    'ui.decorate_tip': '가구를 눌러 고르고 뒤집거나 옮겨요 · 장사는 계속돼요', 'ui.undo_blocked': '손님이 앉은 자리라 되돌릴 수 없어요',
    'ui.photo_saved': '사진을 저장했어요: {0}', 'ui.photo_tip': '화면을 누르면 돌아가요',
    'ui.go_home': '집', 'ui.go_cafe': '카페', 'ui.home_locked': '카페를 한 번 넓히면 사장님 집이 열려요',
    'ui.cozy_chip': '아늑함 {0}', 'ui.cozy_effect': '오프라인 상한 +{0}시간',
    'ui.home_tip': '사장님 집 · 규칙 없이 꾸며요 · 단짝이 놀러 와요', 'ui.visitor': '{0}이(가) 놀러 왔어요! 눌러서 사진',
    'toast.photo_new': '{0}와(과) 사진을 찍었어요! 수첩에 남았어요', 'toast.photo_again': '{0}와(과) 또 한 장!',
    'toast.set_done': '{0} 완성! {1}', 'set.bonus_cafe': '그 테마 손님이 더 자주 와요', 'set.bonus_home': '집이 더 아늑해져요',
    'ui.interior_title': '벽지·바닥', 'ui.apply': '바꾸기', 'ui.applied': '쓰는 중', 'ui.sets_title': '세트',
    'ui.set_row': '{0}/{1} · {2}', 'ui.notebook_photo': '사진 있음', 'ui.sec_interior': '벽지·바닥',
'ui.debug_hearts': '손님 하트 +5', 'ui.debug_tokens': '재화 +10',
    'ui.sec_garden': '정원', 'ui.garden_row': '빈터 {0}곳 → {1}곳  ·  정원 가구를 놓아요', 'ui.garden_none': '빈터 0곳 → {0}곳  ·  정원을 가꿔요',
    'ui.garden_max': '빈터 {0}곳 · 다 가꿨어요', 'ui.garden_open': '가꾸기', 'toast.garden': '정원 빈터가 {0}곳이 됐어요! 정원 가구를 놓아 보세요',
    'ui.garden_kind': '정원 가구 · 정원 빈터를 눌러 놓아요', 'ui.garden_need': '정원 가구는 정원 빈터에만 놓아요 (가게에서 정원 가꾸기)',
    'ui.garden_locked': '아직 잠긴 빈터예요 · 가게에서 정원을 가꿔요', 'ui.garden_empty': '빈 터 · 정원 가구를 골라 눌러요',
    'ui.plot_level': '빈터 Lv{0}', 'ui.plot_up': '다듬기', 'ui.plot_cost': '{0} 코인 + {2} {1}', 'ui.plot_max': '빈터 Lv{0} · 다 다듬었어요',
    'ui.plot_gift': '{0} 손님 정원 선물 {1}%',
    'ui.decorate_hint': '오른쪽 [꾸미기] 버튼에서 가구를 사고 놓아요 · 테이블 옆 의자가 좌석이에요',
    'ui.counter_folded': '주문 {0} · 완성 {1}', 'ui.counter_open': '▲ 카운터',
    'ing.strawberry': '딸기', 'ing.tea_leaf': '찻잎', 'ing.coffee_bean': '커피콩', 'ing.flour': '밀가루',
    'ui.crop_kind': '재배 밭 · 정원 빈터에 놓고 씨앗을 심어 수확해요', 'ui.crop_empty': '빈 밭 · 씨앗 {0}', 'ui.crop_growing': '자라는 중 · {0}',
    'ui.crop_ripe': '다 자랐어요! 눌러서 수확', 'ui.plant': '심기', 'ui.harvest': '수확', 'toast.harvest': '{0} +{1}! 들어가는 메뉴를 서빙하면 더 비싸게 팔려요',
    'toast.need_seed': '씨앗 값이 모자라요 ({0})', 'ui.crop_stock': '보관 {0} {1}개 · {2}에 들어가요', 'ui.debug_grow': '텃밭 다 자라기', 'ui.debug_town_stage': '마을 넓히기', 'ui.stock': '재료', 'ui.debug_mode_ops': '운영 모드로', 'ui.debug_mode_town': '마을 모드로', 'toast.mode_ops': '운영 모드: 손님이 카페로 들어와 주문해요 (v3)', 'toast.mode_town': '마을 모드: 손님이 마을에서 바람을 보여요 (v4)', 'toast.plot_up': '빈터가 Lv{0}이 됐어요! 정원 가구가 더 돋보여요',
    'ui.notebook_met': '{0}명 중 {1}명 만남', 'ui.notebook_all': '전체', 'ui.notebook_locked_short': '소문 {0}', 'aff.short.1': '처음', 'aff.short.2': '친구', 'aff.short.3': '단짝',
    'ui.tab_floor': '바닥', 'ui.tab_garden': '정원', 'ui.tab_stations': '기구', 'ui.tab_staff': '직원', 'ui.tab_village': '마을', 'ui.tab_furniture': '가구',
    'unlock_short.always': '', 'unlock_short.floor': '확장 {0}번', 'unlock_short.garden': '정원 가꾸기', 'unlock_short.guestStage': '소문 {0}', 'unlock_short.served': '손님 {0}명',
    'guide.tap_ticket': '주문표를 눌러 만들기 시작해요', 'guide.serve': '다 됐어요! 완성된 메뉴를 눌러 손님에게 가져다줘요', 'guide.decorate': '[꾸미기]를 눌러 의자를 사 보세요', 'guide.buy_seat': '가구 칸에서 의자를 골라 테이블 옆에 놓아요', 'guide.upgrade': '[가게]에서 조리 기구를 올리면 더 비싸게 팔려요', 'guide.map': '두 손가락으로 지도를 넓혀 보세요 · 건물을 누르면 들어가요',
    'ui.debug_mid': '중반 상태', 'ui.debug_late': '후반 상태',
    'ui.story': '이야기', 'ui.letter': '편지', 'ui.story_title': '{0}의 이야기', 'ui.letter_title': '{0}의 편지', 'ui.story_locked': '친구가 되면', 'ui.letter_locked': '단짝이 되면', 'ui.story_back': '수첩으로', 'ui.story_new': '새 글',
    'facility.workshop': '가구 공방', 'facility.staff_office': '일꾼 사무소', 'facility.owner_house': '사장님 집', 'facility.farm_shed': '재료 창고', 'facility.roastery': '원두 가게',
    'unlock.always': '', 'unlock.floor': '카페를 {0}번 넓히면 열려요', 'unlock.garden': '정원을 가꾸면 열려요', 'unlock.guestStage': '소문이 {0} 모이면 열려요', 'unlock.served': '손님 {0}명을 대접하면 열려요',
    'toast.facility_open': '지도에 {0}이(가) 문을 열었어요!', 'ui.facility_locked': '{0} · {1}',
    'bean.0': '기본 원두', 'bean.1': '고소한 원두', 'bean.2': '향긋한 원두', 'bean.3': '싱글 오리진', 'bean.4': '숲속 로스팅', 'bean.5': '전설의 원두',
    'ui.roastery_title': '원두 가게', 'ui.bean_now': '지금: {0} · 커피·라떼 +{1}%', 'ui.bean_next': '다음: {0} · +{1}%', 'ui.bean_max': '가장 좋은 원두를 쓰고 있어요',
    'ui.bean_up': '바꾸기', 'toast.bean_up': '{0}(으)로 바꿨어요! 커피·라떼가 더 비싸게 팔려요',
    'ui.farm_title': '재료 창고', 'ui.farm_stock': '{0} {1}개', 'ui.farm_empty': '아직 재료가 없어요 · 정원 빈터에 재배 밭을 놓고 심어 보세요', 'ui.farm_go': '정원 보러 가기', 'ui.farm_menus': '{0} → {1}',
    'ui.map_tip': '두 손가락으로 지도를 넓혀 보세요 · 건물을 누르면 들어가요',
    'village.notice_board': '마을 게시판', 'village.well': '우물', 'village.bakery': '빵집', 'village.flower_shop': '꽃집', 'village.market': '시장 노점',
    'village.fountain': '분수 광장', 'village.windmill': '풍차', 'village.library': '작은 도서관', 'village.clock_tower': '시계탑', 'village.station': '기차역',
    'ui.sec_village': '마을', 'ui.village_row': '다음: {0}  ·  분위기 +{1}  ·  {2}/{3}', 'ui.village_max': '마을을 다 가꿨어요 · {0}/{0}', 'ui.village_build': '짓기',
    'ui.village_locked': '카페를 가장 넓게 넓히면 정원 아래 마을을 가꿀 수 있어요', 'toast.village': '마을에 {0}이(가) 생겼어요! 정원 아래로 내려가 보세요',
    'effect.eat_seconds': '식사 {0}초 빨리', 'effect.fast_serve_seconds': '빠른 서빙 +{0}초', 'effect.dish_tip': '그릇 팁 +{0}',
    'ui.metrics_copy_format': '플레이 {0}분 | 첫 서빙 {1}분 | 첫 구매 {2}분 | 손님 {3} | 빠른 서빙 {4} | 번 코인 {5} | 구매 {6} | 배치 {7} | 이동 {8} | 하트 {9} | 재화 {10} | 첫 친구 {11}분 | 첫 레시피 {12}분 | 첫 상위 가구 {13}분 | 그릇 {14} | 러시 {15}',
}.items(): put(k, v)
# 손님 이야기 (2026-11-06): 친구 = story.{id}.2, 단짝 = story.{id}.3 (원본 docs/design/guest_stories.json)
for gid, st in json.load(open('docs/design/guest_stories.json'))['stories'].items():
    for lv, line in st.items(): put(f'story.{gid}.{lv}', line)
json.dump(texts, open(tp, 'w'), ensure_ascii=False, indent=2)
print('guests', len(guests), 'furniture', len(furniture))
