from lib import *
import pickle
admin=login("admin1@explorer.dev",DEMO); ex=login("explorer1@explorer.dev",DEMO)
un=register("nepotvrdjen",False)
vid=q("""select "Id" from identity."AspNetUsers" where "UserName"='skadarska_kuca'""")[0][0]
apps=admin("GET","/api/hospitality/partnership-applications"); print(apps.status_code,apps.text[:200])
api=json.load(open("openapi.json"))["paths"]
inv=[p for p in api if "invit" in p and "hospit" in p]; print(inv)
t=time.time(); r=admin("POST",inv[0].replace("{id}",vid)) ; show("inv",r)
m=mail("skadarska.kuca",t-1); i,tok=link(m[1]); r=requests.post(B+"/api/identity/invitation/accept",json={"userId":i,"token":tok,"password":PASS}); show("accept",r)
ve=login("skadarska_kuca",PASS)
users={"anon":U(),"unconf":un,"explorer":ex,"venue":ve,"admin":admin}
rows=[]
for p,ops in api.items():
    for m in ops:
        path=re.sub(r"\{[^}]+\}",lambda _:str(uuid.uuid4()),p); row={}
        for n,u in users.items():
            body={} if "requestBody" in ops[m] and "json" in str(ops[m]["requestBody"]) else None
            row[n]=u(m.upper(),path,body).status_code
        rows.append((m.upper(),p,row))
pickle.dump(rows,open("matrix.pkl","wb"))
import collections
c=collections.Counter(tuple("no" if r[n] in(401,403) else "IN" for n in users) for _,_,r in rows)
print(list(users)); [print(k,v) for k,v in c.most_common()]
print("--- anon passes"); [print(m,p,r["anon"]) for m,p,r in rows if r["anon"] not in(401,)]
print("--- 500s"); [print(m,p,r) for m,p,r in rows if 500 in r.values()]
print("--- admin only denied by nobody / unusual"); [print(m,p,r) for m,p,r in rows if r["venue"] not in(401,403)]
