import sys
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.comments import Comment
from openpyxl.utils import get_column_letter

OUT = sys.argv[1]
P = dict(  # tunable defaults (may be overridden by argv JSON)
    exp1=6000, exp2=80000, tier0=80, tier1=250, tier2=6000,
    up_base=400, up_growth=1.7, offline_eff=0.1,
)
if len(sys.argv) > 2:
    import json
    P.update(json.loads(sys.argv[2]))

F = "Arial"
BLUE = Font(name=F, color="0000FF")
BLACK = Font(name=F)
GREEN = Font(name=F, color="008000")
BOLD = Font(name=F, bold=True)
TITLE = Font(name=F, bold=True, size=14)
HDR = Font(name=F, bold=True, color="FFFFFF")
HDR_FILL = PatternFill("solid", fgColor="5B4636")
YELLOW = PatternFill("solid", fgColor="FFFF00")
OUTFILL = PatternFill("solid", fgColor="E8F4EA")
thin = Side(style="thin", color="BFBFBF")
BOX = Border(left=thin, right=thin, top=thin, bottom=thin)

wb = Workbook()


def header(ws, row, labels, widths=None):
    for i, l in enumerate(labels, 1):
        c = ws.cell(row=row, column=i, value=l)
        c.font = HDR
        c.fill = HDR_FILL
        c.alignment = Alignment(horizontal="center", vertical="center", wrap_text=True)
        c.border = BOX
    if widths:
        for i, w in enumerate(widths, 1):
            ws.column_dimensions[get_column_letter(i)].width = w


def cell(ws, ref, value, font=BLACK, fmt=None, fill=None):
    c = ws[ref]
    c.value = value
    c.font = font
    c.border = BOX
    if fmt:
        c.number_format = fmt
    if fill:
        c.fill = fill
    return c


# ---------------- 안내 ----------------
ws = wb.active
ws.title = "안내"
ws.column_dimensions["A"].width = 100
lines = [
    ("오늘의 단골 경제 모델 v1", TITLE),
    ("", BLACK),
    ("목적: 코인 수입·가격·업그레이드·확장 비용을 숫자로 짜고, 유저 흐름 v1의 목표 시점(첫 자동화 15~20분, 첫 확장 첫 주 등)에 맞는지 검증해요.", BLACK),
    ("", BLACK),
    ("사용법", BOLD),
    ("1. '입력값' 시트의 파란 글씨 숫자를 바꿔요. 노란 칸은 결과에 가장 크게 영향을 주는 핵심 레버예요.", BLACK),
    ("2. '메뉴', '업그레이드', '가구' 시트의 파란 글씨도 수정할 수 있어요.", BLACK),
    ("3. '진행 시뮬레이션' 시트의 '판정' 열에서 각 구간이 목표 시점 안에 들어오는지 확인해요 (OK / 너무 빠름 / 너무 느림).", BLACK),
    ("4. '태그 점검' 시트에서 모든 취향 태그에 가구가 2개 이상 있는지 확인해요 (퍼즐 선택지 확보).", BLACK),
    ("", BLACK),
    ("글자 색 규칙", BOLD),
    ("파란 글씨 = 직접 입력하는 값 / 검정 글씨 = 수식(건드리지 않기) / 초록 글씨 = 다른 시트 값을 가져오는 수식", BLACK),
    ("", BLACK),
    ("모델의 가정 (단순화)", BOLD),
    ("- 손님은 자리마다 '식사 시간 + 다음 손님 도착 간격'마다 1명씩 처리돼요. 제작 속도가 더 느리면 제작이 병목이 돼요.", BLACK),
    ("- 자동화 전에는 오프라인 수익이 0이에요 (탭해야만 제작). 첫 자동화가 방치 수익의 관문이에요.", BLACK),
    ("- 오프라인 효율은 온라인의 일부만 주도록 낮게 잡았어요. 접속해서 추리하는 플레이가 의미 있게 하려는 의도예요.", BLACK),
    ("- 단골 수 조건(확장)은 코인이 아니라 추리 플레이로 채워지므로 이 모델에서는 계산하지 않고 표시만 해요.", BLACK),
    ("- 모든 초기값은 11/2 기획 단계의 가안이에요. 프로토타입 플레이 후 실제 값으로 보정해요.", BLACK),
]
for i, (t, f) in enumerate(lines, 1):
    c = ws.cell(row=i, column=1, value=t)
    c.font = f
    c.alignment = Alignment(wrap_text=True, vertical="top")

