from setup import *; import pickle
I=pickle.load(open("ids.pkl","rb"))
A=login("alisa",PASS); B=login("boban",PASS); C=login("ceca",PASS)
res=[]
def chk(desc, r, expect_block=True, leak=None):
    blocked = r.status_code in (401,403,404)
    body=r.text
    leaked = leak is not None and leak in body
    status = "OK" if (blocked and not leaked) else "NALAZ"
    res.append((status,desc,r.status_code, (leak if leaked else "")))
    print(f"[{status}] {desc} -> {r.status_code}{' LEAK:'+leak if leaked else ''}")
    return r
# ---- 3: secrets / drafts of A, requested by B (no rights) ----
chk("B cita nacrt ture A (mine/{id})", B("GET",f"/api/exploration/tours/mine/{I['draft']}"))
chk("B preview tudje objavljene ture (vidi tajne?)", B("GET",f"/api/exploration/tours/{I['tour']}/preview"), leak="SREBRNIKLJUC")
chk("C(kupac) preview ture - sme sadrzaj ali ne author-only tajne", C("GET",f"/api/exploration/tours/{I['tour']}/preview"))
chk("B statistika tudje ture", B("GET",f"/api/exploration/tour-statistics/{I['tour']}"))
chk("B rezultati tudje ankete", B("GET",f"/api/exploration/tour-surveys/{I['survey']}/results"))
chk("B odgovori tudje ankete", B("GET",f"/api/exploration/tour-surveys/{I['survey']}/responses"))
chk("B cita tudji nacrt bloga", B("GET",f"/api/social/blogs/mine/{I['blogdraft']}"), leak="TAJNIBLOG")
chk("B slika tudjeg nacrta bloga", B("GET",f"/api/social/blogs/mine/{I['blogdraft']}/images/{I['blogimg']}"))
chk("B analitika tudjeg questa", B("GET",f"/api/games/quests/{I['quest']}/analytics"))
chk("B cita tudji quest (management)", B("GET",f"/api/games/quests/{I['quest']}"))
chk("B foto tudjeg questa", B("GET",f"/api/games/quests/{I['quest']}/photos/{I['qphoto']}"))
# ---- 1: modify A's resources as B ----
chk("B objavljuje tudji nacrt bloga", B("POST",f"/api/social/blogs/{I['blogdraft']}/publish"))
chk("B menja tudji blog", B("PUT",f"/api/social/blogs/{I['blog']}",dict(title="hack",description="hack tekst",images=[])))
chk("B brise tudji blog", B("DELETE",f"/api/social/blogs/{I['blog']}"))
chk("B brise tudji komentar(C) na javnom blogu", B("DELETE",f"/api/social/blogs/{I['blog']}/comments/{I['comment']}"))
chk("B menja tudji komentar(C)", B("PUT",f"/api/social/blogs/{I['blog']}/comments/{I['comment']}",dict(text="hack")))
chk("B objavljuje tudji nacrt ture", B("POST",f"/api/exploration/tours/{I['draft']}/publish",dict(price=0)))
chk("B dodaje KT na tudju turu", B("POST",f"/api/exploration/tours/{I['draft']}/keypoints",KP(up(B,'/api/exploration/tours/keypoint-images'),"x","x",True)))
chk("B menja tudju turu (length)", B("PUT",f"/api/exploration/tours/{I['draft']}/length",dict(lengthKm=9)))
chk("B menja tudji keypoint", B("PUT",f"/api/exploration/tours/{I['tour']}/keypoints/{I['kp'][0]}",dict(name="h",description="h",imageId=up(B,'/api/exploration/tours/keypoint-images'),secret="h",location=dict(latitude=1,longitude=1),lengthKm=1)))
chk("B menja tudji quest", B("PUT",f"/api/games/quests/{I['quest']}",dict(name="h",description="h",xpReward=1)))
chk("B brise tudji korak questa", B("DELETE",f"/api/games/quests/{I['quest']}/steps/{I['step']}"))
chk("B salje tudji quest na pregled", B("POST",f"/api/games/quests/{I['quest']}/submit"))
chk("B zatvara tudji klub", B("PUT",f"/api/social/clubs/{I['club']}/close"))
chk("B menja tudji klub", B("PUT",f"/api/social/clubs/{I['club']}",dict(name="h",description="h",images=["http://x/y.png"])))
chk("B brise tudji klub", B("DELETE",f"/api/social/clubs/{I['club']}"))
chk("B prihvata zahtev za clanstvo (C) u tudjem klubu", B("PUT",f"/api/social/clubs/{I['club']}/membership-requests/{I['C']}/accept"))
chk("B povlaci tudji (C) zahtev za clanstvo", B("DELETE",f"/api/social/clubs/{I['club']}/membership-requests/mine"))  # B nema zahtev
chk("B menja tudju promociju", B("PUT",f"/api/payment/promotions/{I['promo']}",dict(percent=99,startsAt=iso(1),endsAt=iso(2))))
chk("B zaustavlja tudju promociju", B("POST",f"/api/payment/promotions/{I['promo']}/stop"))
chk("B menja tudju anketu (close)", B("POST",f"/api/exploration/tour-surveys/{I['survey']}/close"))
chk("B brise tudju anketu", B("DELETE",f"/api/exploration/tour-surveys/{I['survey']}"))
# ---- cross-user private reads ----
chk("B cita tudju sesiju ture (C)", B("GET",f"/api/exploration/tour-executions/{I['exec']}"))
chk("B cita tudju razglednicu (C)", B("GET",f"/api/games/postcards/{I['exec']}"))
chk("B cita tudju foto razglednice (C)", B("GET",f"/api/games/postcards/photos/{I['pcphoto']}"))
chk("B cita tudju nagradu (C)", B("GET",f"/api/games/tour-rewards/{I['exec']}"))
chk("B cita tudji novcanik? (GET wallet je sopstveni) - koristi tudji poklon", B("GET",f"/api/payment/gift-cards/recipients/{I['C']}"))
chk("B slika tudje recenzije (recenzije su javne explorerima)", B("GET",f"/api/exploration/tour-reviews/{I['review']}/images/{I['revimg']}"), expect_block=False)
chk("B menja tudju recenziju (C)", B("PUT",f"/api/exploration/tour-reviews/{I['review']}",dict(rating=1,comment="hack",imageIds=[])))
chk("B oznacava procitanom tudju notifikaciju (C)", B("POST",f"/api/notifications/{I['notif']}/read"))
chk("B brise tudju notifikaciju (C)", B("DELETE",f"/api/notifications/{I['notif']}"))
pickle.dump(res,open("idor_res.pkl","wb"))
nalazi=[r for r in res if r[0]=="NALAZ"]
print("\n== NALAZA:",len(nalazi)); [print(r) for r in nalazi]
