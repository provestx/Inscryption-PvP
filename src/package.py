import pathlib,zipfile,hashlib,shutil
P=pathlib.Path
root=P('out')
for doc in ['LICENSE','安装说明.txt']:
 shutil.copyfile(P('..')/doc,root/doc)
for os in ['macOS','Windows']:
 d=root/os/'BepInEx/plugins'
 assert {p.name for p in d.iterdir()}=={p.name for p in (P('deps/mod')/os/'BepInEx/plugins').iterdir()}|{'Fix11.dll'}
 assert len(list(d.iterdir()))==14
 for n in ['InscryptionRunPvP','RunTable','Trail','Fix11']:
  assert (b'com.rlabrecque.steamworks.net' in (d/(n+'.dll')).read_bytes())==(os=='macOS')
# Package only current plugins and docs, excluding stale outputs from older builds.
poster="邪恶冥刻双人MOD-1.2更新对照.png"
shutil.copyfile(P("..")/"update-1.2.png",root/poster)
files=sorted([root/poster]+[root/name for name in ['LICENSE','安装说明.txt']]+
             [p for os in ['macOS','Windows'] for p in (root/os/'BepInEx/plugins').glob('*.dll')])
assert len(files)==31
manifest=root/'SHA256SUMS.txt'
manifest.write_text(''.join(hashlib.sha256(p.read_bytes()).hexdigest()+'  '+str(p.relative_to(root))+'\n' for p in files))
dest=P('../Inscryption-PvP-1.2-Windows-macOS.zip')
tmp=dest.with_suffix('.tmp')
with zipfile.ZipFile(tmp,'w',8) as z:
 for p in files+[manifest]:z.write(p,p.relative_to(root))
with zipfile.ZipFile(tmp) as z:
 assert z.testzip()==None and len(z.namelist())==len(files)+1
 for line in z.read('SHA256SUMS.txt').decode().splitlines():
  h,n=line.split('  ');assert hashlib.sha256(z.read(n)).hexdigest()==h
tmp.replace(dest)
print(dest,hashlib.sha256(dest.read_bytes()).hexdigest())
