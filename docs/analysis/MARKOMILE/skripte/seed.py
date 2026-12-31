from setup import *
def user(n):
    try: return login(n,PASS)
    except Exception: return register(n)
A=user("alisa");B_=user("boban");C=user("ceca");V2=None;admin=login("admin1@explorer.dev",DEMO); ve=login("skadarska_kuca",PASS)
I={}
I["draft"]=tour(A,"NacrtAlisa3",None,"ZLATNIKLJUC"); I["tour"]=tour(A,"PlacenaAlisa3",100,"SREBRNIKLJUC")
for u in(A,B_,C): fund(admin,u,500)
I["kp"]=[k["id"] for k in ok(A("GET",f"/api/exploration/tours/{I['tour']}/keypoints"))]
I["dkp"]=[k["id"] for k in ok(A("GET",f"/api/exploration/tours/{I['draft']}/keypoints"))]
# survey
ok(A("POST","/api/exploration/tour-surveys",dict(name="AnketaA",description="opis"))); I["survey"]=q("""select "Id" from exploration."TourSurveys" where "Name"='AnketaA' limit 1""")[0][0]
# C buys and executes A's tour
r=buy(C,I["tour"]); show("C kupuje",r)
ok(C("PUT","/api/exploration/user-positions/mine",dict(latitude=45.25,longitude=19.84)))
I["exec"]=ok(C("POST","/api/exploration/tour-executions",dict(tourId=I["tour"])))
for i in range(3):
    ok(C("PUT","/api/exploration/user-positions/mine",dict(latitude=45.25+i/1000,longitude=19.84))); r=C("POST",f"/api/exploration/tour-executions/{I['exec']}/position-checks")
show("zavrsi",C("POST",f"/api/exploration/tour-executions/{I['exec']}/complete"))
I["revimg"]=up(C,"/api/exploration/tour-reviews/images"); r=C("POST","/api/exploration/tour-reviews",dict(tourId=I["tour"],rating=5,comment="dobra tura",imageIds=[I["revimg"]])); I["review"]=ok(r)
show("nagrada",C("POST",f"/api/games/tour-rewards/{I['exec']}/claim"))
I["pcphoto"]=up(C,"/api/games/postcards/photos"); show("razglednica",C("PUT",f"/api/games/postcards/{I['exec']}",dict(photoId=I["pcphoto"],horizontalOffset=0,verticalOffset=0,zoom=1,message="PRIVATNAPORUKA",frameDesign="Gilded")))
# blog, club, follow
I["blogimg"]=up(A,"/api/social/blogs/images"); ok(A("POST","/api/social/blogs",dict(title="NacrtBloga",description="TAJNIBLOG tekst",images=[I["blogimg"]])))
I["blogdraft"]=q("""select "Id" from social."Blogs" where "Title"='NacrtBloga' order by "CreatedAt" desc limit 1""")[0][0]
ok(A("POST","/api/social/blogs",dict(title="JavniBlog",description="tekst",images=[]))); I["blog"]=q("""select "Id" from social."Blogs" where "Title"='JavniBlog' order by "CreatedAt" desc limit 1""")[0][0]
ok(A("POST",f"/api/social/blogs/{I['blog']}/publish")); ok(C("POST",f"/api/social/blogs/{I['blog']}/comments",dict(text="komentar C"))); I["comment"]=q(f"""select "Id" from social."Comments" order by "CreatedAt" desc limit 1""")[0][0]
I["club"]=ok(A("POST","/api/social/clubs",dict(name="KlubA"+I["tour"][:6],description="opis",images=["http://127.0.0.1/x.png"])))["id"]
ok(C("POST",f"/api/social/clubs/{I['club']}/membership-requests"))
ok(C("POST",f"/api/social/follow-requests/{uid(A)}")); I["follow"]=q(f"""select "Id" from social."FollowRequests" where "SenderId"='{uid(C)}' """)[0][0]
# quest
I["quest"]=ok(A("POST","/api/games/quests",dict(name="PotragaA",description="opis",xpReward=100)))
ok(A("PUT",f"/api/games/quests/{I['quest']}/starting-quiz",dict(latitude=45.25,longitude=19.84,questions=[dict(text="P1",answers=[dict(text="da",isCorrect=True),dict(text="ne",isCorrect=False)])])))
I["qphoto"]=up(A,f"/api/games/quests/{I['quest']}/photos"); I["step"]=ok(A("POST",f"/api/games/quests/{I['quest']}/steps",dict(latitude=45.2512,longitude=19.8412,task="nadji",textClue="trag",photoId=I["qphoto"])))
# payment
I["product"]=q(f"""select "Id" from payment."Products" where "Reference_EntityId"='{I['tour']}'""")[0][0]
ok(A("POST","/api/payment/promotions",dict(productId=I["product"],percent=10,startsAt=iso(1),endsAt=iso(5)))); I["promo"]=q("""select "Id" from payment."Promotions" limit 1""")[0][0]
ok(A("POST","/api/payment/coupons",dict(productId=I["product"],percent=50,expiresAt=iso(5))))
ok(A("POST","/api/payment/gift-cards",dict(recipientId=uid(C),amount=50,message="PORUKAKARTICE"))); I["card"]=q("""select "Id" from payment."GiftCards" order by "CreatedAt" desc limit 1""")[0][0]
I["notif"]=q(f"""select "Id" from notifications."Notifications" where "RecipientId"='{uid(C)}' limit 1""")[0][0]
I["notifA"]=q(f"""select "Id" from notifications."Notifications" where "RecipientId"='{uid(A)}' and "Type"='Follow' limit 1""")
I["C"]=uid(C);I["A"]=uid(A);I["B"]=uid(B_)
pickle.dump(I,open("ids.pkl","wb")); print(json.dumps(I,indent=0)); print([wallet(u) for u in(A,B_,C)])
