"""오늘의단골 경제 모델 v3 (기획 v3, 2026-11-04 '긴 성장 곡선').
수치는 Assets/Resources/Data/config.json(= tools/data/build_v3_data.py)에서, 흐름은 플레이 시뮬레이션 분 단위 기록에서 읽는다.

사용 (저장소 루트):
  SIM_TIMELINE_DIR=$PWD/tools/economy/sim dotnet test tools/LogicTests --filter "FullyQualifiedName~PlaySessionSim&FullyQualifiedName~240"
  python3 tools/economy/build_econ_v3.py            → docs/오늘의단골_경제모델_v3.xlsx

시뮬레이션 봇은 0.7초마다 누르는 '아주 부지런한' 사람이라, 사람 시간 = 봇 시간 × HUMAN (기본 2.5)로 어림한다.
"""
import csv, json, os, sys
from openpyxl import Workbook
from openpyxl.chart import LineChart, Reference
from openpyxl.styles import Font, PatternFill, Alignment
from openpyxl.utils import get_column_letter

ROOT = os.getcwd()
CFG = json.load(open(os.path.join(ROOT, 'Assets/Resources/Data/config.json')))
SIM = os.path.join(ROOT, 'tools/economy/sim')
OUT = os.path.join(ROOT, 'docs/오늘의단골_경제모델_v3.xlsx')
HUMAN = 2.5          # 사람은 봇보다 이만큼 느리다고 어림
DAILY = 30           # 하루 플레이(분) 목표

HEAD = Font(bold=True, color='FFFFFF'); HFILL = PatternFill('solid', fgColor='8A5A3B')
NOTE = Font(italic=True, color='7A6A5A')
wb = Workbook()

def sheet(title, header, rows, widths=None, note=None):
    ws = wb.create_sheet(title)
    r0 = 1
    if note:
        ws.cell(1, 1, note).font = NOTE; r0 = 3
    for j, h in enumerate(header, 1):
        c = ws.cell(r0, j, h); c.font = HEAD; c.fill = HFILL; c.alignment = Alignment(horizontal='center')
    for i, row in enumerate(rows, r0 + 1):
        for j, v in enumerate(row, 1): ws.cell(i, j, v)
    for j, w in enumerate(widths or [14] * len(header), 1): ws.column_dimensions[get_column_letter(j)].width = w
    ws.freeze_panes = ws.cell(r0 + 1, 1)
    return ws, r0

# ---------------------------------------------------------------- 시뮬레이션 기록
tl = []
path = os.path.join(SIM, 'timeline_240.csv')
if os.path.exists(path):
    tl = [{k: float(v) for k, v in r.items()} for r in csv.DictReader(open(path))]

def first(pred):
    for r in tl:
        if pred(r): return r['minute']
    return None

st_max = len(CFG['stationUpgrade']['costs']) + 1
staff_max = sum(len(s['intervals']) for s in CFG['staff'])
miles = [
    ('기구 업그레이드 시작', first(lambda r: r['stationAvgLevel'] > 1.0)),
    ('첫 친구', first(lambda r: r['friends'] >= 1)),
    ('바닥 7×14', first(lambda r: r['floor'] >= 14)),
    ('손님 2무리 (16명)', first(lambda r: r['unlockedGuests'] >= 16)),
    ('첫 직원', first(lambda r: r['staffLevels'] >= 1)),
    ('정원 빈터 2곳 (C안)', first(lambda r: r.get('gardenPlots', 0) >= 2)),
    ('정원 빈터 6곳', first(lambda r: r.get('gardenPlots', 0) >= 6)),
    ('정원 가구 6개', first(lambda r: r.get('gardenItems', 0) >= 6)),
    ('정원 분위기 최대(재화 정원 가구 3종)', None if not tl else first(lambda r: r.get('gardenPremium', 0) >= 3)),
    ('첫 수확 (텃밭)', first(lambda r: r.get('cropsHarvested', 0) >= 1)),
    ('빈터 다듬기 절반 (레벨 합 18)', first(lambda r: r.get('plotLevels', 0) >= 18)),
    ('빈터 모두 Lv5 (레벨 합 30)', first(lambda r: r.get('plotLevels', 0) >= 30)),
    ('바닥 7×18', first(lambda r: r['floor'] >= 18)),
    ('첫 단짝', first(lambda r: r['besties'] >= 1)),
    ('손님 3무리 (24명)', first(lambda r: r['unlockedGuests'] >= 24)),
    ('친구 24명', first(lambda r: r['friends'] >= 24)),
    ('단짝 24명', first(lambda r: r['besties'] >= 24)),
    ('원두 1등급 (원두 가게)', first(lambda r: r.get('beanGrade', 0) >= 1)),
    ('원두 3등급', first(lambda r: r.get('beanGrade', 0) >= 3)),
    ('마을 첫 건물', first(lambda r: r.get('villageLevel', 0) >= 1)),
    ('마을 5채', first(lambda r: r.get('villageLevel', 0) >= 5)),
    ('마을 10채 (다 지음)', first(lambda r: r.get('villageLevel', 0) >= 10)),
    (f'기구 4개 모두 Lv{st_max}', first(lambda r: r['stationAvgLevel'] >= st_max - 0.001)),
    ('직원 모두 최고 레벨', first(lambda r: r['staffLevels'] >= staff_max)),
]
rows = []
for name, m in miles:
    if m is None: rows.append((name, '240분 안에 안 됨', '', '')); continue
    h = m * HUMAN
    rows.append((name, round(m), round(h), f'{h / DAILY:.1f}일째'))

