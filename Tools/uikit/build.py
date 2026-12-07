from key import *
import numpy as np
from PIL import Image
from scipy import ndimage
OUT='/home/claude/nusantara-td/Assets/NusantaraTD/Resources/UI'
import os; os.makedirs(OUT,exist_ok=True)
def arr(im): return np.asarray(im).astype(np.float32)
def img(a): return Image.fromarray(np.clip(a,0,255).astype(np.uint8),'RGBA')
def resize(a,w,h): return arr(img(a).resize((w,h),Image.LANCZOS))

F=key((160,230,710,910)); A=arr(F).copy()
px0,py0,px1,py1=82,122,460,588          # perkamen di dalam bingkai
# perkamen terpisah (tanpa ornamen sudut dalam)
parch=A[py0+56:py1-56, px0+56:px1-56].copy(); parch[...,3]=255
img(parch).save(OUT+'/ui_parchment.png')
# kosongkan perkamen dari bingkai, kecuali ornamen sudut dalam (dideteksi beda dari perkamen halus)
rgb=A[...,:3]
smooth=np.dstack([ndimage.median_filter(rgb[...,c],size=25) for c in range(3)])
diff=np.abs(rgb-smooth).sum(-1)
yy,xx=np.mgrid[0:A.shape[0],0:A.shape[1]]
inP=(xx>=px0)&(xx<px1)&(yy>=py0)&(yy<py1)
Z=58
corner=np.zeros_like(inP)
for cx,cy,sx,sy in ((px0,py0,1,1),(px1,py0,-1,1),(px0,py1,-1*-1,-1),(px1,py1,-1,-1)):
    dx=(xx-cx)*sx; dy=(yy-cy)*sy
    corner|=(dx>=0)&(dy>=0)&(dx+dy<Z)
corner|=(xx>=222)&(xx<330)&(yy<152)            # dagu garuda di bawah bar atas
corner|=(xx>=236)&(xx<316)&(yy>=570)            # permata bawah
orn=np.clip((diff-22)/20,0,1)
orn=ndimage.maximum_filter(orn,3)
keep=np.where(corner, orn, 0.0)
# jalur tepi tipis 3px di sepanjang tepi dalam tetap (garis bingkai)
edge=inP&((xx<px0+3)|(xx>=px1-3)|(yy<py0+3)|(yy>=py1-3))
keep=np.where(edge,1.0,keep)
A[...,3]=np.where(inP, A[...,3]*keep, A[...,3])
bx0,by0,bx1,by1=14,58,530,653
C=122; M=36; N=2*C+M
def R(x0,y0,x1,y1): return A[y0:y1,x0:x1]
out=np.zeros((N,N,4),np.float32)
out[:C,:C]=R(bx0,by0,bx0+C,by0+C)
out[:C,C+M:]=R(bx1-C,by0,bx1,by0+C)
out[C+M:,:C]=R(bx0,by1-C,bx0+C,by1)
out[C+M:,C+M:]=R(bx1-C,by1-C,bx1,by1)
out[:C,C:C+M]=resize(R(141,by0,147,by0+C),M,C)
out[C+M:,C:C+M]=resize(R(168,by1-C,174,by1),M,C)
out[C:C+M,:C]=resize(R(bx0,452,bx0+C,458),C,M)
out[C:C+M,C+M:]=resize(R(bx1-C,452,bx1,458),C,M)
img(out).save(OUT+'/ui_frame.png')
img(R(160,8,392,150)).save(OUT+'/ui_crest.png')
img(R(0,312,78,402)).save(OUT+'/ui_gem_side.png')
img(R(232,580,318,670)).save(OUT+'/ui_gem_bottom.png')
print('inset L,T,R,B', px0-bx0, py0-by0, bx1-px1, by1-py1)

# ---- ornamen: buang potongan bar agar menyatu dengan bingkai yang diregang
def radial(im, cx, cy, r, fall=8):
    a=arr(im); h,w=a.shape[:2]; yy,xx=np.mgrid[0:h,0:w]
    d=np.sqrt((xx-cx)**2+(yy-cy)**2)
    a[...,3]*=np.clip((r-d)/fall,0,1); return img(a)
cr=arr(Image.open(OUT+'/ui_crest.png')); h,w=cr.shape[:2]; yy,xx=np.mgrid[0:h,0:w]
cxm=w/2
barTop=50-2
side=np.clip(np.minimum(xx, w-1-xx)/16.0,0,1)        # ujung bar di kiri-kanan memudar
m=np.where(yy<barTop, 1.0, side)
m=np.where(yy>=118-8, np.minimum(m, np.clip((48-np.abs(xx-cxm))/8,0,1)), m)   # di bawah bar: hanya dagu
cr[...,3]*=m; img(cr).save(OUT+'/ui_crest.png')
radial(Image.open(OUT+'/ui_gem_side.png'),40,45,34).save(OUT+'/ui_gem_side.png')
radial(Image.open(OUT+'/ui_gem_bottom.png'),43,42,30).save(OUT+'/ui_gem_bottom.png')

# ---- tombol emas kosong (teks dihapus): tutup kiri/kanan + badan median per baris
B=arr(key((30,928,264,1019)))
h,w=B.shape[:2]
cap=52
mid=np.median(B[:,cap+12:w-cap-12],axis=1,keepdims=True)    # (h,1,4)
inner=slice(16,h-16)
mid[inner]=ndimage.gaussian_filter1d(mid[inner],4,axis=0)   # haluskan sisa ukiran -> pelat polos mengilap
MW=20
btn=np.concatenate([B[:,:cap], np.repeat(mid,MW,axis=1), B[:,w-cap:]],axis=1)
img(btn).save(OUT+'/ui_button.png')
print('button',btn.shape)


# ---- komponen lain
def save(name, im): im.save(OUT+'/'+name+'.png')
save('ui_banner', key((207,33,656,225)))
save('ui_corner', key((32,32,213,214), fill=False))
save('ui_close', key((613,923,702,1013)))
save('ui_slot', key((610,1026,704,1120)))
# medali bundar polos (bunga di tengah dihapus -> pelat emas untuk teks/ikon)
Rd=arr(key((280,1039,354,1114))); h,w=Rd.shape[:2]; yy,xx=np.mgrid[0:h,0:w]
cx,cy=w/2-0.5,h/2-0.5; d=np.sqrt((xx-cx)**2+(yy-cy)**2); rr=min(w,h)/2
ring=(d>rr*0.62)&(d<rr*0.7)
base=np.median(Rd[ring][:,:3],axis=0)
inner=d<rr*0.64
lit=np.clip(1.08-0.25*(yy-cy+cx-xx)/rr*0.5,0.8,1.2)       # kilap dari kiri atas
for c in range(3):
    Rd[...,c]=np.where(inner, base[c]*lit, Rd[...,c])
edge=(d>=rr*0.6)&(d<=rr*0.68)
Rd[...,:3]=np.where(edge[...,None], Rd[...,:3]*0.85, Rd[...,:3])
save('ui_round', img(Rd))
# bilah kemajuan: alur isi diganti jalur gelap (isi digambar game)
Bb=arr(key((447,1045,593,1108))); h,w=Bb.shape[:2]
print('bar size',w,h)
np.save('/tmp/bar.npy',Bb)
Bb=np.load('/tmp/bar.npy')
col=Bb[21:42,108:113].mean(axis=1,keepdims=True)
Bb[21:42,23:122]=np.repeat(col,99,axis=1)
save('ui_bar', img(Bb))
