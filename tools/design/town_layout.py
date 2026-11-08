"""v4 마을 화면 배치 데이터 (2026-11-06): 배경 그림(월드 px, 위에서 아래로) 위의 손님 자리·걷는 길·카페 문·사장님 자리.
배경: Resources/Sprites/Town/town_bg.png (Gemini 동물 뺀 완성본 540×960, 2026-11-07 — 처음 그림과 구도가 같아 좌표 그대로).
좌표는 미리보기(docs/design/drafts/마을_Gemini원본_도트_2배.png, 화면 2배)에서 읽은 값 / 2.
사용: python3 tools/design/town_layout.py  →  Assets/Resources/Data/town_layout.json
"""
import json

# 들어오는 길: 아래 흙길 끝 → 다리 → 돌길 → 카페 앞마당 (손님은 이 길을 따라 자기 자리까지 걸어옴)
MAIN = [[150, 958], [190, 880], [250, 790], [300, 735], [320, 700], [380, 640], [400, 600], [345, 520], [290, 470], [230, 400], [200, 350]]

SPOTS = [   # 바람 자리 (game-design-v4 3장). path = MAIN 중 몇 번째 점까지 따라온 뒤 자리로
    {'x': 232, 'y': 375, 'via': 10, 'label': 'cafe_left'},     # 카페 문 앞 돌길 (파라솔 탁자 위에 서던 것 옮김, Unity 확인 2026-11-07)
    {'x': 440, 'y': 385, 'via': 10, 'label': 'cafe_right'},    # 오른쪽 파라솔 탁자 옆 흙길 (탁자 위에 서던 것 옮김)
    {'x': 292, 'y': 470, 'via': 8,  'label': 'field'},         # 밭 울타리 밖 흙길 (울타리와 겹치던 것 옮김)
    {'x': 410, 'y': 590, 'via': 6,  'label': 'orchard'},       # 과수원 앞
    {'x': 300, 'y': 735, 'via': 3,  'label': 'bridge'},        # 다리 옆
    {'x': 175, 'y': 785, 'via': 2,  'label': 'market'},        # 빵 노점 왼쪽 흙길 (노점 안에 서던 것 옮김)
]

BEDS = [    # 거두기 칸 (2026-11-07) — config.town.beds 순서와 같음. 표시(심기·자람·수확) 말풍선이 이 점 위에 뜸, 누르는 곳도 여기
    {'x': 90,  'y': 500},   # 밀 (밭 아래쪽 밀 줄)
    {'x': 150, 'y': 455},   # 딸기 (밭 가운데 호박 자리)
    {'x': 360, 'y': 495},   # 원두 (과수원 왼쪽 사과나무 밑동)
    {'x': 468, 'y': 505},   # 찻잎 (과수원 오른쪽 배나무 밑동)
]

# 마을 넓히기 (2026-11-07): 단계 i가 여는 땅의 가운데 (config.town.stages 순서). 열리기 전엔 잠긴 팻말, 열릴 때 화면이 이곳으로 감.
# 0 = 처음부터 있는 카페 앞(쓰지 않음) / 1 = 과수원 풀밭(town_bg_s0에서 덤불·바위 자리) / 2 = 강 건너 장터 빈 땅(town_bg_s1)
STAGE_SIGNS = [{'x': 262, 'y': 300}, {'x': 425, 'y': 470}, {'x': 300, 'y': 815}]

DATA = {
    '_note': 'v4 마을 화면 배치 (tools/design/town_layout.py가 만듦). 좌표 = 배경 그림 월드 px, 왼쪽 위 (0,0).',
    'background': 'Sprites/Town/town_bg',
    'worldW': 540, 'worldH': 960,
    'guestHeight': 34,            # 마을에서 손님 키(월드 px). 지금은 48px 그림을 줄여 그림 — 마을용 손님 그림이 오면 그 크기로
    'walkSpeed': 70,              # 월드 px/초
    'main': [{'x': x, 'y': y} for x, y in MAIN],   # JsonUtility는 중첩 배열을 못 읽어서 {x,y}
    'spots': SPOTS,
    'beds': BEDS,
    'cafeDoor': {'x': 248, 'y': 250, 'w': 52, 'h': 56},   # 누르면 카페 안
    'ownerHome': {'x': 262, 'y': 318},
    'workshop': {'x': 452, 'y': 262},
    'market': {'x': 236, 'y': 845},     # 장터 팻말 (2단계 빵 노점 앞, 2026-11-08) — 장터가 열리면 누르면 재료 사고팔기   # 공방 팻말 (오른쪽 위 공방 건물 앞, 오른쪽 둥근 버튼 줄을 피해 조금 왼쪽) — 누르면 공방 창   # 사장님이 서 있는 곳 (카페 문 앞)
    'ownerSpeed': 140,
    'stageSigns': STAGE_SIGNS,
}

json.dump(DATA, open('Assets/Resources/Data/town_layout.json', 'w'), ensure_ascii=False, indent=1)
print('ok Assets/Resources/Data/town_layout.json', len(SPOTS), 'spots')
