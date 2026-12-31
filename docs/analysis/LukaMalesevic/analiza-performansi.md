# Analiza performansi: zakazivanje ture, predlog polaska i najave

Konverzacija sa alatom Claude Code, 31.12.2026. Kratke poruke o toku rada i pozivi alata su izostavljeni; ostatak teksta je doslovan.

- **Analizirani kod:** grana `hospitality/potvrda-najava`, commit `9c0ed7f6`. U trenutku izvoza nije spojen u `development`, pa se brojevi linija i deo koda (npr. pregled i potvrda najava) odnose na tu granu.
- **Metod:** čitanje koda. Ništa nije mereno, a isečci koda su skice koje nisu kompajlirane ni primenjene.

---

## Student

> Želim da sprovedemo analizu performansi serverske aplikacije, posebno upita i komandi u Exploration i Hospitality modulu (zakazivanje ture, predlog polaska, najave za lokal). Zanima me da li neki upit učitava previše podataka, pravi N+1 upite ili računa u memoriji ono što bi baza uradila brže, i kako se to ponaša kad zakazivanja ima mnogo.
>
> Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj performanse), tvoja pažnja će povući u pravcu koji nije najbolji.
> Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.

---

## Claude

„Analiziraj performanse“ je preširoko: dobio bi spisak opštih saveta (keširanje, `AsNoTracking`, indeksi svuda). Pročitao sam kod ovih tokova i izdvojio šta vredi pitati. Ništa još nije izmereno, pa su ovo hipoteze.

Van baze znanja: (osim N+1 problema, koji pominje lekcija o taktičkim obrascima)

### Prvo: šta znači „mnogo“
Presudno je **koja količina raste**, jer svaka pogađa drugi deo koda:

| Raste | Pogađa |
|---|---|
| zakazivanja **po danu** na celoj platformi | predlog polaska, zakazivanje, najave |
| zakazivanja **jednog turiste** | „moja zakazivanja“ |
| **ukupna istorija** zakazivanja | upite bez upotrebljivog indeksa |
| lokali po turi | broj poziva ka Payment modulu |

### Šta analizirati

1. **Broj upita po zahtevu: raste li sa podacima?**
   - `GetVenueFactsAsync` zove `IsPremiumAsync` u petlji, za svaki lokal.
   - `GetMyBookingsAsync` za svako zakazivanje koje nudi predlog ponovo učitava raspored, premium status i zakazivanja za dva dana. To je N+1 unutar N+1 i, po meni, najjači kandidat.

2. **Koliko se učita, a koliko iskoristi?**
   - `GetDepartingBetweenAsync` vraća zakazivanja **svih tura**, a treba samo ona sa najavom za naše lokale.
   - `GetVenueNoticesAsync` tako učita dva dana cele platforme, plus cele ture samo zbog imena, da bi prikazao jedan lokal.

3. **Računanje u memoriji: koliko puta se ponavlja?**
   - `FindSuggestion` proba do oko 130 polazaka i za svaki lokal ponovo sabira sva učitana zakazivanja. Najgori slučaj je kada **nema slobodnog termina**.
   - Pravila (status najave, zauzetost) namerno žive u domenu. Zato pitanje nije samo „može li u SQL“, već i „može li baza da suzi ulaz, a domen da odluči“.

4. **Može li baza brzo da nađe redove?**
   - Indeksi postoje na `Departure` i na `(TouristId, TourId)`.
   - `GetByNoticeIdAsync` traži najavu unutar JSON kolone bez indeksa, pa potvrda i odbijanje verovatno čitaju celu tabelu. To usporava sa ukupnom istorijom.

### Kako da zaključci budu pouzdani
- **Meri na dve veličine**, npr. 100 i 10.000 zakazivanja po danu. Bitno je kako vreme raste, ne jedan broj.
- **Za svaki tok zabeleži** broj upita, broj učitanih redova i vreme, a za sumnjive upite i `EXPLAIN ANALYZE` (plan izvršavanja u PostgreSQL-u).
- **Rangiraj** po uticaju, učestalosti i ceni izmene. Npr. grupni `IsPremium` menja `Contracts` Payment modula, pa traži dogovor sa drugim timom.
- **„Ovo je u redu“ je validan nalaz.** Petlja nad 5 elemenata nije problem.

**Van opsega** bih ostavio frontend, keširanje, nove biblioteke i mikrooptimizacije. Istovremeno zakazivanje poslednjeg mesta je pitanje ispravnosti, pa zaslužuje posebnu analizu.