# ---------------- 입력값 ----------------
wi = wb.create_sheet("입력값")
wi["A1"] = "입력값 (파란 글씨를 수정)"
wi["A1"].font = TITLE
header(wi, 3, ["항목", "값", "단위", "설명"], [34, 12, 12, 70])
inputs = [
    ("[플레이 패턴]", None, None, None, False),
    ("하루 접속 횟수", 2, "회", "유저 흐름 v1 가정", False),
    ("접속당 플레이 시간", 7, "분", "하루 10~15분 목표", False),
    ("수동 제작 집중도", 0.6, "비율", "온라인 시간 중 실제로 탭하는 비율", False),
    ("탭 속도", 3, "탭/초", "", False),
    ("메뉴 1개 제작 탭 수", 6, "탭", "", False),
    ("[손님]", None, None, None, False),
    ("손님 식사 시간", 40, "초", "", True),
    ("다음 손님 도착 간격", 8, "초", "자리가 빈 뒤 다음 손님이 앉기까지", False),
    ("취향 1개 적중당 팁 보너스", 0.15, "비율", "취향 3개 모두 맞으면 +45%", True),
    ("[오프라인·광고]", None, None, None, False),
    ("오프라인 효율", P["offline_eff"], "비율", "온라인 대비 오프라인 수입 비율", True),
    ("오프라인 수령 상한", 4, "시간", "시간 조작 대책 겸 재접속 유도", True),
    ("보상형 광고 시청 비율", 0.5, "비율", "오프라인 수령 시 광고를 보는 유저 비율 가정", False),
    ("보상형 광고 배율", 2, "배", "오프라인 수익 2배 수령", False),
    ("[러시 타임]", None, None, None, False),
    ("러시 횟수", 2, "회/일", "점심·저녁", False),
    ("러시 지속 시간", 3, "분", "", False),
    ("러시 수익 배율", 1.5, "배", "", False),
    ("러시 참여율", 0.3, "비율", "러시 시간에 접속해 있을 확률", False),
    ("[가구 가격 (해금 단계별)]", None, None, None, False),
    ("가구 가격: 시작 단계", P["tier0"], "코인", "", True),
    ("가구 가격: 확장 1단계", P["tier1"], "코인", "", True),
    ("가구 가격: 확장 2단계", P["tier2"], "코인", "", True),
    ("첫 자동화 전 가구 구매 개수", 2, "개", "튜토리얼 쿠션 의자 등", False),
    ("다음 확장 전 가구 구매 비율", 0.6, "비율", "해금된 가구 중 다음 확장 전까지 사는 비율 가정", False),
    ("[카페 확장]", None, None, None, False),
    ("확장 1 비용 (자리 2→4)", P["exp1"], "코인", "", True),
    ("확장 1 단골 조건", 3, "명", "표시용 (코인 계산에 미포함)", False),
    ("확장 2 비용 (자리 4→6)", P["exp2"], "코인", "", True),
    ("확장 2 단골 조건", 8, "명", "표시용 (코인 계산에 미포함)", False),
    ("[도구 업그레이드]", None, None, None, False),
    ("업그레이드 기본 비용 (Lv1)", P["up_base"], "코인", "첫 자동화 비용", True),
    ("업그레이드 비용 증가율", P["up_growth"], "배/레벨", "", True),
    ("자동 제작 시간 (Lv1)", 8, "초", "", False),
    ("자동 제작 시간 감소율", 0.88, "배/레벨", "", False),
    ("자동 제작 시간 최소값", 2, "초", "", False),
    ("가격 배율 증가 (레벨당)", 0.1, "배", "Lv1 = 1.0, Lv2 = 1.1 ...", False),
]
ref = {}
r = 4
for name, val, unit, desc, key in inputs:
    if val is None:
        c = wi.cell(row=r, column=1, value=name)
        c.font = BOLD
    else:
        cell(wi, f"A{r}", name)
        fmt = "0%" if unit == "비율" else ("#,##0" if isinstance(val, int) else "0.00")
        cell(wi, f"B{r}", val, BLUE, fmt, YELLOW if key else None)
        cell(wi, f"C{r}", unit)
        cell(wi, f"D{r}", desc)
        ref[name] = f"입력값!$B${r}"
    r += 1
