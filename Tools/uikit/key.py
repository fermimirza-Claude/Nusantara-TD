import numpy as np
from PIL import Image
from scipy import ndimage
SRC=np.asarray(Image.open('Tools/uikit/ui_kit_sheet.png').convert('RGB')).astype(np.float32)

def key(box, grow=0, fill=True):
    x0,y0,x1,y1=box
    a=SRC[y0:y1,x0:x1]
    r,g,b=a[...,0],a[...,1],a[...,2]
    lum=0.3*r+0.59*g+0.11*b
    warm=np.clip((r-b-4)/16,0,1)
    bright=np.clip((lum-88)/30,0,1)
    al=np.maximum(warm,bright)
    # isi lubang & buang bintik: ambil komponen terbesar dari mask
    m=al>0.5
    if fill: m=ndimage.binary_fill_holes(m)
    lab,n=ndimage.label(m)
    if n>1:
        sizes=ndimage.sum(m,lab,range(1,n+1))
        keep=np.isin(lab, [i+1 for i,s in enumerate(sizes) if s>sizes.max()*0.02])
        m=keep
    if fill: m=ndimage.binary_fill_holes(m)
    soft=ndimage.gaussian_filter(m.astype(np.float32),0.8)
    al=np.where(m, np.maximum(al,soft), al*soft)
    al=np.clip(np.maximum(al, ndimage.binary_erosion(m,iterations=2)*1.0),0,1)
    out=np.dstack([a,al*255]).astype(np.uint8)
    return Image.fromarray(out,'RGBA')

def checker(im):
    w,h=im.size
    c=Image.new('RGBA',(w,h),(255,0,255,255))
    c.alpha_composite(im); return c
