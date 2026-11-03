"""3단계 화면 배치 미리보기 (Unity GameGui/CafeRoomView와 같은 수치를 흉내냄, 글꼴·세부는 다를 수 있음)."""
import json, sys
from PIL import Image, ImageDraw, ImageFont
R='Assets/Resources/'
FN='/usr/share/fonts/truetype/nanum/NanumGothic.ttf'; FBN='/usr/share/fonts/truetype/nanum/NanumGothicBold.ttf'
W,H=1080,1920; fs=H//60
F=ImageFont.truetype(FN,int(fs*0.75)); FL=ImageFont.truetype(FN,fs); FB=ImageFont.truetype(FBN,fs); FS=ImageFont.truetype(FN,int(fs*0.7))
img=Image.new('RGBA',(W,H),(250,243,232,255)); d=ImageDraw.Draw(img)
WOOD=(138,90,59); PAPER=(245,227,199); INK=(56,43,33)
icon=lambda n: Image.open(R+'Sprites/Icons/'+n+'.png')
def chip(x,y,w,h,ic,t):
    d.rectangle([x,y,x+w,y+h],fill=WOOD); d.rectangle([x+3,y+3,x+w-3,y+h-3],fill=PAPER)
    t_=icon(ic); k=max(1,int((h-6)*0.8//16)); t_=t_.resize((16*k,16*k),Image.NEAREST); img.alpha_composite(t_,(x+9,int(y+h/2-8*k)))
    d.text((x+9+16*k+8,y+h/2),t,font=FB,fill=INK,anchor='lm')
pad=int(W*0.03); ch=int(H*0.045); y0=int(H*0.012)
chip(pad,y0,int(W*0.40),ch,'hud_coin','1,240'); x=pad+int(W*0.40)+pad//2
chip(x,y0,int(W*0.24),ch,'react_heart','단골 2'); x+=int(W*0.24)+pad//2
chip(x,y0,W-pad-x,ch,'hud_tool','도구 Lv 2')
bw=(W-pad*2-pad*0.5*4)/5
for i,t in enumerate(['상점','도감','업그레이드','확장','디버그']):
    x=pad+i*(bw+pad*0.5); d.rectangle([x,H*0.065,x+bw,H*0.105],fill=(115,84,64)); d.text((x+bw/2,H*0.085),t,font=FL,fill='white',anchor='mm')
# 방
L=json.load(open(R+'Data/sprite_layout.json')); piv={p['id']:(p['x'],p['y']) for p in L['furniture']}
bg=Image.open(R+'Sprites/Room/room_bg.png'); k=int(W*0.96//bg.width)
region=(W*0.02,H*0.11,W*0.96,min(H*0.5,bg.height*k+H*0.03))
OX=region[0]+region[2]/2-(bg.width/2-L['roomPivotX'])*k; OY=region[1]+region[3]/2+(bg.height/2-L['roomPivotY'])*k
def put(spr,wx,wy,pvx,pvy,tint=None):
    s=spr.resize((spr.width*k,spr.height*k),Image.NEAREST)
    img.alpha_composite(s,(int(OX+(wx-pvx)*k),int(OY-(wy+(spr.height-pvy))*k)))
put(bg,0,0,L['roomPivotX'],L['roomPivotY'])
cw,chh=L['cellHalfW'],L['cellHalfH']; cell=lambda x,y:((x-y)*cw,-(x+y)*chh)
w2g=lambda wx,wy:(OX+wx*k,OY-wy*k)
ov=Image.new('RGBA',img.size,(0,0,0,0)); od=ImageDraw.Draw(ov)
tables=[(2,5),(5,2)]
for i,(tx,ty) in enumerate(tables):
    for dx in (-1,0,1):
        for dy in (-1,0,1):
            wx,wy=cell(tx+dx,ty+dy); X,Y=w2g(wx+L['floorOffsetX'],wy+L['floorOffsetY'])
            od.polygon([(X,Y-chh*k),(X+cw*k,Y),(X,Y+chh*k),(X-cw*k,Y)],fill=[(242,140,89,77),(89,153,242,77)][i])
img=Image.alpha_composite(img,ov); d=ImageDraw.Draw(img)
items=[(1,4,'monstera'),(3,6,'beanbag'),(1,6,'bookshelf'),(6,1,'gramophone'),(4,3,'shell_lamp'),(6,3,'cookie_stand'),(3,4,'wildflower'),(4,1,'curtain'),(6,2,'check_rug')]
dr=[(x+y-(10 if f.endswith('rug') else 0),0,x,y,f) for x,y,f in items]
for (tx,ty),g in zip(tables,['hedgehog_b','dog_a']): dr+= [(tx+ty,-1,tx,ty,'G:'+g),(tx+ty,0,tx,ty,'table')]
dr.append((16,-1,8,8,'W:rabbit_a'))
for _,_,x,y,f in sorted(dr):
    wx,wy=cell(x,y)
    if f.startswith('G:'): put(Image.open(R+'Sprites/Guests/'+f[2:]+'.png'),wx,wy+L['guestBackOffset'],24,1)
    elif f.startswith('W:'): put(Image.open(R+'Sprites/Guests/'+f[2:]+'.png'),wx,wy,24,1)
    else: put(Image.open(R+'Sprites/Furniture/'+f+'.png'),wx,wy,*piv[f])
# 말풍선
bk=k+1
def bubble(tip,ic):
    b=icon('bubble').resize((22*bk,20*bk),Image.NEAREST); x=round(tip[0]-b.width/2); y=round(tip[1]-b.height)
    img.alpha_composite(b,(x,y)); t=icon(ic).resize((16*bk,16*bk),Image.NEAREST); img.alpha_composite(t,(int(x+(b.width-t.width)/2),y+bk))
    return (x,y,b.width,b.height)
head=lambda tx,ty:w2g(cell(tx,ty)[0],cell(tx,ty)[1]+L['guestBackOffset']+46)
bubble(head(5,2),'menu_coffee')
# 힌트 풍선 (자리 1)
tip=head(2,5); text=['고슴도치 가시','“과자 가게 냄새가 났으면!”']
bw_=max(d.textlength(t,font=FS) for t in text)+30; bh_=70
rx=max(region[0],tip[0]-bw_/2); ry=tip[1]-bh_-10
d.rectangle([rx-2,ry-2,rx+bw_+2,ry+bh_+2],fill=INK); d.rectangle([rx,ry,rx+bw_,ry+bh_],fill='white'); d.rectangle([tip[0]-4,ry+bh_,tip[0]+4,ry+bh_+8],fill=INK)
d.text((rx+12,ry+10),text[0],font=ImageFont.truetype(FBN,int(fs*0.7)),fill=INK); d.text((rx+12,ry+40),text[1],font=FS,fill=INK)
# 입구 손님 태그
fx,fy=w2g(*cell(8,8)); tag='토끼 책벌레 · 3초 뒤 자동 착석'; tw=d.textlength(tag,font=F)+12
gw,gh=40*k,46*k; tx=min(fx+gw/2+4,region[0]+region[2]-tw); ty=fy-gh*0.45
d.rectangle([tx,ty,tx+tw,ty+fs],fill=(255,255,255)); d.text((tx+6,ty+fs/2),tag,font=F,fill=INK,anchor='lm')
y=region[1]+region[3]+H*0.008
for c,t in [((242,190,150),'자리 1  고슴도치 가시 · 식사 중 12초   “과자 가게 냄새가 났으면!”'),((170,200,240),'자리 2  강아지 보리 · 주문 기다림   “신나는 분위기가 좋아요!”')]:
    d.rectangle([pad,y+2,pad+int(H*0.034*0.35),y+H*0.034-2],fill=c); d.text((pad+H*0.034*0.5,y+H*0.017),t,font=F,fill=INK,anchor='lm'); y+=H*0.034
# 주문 패널
y+=H*0.006; h=H*0.085
d.rectangle([pad,y,W-pad,y+h],fill=WOOD); d.rectangle([pad+3,y+3,W-pad-3,y+h-3],fill=PAPER)
d.text((pad+11,y+10),'주문',font=F,fill=INK); ip=int((h-6)*0.5)
for i,m in enumerate(['menu_coffee','menu_cookie']):
    ix=pad+11+i*(ip+4); iy=y+3+(h-6)*0.4
    if i==0: d.rectangle([ix-2,iy-2,ix+ip+2,iy+ip+2],fill=(255,217,77))
    img.alpha_composite(icon(m).resize((ip,ip),Image.NEAREST),(int(ix),int(iy)))
cx=pad+3+(W-pad*2-6)*0.45; cwid=(W-pad*2-6)*0.55-6
d.rectangle([cx,y+7,cx+cwid,y+7+(h-14)*0.78],fill=(204,115,77)); d.text((cx+cwid/2,y+7+(h-14)*0.39),'커피 · 탭해서 만들기',font=FL,fill='white',anchor='mm')
d.rectangle([cx,y+h-7-(h-14)*0.16,cx+cwid,y+h-7],fill=(217,204,191)); d.rectangle([cx,y+h-7-(h-14)*0.16,cx+cwid*0.4,y+h-7],fill=(217,128,77))
# 가구 바
y=H-(H*0.045+H*0.006+H*0.095)-H*0.03
d.rectangle([pad,y,W-pad,y+H*0.045],fill=PAPER); d.text((pad+10,y+H*0.0225),'가구를 눌러 효과를 보고 바닥에 놓아요 · 손님을 누르면 힌트를 다시 봐요',font=F,fill=INK,anchor='lm')
y+=H*0.051; bh=H*0.095; d.rectangle([pad,y,W-pad,y+bh],fill=WOOD); aw=W*0.07
for x0,t in ((pad+3,'◀'),(W-pad-aw+3,'▶')): d.rectangle([x0,y+3,x0+aw-6,y+bh-3],fill=(199,146,92)); d.text((x0+aw/2-3,y+bh/2),t,font=FL,fill='white',anchor='mm')
sw=(W-pad*2-aw*2)/5
for kk,(fid,badge) in enumerate([('cookie_stand','×1'),('bookshelf','300'),('monstera','×2'),('wildflower','120'),('beanbag','150')]):
    x=pad+aw+kk*sw+3; d.rectangle([x,y+5,x+sw-6,y+bh-5],fill=PAPER)
    t=Image.open(R+'Sprites/Furniture/'+fid+'.png'); s=max(1,int(min((sw-14)/t.width,(bh-10)*0.72/t.height))); t=t.resize((t.width*s,t.height*s),Image.NEAREST)
    img.alpha_composite(t,(int(x+(sw-6-t.width)/2),int(y+5+(bh-10)*0.72-t.height+4))); d.text((x+(sw-6)/2,y+bh-5-(bh-10)*0.15),badge,font=F,fill=INK,anchor='mm')
img.save(sys.argv[1])