wi.cell(row=r + 1, column=1, value="노란 칸 = 결과에 크게 영향을 주는 핵심 레버. 모든 값은 11/2 기획 가안(출처: 사용자와 합의한 기획 + 임의 초기값).").font = Font(name=F, italic=True, color="7F7F7F")

I = lambda k: ref[k]

# ---------------- 메뉴 ----------------
wm = wb.create_sheet("메뉴")
wm["A1"] = "메뉴 (6종)"
wm["A1"].font = TITLE
header(wm, 3, ["메뉴", "가격(코인)", "해금 단계", "비고"], [18, 12, 12, 40])
menus = [("커피", 10, 0, "튜토리얼"), ("홍차", 12, 0, ""), ("쿠키", 15, 0, ""),
         ("케이크", 25, 1, "확장 1 해금"), ("파르페", 35, 1, "확장 1 해금"), ("특제 라떼", 50, 2, "확장 2 해금")]
for i, (n, p, s, note) in enumerate(menus, 4):
    cell(wm, f"A{i}", n, BLUE)
    cell(wm, f"B{i}", p, BLUE, "#,##0")
    cell(wm, f"C{i}", s, BLUE, "0")
    cell(wm, f"D{i}", note)
wm["A11"] = "해금 단계: 0 = 시작, 1 = 확장 1 이후, 2 = 확장 2 이후"
wm["A11"].font = Font(name=F, italic=True, color="7F7F7F")
MENU_P = "메뉴!$B$4:$B$9"
MENU_S = "메뉴!$C$4:$C$9"

# ---------------- 업그레이드 ----------------
wu = wb.create_sheet("업그레이드")
wu["A1"] = "도구 업그레이드 (커피머신 등)"
wu["A1"].font = TITLE
header(wu, 3, ["레벨", "비용(코인)", "자동 제작 시간(초)", "자동 처리량(개/분)", "가격 배율", "누적 비용"], [8, 14, 18, 18, 12, 14])
for i, lv in enumerate(range(0, 11), 4):
    cell(wu, f"A{i}", lv, BLACK, "0")
    if lv == 0:
        cell(wu, f"B{i}", 0, BLACK, "#,##0")
        cell(wu, f"C{i}", "자동화 없음")
        cell(wu, f"D{i}", 0, BLACK, "0.0")
        cell(wu, f"E{i}", 1, BLACK, "0.00")
        cell(wu, f"F{i}", "=B4", BLACK, "#,##0")
    else:
        cell(wu, f"B{i}", f"=ROUND({I('업그레이드 기본 비용 (Lv1)')}*{I('업그레이드 비용 증가율')}^(A{i}-1),-1)", BLACK, "#,##0")
        cell(wu, f"C{i}", f"=MAX({I('자동 제작 시간 최소값')},{I('자동 제작 시간 (Lv1)')}*{I('자동 제작 시간 감소율')}^(A{i}-1))", BLACK, "0.0")
        cell(wu, f"D{i}", f"=60/C{i}", BLACK, "0.0")
        cell(wu, f"E{i}", f"=1+{I('가격 배율 증가 (레벨당)')}*(A{i}-1)", BLACK, "0.00")
        cell(wu, f"F{i}", f"=F{i-1}+B{i}", BLACK, "#,##0")
