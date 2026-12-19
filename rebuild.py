"""Recreate the signed 97.40.44 release assets using only public 97.40.43 assets and the six new compressed blocks."""
import base64,json,gzip,hashlib,sys
from pathlib import Path
def digest(x): return hashlib.sha256(x).hexdigest()
def manifest(path):return json.loads(base64.b64decode(json.loads(path.read_bytes())['Payload']))
def chunks(meta):
 return {c['Sha256']:c for f in meta['Files'] for c in f['Chunks']}
def rebuild(prior,delta,target,oldHash,newHash):
 assert digest((prior/'stable.json').read_bytes())==oldHash
 stable=(delta/'stable.json').read_bytes()
 assert digest(stable)==newHash
 prev=manifest(prior/'stable.json')
 current=manifest(delta/'stable.json')
 assert prev['Version']=='97.40.43' and current['Version']=='97.40.44' and current['Sequence']>prev['Sequence']
 old=chunks(prev)
 new=chunks(current)
 assert len(new.keys()-old.keys())==6 and len(current['Files'])==637
 expected={x['Path']:x['Sha256'] for x in prev['Files']}
 actual={x['Path']:x['Sha256'] for x in current['Files']}
 assert set(actual)-set(expected)=={'LeagueOfFriends_Data/StreamingAssets/Atelier44/Loom.bytes'} and not set(expected)-set(actual)
 assert {p for p in expected if actual[p]!=expected[p]}=={'LeagueOfFriends_Data/Managed/Assembly-CSharp.dll','LeagueOfFriends_Data/globalgamemanagers','README-he.md','release.json'}
 assert len(current['Files'])==len(actual)
 target.mkdir(exist_ok=True)
 for pack in sorted({c['Pack'] for c in new.values()}):
  assert len(pack)==64 and pack.isalnum()
  parts=sorted((c for c in new.values() if c['Pack']==pack),key=lambda c:c['Offset'])
  payload=bytearray()
  for c in parts:
   assert len(payload)==c['Offset']
   h=c['Sha256']
   assert len(h)==64 and h.isalnum()
   if h in old:
    src=old[h]
    with (prior/('pack-'+src['Pack']+'.bin')).open('rb') as f:
     f.seek(src['Offset'])
     blob=f.read(src['DownloadBytes'])
   else:blob=(delta/(h+'.gz')).read_bytes()
   assert len(blob)==c['DownloadBytes'] and digest(gzip.decompress(blob))==h
   payload+=blob
  assert digest(payload)==pack and len(payload)==parts[0]['PackBytes']
  filename='pack-'+pack+'.bin'
  if (target/filename).exists():assert digest((target/filename).read_bytes())==pack
  else:(target/filename).write_bytes(payload)
 print('Verified all packs, files and changed paths',len(new))
if __name__=='__main__':rebuild(Path('prior'),Path('delta'),Path('upload'),sys.argv[1],sys.argv[2])
