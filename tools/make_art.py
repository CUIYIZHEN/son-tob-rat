"""손톱 먹은 쥐 캐릭터 · 손톱 그림 만들기. 실행하면 Assets/Resources/Art의 캐릭터와 손톱 PNG를 다시 그린다.
사용법: python3 tools/make_art.py   (Pillow 필요)
낮 색으로만 그리고, 밤에는 게임이 색을 입혀 어둡게 쓴다."""
import math, os, random
from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.join(os.path.dirname(__file__), '..', 'Assets', 'Resources', 'Art')
os.makedirs(OUT, exist_ok=True)
S = 4  # 겹쳐 그린 뒤 줄여서 부드럽게

INK = (48, 36, 32, 255)
SKIN = (240, 205, 170, 255)

def canvas(w, h):
    im = Image.new('RGBA', (w * S, h * S), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)

def sc(pts):
    return [(x * S, y * S) for x, y in pts]

def save(im, name, w, h):
    im = im.resize((w, h), Image.LANCZOS)
    im.save(os.path.join(OUT, name))

def poly(d, pts, fill, outline=INK, width=1.2):
    d.polygon(sc(pts), fill=fill)
    if outline:
        d.line(sc(pts + [pts[0]]), fill=outline, width=int(width * S), joint='curve')

def ell(d, box, fill, outline=INK, width=1.2):
    x0, y0, x1, y1 = box
    d.ellipse([x0 * S, y0 * S, x1 * S, y1 * S], fill=fill, outline=outline, width=int(width * S) if outline else 0)

def line(d, pts, fill=INK, width=1.5):
    d.line(sc(pts), fill=fill, width=int(width * S), joint='curve')

def rect(d, box, fill, outline=INK, width=1.2):
    x0, y0, x1, y1 = box
    d.rectangle([x0 * S, y0 * S, x1 * S, y1 * S], fill=fill, outline=outline, width=int(width * S) if outline else 0)

def shade(c, k):
    return (max(0, min(255, int(c[0] * k))), max(0, min(255, int(c[1] * k))), max(0, min(255, int(c[2] * k))), 255)

# ───────────── 물건

def nail(name):
    im, d = canvas(32, 32)
    for r, a in [(15, 40), (12, 70), (9, 110)]:
        ell(d, (16 - r, 16 - r * 0.7, 16 + r, 16 + r * 0.7), (255, 238, 150, a), None)
    # 손톱 조각: 반달꼴
    d.pieslice([6 * S, 9 * S, 26 * S, 29 * S], 200, 340, fill=(255, 248, 226, 255), outline=INK, width=int(1.1 * S))
    line(d, [(10, 14), (22, 14)], (210, 190, 170, 255), 0.7)
    save(im, name, 32, 32)

# ───────────── 캐릭터 (발 밑이 가운데 아래)

def rat(name, w=56, h=40):
    im, d = canvas(w, h)
    grey = (150, 146, 142, 255)
    line(d, [(10, 26), (4, 20), (3, 12), (7, 7)], (214, 160, 160, 255), 2.2)   # 꼬리
    line(d, [(10, 26), (4, 20), (3, 12), (7, 7)], INK, 0.8)
    ell(d, (8, 12, 38, 34), grey, INK, 1.4)                                    # 몸통
    ell(d, (14, 20, 34, 34), (196, 190, 184, 255), None)
    poly(d, [(32, 14), (50, 22), (34, 32)], grey, INK, 1.3)                    # 머리와 뾰족한 코
    ell(d, (48, 20, 52, 24), (230, 130, 140, 255), INK, 0.8)                   # 코
    ell(d, (26, 6, 38, 18), (232, 170, 176, 255), INK, 1.2)                    # 귀
    ell(d, (38, 19, 42, 23), (20, 16, 16, 255), None)                          # 눈
    ell(d, (39, 19.4, 40.4, 20.6), (255, 255, 255, 255), None)
    for x in (20, 30):                                                         # 발
        ell(d, (x, 32, x + 6, 37), (214, 170, 170, 255), INK, 0.9)
    line(d, [(46, 25), (52, 27)], INK, 0.5); line(d, [(46, 27), (52, 30)], INK, 0.5)  # 수염
    save(im, name, w, h)

def rat_curled(name):
    im, d = canvas(48, 36)
    grey = (150, 146, 142, 255)
    ell(d, (6, 8, 42, 34), grey, INK, 1.4)
    ell(d, (14, 18, 36, 33), (196, 190, 184, 255), None)
    ell(d, (28, 4, 40, 16), (232, 170, 176, 255), INK, 1.2)                    # 귀
    ell(d, (6, 20, 18, 30), (214, 170, 170, 255), INK, 0.9)
    line(d, [(10, 28), (24, 33), (38, 28)], (214, 160, 160, 255), 2.4)         # 몸을 감은 꼬리
    line(d, [(12, 22), (16, 22)], INK, 0.9)                                    # 감은 눈
    save(im, name, 48, 36)

