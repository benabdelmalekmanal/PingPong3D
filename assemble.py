from pathlib import Path
import sys, json, shutil, hashlib
root=Path(__file__).resolve().parent
if len(sys.argv)!=3: sys.exit('Usage: python assemble.py AUTHORIZED_PROJECT NEW_PRIVATE_FOLDER')
src,out=map(lambda v:Path(v).resolve(),sys.argv[1:])
if out.exists() or out.is_relative_to(root) or out.is_relative_to(src): sys.exit('Use a new, separate private destination')
files=json.loads((root/'authorized-files.json').read_text())
for rel,sha in files.items():
    f=(src/rel).resolve()
    if not f.is_relative_to(src/'Assets') or not (out/rel).resolve().is_relative_to(out/'Assets') or not f.is_file() or hashlib.sha256(f.read_bytes()).hexdigest()!=sha:
        sys.exit('Missing or different authorized file: '+rel)
for folder in ('Assets','Packages','ProjectSettings'):
    shutil.copytree(root/folder,out/folder)
for rel in files:
    target=out/rel
    target.parent.mkdir(parents=True,exist_ok=True)
    shutil.copy2(src/rel,target)
(out/'.gitignore').write_text('/*\n')
print('Private Unity project ready:',out)
