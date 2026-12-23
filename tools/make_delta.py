"""Build the fan patch from two aa/ directories and a list of relative paths.
Usage: python tools/make_delta.py ORIGINAL_AA PERSIAN_AA paths.json
This build tool is not needed to install the release.
"""
import json, hashlib, struct, sys
from pathlib import Path

def sha(buf):
    return hashlib.sha256(buf).hexdigest()

def delta(old, new):
    # Positive size followed by a source offset = copy; negative size = literal.
    # Anchors allow the original and the patched file to have different lengths.
    step = 32 if len(old) < 16000000 else 64
    table = {old[i:i+step]:i for i in range(0,len(old)-step+1,step)}
    patch = bytearray()
    def literal(a,b):
        if b>a:
            patch.extend(struct.pack('<i',a-b))
            patch.extend(new[a:b])
    pos = start = 0
    while pos+step <= len(new):
        idx = table.get(new[pos:pos+step])
        if idx is None:
            pos += 1
            continue
        back = 0
        while back < min(pos-start,idx) and old[idx-back-1]==new[pos-back-1]:
            back+=1
        run = step
        end = min(len(old)-idx,len(new)-pos)
        for size in (65536,4096,256,16):
            while run+size<=end and old[idx+run:idx+run+size]==new[pos+run:pos+run+size]:
                run+=size
        while run<end and old[idx+run]==new[pos+run]:
            run+=1
        literal(start,pos-back)
        patch.extend(struct.pack('<ii',run+back,idx-back))
        pos+=run
        start=pos
    literal(start,len(new))
    return patch

if __name__=='__main__':
    source,dest,paths=map(Path,sys.argv[1:])
    folder=Path(__file__).resolve().parents[1]/'data'
    folder.mkdir(exist_ok=True)
    records=[]
    for n,name in enumerate(sorted(json.loads(paths.read_text('utf8')))):
        rel=Path(name.replace('\\','/'))
        assert not rel.is_absolute() and '..' not in rel.parts
        old=(source/rel).read_bytes()
        new=(dest/rel).read_bytes()
        patch=delta(old,new)
        (folder/('%03d.delta'%n)).write_bytes(patch)
        records.append('|'.join((rel.as_posix(),sha(old),sha(new),sha(patch),str(len(new)))))
        print(n,len(new),len(patch),name,flush=True)
    (folder/'manifest.txt').write_bytes(('\n'.join(records)+'\n').encode('ascii'))
