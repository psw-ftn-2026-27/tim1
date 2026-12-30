# Efektivnost automatskih testova u plaćanju korpe

Razgovor sa agentom o tome da li testovi štite od regresija. Pregledani kod je u [commitu 0042e9b](https://github.com/psw-ftn-2026-27/tim1/commit/0042e9b). Poruke su doslovne, osim teksta zadatka u prvoj; izostavljene su kratke poruke o toku rada i razgovor o predaji zadatka, a linkovi ka kodu vode na taj commit.

**Ukratko:** od 16 namernih grešaka u plaćanju testovi su uhvatili 7. Usput je nađen bag: dva istovremena kupca mogu da iskoriste isti kupon, a prodavac pri tome izgubi jednu uplatu. Predloženo rešenje je isprobano u kopiji repozitorijuma i nije uneto u projekat. Na kraju je [dopuna](#dopuna) sa mestima u kodu i gotovim testom.

## Prilozi

- [mutate.mjs](prilozi/mutate.mjs) — skripta koja ubacuje greške u kopiju repozitorijuma i pokreće testove; [rezultati.json](prilozi/rezultati.json) — ishod za svaku grešku (M00 je kontrola bez izmene).
- [ConcurrentCheckoutProbe.cs](prilozi/ConcurrentCheckoutProbe.cs) — proba sa istovremenim kupcima; ishod [pre](prilozi/istovremeni-kupci.txt) i [posle](prilozi/istovremeni-kupci-posle-resenja.txt) rešenja.
- [predlog-resenja.patch](prilozi/predlog-resenja.patch) — isprobano rešenje, bez generisanih fajlova migracije (snapshot i Designer). Migraciju treba napraviti kroz `dotnet ef`.
- [predlog-testa.patch](prilozi/predlog-testa.patch) — gotov integracioni test za dva istovremena kupca, sa potrebnim početnim podacima.

## Korisnik

*(Nalepljen tekst zadatka „Analiza kvaliteta softvera uz agente“: izabrati jednu vrstu analize, precizirati kriterijume sa agentom, sprovesti analizu i detaljno razraditi jedan problem i njegovo rešenje.)*

## Agent

Predlažem analizu **efektivnosti testova da pronađu regresije**, i to na backendu. Imate oko 1.500 testova i CI koji meri pokrivenost, ali ona ne pokazuje da li bi test pao kad se kod pokvari. Vrsta analize je tvoj izbor, a ovo ispod je korak 1. Samu analizu još nisam pokrenuo.

### Šta proveravamo

Glavno pitanje je: **ako neko sutra pokvari ovo pravilo, koji test će pasti?**

| # | Kriterijum | Primer problema |
|---|---|---|
| 1 | **Jačina provera:** da li test proverava posledicu ili samo da je kod izvršen | Test potvrdi status 200, ali ne i da je red upisan u bazu |
| 2 | **Granice i grane:** da li su pokrivene vrednosti na samoj ivici pravila | Pravilo je `>= 3`, a testira se samo sa 10, pa izmena u `> 3` prolazi neprimećeno |
| 3 | **Odbijanja:** da li postoji test za svaki sloj koji može da odbije zahtev | Niko ne proverava da korisnik ne može da menja tuđi blog |
| 4 | **Lažna sigurnost:** da li test može da prođe iz pogrešnog razloga | Očekuje se 400 zbog pravila A, a zahtev je zapravo odbijen zbog pravila B |
| 5 | **Otpornost na refaktorisanje:** da li test pada i kad je ponašanje ostalo ispravno | Test proverava tekst izuzetka umesto njegovog tipa |

Kriterijumi 1, 3 i 5 su već pravila tima u [backend/AGENTS.md](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/AGENTS.md#L334), pa odstupanja možemo da merimo prema njima. Osnova je lekcija [Aspekti kvaliteta testa](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/docs/knowledge-base/testovi/2-aspekti-kvaliteta-testa.md).

### Kako dokazujemo nalaze

Van baze znanja: koristili bismo **mutaciono testiranje**. Namerno se ubaci mala greška u kod, na primer `>=` postane `>`, i pokrenu se testovi. Ako neki test padne, zaštita postoji. Ako svi prođu, našli smo rupu, čak i kad je ta linija 100% pokrivena.

Radili bismo to ručno, sa 10 do 15 ciljanih grešaka u odvojenoj kopiji repozitorijuma. Tako ne uvodimo novu biblioteku i ne diramo tvoje nesačuvane izmene.

### Opseg

Predlažem samo modul **Social** (klubovi, blogovi, praćenje), jer ceo backend ne staje u fokusiran sat. Ima oko 300 testova i dosta pravila o tome ko šta sme.

Već se vidi i jedan problem van tog opsega: frontend ima 6 test fajlova, ali ih [CI](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/.github/workflows/ci.yml) ne pokreće, već radi samo lint i build. Ako se neki od tih testova pokvari, CI to neće prijaviti.

### Sledeći potez

Pre pokretanja probaj da odgovoriš: **koje pravilo u modulu Social bi napravilo najveću štetu ako se tiho pokvari?** Od njega bih počeo. To ti je i dobar uvod za odbranu, jer objašnjava zašto je analiza usmerena baš tu.

## Korisnik

aa ne treba kao za moje delove koda ne?

## Agent

Da, bolje je da analiziramo tvoje delove. Pravila već poznaješ, pa ćeš lakše proceniti nalaze i odbraniti ih. Kriterijumi ostaju isti, menja se samo opseg.

Prema git istoriji (commitovi pod imenom Isidora), na backendu su tvoji:

| Celina | Modul | Šta može tiho da se pokvari |
|---|---|---|
| **Poklon kartice, kuponi i popusti u korpi** | Payment | Zaokruživanje, redosled popusta, istek kupona, stanje na kartici |
| **Zahtevi za praćenje, pratioci i profili** | Social | Ko sme da prihvati ili obriše zahtev, dupli zahtevi |
| **Centar za notifikacije** | Notifications | Slanje, čišćenje pročitanih, podešavanja po tipu |

**Predlažem Payment**, tačnije plaćanje korpe kuponom i poklon karticom:

- **Greška košta novac.** Lako je objasniti zašto je baš ta regresija opasna.
- **Ima mnogo graničnih vrednosti** (iznosi, procenti, datumi), a tu testovi sa visokom pokrivenošću najčešće propuste grešku.
- **Tu je već bilo greške:** commit `3b80e46` ispravlja zaokruživanje popusta i dodaje testove za granične slučajeve. Možemo da proverimo da li bi testovi danas uhvatili povratak te greške.
- **Opseg staje u sat vremena.**

Kad potvrdiš, ubaciću 10 do 15 namernih grešaka u taj kod, u odvojenoj kopiji repozitorijuma, i pokrenuti testove za svaku. Dobićeš spisak grešaka koje su prošle neprimećeno, sa predlogom rešenja za svaku, pa biraš jednu za korak 3.

## Korisnik

a sta ne radimo ceo kod nego deo samo?

## Agent

Može i ceo kod, zadatak to ne zabranjuje. Deo sam predložio zbog dubine: zadatak predviđa oko sat vremena, a na odbrani za tri minuta objašnjavaš **jedan** problem i njegovo rešenje.

- **Ceo backend:** oko 1.500 testova u 8 modula. Za toliko koda analiza bi ostala uglavnom na čitanju testova, a nalazi bi bili opštiji, tipa „ovde fali provera“. Dosta njih bi bilo i u tuđem kodu, koji teže braniš.
- **Jedan deo:** za svako važno pravilo možemo namerno da pokvarimo kod i vidimo da li neki test padne. Tako dobijaš dokaz, na primer: „promenio sam ovu liniju, svi testovi su i dalje prošli“.

Možemo i da spojimo ta dva pristupa, i to **predlažem**:

1. **Široko:** pregledam testove za sav tvoj backend kod (Payment, praćenje i profili, notifikacije) po svih pet kriterijuma.
2. **Duboko:** namerne greške ubacujem samo u plaćanje korpe kuponom i poklon karticom.

Tako analiza pokriva sav tvoj backend kod, a za odbranu imaš bar jedan deo proveren pokretanjem testova.

Da krenem ovako, široko pa duboko?

## Korisnik

može, kreni široko pa duboko

## Agent

Analiza je gotova. **Od 16 namernih grešaka u plaćanju korpe, testovi su uhvatili 7, a 9 je prošlo neprimećeno.** Uz to sam našao i pravi bag u kodu.

Radio sam nad poslednjim commitom (`0042e9b`), bez tvojih nesačuvanih izmena. Bez ubačene greške prolaze sva 403 testa.

### Pravi bag: isti kupon prolazi dvaput, a prodavac gubi novac

Dva različita kupca u isto vreme plaćaju istu turu istim kuponom. U 20 od 20 pokušaja:

| | Očekivano | Stvarno |
|---|---|---|
| Kupon iskorišćen | jednom | **dvaput** |
| Prodavac dobio | za svaku prodaju | 768 od ukupno **1536 EC** |

- **Uzrok:** oba zahteva pročitaju isti kupon i isti novčanik pre nego što ijedan sačuva izmene, pa drugi upis pregazi prvi.
- **Zašto testovi ćute:** svaki šalje samo jedan zahtev u jednom trenutku.
- **Predlog:** zaključati kupon i novčanike dok plaćanje traje. Modul Games već ima takav obrazac u [QuestAttemptRepository.cs](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Games/Games.Infrastructure/Persistence/QuestAttempts/QuestAttemptRepository.cs#L46). Uz to ide test sa dva istovremena kupca.

### Greške koje testovi nisu primetili

| Ubačena greška | Posledica | Test koji nedostaje |
|---|---|---|
| **Ostatak kartice propada posle prve stavke** | Kupac plati više nego što piše na računu | Kartica od 1000 na stavkama od 900 i 1200, uz proveru novčanika |
| **Tuđa kartica može da plati korpu** | Trošenje tuđeg novca | Plaćanje tuđom karticom se odbija |
| Nepostojeća kartica se ignoriše | Kupac plati punu cenu bez upozorenja | Nepostojeća kartica vraća 404 |
| Kartica se ograničava cenom pre kupona | Negativna cena korpe | Kupon i kartica veća od ostatka |
| Kupon se upisuje uz svaku kupovinu | Netačni podaci o kuponima | Druga kupovina nema kupon |
| Kupac sa tačno dovoljno novca je odbijen | Ispravna kupovina ne prolazi | Saldo jednak ceni |
| Istekle kartice se nude za plaćanje | Kupac bira karticu koja ne važi | Istekla kartica nije na listi |
| Kupon od 1% je odbijen | Ispravan kupon ne može da se napravi | Granice 1 i 100 |
| Kupon ističe tren ranije | Zanemarljivo | Nije prioritet |

Povratak ranije greške sa zaokruživanjem (`3b80e46`) testovi **bi uhvatili**.

### Ostatak tvog koda

Ovo sam zaključio čitanjem, bez ubacivanja grešaka:

- **Praćenje:** [servis](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Social/Social.Application/FollowRequesting/FollowRequestingService.cs#L28) ne proverava da li primalac postoji, a nema ni testa za to.
- **Praćenje:** nijedan test ne proverava da kod automatski prihvaćenog zahteva obaveštenje **ne** stiže.
- **Profili:** nijedan test ne proverava iskustvene poene, a za ime se proverava samo da nije prazno, pa bi prošlo i tuđe.
- **Notifikacije:** nema testa da ponovno čitanje zadržava prvo vreme, a od njega zavisi brisanje posle 7 dana.

Inače su testovi dobri: provere uloga i odbijanja su temeljne, a posledice se uglavnom proveravaju u bazi.

### Za korak 3

Predlažem **isti kupon dvaput**. To je stvaran bag sa jasnim brojkama, a pokazuje i da visoka pokrivenost ne garantuje zaštitu. Ostatak kartice je jednostavniji izbor: rešenje je jedan test, a kod je već ispravan.

Skripta i rezultati su u `.workspace/analiza-testova/`, koji git ignoriše, pa ih kasnije možemo dodati uz dokument.

## Korisnik

Isti kupon dvaput

## Agent

Rešenje radi. U kopiji repozitorijuma kupon je u 20 od 20 pokušaja iskorišćen samo jednom, a prodavac je dobio tačan iznos. Prolaze i sva 403 postojeća testa.

### Šta je problem

Kupon važi za jednu kupovinu, i [`Coupon.Use`](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Domain/Coupons/Coupon.cs#L54) to ispravno proverava. Ali provera gleda kopiju kupona u memoriji, a svaki zahtev ima svoju:

| Korak | Ana | Marko |
|---|---|---|
| 1 | pročita kupon: neiskorišćen | pročita kupon: neiskorišćen |
| 2 | pročita novčanik prodavca: 0 | pročita novčanik prodavca: 0 |
| 3 | upiše „iskorišćen“ i novčanik **768** | |
| 4 | | upiše „iskorišćen“ i novčanik **768** |

Marko u koraku 4 pregazi Anin upis. Prodavac ima 768 umesto 1536 EC, a kupon je iskorišćen dvaput. Greška nije u domenskom pravilu, nego u tome što niko ne proverava da li se red promenio **između čitanja i upisa**.

### Rešenje: provera verzije

Van baze znanja: ovo se zove **optimistička kontrola konkurentnosti**. PostgreSQL uz svaki red već čuva oznaku verzije (`xmin`), koja se menja pri svakom upisu. EF Core pri čuvanju tada traži: „upiši samo ako je verzija ista kao kad sam čitao“. Marko dobija odbijanje i ništa od njegove kupovine se ne upisuje.

1. Po jedna linija u [WalletConfiguration.cs](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Infrastructure/Persistence/Wallets/WalletConfiguration.cs) i [CouponConfiguration.cs](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Infrastructure/Persistence/Coupons/CouponConfiguration.cs), uz migraciju:
   ```csharp
   builder.Property<uint>("xmin").IsRowVersion();
   ```
2. U [ExceptionHandlingMiddleware.cs](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Host.Api/ExceptionHandlingMiddleware.cs) se `DbUpdateConcurrencyException` pretvara u **409** sa porukom „pokušaj ponovo“, umesto greške 500. To je platformski fajl, pa izmenu treba dogovoriti sa timom.
3. Test sa dva istovremena kupca, da se bag ne vrati.

### Zašto ne zaključavanje

Prvo sam predložio zaključavanje, kao u modulu Games, ali sam promenio mišljenje. Novčanik se menja na **osam mesta** u četiri klase (plaćanje, kartice, uplate, isplate). Zaključavanje bi moralo da se doda svuda, a jedno zaboravljeno mesto vraća bag. Provera verzije se podešava jednom i važi za sva mesta.

**Mana:** ako dva kupca bez kupona u istom trenutku kupuju od istog prodavca, jedan će morati da pokuša ponovo. To je ređe i bezbolnije od izgubljenog novca.

### Za odbranu (tri minuta)

1. **Analiza:** proveravali smo da li testovi štite od regresija ili samo podižu pokrivenost. Od 16 namernih grešaka u plaćanju, 9 je prošlo neprimećeno.
2. **Problem:** dva istovremena kupca iskoriste isti kupon, a prodavac izgubi jednu uplatu. Testovi to ne vide jer uvek šalju jedan po jedan zahtev.
3. **Rešenje:** provera verzije reda pri upisu. Drugi kupac dobija 409 i ništa mu se ne naplaćuje.

Moguće pitanje: *„Zašto dvostruki klik istog kupca nije pravio duplu kupovinu?“* Oba zahteva brišu stavke iste korpe, pa drugi ne nađe šta da obriše i padne. To je slučajna zaštita, a korisnik je dobijao 500. Sa rešenjem dobija 409 ili 400.

Ako hoćeš da sačuvam analizu, pošalji mi i svoje GitHub korisničko ime, jer ulazi u naziv foldera i grane. Komitovao bih samo dokument, skriptu, rezultate i predlog izmene, bez tvojih nesačuvanih izmena.

## Korisnik

a sta se trazi od mene na odbrani da kazem?

## Agent

Na odbrani za tri minuta odgovaraš na tri pitanja: kakvu si analizu sproveo/la, na koji problem si se fokusirao/la i šta je njegovo rešenje. Možeš da kažeš otprilike ovako:

**1. Kakva analiza (oko 45 sekundi)**
> „Analizirali smo koliko su naši testovi dobri u pronalaženju regresija, jer visoka pokrivenost ne znači da će test pasti kad se kod pokvari. Prvo sam sa agentom odredio/la kriterijume, na primer da li test proverava posledicu i granične vrednosti. Agent je zatim pregledao testove za moj kod, a u plaćanje korpe je ubacio 16 namernih grešaka. Testovi su uhvatili 7, a 9 je prošlo neprimećeno.“

**2. Problem (oko minut)**
> „Fokusirao/la sam se na bag koji smo usput našli. Kad dva kupca u isto vreme plate istim kuponom, oba zahteva pročitaju da je kupon neiskorišćen i oba prođu. Uz to oba pročitaju isti saldo prodavca, pa drugi upis pregazi prvi. Prodato je za 1536, a prodavac je dobio 768. To se desilo u 20 od 20 pokušaja. Testovi to nisu videli jer uvek šalju jedan po jedan zahtev.“

**3. Rešenje (oko minut)**
> „Rešenje je da se pri upisu proveri da li se red promenio otkad smo ga pročitali. Ako jeste, upis se odbija, kupac dobija 409 i ništa mu se ne naplaćuje. Podešava se jednom za novčanik i kupon, pa važi za sva mesta koja ih menjaju. Uz to ide i test sa dva istovremena kupca. Rešenje je isprobano u kopiji projekta: kupon je svaki put iskorišćen samo jednom.“

**Asistent može da pita i:**
- **Da li je rešenje u projektu?** Nije, isprobano je samo u kopiji. Traži migraciju i izmenu platformskog fajla, pa to treba dogovoriti sa timom.
- **Zašto ne zaključavanje?** Novčanik se menja na osam mesta, pa bi jedno zaboravljeno mesto vratilo bag.
- **Koja je mana rešenja?** Ako dva kupca u istom trenutku kupuju od istog prodavca, jedan mora da pokuša ponovo.

Nemoj da učiš tekst napamet. Najvažnije je da svojim rečima objasniš kako **oba zahteva pročitaju staro stanje pre nego što ijedan upiše novo**. Probaj to da mi napišeš u dve-tri rečenice, pa ću ti reći da li nešto fali.

Pored odbrane, treba da predaš i **link do commita** sa sačuvanom analizom. To još nije urađeno, a za naziv foldera i grane mi treba tvoje GitHub korisničko ime.

## Dopuna

Ovaj deo je agent dodao posle razgovora.

### Kako je bag povezan sa testovima

Testovi za plaćanje dobro proveravaju posledice u bazi, ali svaki šalje **jedan zahtev u jednom trenutku**. Pravilo „kupon važi za jednu kupovinu“ zato je provereno samo kad kupovine idu jedna za drugom. Linija koja troši kupon jeste pokrivena testovima, a bag ipak postoji. To je odgovor na početno pitanje: pokrivenost pokazuje da je kod izvršen, a ne u kojim okolnostima je ispravan.

Modul Games već ima [test sa istovremenim zahtevima](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Games/Games.Tests/Integration/QuestPlaying/QuestPlayingCommandTests.cs#L64), pa predloženi test ne uvodi nov pristup.

### Gotov test

[Predloženi test](prilozi/predlog-testa.patch) `Coupon_two_buyers_use_at_the_same_time_is_spent_once_and_the_seller_earns_every_sale`:

1. **Početno stanje:** dva kupca imaju istu turu u korpi i dovoljno novca. Dodati su jedna korpa i jedan novčanik.
2. **Akcija:** oba kupca istovremeno plaćaju istim kuponom.
3. **Očekivani ishod:** tačno jedan zahtev uspeva, kupon je na tačno jednoj kupovini, a prodavac je zaradio njenu cenu.

| Kod | Predloženi test | Postojeća 403 testa |
|---|---|---|
| Sadašnji | **pada**, jer uspevaju oba zahteva | prolaze |
| Sa rešenjem | prolazi | prolaze |

Test ne propisuje da li drugi kupac dobija 400 ili 409. Ako zahtevi slučajno stignu jedan za drugim, drugi dobija 400 jer je kupon već iskorišćen, i to je ispravno. U tom slučaju test prolazi i na neispravnom kodu, pa ne garantuje da će bag uhvatiti pri svakom pokretanju. U probi pre rešenja bag se javio u 20 od 20 pokušaja.

### Zašto verziju proveravaju i novčanik i kupon

Isti kupon uvek znači i istog prodavca, pa bi provera novčanika skoro uvek bila dovoljna. Izuzetak je kupon od **100%**: cena je 0, novčanik prodavca se ne menja, pa kupon štiti samo njegova sopstvena verzija. Sa rešenjem je i taj slučaj prošao u 20 od 20 pokušaja.

### Mesta u kodu za greške koje testovi nisu primetili

| Ubačena greška | Mesto | Test koji nedostaje |
|---|---|---|
| Ostatak kartice propada posle prve stavke | [CartCheckout.cs:68](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Domain/Purchases/CartCheckout.cs#L68) | Kartica prelazi sa prve na drugu stavku, uz proveru novčanika kupca |
| Tuđa kartica plaća korpu | [CartCheckout.cs:58](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Domain/Purchases/CartCheckout.cs#L58), [CartPricing.cs:77](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Domain/Purchases/CartPricing.cs#L77) | Plaćanje tuđom karticom se odbija i kartica ostaje neiskorišćena |
| Nepostojeća kartica se ignoriše | [CheckoutDiscounts.cs:44](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Application/Checkout/CheckoutDiscounts.cs#L44) | Nepostojeća kartica vraća 404 i ništa se ne kupuje |
| Kartica se ograničava cenom pre kupona | [CartPricing.cs:79](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Domain/Purchases/CartPricing.cs#L79) | Kupon i kartica veća od preostale cene |
| Kupon se upisuje uz svaku kupovinu | [CartCheckout.cs:84](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Domain/Purchases/CartCheckout.cs#L84) | Kupovina bez popusta nema kupon |
| Kupac sa tačno dovoljno novca je odbijen | [Wallet.cs:81](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Domain/Wallets/Wallet.cs#L81) | Cena jednaka saldu prolazi |
| Istekle kartice se nude za plaćanje | [GiftCardReadRepository.cs:41](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Infrastructure/Persistence/GiftCards/GiftCardReadRepository.cs#L41) | Istekla kartica nije na listi (kartica uvek važi 3 godine, pa početni podaci traže poseban dogovor) |
| Kupon od 1% je odbijen | [Coupon.cs:32](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Domain/Coupons/Coupon.cs#L32) | Popusti od 1% i 100% su dozvoljeni |
| Kupon ističe tren ranije | [Coupon.cs:77](https://github.com/psw-ftn-2026-27/tim1/blob/0042e9b/backend/Modules/Payment/Payment.Domain/Coupons/Coupon.cs#L77) | Nije prioritet |

### Ograničenja analize

- Mesta za 16 grešaka su birana ciljano, pa odnos 7 uhvaćenih i 9 propuštenih ne važi za ceo projekat.
- Nalazi za praćenje, profile i notifikacije su dobijeni čitanjem koda i nisu provereni pokretanjem.
- Dva kupca bez kupona koja istovremeno kupuju od istog prodavca takođe se sudaraju, pa jedan mora da pokuša ponovo.
