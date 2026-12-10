# 건물 뒤 가림 그림 만들기 (GameView.BuildOccluders가 쓴다).
# 완성 지도(map_day.png)에서 바닥 타일만 다시 깐 그림을 빼서 물체(건물 · 담 · 나무) 픽셀만 뽑고,
# 물체 발밑 칸의 깊이(x+y)별로 occ_<깊이>.png와 occ.txt(「깊이 x0 y0 너비 높이」)로 나눈다.
# 임무 칸 · 손톱 · 쥐구멍 칸 위의 표시는 가림에서 뺀다.
# 쓰는 법: python3 tools/make_occluders.py <지도 편집기 바닥 타일 폴더(floor0~7.png)> <편집기 내보내기 json>
# 필요: Pillow, numpy, scipy
import json, os, sys, numpy as np
from PIL import Image
from scipy import ndimage as ndi
ROOT=os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT=os.path.join(ROOT,'Assets/Resources/Art')+'/'
ART=sys.argv[1].rstrip('/')+'/'
M=OUT+'map_day.png'
U0,V0,HW,HH=549.5,46.5,89.5,41.4
ctr=lambda x,y:(U0+HW*(x-y),V0+HH*(x+y))
band=lambda x,y:abs(x-y)<=4 and 4<=x+y<=29 and 0<=x<17 and 0<=y<17
j=json.load(open(sys.argv[2]))
fl=j['floor']
m=Image.open(M).convert('RGB')
bg=Image.new('RGB',m.size,(233,225,206))
tiles=[Image.open(ART+f'floor{i}.png').convert('RGBA') for i in range(8)]
for y in range(17):
    for x in range(17):
        if not band(x,y):continue
        t=tiles[fl.get(f'{x},{y}',0)].resize((int(2*HW+1.2),int(2*HH+1.2)),Image.LANCZOS)
        cx,cy=ctr(x,y);bg.paste(t,(int(cx-HW-.6),int(cy-HH-.6)),t)
a=np.asarray(m).astype(int);b=np.asarray(bg).astype(int)
diff=np.abs(a-b).sum(2)
mask=diff>60
mask=ndi.binary_opening(mask,iterations=3)
lab,n=ndi.label(mask);sz=ndi.sum(mask,lab,range(1,n+1));mask=np.isin(lab,1+np.where(sz>=600)[0])
mask=ndi.binary_closing(mask,iterations=2)
mask=ndi.binary_fill_holes(mask)
rows=[l.rstrip('\n')[13:-2] for l in open(os.path.join(ROOT,'Assets/Scripts/Core/Village.cs'),encoding='utf-8') if l.strip().startswith('"')]
H_,W_=mask.shape;vv,uu=np.mgrid[0:H_,0:W_]
for yy,r in enumerate(rows):
    for xx,ch in enumerate(r):
        if ch in 'abcNR':
            cx,cy=ctr(xx,yy)
            mask[(np.abs(uu-cx)/HW+np.abs(vv-cy)/HH)<=1.0]=False
lab,n=ndi.label(mask);sz=ndi.sum(mask,lab,range(1,n+1));mask=np.isin(lab,1+np.where(sz>=600)[0])
H,W=mask.shape
depth=np.zeros((H,W),dtype=np.int16)
for u in range(W):
    col=mask[:,u];v=H-1
    while v>=0:
        if col[v]:
            end=v
            while v>=0 and col[v]:v-=1
            start=v+1
            py=end-6
            aa=(u-U0)/HW;bb=(py-V0)/HH
            d=int(round((aa+bb)/2)+round((bb-aa)/2))
            depth[start:end+1,u]=max(4,min(29,d))
        else:v-=1
depth=ndi.median_filter(depth,size=(1,9))
out={}
rgba=np.dstack([a.astype('uint8'),(mask*255).astype('uint8')])
for d in range(4,30):
    sel=(depth==d)&mask
    if sel.sum()<50:continue
    ys,xs=np.where(sel);x0,x1,y0,y1=xs.min(),xs.max()+1,ys.min(),ys.max()+1
    lay=np.zeros((y1-y0,x1-x0,4),dtype='uint8');sub=rgba[y0:y1,x0:x1].copy()
    s=sel[y0:y1,x0:x1];lay[s]=sub[s];lay[...,3]=(s*255)
    Image.fromarray(lay).save(OUT+f'occ_{d}.png',optimize=True)
    out[d]=[int(x0),int(y0),int(x1-x0),int(y1-y0)]
open(OUT+'occ.txt','w').write(''.join(f'{d} {x0} {y0} {w} {h}\n' for d,(x0,y0,w,h) in sorted(out.items())))
print(len(out),'layers')
