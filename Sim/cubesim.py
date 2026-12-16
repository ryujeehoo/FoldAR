import math, itertools
def rot(v, axis, sign):
    # Unity Quaternion.AngleAxis(90*sign, axis) on integer vectors (same as right-handed matrix formula)
    x,y,z=v; s=sign
    if axis==0: return (x, y*0 - z*s, y*s + z*0)
    if axis==1: return (x*0 + z*s, y, -x*s + z*0)
    return (x*0 - y*s, x*s + y*0, z)
MAP={'R':(0,1,1),'L':(0,-1,-1),'U':(1,1,1),'D':(1,-1,-1),'F':(2,-1,-1),'B':(2,1,1)}
def parse(t):
    out=[]
    for tok in t.split():
        a,l,s=MAP[tok[0]]
        if tok.endswith("'"): s=-s
        out.append((a,l,s))
    return out
def solved():
    st={}
    for p in itertools.product([-1,0,1],repeat=3):
        for n in [(1,0,0),(-1,0,0),(0,1,0),(0,-1,0),(0,0,1),(0,0,-1)]:
            if sum(a*b for a,b in zip(p,n))==1: st[(p,n)]=n  # color = home normal
    return st
def move(st,m):
    a,l,s=m; new={}
    for (p,n),c in st.items():
        if p[a]==l: new[(rot(p,a,s),rot(n,a,s))]=c
        else: new[(p,n)]=c
    return new
def apply(st,ms):
    for m in ms: st=move(st,m)
    return st
inv=lambda ms:[(a,l,-s) for a,l,s in reversed(ms)]
def ok(st,pred): return all(c==n for (p,n),c in st.items() if pred(p,n))
D=lambda p,n:p[1]==-1
cross=lambda p,n:p[1]==-1 and abs(p[0])+abs(p[2])<=1
mid=lambda p,n:p[1]<=0
ycross=lambda p,n:mid(p,n) or (n==(0,1,0) and abs(p[0])+abs(p[2])<=1)
yface=lambda p,n:mid(p,n) or n==(0,1,0)
allp=lambda p,n:True
import sys
stages=[l.split('|') for l in sys.argv[1:]]
preds=[cross,D,mid,ycross,yface,allp]
ms=[parse(s[0]) for s in stages]
st=apply(solved(),inv([m for x in ms for m in x]))
print('scrambled solved?',ok(st,allp))
for i,m in enumerate(ms):
    st=apply(st,m)
    print(i+1,stages[i][0],ok(st,preds[i]), 'not-yet-next' if i<5 and ok(st,preds[i+1]) else '')