### Predlog zadatka
> Za tokove: predlog polaska, zakazivanje, moja zakazivanja, pregled najava i potvrda/odbijanje najave, utvrdi broj upita, učitane naspram iskorišćenih redova, ponovljeno računanje i korišćenje indeksa. Izmeri na 100 i 10.000 zakazivanja po danu, na odvojenoj test bazi. Rangiraj nalaze sa dokazom i najmanjom ispravkom. Ne menjaj kod aplikacije.

Pre početka mi treba jedna odluka: koji obim je za vas realan? Predlažem 100 i 10.000 zakazivanja po danu, uz 50 po turisti i 100.000 ukupno u istoriji. Da li da krenem sa tim brojevima?

---

## Student

> Ne treba merenje ni test baza, nemamo vremena. Uradi analizu iz koda za te tokove: predlog polaska, zakazivanje, moja zakazivanja, pregled najava i potvrda/odbijanje. Za svaki nalaz napiši gde je u kodu, koliko upita ili redova raste sa brojem zakazivanja i najmanju ispravku. Rangiraj po uticaju. Ne menjaj kod.

---

## Claude

Najveći problem je što se zakazivanja cele platforme učitavaju tamo gde treba samo nekoliko lokala. To pogađa četiri od pet tokova. Sve je iz čitanja koda, ništa nije izmereno i kod nije menjan.

**Oznake:** B = zakazivanja po danu na celoj platformi, H = sva zakazivanja u istoriji, R = zakazivanja turiste koja trenutno nude predlog, V = lokali na turi.

### Upiti po toku

| Tok | Broj upita | Učitana zakazivanja |
|---|---|---|
| Predlog polaska | 5 + V | 2B |
| Zakazivanje | 5 + V, plus upis | B |
| Moja zakazivanja | 3 + R × (2 + V) | sva turistina + R × 2B |
| Pregled najava | 3 | 2B |
| Potvrda/odbijanje | 2, plus upis | 1, ali baza pretražuje H |

### Nalazi po uticaju

#### 1. Učitavaju se zakazivanja svih tura
- **Gde:** `TourBookingRepository.cs:26`. Pozivaju ga `DeparturePlanningQueries.cs:64`, `TourSchedulingService.cs:52`, `TourSchedulingQueries.cs:82` i `ExplorationApi.cs:59`.
- **Rast:** B ili 2B redova po pozivu. Za 10.000 zakazivanja dnevno to je do 20.000 objekata, sa svim najavama. Pregled najava uz to učitava cele ture svih tih zakazivanja samo zbog imena (`ExplorationApi.cs:60`).
- **Ispravka:** dodati parametar `venueIds` i uslov da zakazivanje ima najavu za neki od tih lokala. Domen i dalje računa zauzetost. Upit nad najavama već postoji u liniji 23, ali treba proveriti da EF prevodi i varijantu sa listom.
- **Još jeftinije:** preskočiti upit kad tura nema premium lokal. U predlogu polaska ga preskočiti i kad `People` nije zadat, jer se `HasRoom` tada odbacuje (`DeparturePlanningQueries.cs:67`).

#### 2. N+1 u „mojim zakazivanjima“
- **Gde:** petlja u `TourSchedulingQueries.cs:55`, poziv u liniji 72, upiti u linijama 79, 82 i 96.
- **Rast:** za R = 5 i V = 3 to je **28 upita** i pet učitavanja po 2B redova. Predlog se ponovo računa pri svakom otvaranju liste.
- **Ispravka:** pre petlje jednom učitati:
  - rasporede, preko postojećeg `GetByTourIdsAsync`
  - premium status svakog lokala
  - zakazivanja za ceo raspon potrebnih dana, uz filter iz nalaza 1

  Tako ostaje 5 upita plus po jedan za svaki različit lokal, nezavisno od R.

#### 3. Najava se traži kroz celu istoriju
- **Gde:** `TourBookingRepository.cs:21`, poziv u `ExplorationApi.cs:100`.
- **Rast:** najave su u `jsonb` koloni bez indeksa, pa baza u najgorem slučaju pregleda svih H redova. Vraća samo jedan.
- **Ispravka:** dodati uslov `Departure > now`. Odlučivanje je ionako dozvoljeno samo pre polaska, a zakazuje se najviše 7 dana unapred. Indeks na `Departure` već postoji, pa pretraga pada sa H na oko 8B, bez migracije.
- **Posledica:** za prošlu najavu vlasnik bi dobio „ne postoji“ umesto „ne može se više odlučiti“.

