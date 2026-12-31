import json,subprocess,re,glob,os,email,uuid,time,requests,html,threading
from email import policy
B="http://127.0.0.1:5100"; S="/tmp/claude-1000/s/341585846845/scratchpad"
REPO="/home/marko/faks/semestar7/psv/projekat/tim1-bezbednost/backend/"
DEMO=re.search(r'DemoPassword = "([^"]+)"',open(REPO+"Modules/Identity/Identity/Infrastructure/IdentityModuleInitializer.cs").read()).group(1)
PASS="Proba-"+"9x!Lokal1"
def q(sql):
    r=subprocess.run([S+"/work/q.sh","-F","|","-c",sql],capture_output=True,text=True)
    if r.returncode: raise Exception(r.stderr)
    return [l.split("|") for l in r.stdout.strip().split("\n") if l]
class U:
    def __init__(s,tok=None,name="anon"): s.t=tok; s.name=name; s.s=requests.Session()
    def __call__(s,m,p,body=None,files=None,**k):
        h={"Authorization":"Bearer "+s.t} if s.t else {}
        return s.s.request(m,B+p,json=body,files=files,headers=h,timeout=60,**k)
def login(n,p): 
    r=requests.post(B+"/api/identity/login",json={"usernameOrEmail":n,"password":p}); r.raise_for_status(); return U(r.json()["accessToken"],n)
def mail(to,after=0,wait=6):
    for _ in range(wait*5):
        for f in sorted(glob.glob(S+"/mail/*.eml"),reverse=True):
            m=email.message_from_bytes(open(f,"rb").read(),policy=policy.default)
            if to.lower() in str(m["To"]).lower() and float(os.path.basename(f).split("-")[0])>after: return str(m["Subject"]),m.get_content()
        time.sleep(.2)
    return None
def link(body):
    from urllib.parse import urlparse,parse_qs
    u=html.unescape(re.search(r'href="([^"]*token=[^"]*)"',body).group(1)); d=parse_qs(urlparse(u).query); return d["userId"][0],d["token"][0]
def register(n,confirm=True):
    t=time.time(); e=f"{n}@proba.test"
    r=requests.post(B+"/api/identity/register",json={"username":n,"email":e,"password":PASS}); r.raise_for_status()
    if confirm:
        uid,tok=link(mail(e,t-1)[1]); requests.post(B+"/api/identity/email-confirmation",json={"userId":uid,"token":tok}).raise_for_status()
        return login(n,PASS)
    return U(r.json()["accessToken"],n)
def uid(u):
    import base64; p=u.t.split(".")[1]; return json.loads(base64.urlsafe_b64decode(p+"=="))["sub"]
def show(label,r): print(f"{label}: {r.status_code} {r.text[:300]}")
