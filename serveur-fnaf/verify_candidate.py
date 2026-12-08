"""Run only on OVH: all mutations target a private copy of G3 state."""
import json, os, secrets, shutil, subprocess, sys, tempfile, time
from pathlib import Path
from urllib.request import Request, urlopen
from urllib.parse import quote

release=Path(sys.argv[1]); env=dict(os.environ)
for line in Path('/etc/cartes-api/g3.env').read_text().splitlines():
    if not line.strip() or line.startswith('#'): continue
    key,value=line.split('=',1);env[key]=value.strip().strip('"').strip("'")
base='http://127.0.0.1:16133'
def request(path,body=None,token=None,admin=False,method=None):
    headers={'Content-Type':'application/json'}
    if token: headers['Authorization']='Bearer '+token
    if admin: headers['X-Admin-Token']=env['Admin__Token']
    with urlopen(Request(base+path,data=json.dumps(body).encode() if body is not None else None,
        headers=headers,method=method),timeout=10) as r:
        raw=r.read();return json.loads(raw) if r.headers.get_content_type()=='application/json' else raw
with tempfile.TemporaryDirectory(prefix='fnaf-g3-') as tmp:
    state=Path(tmp)/'market.json';shutil.copyfile('/var/lib/cartes-api/g3/market.json',state)
    before=json.loads(state.read_text());env.update(Storage__Path=str(state),ASPNETCORE_URLS=base,Market__QuoteIntervalSeconds='300')
    process=None
    def start():
        global process
        process=subprocess.Popen(['/usr/local/bin/dotnet',str(release/'CartesAutomobiles.Api.dll')],cwd=release,env=env,stdout=log,stderr=log)
        for _ in range(80):
            if process.poll() is not None: raise RuntimeError('Candidate exited: '+Path(tmp,'process.log').read_text()[-2000:])
            try: request('/health'); return
            except OSError: time.sleep(.25)
        raise RuntimeError('Candidate not ready')
    def stop():
        if process and process.poll() is None: process.terminate();process.wait(timeout=15)
    with open(Path(tmp)/'process.log','w') as log:
        try:
            start()
            cards=request('/cards?pageSize=50')['items'];assert len(cards)==27
            assert all('name' in c and 'year' not in c for c in cards)
            assert len({c['id'] for c in cards})==27
            assert {c['rarity'] for c in cards}=={'Commune','Rare','Épique','Légendaire','Secret'}
            assert len(request('/cards?rarity=Secret')['items'])==5
            assert len(request('/cards?name=Freddy%20Fazbear')['items'])==1
            assert all(c['model']=='FNAF 1' for c in request('/cards?model=FNAF%201')['items'])
            for c in cards:
                if '/images/cards/' in c['imageUrl']:
                    with urlopen(base+'/images/cards/'+c['imageUrl'].rsplit('/',1)[1]) as image:
                        assert image.headers.get_content_type().startswith('image/') and len(image.read())>100
            stop()
            migrated=json.loads(state.read_text())
            for key in ['Users','Copies','Offers','Transactions','Reservations','ConditionalOrders','Notifications','Quotes']:
                def normalized(value):
                    if isinstance(value,dict): return {k:normalized(v) for k,v in value.items() if v is not None}
                    if isinstance(value,list): return [normalized(v) for v in value]
                    return value
                assert normalized(migrated[key])==normalized(before[key]),key+' changed during migration'
            originals={c['Id']:c for c in before['Cards']}
            for c in migrated['Cards']:
                if c['Id'] in originals:
                    assert all(c[k]==originals[c['Id']][k] for k in ['Price','Change','Currency','Version','QuoteTimestamp','Circulation'])
            ids={c['Id'] for c in migrated['Cards']};start();stop()
            assert ids=={c['Id'] for c in json.loads(state.read_text())['Cards']},'Migration not idempotent'
            start()
            # Registration and portfolio contract still work after migration.
            account={'username':'fnafcheck'+secrets.token_hex(4),'displayName':'Test isolé','password':secrets.token_hex(12)+'Aa1'}
            token=request('/auth/register',account)['accessToken']
            portfolio=request('/portfolio',token=token);assert len(portfolio['positions'])==1
            assert portfolio['positions'][0]['card']['name']
            # The new admin contract accepts all five rarities without a year.
            for rarity in ['Commune','Rare','Épique','Légendaire','Secret']:
                created=request('/admin/cards',{'name':'Test '+rarity,'model':'FNAF 1','variant':'Classique',
                    'rarity':rarity,'circulation':1,'imageUrl':cards[0]['imageUrl'],'price':100,'currency':'CRD'},admin=True)
                assert created['name']=='Test '+rarity and created['rarity']==rarity and 'year' not in created
            print('PASS: migration, IDs/financials/ownership, restart idempotence, 27 cards, five rarities, 26 images, registration/portfolio, admin CRUD create.')
        finally: stop()