UP_LV = "업그레이드!$A$4:$A$14"
UP_COST = "업그레이드!$B$4:$B$14"
UP_THR = "업그레이드!$D$4:$D$14"
UP_MUL = "업그레이드!$E$4:$E$14"

# ---------------- 가구 ----------------
wf = wb.create_sheet("가구")
wf["A1"] = "가구 30개 (가안)"
wf["A1"].font = TITLE
header(wf, 3, ["번호", "이름(가안)", "주 태그", "계열", "테마", "소음축 (+활기/−조용)", "빛축 (+밝음/−아늑)", "해금 단계", "가격(코인)"],
       [6, 18, 12, 10, 10, 18, 18, 10, 12])
furn = [
    # name, main tag, family, theme, noise, light, stage
    ("몬스테라 화분", "식물", "소품", "숲속", 0, 0, 0),
    ("해초 수조", "식물", "소품", "바다", 0, 0, 1),
    ("원목 책장", "책", "소품", "숲속", -1, 0, 0),
    ("잡지 꽂이", "책", "소품", "레트로", 0, 0, 1),
    ("빈백 쿠션", "쿠션", "소품", "", 0, 0, 0),
    ("조개 쿠션", "쿠션", "소품", "바다", 0, 0, 0),
    ("들꽃 화병", "꽃", "소품", "숲속", 0, 0, 0),
    ("장미 화병", "꽃", "소품", "레트로", 0, 0, 1),
    ("축음기", "음악", "소품", "레트로", 2, 0, 0),
    ("소라 오르골", "음악", "소품", "바다", -1, 0, 2),
    ("쿠키 진열대", "간식", "소품", "레트로", 0, 0, 0),
    ("과일 바구니", "간식", "소품", "숲속", 0, 0, 1),
    ("두꺼운 커튼", "조용함", "분위기", "", -2, -1, 0),
    ("방음 칸막이", "조용함", "분위기", "", -2, 0, 1),
    ("네온 간판", "활기", "분위기", "레트로", 1, 1, 2),
    ("다트판", "활기", "분위기", "", 2, 0, 1),
    ("조개 램프", "밝음", "분위기", "바다", 0, 2, 0),
    ("채광창", "밝음", "분위기", "", 0, 2, 2),
    ("벽난로", "아늑함", "분위기", "숲속", 0, -2, 1),
    ("캔들 선반", "아늑함", "분위기", "", 0, -2, 2),
    ("통나무 벽장식", "숲속", "테마", "숲속", 0, 0, 1),
    ("버섯 스툴", "숲속", "테마", "숲속", 0, 0, 2),
    ("구명 튜브 장식", "바다", "테마", "바다", 0, 0, 1),
    ("돛단배 모형", "바다", "테마", "바다", 0, 0, 2),
    ("체크무늬 러그", "레트로", "테마", "레트로", 0, 0, 2),
    ("레트로 벽시계", "레트로", "테마", "레트로", 0, 0, 2),
    ("기본 의자", "중립", "중립", "", 0, 0, 0),
    ("화이트 러그", "중립", "중립", "", 0, 0, 0),
    ("심플 벽선반", "중립", "중립", "", 0, 0, 0),
    ("메뉴 보드", "중립", "중립", "", 0, 0, 0),
]
tier = {0: I("가구 가격: 시작 단계"), 1: I("가구 가격: 확장 1단계"), 2: I("가구 가격: 확장 2단계")}
for i, (n, t, fam, th, nz, lt, st) in enumerate(furn, 4):
    cell(wf, f"A{i}", i - 3, BLACK, "0")
    cell(wf, f"B{i}", n, BLUE)
    cell(wf, f"C{i}", t, BLUE)
    cell(wf, f"D{i}", fam, BLUE)
    cell(wf, f"E{i}", th, BLUE)
    cell(wf, f"F{i}", nz, BLUE, "+0;-0;0")
    cell(wf, f"G{i}", lt, BLUE, "+0;-0;0")
    cell(wf, f"H{i}", st, BLUE, "0")
    cell(wf, f"I{i}", f"=IF(H{i}=0,{tier[0]},IF(H{i}=1,{tier[1]},{tier[2]}))", GREEN, "#,##0")