#### 4. Predlog termina stalno ponovo sabira
- **Gde:** `TourBookingPlanner.cs:60` (`FindSuggestion`) i sabiranje u liniji 184.
- **Rast:** oko 129 polazaka × V × 2B. Za V = 3 i B = 10.000 to je oko **7,7 miliona provera** kad nema slobodnog termina.
- **Ispravka:** prvo nalaz 1, jer smanjuje B na zakazivanja relevantnih lokala. Tek ako to nije dovoljno, jednom izračunati zauzetost po lokalu i satu.

#### 5. Provera kupovine nema indeks
- **Gde:** `PurchaseReadRepository.HasPurchasedAsync`, a `PurchaseConfiguration.cs` nema indeks. Koriste je predlog i zakazivanje.
- **Rast:** sa brojem **kupovina**, ne zakazivanja.
- **Ispravka:** indeks na `BuyerId`, uz migraciju. Vlasnik je Payment tim.

#### 6. Premium status u petlji
- **Gde:** `DeparturePlanningQueries.cs:118`, `TourSchedulingService.cs:101`.
- **Rast:** V upita, nezavisno od broja zakazivanja, a `OwnerId` ima indeks.
- **Ispravka:** zasad nijedna. Grupna metoda bi menjala `Payment.Contracts` zbog male dobiti.

### U redu je
- Simulacija polazaka (`FindWindow`, `FindNextFullDay`) ne zavisi od broja zakazivanja.
- Grupisanje najava po satu u Hospitality modulu radi nad jednim lokalom i danom.
- „Moja zakazivanja“ nemaju straničenje, što je prihvatljivo dok ih turista ima malo.

### Redosled ispravki
Krenuo bih sa **1, 3, pa 2**. Prva i treća su male izmene unutar Exploration modula, a prva ublažava i nalaze 2 i 4. Nalaz 5 prijavite Payment timu.

---

## Student

> Uzmimo nalaz 2, N+1 u „mojim zakazivanjima“. Objasni mi jednostavno zašto broj upita raste sa brojem zakazivanja i pokaži kako bi izgledao kod pre i posle ispravke, na kratkom primeru iz TourSchedulingQueries. Ne menjaj kod.

---

## Claude

### Zašto broj raste

Metoda prvo jednim upitom učita listu zakazivanja. Zatim kroz nju prolazi petljom, a **u petlji ponovo ide u bazu** za svako zakazivanje koje nudi predlog, tj. koje je lokal odbio, a turista još nije odbio predlog.

To je kao da za pet namirnica pet puta ideš u prodavnicu, umesto jednom sa spiskom.

Za turu sa 3 lokala, svako takvo zakazivanje dodaje 5 upita: 1 za raspored, 3 za premium status i 1 za zakazivanja tih dana. Uz 3 početna upita:

| Zakazivanja sa predlogom | Upita |
|---|---|
| 1 | 8 |
| 5 | 28 |
| 10 | 53 |

### Pre (skraćeno)

```csharp
foreach (var booking in bookings)
{
    var suggestion = booking.OffersSuggestion(now)
        ? await FindSuggestionAsync(booking, tours[booking.TourId], venues, now)
        : null;
}

// Unutar FindSuggestionAsync, za SVAKO takvo zakazivanje:
var schedule = await _scheduleRepository.GetByTourIdAsync(tour.Id);          // 1 upit
var facts = await GetVenueFactsAsync(tour, venues);                          // upit po lokalu
var bookings = await _bookingRepository.GetDepartingBetweenAsync(from, to);  // 1 upit
```

### Posle (skica)

Van baze znanja: sve što petlji treba učita se pre nje, pa petlja samo čita iz memorije.

```csharp
var offering = bookings
    .Where(booking => tours.ContainsKey(booking.TourId) && booking.OffersSuggestion(now))
    .ToList();

// Ako je offering prazan, ovaj deo se preskače.
var tourIds = offering.Select(booking => booking.TourId).Distinct().ToList();
var schedules = (await _scheduleRepository.GetByTourIdsAsync(tourIds))
    .ToDictionary(schedule => schedule.TourId);                              // 1 upit
var facts = await GetVenueFactsAsync(offeringVenues);                        // upit po različitom lokalu
var nearby = await _bookingRepository.GetDepartingBetweenAsync(from, to);    // 1 upit

foreach (var booking in bookings)
{
    // FindSuggestion više nema await: samo računa nad učitanim podacima.
    var suggestion = booking.OffersSuggestion(now)
        ? FindSuggestion(booking, tours[booking.TourId], schedules, facts, nearby, now)
        : null;
}
```

