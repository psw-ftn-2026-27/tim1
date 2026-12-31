# Performanse servera: broj upita ka bazi

Razgovor sa agentom (Claude Code) o performansama serverske aplikacije. Poruke su doslovne. Izostavljeni su pozivi alata, kratke poruke o toku rada, dugmad sa ponuđenim odgovorima i zahtev za predaju, a linkovi ka kodu vode na [commit 27a3763](https://github.com/psw-ftn-2026-27/tim1/commit/27a3763).

**Ukratko:** stranica sa kupljenim turama šalje jedan upit po objavljenoj turi. Pri 5.000 tura to je 5.002 upita i 12,3 sekunde, a sa jednim pozivom ka Payment modulu 4 ms. Rešenje je isprobano u kopiji repozitorijuma i nije uneto u projekat.

## Prilozi

- [merenje-kupljene-ture.py](prilozi/optimizacija-baze/merenje-kupljene-ture.py) i [merenje-ostali-tokovi.py](prilozi/optimizacija-baze/merenje-ostali-tokovi.py): skripte koje pune bazu i mere broj upita i trajanje. Podaci se brišu i dodaju samo u posebnoj bazi `explorer-perf`.
- [okruzenje.sh](prilozi/optimizacija-baze/okruzenje.sh): podešavanja za tu bazu; lozinku čita iz lokalne konfiguracije.
- [rezultati.txt](prilozi/optimizacija-baze/rezultati.txt): izlaz merenja.
- [probna-izmena.patch](prilozi/optimizacija-baze/probna-izmena.patch): izmena korišćena za poređenje. **Nije spremna za spajanje:** nema uslov da je tura objavljena, pa bi prikazala i arhivirane kupljene ture.

Skripte očekuju tri pokrenute kopije aplikacije nad bazom `explorer-perf`: na portu 5077 sa uključenim SQL logom u datoteci `app.log`, na 5078 bez loga, i na 5079 sa probnom izmenom. Argument skripte je direktorijum u kom je `app.log`. Putanje u skriptama važe za računar na kom je mereno.

## Korisnik

Želim da sprovedemo analizu performanse servrse aplikacije, re analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji. bjasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

## Agent

Van baze znanja: nijedna lekcija ne obrađuje performanse kao celinu. Lekcija o asinhronom programiranju pokriva samo čekanje niti.

Tvoja briga je opravdana. Na zahtev „analiziraj performanse“ verovatno bih izlistao sve što *liči* na problem, bez dokaza da ga iko oseća. Zato analiza prvo treba da odgovori na pitanje: **koji zahtev je spor, pri kojoj količini podataka i zbog čega?**

### Šta zadati pre analize

1. **Tokovi:** 4-6 zahteva koji su česti ili teški, a ne cela aplikacija.
2. **Količina podataka:** nad 20 tura je sve brzo. Treba nam, na primer, 5.000 tura i 50.000 kupovina.
3. **Prag:** na primer, 95% zahteva završi za manje od 300 ms. Bez praga ne znamo kada da stanemo.

### Šta analizirati, po prioritetu

Pregledao sam kod da primeri budu naši. To su kandidati, još ništa nije izmereno.

| Šta gledamo | Pitanje | Kandidat kod nas |
|---|---|---|
| **1. Broj upita po zahtevu** | Raste li sa brojem redova? | [Kupljene ture](https://github.com/psw-ftn-2026-27/tim1/blob/27a3763/backend/Modules/Exploration/Exploration.Application/TourExecuting/TourExecutingQueries.cs#L93) pozivaju Payment jednom za svaku objavljenu turu |
| **2. Cena jednog upita** | Čita li baza celu tabelu? | [Pretraga tura](https://github.com/psw-ftn-2026-27/tim1/blob/27a3763/backend/Modules/Exploration/Exploration.Infrastructure/Persistence/Tours/TourReadRepository.cs#L89) računa sličnost teksta za svaku objavljenu turu, bez indeksa za to |
| **3. Količina podataka** | Učitavamo li više nego što prikazujemo? | Ista pretraga učitava sve kandidate, a globalna prikazuje tri |
| **4. Posao tokom zahteva** | Mora li korisnik da čeka? | [Slanje notifikacija](https://github.com/psw-ftn-2026-27/tim1/blob/27a3763/backend/Modules/Notifications/Notifications.Application/NotificationSending/NotificationSendingService.cs#L39) obrađuje primaoce jednog po jednog |
| **5. Istovremeni korisnici** | Šta puca kad ih je 50 odjednom? | Čekanje na konekcije i zaključane redove, npr. pri kupovini |

Prve tri stavke obično nose najveći deo problema u ovakvoj aplikaciji. Petu ima smisla meriti tek kad su one rešene.

### Šta svesno izostaviti

- **Mikrooptimizacije C# koda:** jedan upit ka bazi obično košta više od njih.
- **Keširanje kao prvi odgovor:** ono sakrije spor upit i uvede problem zastarelih podataka.
- **Petlje nad malim skupovima:** na primer, [premium lokali](https://github.com/psw-ftn-2026-27/tim1/blob/27a3763/backend/Modules/Exploration/Exploration.Application/KeypointVenueLinking/KeypointVenueLinkingQueries.cs#L43) namerno pitaju za svakog vlasnika, jer je lokala malo.

### Kako izgleda dobar nalaz

> Zahtev X, uz N redova, traje T ms i šalje K upita. Uzrok je Y. Posle izmene traje T₂ ms.

Nalaz bez brojeva je samo pretpostavka. Za početak su dovoljni SQL log iz EF Core-a i `EXPLAIN ANALYZE` u PostgreSQL-u, bez novih biblioteka. Alat za simulaciju više korisnika bio bi nova tehnologija, pa o njemu odlučuje tim.

Predlažem da prvo izmerimo četiri toka: kupljene ture, pretragu tura, globalnu pretragu i slanje notifikacija. Koristili bismo gore navedene količine podataka i prag od 300 ms, u posebnoj lokalnoj bazi i bez izmena koda aplikacije.

Da krenem sa merenjem ta četiri toka?

## Korisnik

hajde onda se fokusiramo da optimizaciju baze, to je cini mi se problem 1

## Agent

U pravu si, problem 1 je stvaran, a najgori je na strani kupljenih tura. Našao sam tri mesta gde broj upita raste sa podacima. Popraviti odmah treba samo kupljene ture.

Merio sam na kopiji aplikacije, u posebnoj bazi `explorer-perf`. Kod i tvoje baze nisu menjani.

### Glavni nalaz: kupljene ture

Turista ima 20 kupljenih tura, a u bazi je ukupno 50.000 kupovina:

| Objavljenih tura | Upita sada | Trajanje sada | Uz indeks | Uz jedan poziv ka Payment-u |
|---|---|---|---|---|
| 100 | 102 | 315 ms | 30 ms | 5 ms |
| 1.000 | 1.002 | 2.740 ms | 250 ms | 6 ms |
| 5.000 | 5.002 | **12.276 ms** | 1.288 ms | **4 ms** |

Uzroka su dva, i množe se:

1. **Previše upita:** [kod](https://github.com/psw-ftn-2026-27/tim1/blob/27a3763/backend/Modules/Exploration/Exploration.Application/TourExecuting/TourExecutingQueries.cs#L93) za svaku objavljenu turu posebno pita „da li je kupljena?“.
2. **Skup upit:** `Purchases` nema indeks po kupcu, pa baza često čita veliki deo tabele za jedan odgovor.

**Indeks ubrzava svaki upit, ali ih i dalje ima 5.002.** Zato prvo smanjujemo broj upita, pa tek onda njihovu cenu.

Komentar u kodu kaže da Payment još ne nudi listu kupovina, ali to više nije tačno. [`GetPurchasedEntityIdsAsync`](https://github.com/psw-ftn-2026-27/tim1/blob/27a3763/backend/Modules/Payment/Payment.Contracts/IPaymentApi.cs#L47) već postoji, pa ugovor ne treba menjati.

### Druga dva mesta

| Mesto | Pri 500 | Preporuka |
|---|---|---|
| Objava bloga (500 pratilaca) | 1.505 upita, 398 ms | Sledeći kandidat, prelazi prag od 300 ms |
| Premium lokali (500 lokala) | 502 upita, 114 ms | Ne dirati, lokala je malo |

Brojke važe za jednog korisnika i bazu na istom računaru. Uz udaljenu bazu svaki upit bi dobio i mrežno kašnjenje.

### Predlog popravke

- **Exploration:** petlju zamenjuje jedan poziv, uz zadržan uslov da je tura objavljena. Moja probna verzija nije imala taj uslov, pa bi prikazala i arhivirane ture. Dodao bih i integracioni test, jer ga ovaj tok sada nema.
- **Payment, kao odvojena izmena:** indeks na `Purchases.BuyerId`, uz migraciju. Na ovoj strani posle prve popravke štedi samo par milisekundi, ali koristi i ostalim upitima po kupcu.

Oba modula pripadaju drugim timovima, pa izmene treba dogovoriti s njima. Bazu `explorer-perf` ostavljam za merenje posle popravke.

Da uradim popravku kupljenih tura u Exploration modulu, sa testom, na posebnoj grani?

## Korisnik

okej da li je to ostao problem vezan oko migracija

## Agent

Ne, migracije nisu ostale kao problem. Proverio sam svih sedam modula koji imaju bazu: model i migracije se slažu, a sve migracije su prošle i na potpuno praznoj bazi.

Ono što je ostalo od performansi samo delimično ima veze sa migracijama:

| Šta je ostalo | Treba li migracija? |
|---|---|
| Kupljene ture: petlja sa 5.002 upita | **Ne**, menja se samo C# kod u Exploration modulu |
| Indeks na `Purchases.BuyerId` | **Da**, jedna mala migracija u Payment modulu |
| Objava bloga: 1.505 upita | **Ne** za smanjenje broja upita |

Glavni problem je dakle u kodu, a ne u strukturi baze. Zato popravka kupljenih tura može odmah, bez migracije.

Kad dođe red na indeks, treba proveriti da li je u međuvremenu neko drugi dodao migraciju u Payment. Ako jeste, našu treba ponovo generisati preko `dotnet ef`, a ne spajati ručno.

Uz to, alat `dotnet-ef` je verzija 10.0.11, a EF Core 10.0.16. To sada daje samo upozorenje. Nadogradnja već postoji na tvojoj lokalnoj grani `platform/dotnet-ef-10.0.16`, ali nije spojena u `development`, niti vidim da je poslata na GitHub.

Ako si pitao za neku konkretnu grešku sa migracijama, pošalji mi njen tekst.

Da uradim popravku kupljenih tura, sa testom i bez migracije, na posebnoj grani?

## Korisnik

kako se javio taj problem, da li zbog cotracta

## Agent

Delimično: povod je bio ugovor, ali on više nije uzrok. Problem je ostao jer se dve grane istog dana nisu uskladile.

| Kada | Šta se desilo |
|---|---|
| 18. nov | Ugovor dobija `HasPurchasedAsync`: „da li je korisnik kupio **ovu jednu** turu?“ |
| 9. dec, 17:44 | Payment dodaje `GetPurchasedEntityIdsAsync`: „daj **sve** što je kupio“. U opisu commita piše da služi upravo da Exploration ne bi pitao turu po turu |
| 18:01 | Ta izmena ulazi u `development` |
| 18:31 | Exploration na svojoj grani, koja je još nema, commituje petlju uz komentar „kompromis dok Payment ne ponudi listu“ |
| 18:36 | Exploration spaja `development` u svoju granu. **Nova metoda je sada tu, ali petlja ostaje** |
| 19:19 | Petlja ulazi u `development` |

Petlja je dakle bila svestan i razuman kompromis, a rešenje je stiglo praktično u isto vreme. Git nije prijavio konflikt jer su izmene bile u različitim datotekama. Test za ovaj tok nije postojao, a i da jeste, verovatno bi prošao: rezultat je tačan, samo je spor.

**Nije kriva ideja ugovora.** Exploration ispravno pita Payment umesto da čita njegove tabele. Problem je bio oblik pitanja: ugovor je nudio pitanje za jednu stavku, a ekran prikazuje listu.

Dve pouke:

1. Ako drugi modul prikazuje **listu**, ugovor treba da ima metodu koja vraća listu. Čim se `await` ka drugom modulu nađe u petlji, treba zastati.
2. Komentar „kompromis dok…“ niko ne prati sam od sebe. Uz njega treba da ide kartica.

Indeks koji nedostaje je odvojen propust u Payment modulu: tabela je napravljena bez njega, a sa malo podataka se to ne primeti.

Da sada zamenim petlju postojećom metodom, uz test, na posebnoj grani?