def lord(name):
    w, h = 44, 70
    im, d = canvas(w, h)
    blue = (74, 112, 200, 255)
    poly(d, [(11, 30), (33, 30), (40, 66), (4, 66)], blue, INK, 1.4)            # 도포
    poly(d, [(18, 30), (26, 30), (22, 44)], (244, 240, 230, 255), INK, 1.0)     # 옷깃
    line(d, [(12, 44), (32, 44)], (200, 50, 50, 255), 2.0)                      # 띠
    for dx in (-7, 7):
        poly(d, [(11 if dx < 0 else 33, 32), (4 if dx < 0 else 40, 52), (9 if dx < 0 else 35, 54), (13 if dx < 0 else 31, 36)], shade(blue, 0.88), INK, 1.0)
    rect(d, (14, 66, 21, 69), INK, INK, 0.5); rect(d, (23, 66, 30, 69), INK, INK, 0.5)
    ell(d, (13, 12, 31, 32), SKIN, INK, 1.3)                                    # 얼굴
    ell(d, (4, 10, 40, 18), (30, 28, 34, 255), INK, 1.3)                        # 갓 챙
    ell(d, (14, 0, 30, 14), (40, 36, 44, 255), INK, 1.3)                        # 갓 윗부분
    ell(d, (17, 21, 20, 24), INK, None); ell(d, (24, 21, 27, 24), INK, None)
    line(d, [(16, 19), (20, 20)], INK, 0.8); line(d, [(28, 19), (24, 20)], INK, 0.8)
    line(d, [(19, 27), (25, 27)], (150, 70, 70, 255), 0.8)
    save(im, name, w, h)

def lord_run(name):
    """사람 모습 그대로 쥐처럼 네 발로 달리는 도령."""
    w, h = 64, 44
    im, d = canvas(w, h)
    blue = (74, 112, 200, 255)
    line(d, [(10, 24), (4, 22), (1, 14)], (214, 160, 160, 255), 2.0)             # 옷 밑으로 삐져나온 쥐 꼬리
    for (x0, y0, x1, y1) in [(10, 30, 5, 41), (22, 32, 20, 41)]:                  # 뒷다리(바지와 신)
        line(d, [(x0, y0), (x1, y1)], shade(blue, 0.8), 4.0)
        ell(d, (x1 - 4, y1 - 1.5, x1 + 3, y1 + 2.5), (30, 28, 34, 255), INK, 0.8)
    poly(d, [(8, 16), (38, 14), (42, 28), (40, 36), (10, 36)], blue, INK, 1.4)    # 엎드린 도포
    line(d, [(14, 30), (36, 29)], (200, 50, 50, 255), 1.8)                        # 띠
    for (x0, y0, x1, y1) in [(36, 26, 44, 40), (44, 24, 54, 40)]:                 # 앞다리(소매와 손)
        line(d, [(x0, y0), (x1, y1)], shade(blue, 0.92), 4.0)
        ell(d, (x1 - 2.5, y1 - 2, x1 + 3.5, y1 + 2.5), SKIN, INK, 0.8)
    ell(d, (42, 8, 60, 27), SKIN, INK, 1.3)                                       # 얼굴
    ell(d, (38, 6, 62, 14), (30, 28, 34, 255), INK, 1.3)                          # 갓 챙
    ell(d, (44, -1, 58, 9), (40, 36, 44, 255), INK, 1.3)                          # 갓 윗부분
    ell(d, (53, 16, 56, 19.5), INK, None)
    line(d, [(51, 14), (56, 15.5)], INK, 0.8)                                     # 굳은 눈썹
    line(d, [(54, 23), (58, 22.5)], (150, 70, 70, 255), 0.7)
    save(im, name, w, h)

