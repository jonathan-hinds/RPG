from pathlib import Path
import re,yaml,csv
root=Path('Assets/_Project/Configs')
here=Path(__file__).resolve().parent.parent
def read(p):return yaml.safe_load(p.read_text(encoding='utf-8-sig').split('MonoBehaviour:\n')[1])
guid={p.read_text(encoding='utf-8-sig',errors='ignore').split('guid: ')[1][:32]:p.with_suffix('') for p in Path('Assets').rglob('*.meta') if 'guid: ' in p.read_text(encoding='utf-8-sig',errors='ignore')}
def path(a):return guid.get(a.get('guid'),Path(''))
def ref(a):return (str(a['quantity'])+' x '+ref(a['item'])) if 'item' in a else path(a).stem.replace('_',' ')
def table(name,heads,rows):
    with (here/(name+'.csv')).open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f);w.writerow(heads.split('|'));w.writerows(rows)
rows=[]
for a in read(root/'Quests/Starter_Quest_Catalog.asset')['quests']:
    q=read(path(a));r=q['rewards']
    opts=lambda a:', '.join(map(ref,a))
    goals=' / '.join(str(o['requiredCount'])+' '+(ref(o['requiredCreature']) or o.get('requiredCreatureId') or o.get('requiredNpcId') or '')+' '+(o.get('requiredWorldObjectId') or ref(o['requiredItem']) or '') for o in q['objectives'])
    print(q['minimumLevel'],q['displayName'],q['offeredByNpcId'],q['turnedInToNpcId'],opts(q['prerequisiteQuests']),goals)
    rows.append([q['questId'],q['displayName'],q['questLevel'],q['minimumLevel'],opts(q['prerequisiteQuests']),q['offeredByNpcId'],q['turnedInToNpcId'],q['objectiveSummary'],goals,opts(q['startItems']),r['experience'],r['moneyCopper'],opts(r['guaranteedItems']),opts(r['choiceItems']),q['offerText']])
table('Quests','ID|Quest|Level|Minimum|Requires|From|To|Objective|Targets|Start items|XP|Copper|Guaranteed|Choices|Brief',rows)
rows=[]
for p in sorted((root/'Enemies').glob('*.asset')):
    d=read(p);c=read(path(d['characterProfile']))
    row=[p.stem,c['level'],c['maxHealth'],d['disposition'],d['aggroRadius'],d['roamRadius'] if d['canRoam'] else 0,d['leashRadius'],d['respawnSeconds'],d['experienceReward'],ref(d['lootTable'])]
    print(*row);rows.append(row)
table('Creatures','Definition|Level|HP|Disposition|Aggro|Roam|Leash|Respawn|XP|Drops',rows)
table('Inventory','Project path|GUID|Bytes',((p.as_posix(),g,p.stat().st_size) for g,p in sorted(guid.items(),key=lambda i:i[1]) if p.is_file() and here not in p.resolve().parents))


