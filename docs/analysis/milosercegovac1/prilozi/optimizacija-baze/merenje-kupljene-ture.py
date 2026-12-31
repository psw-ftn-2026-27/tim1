import json,urllib.request,subprocess,os,re,time,statistics,sys
S=sys.argv[1]
src=open('C:/PSW/tim1/backend/Modules/Identity/Identity/Infrastructure/IdentityModuleInitializer.cs',encoding='utf-8-sig').read()
pw=re.search(r'DemoPassword = "([^"]+)"',src)[1]
psql='C:/Program Files/PostgreSQL/18/bin/psql.exe'
def sql(s):
    r=subprocess.run([psql,'-h','localhost','-U','postgres','-d','explorer-perf','-v','ON_ERROR_STOP=1','-qAt'],input=s.encode(),capture_output=True)
    if r.returncode: raise Exception(r.stderr.decode())
    return r.stdout.decode().strip()
def call(port,m,path,tok=None,body=None):
    r=urllib.request.Request(f'http://localhost:{port}/api/{path}',method=m,data=json.dumps(body).encode() if body is not None else (b'' if m=='POST' else None))
    r.add_header('Content-Type','application/json')
    if tok: r.add_header('Authorization','Bearer '+tok)
    t=time.perf_counter(); b=urllib.request.urlopen(r,timeout=300).read(); return (time.perf_counter()-t)*1000,b
def login(e):
    b=json.loads(call(5077,'POST','identity/login',None,{'usernameOrEmail':e,'password':pw})[1]); return b.get('accessToken') or b.get('token') or next(v for v in b.values() if isinstance(v,str) and v.count('.')==2)
def nq(): return open(S+'/app.log',encoding='utf-8',errors='ignore').read().count('Executed DbCommand')
def bench(name,mk,ports,runs=5):
    out={}
    a=nq(); _,b=mk(5077); time.sleep(.7); out['queries']=nq()-a
    try: out['rows']=len(json.loads(b))
    except: pass
    for lab,p in ports.items():
        mk(p); ts=[mk(p)[0] for _ in range(runs)]; out[lab]=f'{statistics.median(ts):.0f} ms (max {max(ts):.0f})'
    print(name,out,flush=True)
for p in (5078,5079):
    for _ in range(60):
        try: urllib.request.urlopen(f'http://localhost:{p}/'); break
        except urllib.error.HTTPError: break
        except Exception: time.sleep(1)
U='20000000-0000-0000-0000-000000000001'
tok=login('explorer@explorer.dev') if 'explorer@explorer.dev' in src else login(re.search(r'"([^"]*)", "explorer"\)',src)[1])
sql('''delete from payment."Purchases";
insert into payment."Purchases"("Id","BuyerId","Reference_EntityType","Reference_EntityId","Price","PurchasedAt") select gen_random_uuid(),gen_random_uuid(),'Tour',gen_random_uuid(),100,now() from generate_series(1,49980); analyze payment."Purchases";''')
have=3
for n in (100,1000,5000):
    sql(f'''insert into exploration."Tours" select (jsonb_populate_record(t, jsonb_build_object('Id',gen_random_uuid(),'Name','Perf '||g))).* from exploration."Tours" t, generate_series(1,{n-have}) g where t."Id"=(select "Id" from exploration."Tours" where "Status"='Published' order by "Id" limit 1);
    delete from payment."Purchases" where "BuyerId"='{U}';
    insert into payment."Purchases"("Id","BuyerId","Reference_EntityType","Reference_EntityId","Price","PurchasedAt") select gen_random_uuid(),'{U}','Tour',"Id",100,now() from (select "Id" from exploration."Tours" where "Status"='Published' order by random() limit 20) x; analyze exploration."Tours"; analyze payment."Purchases";'''); have=n
    f=lambda p:call(p,'GET','exploration/tour-executions/purchased-tours',tok)
    bench(f'purchased tours={n}, no index',f,{'now':5078,'one-call':5079},3 if n>1000 else 5)
    sql('create index perf_buyer on payment."Purchases"("BuyerId"); analyze payment."Purchases"')
    bench(f'purchased tours={n}, index BuyerId',f,{'now':5078,'one-call':5079},3 if n>1000 else 5)
    sql('drop index payment.perf_buyer')
print(sql(f'''explain (analyze,buffers) select 1 from payment."Purchases" where "BuyerId"='{U}' and "Reference_EntityType"='Tour';'''))