# ---------------------------------------------------------------- 시트
ws = wb.active; ws.title = '안내'
for i, line in enumerate([
    '오늘의단골 경제 모델 v3 — 기획 v3 (docs/game-design-v3.md), 2026-11-04 긴 성장 곡선',
    '',
    '· 수치 출처: Assets/Resources/Data/config.json (생성: tools/data/build_v3_data.py). 이 엑셀은 그 수치를 보기 좋게 옮긴 것 — 고칠 땐 build_v3_data.py를 고친 뒤 다시 만든다.',
    '· 흐름: PlaySessionSim(0.7초마다 누르는 부지런한 봇, 20초마다 가게 확인) 240분 기록 → tools/economy/sim/timeline_240.csv',
    f'· 사람 시간 = 봇 시간 × {HUMAN} 로 어림, 하루 {DAILY}분 플레이 기준 며칠째인지.',
    '· 목표: 하루 30분씩 2주(약 7시간) 동안 새 목표가 끊기지 않기. 첫 30분은 2~3분마다 새 목표.',
    '· v1 경제 모델(docs/오늘의단골_경제모델_v1.xlsx)은 숨은 취향·단골 규칙 기준이라 기록으로만 남김.',
    '',
    '다시 만들기:',
    '  SIM_TIMELINE_DIR=$PWD/tools/economy/sim dotnet test tools/LogicTests --filter "FullyQualifiedName~PlaySessionSim&FullyQualifiedName~240"',
    '  python3 tools/economy/build_econ_v3.py',
], 1):
    ws.cell(i, 1, line).font = Font(bold=(i == 1), size=13 if i == 1 else 11)
ws.column_dimensions['A'].width = 120

sheet('성장 이정표', ['이정표', '봇(분)', '사람 어림(분)', f'하루 {DAILY}분이면'], rows, [30, 12, 16, 16],
      note=f'플레이 시뮬레이션 240분 기록에서. 사람 = 봇 × {HUMAN}')

su = CFG['stationUpgrade']
r, cum = [], 0
for lv in range(1, st_max + 1):
    cost = su['costs'][lv - 2] if lv >= 2 else 0
    cum += cost
    slots = 1 + (lv >= su['extraSlotLevel']) + (su.get('secondExtraSlotLevel', 0) > 0 and lv >= su['secondExtraSlotLevel'])
    r.append((lv, cost, cum, round(max(0.3, 1 - su['cookSpeedPerLevel'] * (lv - 1)), 2), round(1 + su['priceBonusPerLevel'] * (lv - 1), 2), slots, cum * 4))
sheet('조리 기구', ['레벨', '이 레벨 비용', '누적(한 기구)', '제조 시간 배율', '메뉴 가격 배율', '동시에', '누적(기구 4개)'], r,
      [8, 14, 14, 15, 15, 9, 15], note=su.get('_note'))

