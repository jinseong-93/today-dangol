"""Gemini 마을 그림을 우리 도트 격자로 다시 찍어 게임 화면처럼 보기 (2026-11-06, 방향 v4 1단계 확인용).
원본을 270×480으로 줄이고(BOX) 48색으로 정리(디더링 없음) → 4배 = 1080×1920, 위에 UI v5 띠·받침.
사용: python3 tools/design/gem_village_preview.py <gemini.png|webp> <out.png>
"""
import sys
from PIL import Image
import ui_preview_v5 as u5

src, out = sys.argv[1], sys.argv[2]
im = Image.open(src).convert('RGB')
sm = im.resize((270, 480), Image.BOX)
q = sm.quantize(colors=48, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert('RGB')
screen = q.resize((1080, 1920), Image.NEAREST).convert('RGBA')
u5.top_bar(screen); u5.dock(screen)
screen.convert('RGB').save(out)
q.save(out.replace('.png', '_월드.png'))
print('ok', out, im.size)