def cat(name):
    w, h = 64, 48
    im, d = canvas(w, h)
    fur = (156, 120, 190, 255)
    line(d, [(10, 30), (4, 22), (6, 10), (12, 6)], fur, 4.0)                     # 꼬리
    line(d, [(10, 30), (4, 22), (6, 10), (12, 6)], INK, 0.8)
    ell(d, (8, 18, 44, 40), fur, INK, 1.5)                                       # 몸통
    ell(d, (14, 28, 38, 40), (206, 188, 224, 255), None)
    ell(d, (34, 10, 56, 32), fur, INK, 1.5)                                      # 머리
    poly(d, [(36, 14), (38, 3), (45, 11)], fur, INK, 1.3)                        # 귀
    poly(d, [(46, 12), (52, 3), (54, 15)], fur, INK, 1.3)
    poly(d, [(38, 12), (39, 7), (42, 11)], (236, 170, 190, 255), None)
    ell(d, (43, 17, 49, 23), (255, 224, 80, 255), INK, 0.9)                      # 눈
    ell(d, (45.2, 17.5, 46.8, 22.5), INK, None)
    poly(d, [(52, 24), (55, 24), (53.5, 26)], (240, 140, 150, 255), INK, 0.6)    # 코
    for x in (14, 34):
        ell(d, (x, 36, x + 8, 44), fur, INK, 1.1)
    line(d, [(50, 25), (60, 22)], INK, 0.5); line(d, [(50, 27), (60, 29)], INK, 0.5)
    save(im, name, w, h)

def villager(name, kind):
    w, h = 44, 66
    im, d = canvas(w, h)
    if kind == 'ajumma':
        poly(d, [(10, 30), (34, 30), (40, 64), (4, 64)], (200, 70, 90, 255), INK, 1.4)      # 붉은 치마
        poly(d, [(12, 24), (32, 24), (34, 38), (10, 38)], (246, 242, 232, 255), INK, 1.3)    # 흰 저고리
        line(d, [(18, 28), (26, 40)], (190, 60, 70, 255), 1.4)
        ell(d, (13, 6, 31, 26), SKIN, INK, 1.3)
        ell(d, (11, 3, 33, 16), (36, 30, 30, 255), INK, 1.2)
        ell(d, (17, -1, 27, 6), (36, 30, 30, 255), INK, 1.0)                                  # 쪽
    elif kind == 'child':
        poly(d, [(12, 40), (32, 40), (36, 64), (8, 64)], (240, 200, 90, 255), INK, 1.4)       # 노란 옷
        poly(d, [(12, 40), (32, 40), (30, 50), (14, 50)], (250, 232, 150, 255), INK, 1.0)
        ell(d, (11, 18, 33, 42), SKIN, INK, 1.3)
        ell(d, (17, 8, 27, 20), (30, 26, 28, 255), INK, 1.1)                                  # 상투
        ell(d, (10, 17, 34, 28), (30, 26, 28, 255), INK, 1.1)
        rect(d, (30, 44, 40, 52), (240, 232, 205, 255), INK, 0.9)                             # 책
    elif kind == 'peddler':
        poly(d, [(12, 26), (32, 26), (37, 64), (7, 64)], (150, 118, 78, 255), INK, 1.4)
        rect(d, (24, 16, 42, 46), (186, 150, 100, 255), INK, 1.3)                             # 짐
        line(d, [(26, 16), (26, 46)], (120, 90, 60, 255), 1.0)
        ell(d, (13, 8, 31, 28), SKIN, INK, 1.3)
        poly(d, [(8, 12), (22, 3), (36, 12)], (140, 108, 60, 255), INK, 1.2)                  # 벙거지
    else:  # farmer
        poly(d, [(10, 28), (34, 28), (38, 64), (6, 64)], (118, 140, 108, 255), INK, 1.4)
        line(d, [(14, 36), (30, 36)], (96, 116, 88, 255), 1.0)
        ell(d, (13, 10, 31, 30), SKIN, INK, 1.3)
        poly(d, [(2, 14), (22, -1), (42, 14), (22, 18)], (214, 184, 100, 255), INK, 1.3)      # 삿갓
        line(d, [(36, 30), (40, 14)], (130, 96, 60, 255), 1.6)                                # 괭이 자루
    for (x, y) in [(18, 20), (26, 20)]:
        ell(d, (x - 1.2, y - 1.2, x + 1.2, y + 1.2), INK, None)
    if kind != 'farmer':
        line(d, [(19, 25), (25, 25)], (150, 70, 70, 255), 0.7)
    save(im, name, w, h)

if __name__ == '__main__':
    nail('nail.png')
    rat('rat.png'); rat_curled('rat_curled.png'); lord('lord.png'); lord_run('lord_run.png'); cat('cat.png')
    for k, n in [('ajumma', 'villager_ajumma.png'), ('child', 'villager_child.png'), ('peddler', 'villager_peddler.png'), ('farmer', 'villager_farmer.png')]:
        villager(n, k)
    # 지도(map_day.png)와 컷(dawn · end_success · end_fail)은 jin의 그림이라 여기서 그리지 않는다.
    print('done', sorted(os.listdir(OUT)))