last = 3 + len(furn)
F_TAG = f"가구!$C$4:$C${last}"
F_THEME = f"가구!$E$4:$E${last}"
F_NZ = f"가구!$F$4:$F${last}"
F_LT = f"가구!$G$4:$G${last}"
F_ST = f"가구!$H$4:$H${last}"
F_PR = f"가구!$I$4:$I${last}"
wf[f"A{last+2}"] = "해금 단계: 0 = 시작, 1 = 확장 1 이후, 2 = 확장 2 이후. 이름은 가안이며 디자인 단계에서 바뀔 수 있어요."
wf[f"A{last+2}"].font = Font(name=F, italic=True, color="7F7F7F")
for col, lab, f in [("H", "단계 0 합계", 0), ("H", "단계 1 합계", 1), ("H", "단계 2 합계", 2)]:
    pass
sr = last + 4
wf[f"B{sr}"] = "해금 단계별 가구 합계"
wf[f"B{sr}"].font = BOLD
header_row = sr + 1
for j, lab in enumerate(["단계", "개수", "가격 합계"]):
    c = wf.cell(row=header_row, column=2 + j, value=lab)
    c.font = HDR
    c.fill = HDR_FILL
    c.border = BOX
STAGE_SUM = {}
for k in range(3):
    rr = header_row + 1 + k
    cell(wf, f"B{rr}", k, BLACK, "0")
    cell(wf, f"C{rr}", f"=COUNTIF({F_ST},B{rr})", BLACK, "0")
    cell(wf, f"D{rr}", f"=SUMIF({F_ST},B{rr},{F_PR})", BLACK, "#,##0")
    STAGE_SUM[k] = f"가구!$D${rr}"

# ---------------- 태그 점검 ----------------
wt = wb.create_sheet("태그 점검")
wt["A1"] = "태그 점검: 취향마다 고를 수 있는 가구가 2개 이상인가?"
wt["A1"].font = TITLE
header(wt, 3, ["계열", "태그", "해당 가구 수", "판정"], [10, 12, 14, 14])
checks = [("소품", t) for t in ["식물", "책", "쿠션", "꽃", "음악", "간식"]] + \
         [("분위기", t) for t in ["조용함", "활기", "밝음", "아늑함"]] + \
         [("테마", t) for t in ["숲속", "바다", "레트로"]]
for i, (fam, t) in enumerate(checks, 4):
    cell(wt, f"A{i}", fam)
    cell(wt, f"B{i}", t)
    if fam == "소품":
        f = f'=COUNTIF({F_TAG},B{i})'
    elif t == "조용함":
        f = f'=COUNTIF({F_NZ},"<0")'
    elif t == "활기":
        f = f'=COUNTIF({F_NZ},">0")'
    elif t == "밝음":
        f = f'=COUNTIF({F_LT},">0")'
    elif t == "아늑함":
        f = f'=COUNTIF({F_LT},"<0")'
    else:
        f = f'=COUNTIF({F_THEME},B{i})'
    cell(wt, f"C{i}", f, BLACK, "0")
    cell(wt, f"D{i}", f'=IF(C{i}>=2,"OK","부족")')
n = 4 + len(checks) + 1
wt[f"A{n}"] = "분위기는 가구의 축 점수 부호로 셉니다 (예: 소음축이 음수면 조용함). 테마는 '테마' 열 기준."
wt[f"A{n}"].font = Font(name=F, italic=True, color="7F7F7F")

