# jin의 그림 시트(캐릭터 · 아이콘 · HUD · 컷)를 게임 그림(Assets/Resources/Art)으로 바꾼다.
# 쓰는 법: python3 tools/import_art.py <ui-art 폴더> <캐릭터 일람 시트.png> <아이콘 일람 시트.png> <걸음 다함 컷.png>
#   ui-art 폴더: compose/parts(쥐 · 고양이 · 도령 · 마을 사람 · HUD 부품)와 chars(꼬리 없는 진짜 도령)
#   일람 시트에서는 parts에 없는 것(찬모 4B, 임무 아이콘, 말풍선, 고양이 발자국)만 잘라 흰 바탕을 지운다.
# 캐릭터는 모두 화면 오른쪽을 보도록 맞추고(게임이 왼쪽은 뒤집어 쓴다) 1유닛(칸 폭) = 256픽셀 크기로 줄인다.
# 필요: Pillow, numpy, scipy
import os, sys
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage as ndi

UI, CHSHEET, ICSHEET, DUSK = sys.argv[1:5]
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, 'Assets/Resources/Art')
UNIT = 256
P = os.path.join(UI, 'compose/parts')


def cutout(im, thr=232):
    """흰 바탕을 가장자리에서부터 지워 투명하게 하고 그림 크기로 자른다."""
    a = np.asarray(im.convert('RGB')).astype(int)
    lab, _ = ndi.label(a.min(2) >= thr)
    edge = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    m = ndi.binary_opening(~np.isin(lab, list(edge)), iterations=1)
    lab2, n2 = ndi.label(m)
    if n2:
        sz = ndi.sum(m, lab2, range(1, n2 + 1))
        m = np.isin(lab2, 1 + np.where(sz >= 0.02 * sz.max())[0])
    alpha = np.asarray(Image.fromarray((m * 255).astype('uint8')).filter(ImageFilter.GaussianBlur(0.6)))
    ys, xs = np.where(m)
    out = np.dstack([a.astype('uint8'), alpha])[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    return Image.fromarray(out)


def trim(im):
    im = im.convert('RGBA')
    return im.crop(im.getbbox())


def save(im, name):
    im.save(os.path.join(OUT, name + '.png'), optimize=True)


def fit(im, w=None, h=None):
    """가로 w 또는 세로 h 유닛에 맞춰 줄인다."""
    k = (w * UNIT / im.width) if w else (h * UNIT / im.height)
    return im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)


def char(src, name, faces_right, w=None, h=None):
    im = trim(Image.open(src))
    if not faces_right:
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    save(fit(im, w, h), name)


ch = Image.open(CHSHEET)
ic = Image.open(ICSHEET)

# 캐릭터(UI 문서 7절 크기: 쥐 폭 0.5, 고양이 폭 0.7, 도령 높이 1, 달리기 폭 0.7, 마을 사람 높이 0.8)
char(f'{P}/rat_front.png', 'rat_front', False, w=0.5)
char(f'{P}/rat_back.png', 'rat_back', True, w=0.5)
char(f'{P}/rat_curl.png', 'rat_curled', True, w=0.55)
char(f'{P}/cat_front.png', 'cat_front', True, w=0.7)
char(f'{P}/cat_back.png', 'cat_back', True, w=0.7)
char(f'{P}/lord_front.png', 'lord_front', True, h=1.0)
char(f'{P}/lord_back.png', 'lord_back', True, h=1.0)
char(f'{P}/lord_run_front.png', 'lord_run_front', True, w=0.7)
char(f'{P}/lord_run_back.png', 'lord_run_back', True, w=0.7)
char(f'{UI}/chars/real_front.png', 'real_front', True, h=1.0)
char(f'{UI}/chars/real_back.png', 'real_back', True, h=1.0)
char(f'{P}/kid_front.png', 'kid_front', True, h=0.8)
char(f'{P}/kid_back.png', 'kid_back', False, h=0.8)
char(f'{P}/peddler_front.png', 'peddler_front', True, h=0.8)
char(f'{P}/peddler_back.png', 'peddler_back', True, h=0.8)
char(f'{P}/farmer_front.png', 'farmer_front', False, h=0.8)
char(f'{P}/farmer_back.png', 'farmer_back', True, h=0.8)
save(fit(cutout(ch.crop((620, 255, 790, 465))), h=0.8), 'chanmo_front')
save(fit(cutout(ch.crop((800, 255, 960, 465))).transpose(Image.FLIP_LEFT_RIGHT), h=0.8), 'chanmo_back')

# 아이콘(시트 6, 6B). 128픽셀 안팎으로
def icon(im, name, size=128):
    im.thumbnail((size, size), Image.LANCZOS)
    save(im, name)

for n in ['paw', 'eye', 'nail', 'stamp']:
    icon(trim(Image.open(f'{P}/i_{n}.png')), 'i_' + n)
chk = trim(Image.open(f'{P}/i_check.png'))
icon(trim(chk.crop((0, 0, chk.width // 2, chk.height))), 'i_box', 64)
icon(trim(chk.crop((chk.width // 2, 0, chk.width, chk.height))), 'i_boxcheck', 64)
for name, box in {'i_book': (300, 270, 520, 420), 'i_trap': (590, 255, 780, 420), 'i_rice': (870, 255, 1060, 420),
                  'i_seen': (30, 500, 230, 680), 'i_think': (300, 500, 520, 680), 'i_catpaw': (600, 500, 780, 680)}.items():
    icon(cutout(ic.crop(box)), name)

# HUD 부품(시트 5, 6). 9조각으로 늘려 쓰므로 반쯤 줄여 테두리를 얇게
for n, k in {'p_day': 0.75, 'p_night': 0.75, 'box': 0.75, 'b_norm': 0.5, 'b_press': 0.5, 'b_dis': 0.5, 'b_ready': 0.5,
             'g_empty': 0.5, 'g_full': 0.5}.items():
    im = trim(Image.open(f'{P}/{n}.png'))
    save(im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS), n)

# 걸음 다함 컷(756 × 1344 → 540 × 960). 오른쪽 아래 생성 도구 표시가 들어가지 않게 아래를 조금 잘라 9 : 16로
d = Image.open(DUSK).convert('RGB')
cw = round(d.height * 0.92 * 9 / 16)
d = d.crop(((d.width - cw) // 2, 0, (d.width - cw) // 2 + cw, round(d.height * 0.92)))
d.resize((540, 960), Image.LANCZOS).save(os.path.join(OUT, 'end_stepsout.png'), optimize=True)
print('done')
