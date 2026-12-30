"""Queue one Local Meshy texture job at a time with the matching Blender portrait."""
from pathlib import Path
import json, urllib.request as http, time,sys
root=Path.home()/'Desktop/Local Meshy'
url='http://127.0.0.1:8188/'
for animal in sys.argv[1:] or ['Wolf','Snapper','Lion','Falcon']:
    name='Elder'+animal
    for source in (root/'input'/(name+'.png'),root/'input/3d'/(name+'.glb')):
        if not source.is_file():
            raise FileNotFoundError(f'{source} is missing. Run Carve.py in Blender from the project root first.')
    p=json.loads(next((root/'workflows/api').glob('03*.json')).read_text())
    p['1']['inputs']['image']=name+'.png'
    p['10']['inputs']['mesh_file']='3d/'+name+'.glb'
    p['23']['inputs']['name']=name
    del p['24'],p['25']
    request=http.Request(url+'prompt',data=json.dumps(dict(prompt=p)).encode(),headers={'Content-Type':'application/json'})
    job=json.load(http.urlopen(request,timeout=30))['prompt_id']
    print(name,job,flush=True)
    deadline=time.monotonic()+3600
    while time.monotonic()<deadline:
        time.sleep(3)
        result=json.load(http.urlopen(url+'history/'+job,timeout=30)).get(job)
        if result:
            (root/'logs'/(name+'-'+job+'.json')).write_text(json.dumps(result,indent=2))
            print(result['status']['status_str'],result['outputs'].get('23'),flush=True)
            if result['status']['status_str']!='success' or '23' not in result['outputs']:
                raise RuntimeError(f'Check the Local Meshy log for {name}, job {job}')
            break
    else:
        raise TimeoutError(f'Check the Local Meshy queue for {name}, job {job} before resubmitting.')