# ---------------- 진행 시뮬레이션 ----------------
wsim = wb.create_sheet("진행 시뮬레이션")
wsim["A1"] = "진행 시뮬레이션: 목표 시점 검증"
wsim["A1"].font = TITLE
wsim["A2"] = "파란 글씨(구간별 상태 가정, 목표 시점)는 수정 가능. '판정'이 모두 OK가 되도록 '입력값'의 노란 칸을 조정해요."
wsim["A2"].font = Font(name=F, italic=True, color="7F7F7F")
cols = ["구간", "자리 수", "도구 레벨\n(구간 시작)", "메뉴\n해금 단계", "평균 적중\n취향 수",
        "평균 메뉴\n가격", "가격 배율", "손님 1명당\n코인", "자리 처리량\n(명/분)", "자동 처리량\n(개/분)",
        "수동 처리량\n(개/분)", "온라인 처리량\n(명/분)", "오프라인 처리량\n(명/분)", "온라인\n코인/분",
        "하루 온라인\n수입", "하루 오프라인\n수입", "하루 러시\n수입", "하루 합계", "업그레이드\n구매 시작 Lv",
        "업그레이드\n구매 끝 Lv", "업그레이드\n비용", "확장 비용", "가구 구매비", "필요 코인 합계",
        "소요 시간", "단위", "누적 일수", "목표 최소", "목표 최대", "판정"]