- `offeringVenues` su lokali sa tura iz `offering`, svaki samo jednom.
- `from` je početak najranijeg dana među tim zakazivanjima, a `to` je kraj dana posle najkasnijeg, jer predlog može pasti i na sutradan.

Za 5 zakazivanja **iste ture** sa 3 lokala sada je 3 + 1 + 3 + 1 = **8 upita umesto 28**, a za 10 takvih zakazivanja i dalje 8. Ako su ture različite, broj raste samo sa brojem različitih lokala.

**Kako da ga prepoznaš:** `await` ka repozitorijumu ili tuđem `Contracts` interfejsu unutar petlje. Po tome ćeš primetiti i da `GetVenueFactsAsync` zadržava malu petlju sa upitom po lokalu. Za potpuno uklanjanje trebala bi grupna metoda u `Payment.Contracts`, što je dogovor sa Payment timom.

---

## Student

> Da li to rešenje ima neku manu ili cenu (npr. više podataka u memoriji ako su ture različite), i kako bih proverio da je stvarno manje upita, recimo testom ili logom EF upita?

---

## Claude

Da, ima cenu, i ona ne dolazi od različitih tura, nego od **udaljenih datuma**.

### Mane

Van baze znanja:

**1. Učitava i dane koji ne trebaju.** Jedan upit pokriva ceo raspon od najranijeg do najkasnijeg datuma. Uz 10.000 zakazivanja dnevno na platformi:

| Predlozi turiste | Pre | Posle |
|---|---|---|
| 5 za isti dan | 5 × 20.000 = 100.000 redova | **20.000** |
| 2: danas i za 7 dana | 2 × 20.000 = **40.000** | 90.000 (9 dana) |

Gornja granica je tih 9 dana, jer se zakazuje najviše 7 dana unapred. Filter po lokalima iz nalaza 1 ublažava ovo, pa bih njega uradio prvo.

**2. Moja skica može da uspori računanje.** `FindSuggestion` za svaki mogući polazak prolazi kroz sva prosleđena zakazivanja. Ako mu daš svih 9 dana umesto 2, radi više posla. Zato mu u petlji treba proslediti samo potrebna dva dana:

```csharp
var bookingsOfDays = nearby
    .Where(other => other.Departure >= dayStart && other.Departure < dayEnd)
    .ToList();
```

**3. Kod je malo duži**, a kad nema nijednog predloga, dodatno učitavanje mora da se preskoči.

Različite ture dodaju samo svoje rasporede i lokale, što je malo podataka.

### Provera logom

Log je najlakši put: nivo je već `Information`, pa EF ispisuje svaki upit u konzolu bez izmene podešavanja.

1. Pripremi turistu sa **bar 2** zakazivanja iste ture koja nude predlog. Sa jednim nema razlike: 8 upita i pre i posle.
2. Pokreni server i pozovi `GET /api/exploration/tour-bookings`.
3. Prebroj redove `Executed DbCommand` samo za taj zahtev.
4. Ponovi posle ispravke, sa istim podacima.

Za turu sa 3 lokala očekuj:

| Zakazivanja sa predlogom | Pre | Posle |
|---|---|---|
| 2 | 13 | 8 |
| 3 | 18 | 8 |

Najvažnije je da broj **prestane da raste**, a ne da bude baš 8.

### Provera testom

- **Da li je rezultat ostao isti:** nisam našao test za ovaj GET među testovima zakazivanja, pa bih ga napisao **pre** ispravke. `TourBookingSeed` već ima `ExplorersRejectedInFourDays`, a treba dodati još jedno odbijeno zakazivanje. Test proverava da oba dobiju očekivani predlog.
- **Da li je upita manje:** to može da broji EF `DbCommandInterceptor`, klasa koju EF pozove pri svakom upitu. Projekat ga trenutno ne koristi, a morao bi da pokrije kontekste sva tri modula (Exploration, Hospitality, Payment). To je nov koncept, pa prvo ide dogovor sa platformskim timom.

Za ovu ispravku predlažem **test rezultata i ručno brojanje u logu**. Test koji broji upite ima smisla tek ako želite trajnu zaštitu od N+1.
