# chk.py [editor] [player] : compiles the project with the staged files (stage/<path under Assets>) laid over it, without touching Assets
import os, re, subprocess, sys
ROOT='K:/Repository/429R'; S='C:/Users/Admin/AppData/Local/Temp/claude/s/530733893845/scratchpad'; U='K:/Unity/6000.3.10f1/Editor/Data'
stage={}
for r,_,fs in os.walk(S+'/stage'):
    for f in fs:
        if f.endswith('.cs'):
            p=os.path.join(r,f).replace('\\','/'); stage[p[len(S+'/stage/'):]]=p
os.makedirs(S+'/chk',exist_ok=True)
def build(name, editor, swap, player=False):
    text=open(f'{ROOT}/{name}.csproj',encoding='utf-8').read()
    src=[s.replace('\\','/') for s in re.findall(r'<Compile Include="([^"]+)"',text)]
    # files on disk the csproj doesn't know yet
    have=set(src)
    for r,_,fs in os.walk(ROOT+'/Assets/Scripts'):
        for f in fs:
            if f.endswith('.cs'):
                p=os.path.join(r,f).replace('\\','/')[len(ROOT)+1:]
                if p not in have and (('/Editor/' in p)==editor): src.append(p)
    src=[s for s in src if os.path.exists(ROOT+'/'+s) or s in stage]
    for p in stage:
        if p not in src and (('/Editor/' in p)==editor): src.append(p)
    refs=[r.replace('\\','/') for r in re.findall(r'<HintPath>([^<]+)</HintPath>',text)]
    for n in re.findall(r'<ProjectReference Include="([^"]+)\.csproj"',text):
        d=f'{ROOT}/Library/ScriptAssemblies/{os.path.basename(n)}.dll'
        if os.path.exists(d): refs.append(d)
    refs=[swap.get(os.path.basename(r),r) for r in refs]
    defs=re.search(r'<DefineConstants>([^<]*)',text).group(1)
    if player:
        defs=';'.join(d for d in defs.split(';') if not d.startswith('UNITY_EDITOR'))
        refs=[r for r in refs if 'UnityEditor' not in os.path.basename(r)]
    out=f'{S}/chk/{name}{"_player" if player else ""}.dll'
    lines=['-nologo','-noconfig','-nostdlib+','-target:library',f'-langversion:{re.search(r"<LangVersion>([^<]*)",text).group(1)}','-unsafe','-nowarn:CS0618,CS0649,CS0414,CS0169,CS0067,CS0105,CS1998','-warn:0',f'-define:{defs}',f'-out:"{out}"']
    lines+=[f'-r:"{r}"' for r in refs]+[f'"{stage.get(s,ROOT+"/"+s)}"' for s in src]
    open(S+'/chk/x.rsp','w',encoding='utf-8').write('\n'.join(lines))
    r=subprocess.run([U+'/NetCoreRuntime/dotnet.exe',U+'/DotNetSdkRoslyn/csc.dll','@'+S+'/chk/x.rsp'],capture_output=True,text=True)
    e=[l for l in (r.stdout+r.stderr).splitlines() if ': error ' in l]
    print(f'{name}{" (player)" if player else ""}: {len(src)} files, {len(e)} errors')
    for l in e[:40]: print('  '+l.replace('\\','/').replace(S+'/stage/','').replace(ROOT+'/','')[:260])
    return not e
ok=build('Assembly-CSharp',False,{})
if ok and 'player' in sys.argv: build('Assembly-CSharp',False,{},True)
if ok and 'editor' in sys.argv: build('Assembly-CSharp-Editor',True,{'Assembly-CSharp.dll':S+'/chk/Assembly-CSharp.dll'})
