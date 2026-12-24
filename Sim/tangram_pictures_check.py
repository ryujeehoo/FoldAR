import math, os, sys
from PIL import Image, ImageDraw
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))  # 어느 폴더에서 실행해도 같은 폴더의 tangram_puzzles를 찾게
from tangram_puzzles import LOCAL, place, same_poly
AREA={'Large':4,'Medium':2,'Small':1,'Square':2,'Para':2}
def area(p): return abs(sum(p[i][0]*p[(i+1)%len(p)][1]-p[(i+1)%len(p)][0]*p[i][1] for i in range(len(p))))/2
def ident(poly):
    cx=sum(x for x,y in poly)/len(poly); cy=sum(y for x,y in poly)/len(poly)
    for k in LOCAL:
        for r in range(8):
            if same_poly(place(k,cx,cy,r),poly,1e-4): return k,cx,cy,r
    raise Exception(f'no match {poly}')
def inside(pt,poly):
    # strict interior test for convex poly
    s=None
    for i in range(len(poly)):
        a=poly[i]; b=poly[(i+1)%len(poly)]
        c=(b[0]-a[0])*(pt[1]-a[1])-(b[1]-a[1])*(pt[0]-a[0])
        if abs(c)<1e-6: return False
        if s is None: s=c>0
        elif s!=(c>0): return False
    return True
COL=['#ffb59e','#9ecdfa','#c2bafa','#8fdbc2','#ffd659','#f799b8','#ffa861']
def check(name,polys):
    ids=[ident(p) for p in polys]
    kinds=sorted(k for k,*_ in ids)
    full=sorted(['Large','Large','Medium','Small','Small','Square','Para'])
    assert all(kinds.count(k)<=full.count(k) for k in kinds),(name,kinds)
    xs=[x for p in polys for x,y in p]; ys=[y for p in polys for x,y in p]
    over=0; n=0
    y=min(ys)+0.013
    while y<max(ys):
        x=min(xs)+0.017
        while x<max(xs):
            c=sum(inside((x,y),p) for p in polys)
            if c>1: over+=1
            x+=0.05
        y+=0.05
    assert over==0,(name,'overlap',over)
    return ids
def draw(figs,out):
    W=300; im=Image.new('RGB',(W*len(figs),W+40),'white'); d=ImageDraw.Draw(im)
    for fi,(name,polys) in enumerate(figs):
        xs=[x for p in polys for x,y in p]; ys=[y for p in polys for x,y in p]
        cx=(min(xs)+max(xs))/2; cy=(min(ys)+max(ys))/2; s=W*0.8/max(max(xs)-min(xs),max(ys)-min(ys))
        for i,p in enumerate(polys):
            d.polygon([(fi*W+W/2+(x-cx)*s, W/2-(y-cy)*s+20) for x,y in p],fill=COL[i],outline='#333')
        d.text((fi*W+10,5),name,fill='black')
    im.save(out)
