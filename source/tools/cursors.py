import ctypes as C, sys, os
from ctypes import wintypes as W
import numpy as np
from PIL import Image, ImageDraw
k=C.WinDLL('kernel32',use_last_error=True); u=C.WinDLL('user32'); g=C.WinDLL('gdi32')
k.LoadLibraryExW.restype=W.HMODULE; k.LoadLibraryExW.argtypes=[W.LPCWSTR,W.HANDLE,W.DWORD]
CB=C.WINFUNCTYPE(W.BOOL,C.c_void_p,C.c_void_p,C.c_void_p,C.c_void_p); k.EnumResourceNamesW.argtypes=[W.HMODULE,C.c_void_p,CB,C.c_void_p]
u.LoadImageW.restype=C.c_void_p; u.LoadImageW.argtypes=[W.HMODULE,C.c_void_p,W.UINT,C.c_int,C.c_int,W.UINT]
for f in ('CreateCompatibleDC','SelectObject','CreateDIBSection'): getattr(g,f).restype=C.c_void_p
g.CreateCompatibleDC.argtypes=[C.c_void_p]; g.CreateDIBSection.argtypes=[C.c_void_p,C.c_void_p,W.UINT,C.c_void_p,C.c_void_p,W.DWORD]; g.SelectObject.argtypes=[C.c_void_p]*2; g.DeleteObject.argtypes=[C.c_void_p]; g.DeleteDC.argtypes=[C.c_void_p]
u.DrawIconEx.argtypes=[C.c_void_p,C.c_int,C.c_int,C.c_void_p,C.c_int,C.c_int,W.UINT,C.c_void_p,W.UINT]
class BI(C.Structure): _fields_=[('s',W.DWORD),('w',C.c_long),('h',C.c_long),('p',W.WORD),('b',W.WORD),('r',W.DWORD*6)]
def draw(cur,bg,n=32):
    dc=g.CreateCompatibleDC(None); b=BI(40,n,-n,1,32); bits=C.c_void_p(); h=g.CreateDIBSection(dc,C.byref(b),0,C.byref(bits),None,0); g.SelectObject(dc,h)
    C.memset(bits,bg,n*n*4); u.DrawIconEx(dc,0,0,cur,n,n,0,None,3); g.GdiFlush(); r=np.frombuffer(C.string_at(bits.value,n*n*4),np.uint8).reshape(n,n,4)[:,:,:3][:,:,::-1].copy(); g.DeleteDC(dc); g.DeleteObject(h); return r
def pointers(path):
    m=k.LoadLibraryExW(path,None,0x22); ids=[]; out=[]
    if not m: return out
    def cb(a,b,n,d): ids.append(n if n<65536 else C.wstring_at(n)); return True
    k.EnumResourceNamesW(m,12,CB(cb),None)
    for i in ids:
        h=u.LoadImageW(m,C.cast(C.c_wchar_p(i),C.c_void_p) if isinstance(i,str) else i,2,32,32,0)
        if h: out.append((i,draw(h,255)))
    return out
if __name__=='__main__':
    allp=[]
    for p in sys.argv[2:]:
        q=pointers(p); print(os.path.basename(p)[-20:].encode('ascii','replace').decode(),len(q)); allp+=[(os.path.basename(p)[:10],i,a) for i,a in q]
    n=len(allp); R=Image.new('RGB',(16*76,((n+15)//16)*98),(90,120,160)); d=ImageDraw.Draw(R)
    for j,(f,i,a) in enumerate(allp): R.paste(Image.fromarray(a).resize((64,64),0),(j%16*76+6,j//16*98+4)); d.text((j%16*76+6,j//16*98+70),str(i)[:12],fill='white'); d.text((j%16*76+6,j//16*98+82),f,fill='yellow')
    R.save(sys.argv[1])
