"""Sheru Bhai economy pacing sim. GameData.cs ke constants yahan copy hain.
Player model: agli cheez ki boli tab lagata hai jab cash >= price*1.05 (avg final keemat ~ rival budget),
beech mein sabse sasta upgrade le leta hai agar woh 25 second ki kamai se kam ho."""
import math, random
FirstPrice=500; Growth=3.2; PB=15; PBG=1.25; MaxL=10; LvlMul=0.5; UB=0.45; UG=1.55; Start=650
N=30
price=[FirstPrice*Growth**i for i in range(N)]
inc=[price[i]/(PB*PBG**i) for i in range(N)]
def income(lv): return sum(inc[i]*(1+LvlMul*(lv[i]-1)) for i in range(N) if lv[i]>0)
random.seed(1)
lv=[0]*N; cash=Start; t=0; dt=1; log=[]
nxt=0
while nxt<N and t<60*60*40:
    pay = price[nxt]*random.uniform(0.85,1.2)
    if cash>=pay:
        cash-=pay; lv[nxt]=1; log.append((nxt,t)); nxt+=1; continue
    inc_s=income(lv)
    best=None
    for i in range(N):
        if 0<lv[i]<MaxL:
            c=price[i]*UB*UG**(lv[i]-1)
            gain=inc[i]*LvlMul
            if c<=cash and c<inc_s*25 and (best is None or c/gain<best[0]): best=(c/gain,i,c)
    if best: cash-=best[2]; lv[best[1]]+=1; continue
    cash+=inc_s*dt; t+=dt
prev=0
for i,tt in log:
    print(f"item {i:2d} at {tt/60:7.1f} min  (gap {(tt-prev)/60:6.1f} min)"); prev=tt
