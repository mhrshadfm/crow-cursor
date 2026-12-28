# Makes sprites/known.txt: the patterns by which he recognises the pointers that apps bring along. Run from the main folder after "CrowTest prints build/prints32.txt 32 <files>" (also 48 and 64); build/chrome_path.txt holds the path of chrome.dll.
import re,os
T={}
def f(file,text):
    d=T.setdefault(file,{})
    for w in text.split(';'):
        ids,k=w.strip().split('='); 
        for i in ids.split(','): d[i.strip()]=k.strip()
P=lambda s:'Pan'+s
f('user32.dll','100=Plain;101=Text;102=Busy;103=Cross;104=Up;105=Sizenwse;106=Sizenesw;107=Sizewe;108=Sizens;109=Move;110=No;111,116=Work;112=Help;113=Pen;114=Link;117=Pin;118=Person;32652=Panns;32653=Panwe;32654=Panmove;32655=Pann;32656=Pans;32657=Panw;32658=Pane;32659=Pannw;32660=Panne;32661=Pansw;32662=Panse')
f('chrome.dll','50110=Alias;50111=Plain;50112=Sizewe;50113=Copy;50114,50115=Grab;50116=Pane;50117=Panmove;50118=Panwe;50119=Panns;50120=Pann;50121=Panne;50122=Pannw;50123=Pans;50124=Panse;50125=Pansw;50126=Panw;50127=Sizens;50128=Text;50129=ZoomIn;50130=ZoomOut')
f('comctl32.dll','104=Copy;105=Plain;106,107=Sizewe;108=Link;109=Panns;110=Panwe;111=Panmove;112=Pann;113=Pans;114=Pane;115=Panw;116=Panne;117=Pannw;118=Panse;119=Pansw;135=Sizens')
f('msftedit.dll','106,129=Text;107=Plain;108=Move;112=Panwe;113=Panns;114=Panmove;115=Pane;116=Panne;117=Pann;118=Pannw;119=Panse;120=Pans;121=Pansw;122=Panw;131=Sizewe;132=Sizens')
f('ieframe.dll','103,642=No;104,105=Grab;845=ZoomIn;846=ZoomOut')
f('mshtml.dll','2008=Plain;2025=Panmove;9801=Link;9802=No;9803=Text;9804=Sizens;9805=Sizewe;9806=Pans;9807=Pann;9808=Pane;9809=Panw;9810=Panse;9811=Pansw;9812=Panne;9813=Pannw;9814=Panwe;9815=Panns;9816=Panmove;9817=Menu;9818=Plain;9819=Copy;9820=Alias')
f('EXCEL.EXE','256=Panmove;257,278,305=Plain;258,261,277,282,344,347=Sizewe;259=Help;260,262,276,283,345,348=Sizens;263,309,310=Move;264=ZoomEmpty;265,266,270,311=Cross;268,361=Link;269,279=Copy;271=No;280,350,351=Sizenwse;281,349,346=Sizenesw;289,338=Pen;293,353=Pann;294,354=Panne;295,355,303=Pane;296,356,342=Panse;297,357,302=Pans;298,358,343=Pansw;299,359,304=Panw;300,360=Pannw;323,324=Move;328=Text')
cur={'aero_arrow':'Plain','aero_busy':'Busy','aero_ew':'Sizewe','aero_helpsel':'Help','aero_link':'Link','aero_move':'Move','aero_nesw':'Sizenesw','aero_ns':'Sizens','aero_nwse':'Sizenwse','aero_pen':'Pen','aero_person':'Person','aero_pin':'Pin','aero_unavail':'No','aero_up':'Up','aero_working':'Work','arrow':'Plain','beam':'Text','busy':'Work','wait':'Busy','cross':'Cross','help':'Help','move':'Move','no':'No','pen':'Pen','person':'Person','pin':'Pin','size1':'Sizenesw','size2':'Sizenwse','size3':'Sizewe','size4':'Sizens','up':'Up','lappstrt':'Work','larrow':'Plain','lcross':'Cross','libeam':'Text','lmove':'Move','lnesw':'Sizenesw','lnodrop':'No','lns':'Sizens','lnwse':'Sizenwse','lperson':'Person','lpin':'Pin','lwait':'Busy','lwe':'Sizewe'}
def ofcur(n): return cur.get(n) or cur.get(re.sub(r'_(i|il|im|l|m|r|rl|rm|xl)$','',n))
rows=[]
for size in (32,48,64):
    for l in open(f'build/prints{size}.txt'):
        file,name,wide,hx=l.split()
        k=ofcur(name) if file.endswith(('.cur','.ani')) else T.get(file,{}).get(name)
        rows.append((file,name,k,float(wide),hx,size))
def split(k):
    if k.startswith('Zoom'): return ('Zoom',dict(In='in',Out='out',Empty='none')[k[4:]])
    m=re.match(r'(Size|Pan|[A-Z][a-z]+)(.*)',k); k0='Size' if k.startswith('Size') else 'Pan' if k.startswith('Pan') and k not in('Pane',) or k=='Pane' else k; return (k0,k[len(k0):] or '-')
gap=lambda a,b: sum(abs(int(x,16)-int(y,16)) for x,y in zip(a,b))/max(1,sum(int(x,16)+int(y,16) for x,y in zip(a,b)))
keep=[]
for file,name,k,w,hx,size in rows:
    if hx=='-' or not k and not (file=='EXCEL.EXE' and name=='341'): continue
    k=k or 'Other'
    if any(q[0]==k and gap(q[2],hx)<.07 and abs(q[1]/w-1)<.06 for q in keep): continue
    keep.append((k,w,hx))
open('source/sprites/known.txt','w',newline='\n').write('\n'.join('%s %s %.3f %s'%(*split(k),w,hx) for k,w,hx in keep))
S='C:\\Windows\\System32\\'; full={'chrome.dll':open('build/chrome_path.txt').read().strip(),'EXCEL.EXE':'C:\\Program Files\\Microsoft Office\\root\\Office16\\EXCEL.EXE'}
seen=set(); out=[]
for file,name,k,w,hx,size in rows:
    p=full.get(file) or ('C:\\Windows\\Cursors\\'+file if file.endswith(('.cur','.ani')) else S+file)
    if hx=='-' and k: print('empty print',file,name)
    if (p,name) not in seen: seen.add((p,name)); out.append(f'{p}|{name}|{k or "Other"}')
open('build/truth.txt','w',encoding='utf-8').write('\n'.join(out)); print(len(rows),'pointers,',len(keep),'patterns,',os.path.getsize('source/sprites/known.txt'),'bytes')
