# 손님 24명 설계 검증: 취향 조합 중복 여부, 각 손님이 자기 해금 단계 가구로 풀 수 있는지(최소 해답 탐색).
# 실행: cd tools/design && python3 guests24.py  → docs/design/guests_v1.json 갱신
import itertools, json, sys
sys.path.insert(0, ".")
from furniture30 import FURN

MOOD = {"dog": "lively", "squirrel": "lively", "rabbit": "quiet", "owl": "quiet",
        "penguin": "bright", "hedgehog": "bright", "cat": "cozy", "bear": "cozy"}
SPECIES_KO = {"dog": "강아지", "squirrel": "다람쥐", "rabbit": "토끼", "owl": "부엉이",
              "penguin": "펭귄", "hedgehog": "고슴도치", "cat": "고양이", "bear": "곰"}

# id, species, name, prop, theme, stage, 성격 한 줄, 디자인 포인트(색·소품),
# hints: (prop direct, prop metaphor), (mood direct, mood metaphor), (theme direct, theme metaphor)
G = [
 ("dog_a","dog","보리","cushion","retro",0,"첫 손님. 뭐든 신나 하는 동네 강아지","황토색, 빨간 반다나",
  ("푹신한 데 앉고 싶어요!","구름 위에 앉은 기분이면 좋겠다~"),("신나는 분위기가 좋아요!","발이 저절로 들썩였으면!"),("옛날 느낌 나는 물건이 좋아요","할머니 댁 다락방 냄새가 그리워요")),
 ("dog_b","dog","해랑","snack","ocean",1,"방학마다 바닷가에 가는 활발한 강아지","하늘색 털끝, 선글라스",
  ("맛있는 간식이 보이면 좋겠어요","입이 심심하지 않은 자리면…"),("시끌벅적한 게 좋아요!","놀이공원에 온 것 같으면 좋겠다!"),("바다 느낌이 나면 좋겠어요","파도 소리가 들리는 것 같으면…")),
 ("dog_c","dog","단풍","flower","forest",1,"산책이 취미인 꽃 좋아하는 강아지","적갈색, 귀에 꽂은 꽃",
  ("꽃이 있으면 좋겠어요","향기로운 길을 걷는 기분이면!"),("왁자지껄한 데가 좋아요","축제 한가운데 있는 것 같았으면!"),("숲 느낌이 좋아요","산책로 끝에 있는 오두막 같으면…")),
 ("squirrel_a","squirrel","도토리","snack","forest",1,"간식을 모아두는 게 취미인 다람쥐","갈색, 볼에 문 도토리",
  ("간식이 있는 자리가 좋아요","겨울잠 준비하듯 배부르고 싶어요"),("활기찬 게 좋아요!","나무 사이를 뛰어다니는 기분이면!"),("숲속 같은 분위기가 좋아요","도토리나무 아래 같았으면…")),
 ("squirrel_b","squirrel","밤톨","book","retro",0,"헌책방을 운영하는 수다쟁이 다람쥐","밤색, 동그란 안경",
  ("읽을거리가 있으면 좋겠어요","옛날이야기가 가득한 자리면…"),("떠들썩해야 기운이 나요","시장 골목처럼 북적였으면!"),("레트로한 게 좋아요","흑백 사진 속 거리 같았으면…")),
 ("squirrel_c","squirrel","솔방울","music","ocean",2,"바닷가 버스킹을 하는 다람쥐","회색, 작은 우쿨렐레",
  ("음악이 있으면 좋겠어요","귀가 심심하지 않은 자리면!"),("들썩이는 분위기가 좋아요","공연장 맨 앞줄 같았으면!"),("바다가 좋아요","갈매기가 날아다니는 것 같으면…")),
 ("rabbit_a","rabbit","책벌레","book","forest",0,"하루 종일 책만 읽는 조용한 토끼","흰색, 귀에 꽂은 책갈피",
  ("책이 있는 자리면 좋겠어요","종이 냄새가 나는 곳이면…"),("조용히 있고 싶어요","내 숨소리만 들릴 만큼이면 좋겠어요"),("숲속 같은 분위기가 좋아요","나뭇잎 사이로 햇살이 드는 곳이면…")),
 ("rabbit_b","rabbit","장미","flower","retro",1,"오래된 영화를 좋아하는 멋쟁이 토끼","분홍빛 회색, 리본 모자",
  ("꽃이 있으면 좋겠어요","꽃다발을 받은 날 같았으면…"),("조용한 곳이 좋아요","영화관 불이 꺼진 순간처럼…"),("옛날 분위기가 좋아요","엄마의 옛날 앨범 속 같았으면…")),
 ("rabbit_c","rabbit","여행가","snack","ocean",1,"세계 일주 중인 여행가 토끼","베이지, 큰 배낭",
  ("간식이 있으면 좋겠어요","여행 중엔 늘 주전부리가 필요하죠"),("조용히 쉬고 싶어요","파도 말고는 아무 소리도 없었으면…"),("바다 느낌이 좋아요","항구에 막 도착한 기분이면…")),
 ("owl_a","owl","부엉 박사","book","retro",1,"밤마다 논문을 쓰는 학자 부엉이","짙은 갈색, 외눈 안경",
  ("읽을거리가 필요해요","지식의 냄새가 나는 자리면…"),("조용해야 집중이 돼요","도서관 맨 안쪽 자리처럼…"),("옛날 물건이 좋아요","할아버지 서재 같았으면…")),
 ("owl_b","owl","루나","music","ocean",2,"바다의 자장가를 모으는 부엉이","남색, 별 모양 목걸이",
  ("음악이 있으면 좋겠어요","작은 소리로 노래가 흘렀으면…"),("조용한 곳이 좋아요","모두가 잠든 새벽처럼…"),("바다 느낌이 좋아요","달빛 비친 밤바다 같았으면…")),
 ("owl_c","owl","소복","plant","forest",0,"숲을 지키는 과묵한 부엉이","잿빛, 머리 위 작은 잎사귀",
  ("초록 식물이 있으면 좋겠어요","살아 있는 잎의 숨소리가 들렸으면…"),("고요한 게 좋아요","눈 내리는 밤처럼 조용했으면…"),("숲속이 좋아요","오래된 나무 구멍 속 같았으면…")),
 ("cat_a","cat","모카","plant","forest",0,"창가 화분 옆에서 낮잠 자는 고양이","갈색 얼룩, 초록 목걸이",
  ("초록 잎이 보이면 좋겠어요","살아 숨 쉬는 무언가 곁에 있고 싶어"),("아늑하고 어둑한 곳이 좋아요","따뜻하고 어두운 구석이 최고야"),("숲속 오두막 같았으면","이끼 냄새가 나는 곳이면…")),
 ("cat_b","cat","로즈","flower","retro",0,"옛날 영화 배우를 꿈꾸는 고양이","크림색, 진주 목걸이",
  ("꽃이 있으면 좋겠어요","꽃향기가 나면 기분이 좋아질 텐데"),("아늑한 자리가 좋아요","촛불 하나 켜둔 밤 같았으면…"),("레트로한 게 좋아요","옛날 영화 속 카페 같았으면…")),
 ("cat_c","cat","나비","cushion","ocean",1,"바닷가 마을에서 온 나른한 고양이","하얀색, 파란 줄무늬 스카프",
  ("푹신한 데가 좋아요","하루 종일 파묻혀 있고 싶어"),("어둑한 게 좋아요","해 질 녘 그늘 같았으면…"),("바다 냄새가 좋아요","배 위에서 낮잠 자는 기분이면…")),
 ("bear_a","bear","꿀단지","snack","forest",1,"꿀과 간식이면 행복한 느긋한 곰","황갈색, 꿀단지 가방",
  ("간식이 있으면 좋겠어요","달콤한 냄새가 나는 자리면…"),("포근한 곳이 좋아요","겨울잠 자는 굴 같았으면…"),("숲이 좋아요","꿀벌이 윙윙대는 숲 같으면…")),
 ("bear_b","bear","곰돌 할아버지","music","retro",0,"옛 노래를 흥얼거리는 할아버지 곰","회갈색, 중절모",
  ("음악이 있으면 좋겠구나","젊은 날 듣던 노래가 그립구나"),("아늑한 데가 좋구나","난롯가에 앉은 저녁 같았으면…"),("옛날 물건이 좋구나","내가 젊었을 적 다방 같았으면…")),
 ("bear_c","bear","몽실","book","ocean",1,"바다 이야기책을 좋아하는 아기 곰","밝은 갈색, 파란 멜빵",
  ("책 읽고 싶어요","그림책 속으로 들어가고 싶어요"),("어둑하고 포근한 게 좋아요","이불 속에서 손전등 켠 것처럼…"),("바다가 좋아요","고래가 사는 바다 이야기 같았으면…")),
 ("penguin_a","penguin","뿌우","cushion","ocean",0,"햇볕 쬐기를 좋아하는 낙천적인 펭귄","검정·흰색, 노란 튜브",
  ("푹신한 쿠션이 있으면 좋겠어요","폭신폭신 눈밭 같은 자리면!"),("환한 자리가 좋아요","한낮의 햇볕을 듬뿍 받고 싶어요"),("바다 느낌이 좋아요","바닷가 모래사장에 누운 느낌이면!")),
 ("penguin_b","penguin","펭돌","music","retro",2,"춤추는 걸 좋아하는 펭귄","검정·흰색, 빨간 나비넥타이",
  ("음악이 있으면 좋겠어요","몸이 저절로 흔들리는 자리면!"),("밝은 데가 좋아요","무대 조명 아래 같았으면!"),("레트로한 게 좋아요","옛날 댄스홀 같았으면!")),
 ("penguin_c","penguin","하양","plant","forest",2,"남극에선 못 보던 식물에 빠진 펭귄","검정·흰색, 작은 화분",
  ("식물이 있으면 좋겠어요","초록색을 실컷 보고 싶어요!"),("환한 곳이 좋아요","햇살이 쏟아지는 온실 같았으면!"),("숲이 좋아요","처음 보는 숲에 온 것 같았으면!")),
 ("hedgehog_a","hedgehog","밤송이","flower","forest",2,"꽃밭 산책이 취미인 수줍은 고슴도치","밤색 가시, 꽃 머리핀",
  ("꽃이 있으면 좋겠어요","꽃잎이 가시에 꽂힐 만큼 가까이…"),("밝은 곳이 좋아요","봄날 오후처럼 환했으면…"),("숲이 좋아요","들꽃 핀 숲길 같았으면…")),
 ("hedgehog_b","hedgehog","가시","snack","retro",2,"과자 가게 손녀 고슴도치","연갈색 가시, 체크 앞치마",
  ("간식이 있으면 좋겠어요","과자 가게 냄새가 났으면!"),("환한 자리가 좋아요","가게 간판 불이 켜진 것처럼!"),("레트로한 게 좋아요","할머니 과자 가게 같았으면!")),
 ("hedgehog_c","hedgehog","동글","book","ocean",1,"등대지기의 일기를 읽는 고슴도치","회색 가시, 선원 모자",
  ("책이 있으면 좋겠어요","누군가의 일기장을 펼친 것처럼…"),("밝은 곳이 좋아요","등대 불빛 아래 같았으면…"),("바다가 좋아요","등대가 보이는 바닷가 같았으면…")),
]

