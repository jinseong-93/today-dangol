"""v4 새 가구 27개 (2026-11-07, 사용자 "초안대로 넣기" — docs/design/gemini-request-furniture.md '새 가구 초안').

왜: v4 봇 시뮬에서 카페 가구 42종을 12일째에 다 만들고(꾸밀 것이 바닥남), 상위 가구가 6종뿐이라 테마 재화가 쌓였음.
손님이 좋아하는데 맞는 가구가 없던 조합(바다+간식·바다+책·레트로+쿠션 등)도 채움. 새 시스템·재화 없이 있는 종류·태그만.

한 곳에서 읽음:
  - tools/data/build_v3_data.py  → furniture.json·texts_ko.json
  - tools/design/export_topdown.py → 임시 그림: 비슷한 가구 그림(base)의 색을 돌린 것 (Gemini 묶음 7~9가 오면 바꿈)
  - tools/design/check_sprites.py → 임시 그림은 '손그림 목록에 없음' 검사에서 뺌 (복셀이 아니라 base 그림을 복사한 것)

항목: (id, 이름, kind, tag, theme, 원래 가격, 재화, 분위기, base 그림, 색 돌리기(도, -180~180), 채도 배수)
원래 가격은 v3 기준(공방은 config.town.workshop.coinMultiplier를 곱함). 분위기 = 바닥 장식 가격/22, 벽·소품 1~3, 의자 1~2, 상위 10~14.
"""

NEW = [
    # ---- 숲+ (묶음 7)
    ('acorn_cookie_jar',  '도토리 쿠키 단지',   'tabletop', 'snack',   'forest', 50,  0,  2, 'cake_stand',     25, 1.0),
    ('hanging_fern',      '걸이 고사리',        'wall',     'plant',   'forest', 70,  0,  2, 'plant_shelf',    -15, 1.1),
    ('herbarium_shelf',   '식물 도감 책꽂이',   'decor',    'book',    'forest', 140, 0,  6, 'bookshelf',      40, 0.9),
    ('bluebell_bucket',   '블루벨 양동이',      'decor',    'flower',  'forest', 140, 0,  6, 'wildflower',     150, 1.0),
    ('moss_bench',        '이끼 통나무 벤치',   'seat',     '',        'forest', 70,  0,  1, 'mushroom_stool', 90, 0.8),
    ('bunny_lantern',     '토끼 등불',          'decor',    '',        'forest', 90,  0,  4, 'shell_lamp',     -25, 1.0),
    ('treehouse_bookcase', '나무집 책장',       'decor',    'book',    'forest', 300, 30, 14, 'bookshelf',     70, 1.1),
    ('mushroom_lamps',    '버섯 등 무리',       'decor',    '',        'forest', 200, 20, 10, 'mushroom_stool', -20, 1.2),
    ('owl_cuckoo_clock',  '부엉이 뻐꾸기시계',  'wall',     '',        'forest', 200, 20, 10, 'wall_clock',    30, 1.0),
    # ---- 바다+ (묶음 8)
    ('shell_cookie_tray', '조개 쿠키 쟁반',     'tabletop', 'snack',   'ocean',  50,  0,  2, 'shell_dish',     -30, 1.0),
    ('logbook_stand',     '항해 일지 받침대',   'decor',    'book',    'ocean',  140, 0,  6, 'magazine_rack',  170, 0.9),
    ('coral_pot',         '산호 화분',          'decor',    'plant',   'ocean',  140, 0,  6, 'monstera',       -110, 1.0),
    ('seaglass_vase',     '바다 유리 꽃병',     'decor',    'flower',  'ocean',  140, 0,  6, 'rose_vase',      160, 0.9),
    ('anchor_stool',      '닻 스툴',            'seat',     '',        'ocean',  70,  0,  1, 'wood_stool',     180, 0.7),
    ('ship_wheel',        '배 키 장식',         'wall',     '',        'ocean',  70,  0,  2, 'porthole',       -35, 1.0),
    ('whale_sofa',        '고래 쿠션 소파',     'seat',     'cushion', 'ocean',  300, 30, 14, 'beanbag',       175, 1.0),
    ('lighthouse_lamp',   '등대 스탠드',        'decor',    '',        'ocean',  300, 30, 14, 'shell_lamp',    150, 1.1),
    ('jellyfish_tank',    '해파리 수조',        'decor',    'plant',   'ocean',  200, 20, 10, 'seaweed_tank',  60, 1.0),
    # ---- 레트로+ (묶음 9)
    ('record_crate',      '레코드 상자',        'decor',    'music',   'retro',  140, 0,  6, 'magazine_rack',  -40, 1.1),
    ('velvet_armchair',   '벨벳 안락의자',      'seat',     'cushion', 'retro',  90,  0,  2, 'beanbag',        -60, 1.2),
    ('donut_display',     '도넛 진열대',        'decor',    'snack',   'retro',  140, 0,  6, 'cookie_stand',   -50, 1.1),
    ('typewriter_desk',   '타자기 책상',        'decor',    'book',    'retro',  140, 0,  6, 'simple_shelf',   -20, 1.1),
    ('floral_lamp',       '꽃무늬 램프',        'decor',    '',        'retro',  90,  0,  4, 'shell_lamp',     -90, 1.1),
    ('retro_tv',          '레트로 TV',          'decor',    '',        'retro',  90,  0,  4, 'gramophone',     130, 0.8),
    ('jukebox',           '주크박스',           'decor',    'music',   'retro',  300, 30, 14, 'gramophone',    -60, 1.3),
    ('pinball',           '핀볼 기계',          'decor',    '',        'retro',  300, 30, 14, 'cookie_stand',  100, 1.2),
    ('rotary_phone',      '다이얼 전화기',      'tabletop', '',        'retro',  200, 20, 10, 'candle',        -70, 1.1),
]

IDS = [n[0] for n in NEW]


def sprite_name(fid, kind):
    """그림 파일 이름 (벽 장식은 _W)."""
    return fid + '_W' if kind == 'wall' else fid