r = []
s0, s1 = CFG['staff'][0], CFG['staff'][1]
for lv in range(1, len(s0['intervals']) + 1):
    r.append((lv, s0['intervals'][lv - 1], s0['hireCost'] if lv == 1 else s0['levelCosts'][lv - 2],
              s1['hireCost'] if lv == 1 else s1['levelCosts'][lv - 2]))
sheet('직원', ['레벨', '일하는 간격(초)', '서빙 알바 비용', '주방 알바 비용'], r, [8, 16, 16, 16], note=CFG.get('_staffNote'))

ex = CFG['expansion']; gs = CFG['guestStages']; af = CFG['affection']
r = [('바닥', f"{w}×{d}", c) for w, d, c in zip(ex.get('widths') or ex['sizes'], ex.get('depths') or ex['sizes'], ex['costs'])]
r += [('손님 무리', f'{i + 1}무리 (+8명)', f'소문(누적 하트) {h}') for i, h in enumerate(gs['heartsNeeded'])]
r += [('호감도', ['처음 보는 손님', '친구', '단짝'][i], f"하트 {h} · 방문 {af.get('tokenEveryVisits', 1)}번마다 재화 {t}") for i, (h, t) in enumerate(zip(af['levelHearts'], af['tokensPerVisit']))]
r += [('인테리어', it['id'], f"{it['price']}코인 + 재화 {it['tokenCost']}") for it in CFG['interiors']]
sheet('바닥·손님·호감도', ['종류', '단계', '조건·비용'], r, [14, 18, 40], note=gs.get('_note'))

vg, bn = CFG['village'], CFG['beans']
r = [('마을', i + 1, p['id'], p['cost'], '', f"분위기 +{p['atmosphere']}") for i, p in enumerate(vg['projects'])]
r += [('원두', g + 1, bn['gradeNameKeys'][g + 1] if g + 1 < len(bn['gradeNameKeys']) else '', c, t, f"커피·라떼 +{round(bn['priceBonusPerGrade'] * 100 * (g + 1))}%")
      for g, (c, t) in enumerate(zip(bn['costs'], bn['tokenCosts'] + [0] * len(bn['costs'])))]
r += [('지도 시설', '', f['id'], '', '', f"{f['unlock']} {f['unlockValue']} → {f['action']}") for f in CFG['map']['facilities']]
sheet('후반 - 마을·원두·시설', ['종류', '단계', '이름', '코인', '재화(레트로 티켓)', '효과·조건'], r, [12, 8, 18, 12, 18, 36],
      note=vg.get('_note', '') + ' / ' + bn.get('_note', ''))

if tl:
    hdr = ['분', '코인', '번 코인 누적', '분당 수입', '손님 누적', '좌석', '바닥 깊이', '분위기', '기구 평균 Lv', '직원 Lv 합', '온 손님', '친구', '단짝', '할 일 없음 %', '터치/분']
    rows, prev = [], 0
    for t in tl:
        rows.append((t['minute'], t['coins'], t['earned'], t['earned'] - prev, t['guests'], t['seats'], t['floor'], t['atmosphere'],
                     t['stationAvgLevel'], t['staffLevels'], t['unlockedGuests'], t['friends'], t['besties'], t['idlePct'], t['tapsPerMin']))
        prev = t['earned']
    ws, r0 = sheet('타임라인(240분)', hdr, rows, [7] + [11] * (len(hdr) - 1), note='플레이 시뮬레이션 1분마다 (봇 기준)')
    n = len(rows)
    ch = LineChart(); ch.title = '분당 수입 (코인)'; ch.height = 8; ch.width = 22
    ch.add_data(Reference(ws, min_col=4, min_row=r0, max_row=r0 + n), titles_from_data=True)
    ch.set_categories(Reference(ws, min_col=1, min_row=r0 + 1, max_row=r0 + n))
    ws.add_chart(ch, 'Q3')
    ch2 = LineChart(); ch2.title = '손님 · 친구 · 단짝'; ch2.height = 8; ch2.width = 22
    for col in (11, 12, 13): ch2.add_data(Reference(ws, min_col=col, min_row=r0, max_row=r0 + n), titles_from_data=True)
    ch2.set_categories(Reference(ws, min_col=1, min_row=r0 + 1, max_row=r0 + n))
    ws.add_chart(ch2, 'Q21')

wb.save(OUT)
print('saved', OUT)
for name, m in miles: print(f'{name}: {m}')
