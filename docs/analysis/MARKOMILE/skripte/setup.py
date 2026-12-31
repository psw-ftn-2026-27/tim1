from lib import *
import zlib,struct,datetime,pickle
def png(w=200,h=200,c=(200,30,30)):
    raw=b"".join(b"\0"+bytes(c)*w for _ in range(h)); ch=lambda t,d: struct.pack(">I",len(d))+t+d+struct.pack(">I",zlib.crc32(t+d))
    return b"\x89PNG\r\n\x1a\n"+ch(b"IHDR",struct.pack(">IIBBBBB",w,h,8,2,0,0,0))+ch(b"IDAT",zlib.compress(raw))+ch(b"IEND",b"")
def ok(r):
    if r.status_code>=300: raise Exception(f"{r.request.method} {r.request.url} {r.status_code} {r.text[:400]}")
    try: return r.json()
    except Exception: return None
def up(u,p): return ok(u("POST",p,files={"file":("a.png",png(),"image/png")}))
def iso(days): return (datetime.datetime.utcnow()+datetime.timedelta(days=days)).strftime("%Y-%m-%dT%H:%M:%SZ")
KP=lambda img,n,s,pub,lat=45.25,lon=19.84: dict(name=n,description="opis "+n,imageId=img,secret=s,location=dict(latitude=lat,longitude=lon),lengthKm=1.5,publiclyVisible=pub)
def tour(u,name,price,secret="TAJNA"):
    ok(u("POST","/api/exploration/tours",dict(name=name,description="Dovoljno dugacak opis probne ture. "*4,difficulty="Easy",tags=["grad"],groupSize=dict(min=1,max=9))))
    t=[x for x in ok(u("GET","/api/exploration/tours/mine")) if x["name"]==name][0]["id"]
    for i,(pub) in enumerate([True,False,True]):
        ok(u("POST",f"/api/exploration/tours/{t}/keypoints",KP(up(u,"/api/exploration/tours/keypoint-images"),f"{name}-KT{i+1}",f"{secret}-{i+1}",pub,45.25+i/1000)))
    if price is not None:
        ok(u("PUT",f"/api/exploration/tours/{t}/transport-times",dict(times=[dict(transport="Walking",legSeconds=[600,600])])))
        ok(u("PUT",f"/api/exploration/tours/{t}/length",dict(lengthKm=2)))
        ok(u("POST",f"/api/exploration/tours/{t}/publish",dict(price=price)))
    return t
def fund(admin,u,amount):
    ok(u("POST","/api/payment/wallet/top-up-requests",dict(amount=amount)))
    i=q(f"""select r."Id" from payment."TopUpRequests" r join payment."Wallets" w on w."Id"=r."WalletId" where w."OwnerId"='{uid(u)}' and r."Status"='Pending' order by r."CreatedAt" desc limit 1""")
    if not i: return
    for l in("Unknown","Low","Medium","High"):
        r=admin("POST",f"/api/payment/wallet/requests/top-ups/{i[0][0]}/approve",dict(seenLevel=l))
        if r.status_code<300: return
    raise Exception(r.text)
def wallet(u): 
    r=q(f"""select "AvailableBalance","ReservedBalance" from payment."Wallets" where "OwnerId"='{uid(u)}'"""); return [float(x) for x in r[0]] if r else None
def buy(u,*ts,**k):
    for t in ts: ok(u("POST","/api/payment/cart/items",dict(type="Tour",entityId=t)))
    return u("POST","/api/payment/cart/checkout",k or {})
