import itertools
from cubesim import parse, solved, apply, inv
def ok(st,pred): return all(c==n for (p,n),c in st.items() if pred(p,n))
DN=(0,-1,0); UP=(0,1,0)
crossE=lambda p:p[1]==-1 and abs(p[0])+abs(p[2])==1
G=[
 lambda p,n: p[1]==-1 and abs(p[0])+abs(p[2])<=1 and n==DN,          #1 white cross (down stickers)
 lambda p,n: p[1]==-1 and abs(p[0])+abs(p[2])<=1,                     #2 cross + side colors
 lambda p,n: p[1]==-1,                                                #3 first layer
 lambda p,n: p[1]<=0,                                                 #4 two layers
 lambda p,n: p[1]<=0 or (n==UP and abs(p[0])+abs(p[2])<=1),           #5 top cross
 lambda p,n: p[1]<=0 or n==UP,                                        #6 top face
 lambda p,n: p[1]<=0 or n==UP or (abs(p[0])==1 and abs(p[2])==1),     #7 top corners
 lambda p,n: True]
def check(stages,verbose=True):
    ms=[parse(s) for s in stages]
    st=apply(solved(),inv([m for x in ms for m in x]))
    good=not ok(st,G[0])
    for i,m in enumerate(ms):
        st=apply(st,m)
        a=ok(st,G[i]); b= i==7 or not ok(st,G[i+1])
        if verbose: print(i+1,stages[i],a,b)
        good=good and a and b
    return good
