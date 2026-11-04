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
guests = [{'id': g['id'], 'species': g['species'], 'nameKey': 'guest.' + g['id'], 'theme': g['theme'],
           'favorite': g['prop'], 'unlockStage': 0} for g in gv1]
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
furniture.insert(0, {'id': 'table', 'nameKey': 'furn.table', 'kind': 'table', 'tag': '', 'theme': '', 'price': 120, 'atmosphere': 1, 'unlockStage': 0})
names['furn.table'] = '카페 테이블'
dump('furniture.json', {'_source': SRC, '_kinds': 'table = 테이블(상하좌우에 붙은 좌석을 살림) / seat = 손님이 앉는 자리(테이블 옆에 있어야 함) / decor = 장식', 'furniture': furniture})

# ---------------- 메뉴·조리 기구
dump('menus.json', {'_source': SRC, 'menus': [
    {'id': 'coffee', 'nameKey': 'menu.coffee', 'price': 10, 'station': 'coffee_machine', 'cookSeconds': 4, 'unlockStage': 0},
    {'id': 'tea', 'nameKey': 'menu.tea', 'price': 12, 'station': 'teapot', 'cookSeconds': 5, 'unlockStage': 0},
    {'id': 'cookie', 'nameKey': 'menu.cookie', 'price': 15, 'station': 'oven', 'cookSeconds': 6, 'unlockStage': 0},
]})
dump('stations.json', {'_source': SRC, 'stations': [
    {'id': 'coffee_machine', 'nameKey': 'station.coffee_machine', 'icon': 'station_coffee', 'slots': 1},
    {'id': 'teapot', 'nameKey': 'station.teapot', 'icon': 'station_teapot', 'slots': 1},
    {'id': 'oven', 'nameKey': 'station.oven', 'icon': 'station_oven', 'slots': 1},
]})
if os.path.exists(D + 'upgrades.json'): os.remove(D + 'upgrades.json')   # v1 도구 업그레이드 표 — v3-M4에서 새로

# ---------------- 설정
cfg = {
    '_source': SRC,
    'grid': {'width': 8, 'height': 8},
    'favoriteRadius': 1,
    'guest': {'arrivalIntervalSeconds': 4.0, 'walkInSeconds': 2.5, 'eatSeconds': 10},   # 분위기 0일 때. 6초는 좌석이 놀아서 줄임 (PacingSimTests)
    'atmosphere': {'_note': '분위기 점수 = 놓인 가구·테이블의 atmosphere 합. 점점 덜 오르는 곡선: 도착 간격 = 하한 + (기본−하한)×half/(half+점수), 팁 = 최대×점수/(half+점수). 처음 직선식은 5분 만에 상한(PacingSim)이라 바꿈',
                   'minIntervalSeconds': 2.2, 'intervalHalfPoints': 60, 'maxTip': 0.4, 'tipHalfPoints': 100},
    'themeWeightPerItem': 0.6,
    '_themeNote': '손님 등장 가중치 = 1 + (그 손님 테마 가구 수 × themeWeightPerItem)',
    'service': {'fastServeSeconds': 15, 'fastServeTipRate': 0.2, 'shelfSlots': 3,
                'dishTipCoins': 2, 'dishAutoClearSeconds': 12},
    'rush': {'_note': '러시 타임: 2분 30초부터 4분마다 45초 동안 손님이 몰림(도착 간격 ×0.4, 하한 0.8초), 결제 팁 +20%. 5초 전 예고. 부지런한 플레이어의 바쁜 정점(손맛 시뮬 제안 4)',
             'firstAtSeconds': 150, 'everySeconds': 240, 'durationSeconds': 45, 'warnSeconds': 5,
             'arrivalMultiplier': 0.4, 'minIntervalSeconds': 0.8, 'tipBonus': 0.2},
    'start': {
        'coins': 30,
        '_note': '시작 카페: 테이블 2개 + 의자 4개(좌석 4) + 장식 2개. 좌표 = 바닥 칸 (x, y)',
        'tables': [{'x': 2, 'y': 4}, {'x': 5, 'y': 3}],
        'furniture': [{'id': 'basic_chair', 'x': 1, 'y': 4}, {'id': 'basic_chair', 'x': 3, 'y': 4},
                      {'id': 'basic_chair', 'x': 5, 'y': 2}, {'id': 'basic_chair', 'x': 4, 'y': 3},
                      {'id': 'monstera', 'x': 0, 'y': 1}, {'id': 'wildflower', 'x': 7, 'y': 6}],
    },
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
for k, v in names.items(): put(k, v)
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
    'ui.metrics_copy_format': '플레이 {0}분 | 첫 서빙 {1}분 | 첫 구매 {2}분 | 손님 {3} | 빠른 서빙 {4} | 번 코인 {5} | 구매 {6} | 배치 {7} | 이동 {8}',
}.items(): put(k, v)
json.dump(texts, open(tp, 'w'), ensure_ascii=False, indent=2)
print('guests', len(guests), 'furniture', len(furniture))
