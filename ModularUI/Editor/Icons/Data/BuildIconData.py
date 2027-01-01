from fontTools.ttLib import TTFont
from fontTools.pens.basePen import BasePen
import sys, struct, gzip, math, pathlib, concurrent.futures
src=pathlib.Path(sys.argv[1]); dst=pathlib.Path(sys.argv[2])
class Pen(BasePen):
 def __init__(self,g): super().__init__(g);self.contours=[];self.points=None
 def add(self,p): 
  q=tuple(round(v) for v in p)
  if not self.points or self.points[-1]!=q:self.points.append(q)
 def _moveTo(self,p): self.points=[];self.add(p)
 def _lineTo(self,p): self.add(p)
 def _qCurveToOne(self,p1,p2):
  p0=self._getCurrentPoint()
  n=max(2,min(32,math.ceil((math.dist(p0,p1)+math.dist(p1,p2))/28)))
  for i in range(1,n+1):
   t=i/n;u=1-t;self.add(tuple(u*u*a+2*u*t*b+t*t*c for a,b,c in zip(p0,p1,p2)))
 def _curveToOne(self,p1,p2,p3):
  p0=self._getCurrentPoint();n=max(3,min(48,math.ceil((math.dist(p0,p1)+math.dist(p1,p2)+math.dist(p2,p3))/28)))
  for i in range(1,n+1):
   t=i/n;u=1-t;self.add(tuple(u**3*a+3*u*u*t*b+3*u*t*t*c+t**3*d for a,b,c,d in zip(p0,p1,p2,p3)))
 def _closePath(self):
  if self.points and self.points[-1]==self.points[0]:self.points.pop()
  if len(self.points)>=3:self.contours.append(self.points)
  self.points=None
 def _endPath(self): self._closePath()
def build(job):
 style,fill=job
 stem='MaterialSymbols'+style+'[FILL,GRAD,opsz,wght]'
 font=TTFont(src/(stem+'.ttf'))
 gs=font.getGlyphSet(location={'FILL':fill,'GRAD':0,'opsz':24,'wght':400}); cmap=font.getBestCmap()
 names={n:int(cp,16) for n,cp in [l.split() for l in (src/(stem+'.codepoints')).read_text().splitlines() if l.strip()]}
 data={}; missing=[]
 for name,cp in sorted(names.items()):
  glyph=cmap.get(cp)
  if glyph is None: missing.append(name);continue
  if cp not in data:
   p=Pen(gs);gs[glyph].draw(p)
   if p.points: p._closePath()
   data[cp]=p.contours
  if not data[cp]: missing.append(name)
 valid={n:cp for n,cp in names.items() if cp in data and data[cp]}
 # header + codepoint contours, then sorted name alias table
 path=dst/(style+str(fill)+'.bytes')
 with gzip.GzipFile(filename=str(path),mode='wb',mtime=0,compresslevel=9) as f:
  f.write(b'MSYM'+struct.pack('<III',font['head'].unitsPerEm,len(data),len(valid)))
  for cp,contours in sorted(data.items()):
   f.write(struct.pack('<IH',cp,len(contours)))
   for c in contours:
    f.write(struct.pack('<H',len(c)))
    for x,y in c:f.write(struct.pack('<hh',x,y))
  for n,cp in sorted(valid.items()):
   b=n.encode('ascii');f.write(struct.pack('<H',len(b))+b+struct.pack('<I',cp))
 print(style,fill,len(valid),len(data),path.stat().st_size,'missing',len(missing),flush=True)
if __name__=='__main__':
 with concurrent.futures.ProcessPoolExecutor(max_workers=3) as pool:list(pool.map(build,[(s,f) for s in ('Outlined','Rounded','Sharp') for f in (0,1)]))