def ok(g, items):
    _, sp, _, prop, theme, *_ = g
    mood = MOOD[sp]
    if not any(f[2] == prop for f in items): return False
    n = sum(f[4] for f in items); l = sum(f[5] for f in items)
    if not {"lively": n > 0, "quiet": n < 0, "bright": l > 0, "cozy": l < 0}[mood]: return False
    cnt = {}
    for f in items:
        if f[3]: cnt[f[3]] = cnt.get(f[3], 0) + 1
    mine = cnt.get(theme, 0)
    return mine > 0 and all(v < mine for k, v in cnt.items() if k != theme)

def min_solution(g, stage, maxk=6):
    pool = [f for f in FURN if f[6] <= stage and (f[2] or f[3] or f[4] or f[5])]
    for k in range(1, maxk + 1):
        for combo in itertools.combinations(pool, k):
            if ok(g, combo): return combo
    return None

rows, problems = [], []
triples = set()
for g in G:
    gid, sp, name, prop, theme, stage = g[:6]
    t = (MOOD[sp], prop, theme)
    if t in triples: problems.append(f"중복 취향: {gid} {t}")
    triples.add(t)
    sol = min_solution(g, stage)
    earliest = next((s for s in range(3) if min_solution(g, s)), None)
    if sol is None: problems.append(f"해당 단계에서 풀 수 없음: {gid} stage {stage}")
    k = len(sol) if sol else None
    diff = "쉬움" if k and k <= 2 else "보통" if k == 3 else "어려움" if k else "-"
    rows.append(dict(id=gid, species=sp, speciesKo=SPECIES_KO[sp], name=name, mood=MOOD[sp], prop=prop, theme=theme,
                     unlockStage=stage, earliestSolvableStage=earliest, minItems=k, difficulty=diff,
                     minSolution=[f[0] for f in sol] if sol else [], personality=g[6], designPoint=g[7],
                     hints=dict(prop=list(g[8]), mood=list(g[9]), theme=list(g[10]))))

from collections import Counter
print("문제:", problems or "없음")
print("단계별 인원:", Counter(r["unlockStage"] for r in rows))
print("소품 분포:", Counter(r["prop"] for r in rows))
print("테마 분포:", Counter(r["theme"] for r in rows))
print("난이도:", Counter(r["difficulty"] for r in rows))
for r in rows:
    print(f'{r["id"]:12} {r["speciesKo"]} {r["name"]:8} st{r["unlockStage"]} (최초 {r["earliestSolvableStage"]}) {r["difficulty"]} {r["minSolution"]}')
json.dump(rows, open("../../docs/design/guests_v1.json", "w"), ensure_ascii=False, indent=2)