widths = [24, 8, 10, 10, 10, 10, 9, 11, 11, 11, 11, 12, 12, 11, 12, 13, 11, 12, 12, 12, 12, 11, 11, 13, 10, 6, 10, 9, 9, 11]
header(wsim, 4, cols, widths)
wsim.row_dimensions[4].height = 44
stages = [
    # label, seats, lv, menu stage, hits, up_from, up_to, exp, tmin, tmax
    ("① 시작 → 첫 자동화", 2, 0, 0, 0.3, 1, 1, None, 15, 20),
    ("② 첫 자동화 → 확장 1", 2, 1, 0, 0.8, 2, 3, "확장 1 비용 (자리 2→4)", 5, 7),
    ("③ 확장 1 → 확장 2", 4, 3, 1, 1.2, 4, 6, "확장 2 비용 (자리 4→6)", 12, 16),
    ("④ 확장 2 → 가구 전부 구매", 6, 6, 2, 1.8, 7, 10, None, 26, 30),
]
seat_thr = f"60/({I('손님 식사 시간')}+{I('다음 손님 도착 간격')})"
manual = f"{I('수동 제작 집중도')}*60*{I('탭 속도')}/{I('메뉴 1개 제작 탭 수')}"
buy = I("다음 확장 전 가구 구매 비율")
for idx, (lab, seats, lv, ms, hits, uf, ut, exp, tmin, tmax) in enumerate(stages):
    r = 5 + idx
    cell(wsim, f"A{r}", lab, BOLD)
    cell(wsim, f"B{r}", seats, BLUE, "0")
    cell(wsim, f"C{r}", lv, BLUE, "0")
    cell(wsim, f"D{r}", ms, BLUE, "0")
    cell(wsim, f"E{r}", hits, BLUE, "0.0")
    cell(wsim, f"F{r}", f'=AVERAGEIF({MENU_S},"<="&D{r},{MENU_P})', GREEN, "0.0")
    cell(wsim, f"G{r}", f"=INDEX({UP_MUL},MATCH(C{r},{UP_LV},0))", GREEN, "0.00")
    cell(wsim, f"H{r}", f"=F{r}*G{r}*(1+E{r}*{I('취향 1개 적중당 팁 보너스')})", BLACK, "0.0")
    cell(wsim, f"I{r}", f"=B{r}*{seat_thr}", BLACK, "0.00")
    cell(wsim, f"J{r}", f"=INDEX({UP_THR},MATCH(C{r},{UP_LV},0))", GREEN, "0.0")
    cell(wsim, f"K{r}", f"={manual}", BLACK, "0.0")
    cell(wsim, f"L{r}", f"=MIN(I{r},J{r}+K{r})", BLACK, "0.00")
    cell(wsim, f"M{r}", f"=MIN(I{r},J{r})", BLACK, "0.00")
    cell(wsim, f"N{r}", f"=L{r}*H{r}", BLACK, "#,##0.0")
    cell(wsim, f"O{r}", f"={I('하루 접속 횟수')}*{I('접속당 플레이 시간')}*N{r}", BLACK, "#,##0")
    cell(wsim, f"P{r}", f"={I('하루 접속 횟수')}*MIN(24/{I('하루 접속 횟수')},{I('오프라인 수령 상한')})*60*M{r}*H{r}*{I('오프라인 효율')}*(1+{I('보상형 광고 시청 비율')}*({I('보상형 광고 배율')}-1))", BLACK, "#,##0")
    cell(wsim, f"Q{r}", f"={I('러시 횟수')}*{I('러시 지속 시간')}*N{r}*({I('러시 수익 배율')}-1)*{I('러시 참여율')}", BLACK, "#,##0")
    cell(wsim, f"R{r}", f"=O{r}+P{r}+Q{r}", BLACK, "#,##0", OUTFILL)
    cell(wsim, f"S{r}", uf, BLUE, "0")
    cell(wsim, f"T{r}", ut, BLUE, "0")
    cell(wsim, f"U{r}", f'=SUMIFS({UP_COST},{UP_LV},">="&S{r},{UP_LV},"<="&T{r})', GREEN, "#,##0")
    cell(wsim, f"V{r}", f"={I(exp)}" if exp else 0, GREEN if exp else BLACK, "#,##0")
    if idx == 0:
        wf_cost = f"={I('첫 자동화 전 가구 구매 개수')}*{I('가구 가격: 시작 단계')}"
    elif idx == 1:
        wf_cost = f"=MAX(0,{buy}*{STAGE_SUM[0]}-W5)"
    elif idx == 2:
        wf_cost = f"=(1-{buy})*{STAGE_SUM[0]}+{buy}*{STAGE_SUM[1]}"
    else:
        wf_cost = f"=(1-{buy})*{STAGE_SUM[1]}+{STAGE_SUM[2]}"
    cell(wsim, f"W{r}", wf_cost, GREEN, "#,##0")
    cell(wsim, f"X{r}", f"=U{r}+V{r}+W{r}", BLACK, "#,##0")
    if idx == 0:
        cell(wsim, f"Y{r}", f"=X{r}/N{r}", BLACK, "0.0", OUTFILL)
        cell(wsim, f"Z{r}", "분")
        cell(wsim, f"AA{r}", 1, BLACK, "0.0")
        val = f"Y{r}"
    else:
        cell(wsim, f"Y{r}", f"=X{r}/R{r}", BLACK, "0.0", OUTFILL)
        cell(wsim, f"Z{r}", "일")
        cell(wsim, f"AA{r}", f"=AA{r-1}+Y{r}", BLACK, "0.0", OUTFILL)
        val = f"AA{r}"
    cell(wsim, f"AB{r}", tmin, BLUE, "0")
    cell(wsim, f"AC{r}", tmax, BLUE, "0")
    cell(wsim, f"AD{r}", f'=IF({val}<AB{r},"너무 빠름",IF({val}>AC{r},"너무 느림","OK"))', BOLD)

notes = [
    "읽는 법",
    "- ① 구간은 '분' 단위(첫날 온라인 플레이, 수동 제작만)로 판정하고, ②~④는 '누적 일수'로 판정해요.",
    "- 목표: ① 15~20분(첫 자동화), ② 첫 주 5~7일(확장 1), ③ 12~16일(확장 2), ④ 26~30일(가구 전부 = 4주 콘텐츠).",
    "- 하루 오프라인 수입 = 접속 횟수 × min(접속 간격, 수령 상한) × 오프라인 처리량 × 코인 × 효율 × (광고 보정).",
    "- 업그레이드 구매 범위와 구간별 상태(자리 수, 레벨, 적중 수)는 가정이에요. 실제 플레이 순서와 다르면 파란 칸을 고쳐요.",
    "- 단골 수 조건(확장 1: 3명, 확장 2: 8명)은 추리 플레이 속도에 달려 있어서 이 표에 없어요. 프로토타입에서 따로 재요.",
]
for i, t in enumerate(notes):
    c = wsim.cell(row=11 + i, column=1, value=t)
    c.font = BOLD if i == 0 else BLACK
wsim.freeze_panes = "B5"

wb.save(OUT)
print("saved", OUT)
