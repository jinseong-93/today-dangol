"""export_topdown.py 뒤에 '보이는 픽셀이 같은' 방 그림만 되돌림 (2026-11-07).

왜: 방 그림은 픽셀이 같아도 다시 저장돼 git에 바뀜으로 잡힘(CLAUDE.md). 그런데 PIL ImageChops.difference(RGBA).getbbox()는
알파 채널만 보고 판단해서, 색이 바뀐 방(v4 벽 장식 떼기)까지 '같다'고 보고 되돌린 적이 있음(같은 실수 두 번 → 스크립트로).
여기서는 둘 중 하나라도 보이는(알파>0) 점의 RGBA가 다르면 '바뀜'.
사용: python3 tools/design/revert_same_rooms.py [--dry]
"""
import io
import subprocess
import sys
from PIL import Image


def visible_diff(a, b):
    if a.size != b.size: return -1
    pa, pb = a.load(), b.load(); n = 0
    for y in range(a.height):
        for x in range(a.width):
            ca, cb = pa[x, y], pb[x, y]
            if (ca[3] or cb[3]) and ca != cb: n += 1
    return n


def main(dry=False):
    out = subprocess.run(['git', 'status', '--short', 'Assets/Resources/Sprites/Room'], capture_output=True, text=True).stdout
    same = []
    for line in out.splitlines():
        if not line.startswith(' M'): continue
        f = line[3:]
        head = subprocess.run(['git', 'show', 'HEAD:' + f], capture_output=True).stdout
        n = visible_diff(Image.open(io.BytesIO(head)).convert('RGBA'), Image.open(f).convert('RGBA'))
        print(f'{f}: 보이는 점 {n}개 다름' if n else f'{f}: 같음')
        if n == 0: same.append(f)
    if same and not dry: subprocess.run(['git', 'checkout', '--'] + same)
    print(f'되돌림 {0 if dry else len(same)}개')


if __name__ == '__main__':
    main('--dry' in sys.argv)
