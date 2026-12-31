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

sql(f"""delete from payment."Purchases" where "BuyerId"='{U}';
delete from exploration."Tours" where "Id" in (select "Id" from exploration."Tours" where "Name" like 'Perf %' offset 97);
insert into payment."Purchases"("Id","BuyerId","Reference_EntityType","Reference_EntityId","Price","PurchasedAt") select gen_random_uuid(),'{U}','Tour',"Id",100,now() from (select "Id" from exploration."Tours" where "Status"='Published' order by random() limit 20) x;""")
sql('vacuum analyze exploration."Tours"'); sql('vacuum analyze payment."Purchases"')
f=lambda p:call(p,'GET','exploration/tour-executions/purchased-tours',tok)
bench('RERUN tours=100 no index',f,{'now':5078,'one-call':5079},15)
sql('create index perf_buyer on payment."Purchases"("BuyerId")')
bench('RERUN tours=100 index',f,{'now':5078,'one-call':5079},15)
sql('drop index payment.perf_buyer')
aid=sql("""select "AuthorId" from exploration."Tours" limit 1"""); mail=sql(f"""select "Email" from identity."AspNetUsers" where "Id"='{aid}'""")
at=login(mail); tid=sql(f"""select "Id" from exploration."Tours" where "AuthorId"='{aid}' limit 1""")
have=int(sql('select count(*) from hospitality."Venues"'))
for n in (10,100,500):
    sql(f"""insert into hospitality."Venues" select gen_random_uuid(),gen_random_uuid(),'V'||g,"Type","Address","Phone",now(),"Location_Latitude","Location_Longitude" from (select * from hospitality."Venues" limit 1) v, generate_series(1,{n-have}) g"""); have=n
    bench(f'premium venues={n}',lambda p:call(p,'GET',f'exploration/tours/{tid}/premium-venues',at),{'now':5078},5)
for n in (10,100,500):
    sql(f"""delete from social."FollowRequests" where "RecipientId"='{U}'; insert into social."FollowRequests" select gen_random_uuid(),gen_random_uuid(),'{U}','Accepted',now() from generate_series(1,{n})""")
    def pub(p):
        i=sql(f"""insert into social."Blogs"("Id","AuthorId","Title","Description","CreatedAt","Status") values(gen_random_uuid(),'{U}','Perf','opis',now(),'Draft') returning "Id" """)
        return call(p,'POST',f'social/blogs/{i}/publish',tok)
    c0=int(sql('select count(*) from notifications."Notifications"')); bench(f'publish blog, followers={n}',pub,{'now':5078},5)
    print(' notifications stored', int(sql('select count(*) from notifications."Notifications"'))-c0)
