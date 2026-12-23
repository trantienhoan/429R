import sys
def ed(p,pairs):
    raw=open(p,'rb').read(); bom=raw.startswith(b'\xef\xbb\xbf'); s=raw.decode('utf-8-sig'); crlf='\r\n' in s; s=s.replace('\r\n','\n')
    for a,b in pairs:
        n=s.count(a)
        if n!=1: print('!!',p.split('/')[-1],n,'x',a[:90]); sys.exit(1)
        s=s.replace(a,b)
    if crlf: s=s.replace('\n','\r\n')
    open(p,'wb').write((b'\xef\xbb\xbf' if bom else b'')+s.encode('utf8'))
D='K:/Repository/429R/Assets/Scripts/Dreamland/'
T='K:/Repository/429R/Assets/Scripts/Testing/Editor/'
