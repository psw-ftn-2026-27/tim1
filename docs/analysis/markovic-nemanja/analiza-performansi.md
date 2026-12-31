# Analiza performansi serverske aplikacije

Razgovor sa agentom (Claude Code), 2026-12-31, izvučen iz zapisa sesije. Izostavljeni su pozivi alata i njihov izlaz.

Prateće skripte (rade samo nad privremenim tabelama, pokreću se sa `psql -X -f <fajl>`):

- [merenje-n-plus-1.sql](merenje-n-plus-1.sql): 1.000 upita naspram jednog, sa indeksom i bez njega, i množenje redova
- [merenje-cena-indeksa.sql](merenje-cena-indeksa.sql): koliko indeks usporava upis i ubrzava čitanje

## Napomena o stanju koda

Analiza je rađena nad granom `platform/redizajn` (`fcaaab7`), koja je kasnila za `development`. Nalazi su naknadno provereni na `development` (`1e0ac78`):

- **Nalaz 1 (N+1 za kupljene ture) je tamo već rešen**, nezavisno od ove analize i na isti način koji je u njoj predložen: jedan poziv `GetPurchasedEntityIdsAsync`. Time su i kupljene arhivirane ture na listi.
- **Nalazi 2–8 i dalje važe.** Za fokus analize je najvažniji nalaz 2: tabela `Purchases` još nema indeks `(BuyerId, EntityType, EntityId)`.

## Student

> Cilj zadatka je da isprobaš rad sa agentskom tehnologijom van standardnog zahtevi/dizajn/implementacija ciklusa.
>
> Biraš jednu vrstu analize koju sprovodiš nad svojim repozitorijumom:
>
> Upotrebljivost korisničkog interfejsa
> Performanse serverske ili klijentske aplikacije
> Lakoća održavanja serverske ili klijentske aplikacije
> Efektivnost automatskih testova da pronađu regresije
> Bezbednost kompletne aplikacije
> Za rešavanje zadatka je potrebno izdvojiti okvirno jedan fokusiran sat da se sprovede sledeći algoritam:
>
> Kažeš agentu da želiš da sprovedeš određenu analizu i tražiš od njega da ti pomogne da preciziraš kakav oblik analize da sprovedeš. Za to te može služiti prompt poput:
> Želim da sprovedemo analizu kvaliteta automatskih testova u ovom rešenju, gde me zanima da li smo nabili code coverage ili stvarno imamo dobre testove koji štite od regresije.
>
> Pre analize mi treba tvoja pomoć da razumem šta se konkretno treba uzeti u obzir da se ova analiza dobro sprovede. Brine me da ako ostanemo na visokom nivou (npr. analiziraj kvalitet), tvoja pažnja će povući u pravcu koji nije najbolji.
> Objasni šta sve konkretno ima smisla analizirati da se ostvari viši cilj. Daj mi dovoljno informacije da razumem bez da me preopteretiš sa tekstom.
> Po potrebi tražiš dodatna objašnjenja i primere (npr. kroz /btw) da razumeš sve što treba. Zatim tražiš da se analiza pokrene za date kriterijume, gde pored identifikovanih problema tražiš i predlog rešenja.
> Kada dobiješ rezultate analize, uhvati se problema koji te najviše interesuje i traži da ti agent detaljnije objasni šta je problem i kako bi rešenje izgledalo. Ovo možeš realizovati kroz više razmena i slobodno usmeri konverzaciju sa svojim idejama vezanim za problem i moguće rešenje.
> Na odbrani ćeš asistentu u tri minuta objasniti:
>
> Kakvu si analizu sproveo.
> Šta je bio problem na koji si se fokusirao u koraku 3.
> Šta je rešenje tog problema.

## Agent

Prvo ću kratko pogledati repo, da predlog vrste analize bude zasnovan na stvarnom kodu.

**Predlažem performanse serverske aplikacije.** To je tvoj sloj (Infrastructure: upiti, indeksi, repozitorijumi), problemi se mogu izmeriti, a u kodu već vidim konkretne kandidate. Druga dobra opcija su testovi, ali na odbrani je lakše pokazati „bilo je 200 upita, sada je 1“.

Ovo je korak 1, precizno definisanje analize. Samu analizu još nisam pokrenuo.

### Šta konkretno gledati

Viši cilj je da **aplikacija ostane brza kad podaci porastu**. Sa 10 tura sve je brzo, pa se za svaki upit pitamo šta biva sa 10.000.

Van baze znanja: (nisam proveravao da li lekcije ovo pokrivaju)

| # | Kriterijum | Pitanje | Primer |
|---|---|---|---|
| 1 | **Broj upita po zahtevu (N+1)** | Raste li broj upita sa brojem redova? | `await` ka bazi u `foreach` petlji |
| 2 | **Količina učitanih podataka** | Učitavamo li više nego što vraćamo? | Straničenje u memoriji umesto u bazi |
| 3 | **Indeksi (*indeksi*)** | Ima li kolona iz `WHERE` ili `ORDER BY` indeks? | Filter po `AuthorId` bez indeksa čita celu tabelu |
| 4 | **Čitanje bez izmene** | Učitavamo li ceo agregat (*agregat*) samo za prikaz? | Projekcija u DTO je jeftinija |
| 5 | **Pozivi između modula** | Tera li nas `Contracts` na mnogo malih poziva? | Pitanje „da li je kupljeno?“ za svaku turu posebno |

Peti je najzanimljiviji za ovaj projekat, jer granica modula zabranjuje `JOIN` preko tuđih tabela. Performanse tu zavise od dizajna ugovora.

**Izostavio bih** keširanje, mikrooptimizacije C# koda i test opterećenja: ili uvode nove koncepte ili ne staju u sat vremena.

### Pravila da analiza ne odluta

- Prednost imaju česte putanje: lista tura, pretraga, kupljene ture, korpa.
- Svaki nalaz ima fajl i liniju, kriterijum, ponašanje pri rastu podataka, predlog rešenja i sloj koji se menja.
- Najviše 8 nalaza, poređanih po uticaju.
- Svesni kompromisi (*trade-off*) se označavaju kao kompromisi, a ne kao greške.

### Kandidat za korak 3

`Exploration.Application/TourExecuting/TourExecutingQueries.cs`, metoda `GetMyPurchasedToursAsync`: za **svaku objavljenu turu** posebno pita Payment da li ju je korisnik kupio. Komentar u kodu to već navodi kao kompromis. Rešenje bi bilo da Payment u ugovoru ponudi listu kupljenih ID-jeva jednim pozivom, a to je promena `Contracts` površine, pa se dogovara sa Payment timom.

Ako ti neki kriterijum nije jasan, pitaj pre pokretanja, jer to i jeste poenta ovog koraka.

Da pokrenem analizu performansi po ovih 5 kriterijuma, bez izmena koda, ili želiš drugu vrstu analize?

## Student

> pokreni analizu performansi po ovih 5 kriterijuma

## Agent

Čitam prvo sve upite i pozive između modula, pa ću glavne nalaze potvrditi u kodu. Kod ne menjam.

Analiza je gotova i kod nisam menjao. Najveći problem je stranica **„Kupljene ture“**: šalje po jedan upit za svaku objavljenu turu, i to nad tabelom bez indeksa.

**Ispravka:** ranije sam rekao da rešenje traži promenu `Contracts` i dogovor sa Payment timom. To nije tačno. `IPaymentApi.GetPurchasedEntityIdsAsync` već postoji (linija 47), ali je niko ne poziva, a komentar u Exploration kodu je zastareo.

### Nalazi, po uticaju

Procena uticaja je moja, na osnovu čitanja koda. Izmerio sam samo nalaze 1 i 2.

| # | Problem | Krit. | Kad podaci porastu | Rešenje | Sloj |
|---|---|---|---|---|---|
| 1 | **N+1 za kupljene ture**, `TourExecutingQueries.cs:73` | 1, 5 | 1.000 tura = oko 1.000 upita | Jedan poziv `GetPurchasedEntityIdsAsync` | Exploration.Application |
| 2 | **`Purchases` ima samo primarni ključ**, `PurchaseConfiguration.cs:14` | 3 | Svaka provera kupovine čita celu tabelu | Indeks `(BuyerId, EntityType, EntityId)` i migracija | **Payment.Infrastructure** |
| 3 | **Množenje redova** pri učitavanju bloga i kluba, `BlogConfiguration.cs:27,34`, `ClubConfiguration.cs:35-37` | 2 | Za jedan glas: 100 komentara × 300 glasova = 30.000 redova | `AsSplitQuery()`, kao u `QuestAttemptRepository.cs:24` | **Social.Infrastructure** |
| 4 | **Ceo katalog zbog jedne cene**, `TourBrowsingQueries.cs:107` | 2, 5 | Otvaranje jedne ture učitava sve ponude i imena vlasnika | Metoda za cenu jednog proizvoda | Payment.Contracts, **traži dogovor** |
| 5 | **Obaveštenja jedno po jedno**, `NotificationSendingService.cs:46` | 1 | Blog sa 1.000 pratilaca = oko 3.000 upita dok autor čeka | Učitati podešavanja i brojače grupno | Notifications |
| 6 | **Lista tura se straniči u memoriji**, `TourBrowsingQueries.cs:123` | 2 | Za 10 prikazanih tura učitava sve koje prođu filter | Straničiti u bazi kad nema filtera lokacije i termina ni sortiranja po ceni | Exploration, **kompromis** |
| 7 | **Još indeksa nedostaje**: `FollowRequests` (pošiljalac, primalac), `TourReviews.TourId`, `TourExecutions.TourId`, `Tours.AuthorId` | 3 | Čita se cela tabela | Dodati indekse i migracije | **Infrastructure** |
| 8 | **Svi komentari zbog broja**, `BlogReadRepository.cs:134` | 2 | „Moji blogovi“ učitava tekst komentara, a prikazuje samo `comments.length` | `CommentCount` u DTO | Social, i frontend |

Kriterijum 4 nije dao zaseban ozbiljan nalaz: čitanja uglavnom već koriste projekciju u DTO.

### Merenje za nalaze 1 i 2

Koristio sam privremene tabele sa 100.000 kupovina i 1.000 tura:

| | Bez indeksa | Sa indeksom |
|---|---|---|
| **1.000 upita (kao sada)** | **10.252 ms** | 3,4 ms |
| **1 upit** | 5,4 ms | **0,07 ms** |

Ovo je samo vreme u bazi, jer su se upiti izvršavali unutar nje. U aplikaciji svaki od 1.000 upita dodaje i EF i komunikaciju sa bazom, pa indeks sam nije dovoljan. Tvoja lokalna baza ima 15 tura, zato se problem sada ne primećuje.

### Preporuka za korak 3

Uzmi **1 i 2 zajedno**: imaš brojke, granicu modula i indeks iz svog sloja. Izmenu za nalaz 1 radi vlasnik Exploration.Application, a nalaz 2 je tvoj.

Pre rešavanja razmisli o ovome: sadašnji kod proverava samo **objavljene** ture, pa kupljena tura nestaje kupcu sa liste kad je autor arhivira. Nova metoda vraća **sve** kupljene. Da li bi arhivirane trebalo prikazati, i zašto?

## Student

> Samo da napomenem: Ovo je šta se očekuje u rešenju:
>
>
>
>
> Šta tražimo u tvom rešenju?
> A. Analiza sprovedena kroz bar tri poteza
> / 2 boda
> Na kraju razmene instruiraj agenta da sačuva rezultate analize koristeći sledeći prompt:
>
> Sačuvaj kao markdown dokument ovu konverzaciju u direktorijum `docs/analysis/MOJ-GITHUB-UNAME`. Ako je usput generisan interesantan propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.
>
> Na kraju formiraj commit na grani analysis/MOJ-GITHUB-UNAME i uradi push. Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu. Primer: https://github.com/Clean-CaDET/tutor/commit/9d3f671042e91bda63e20dfdbe9c31204f9d6b12
> U nastavku navedi link do commita na GitHubu koji uključuje naziv repozitorijuma i heš kod commita. Primer: https://github.com/Clean-CaDET/tutor/commit/9d3f671042e91bda63e20dfdbe9c31204f9d6b12

## Agent

Važi. Još ne čuvam i ne komitujem, jer prompt za čuvanje ide **na kraju razmene**, a nama ostaje korak 3.

**Gde smo sa „bar tri poteza“:**
1. ✅ Preciziranje kriterijuma
2. ✅ Analiza sa nalazima i predlozima rešenja
3. ⏳ Detaljna razrada jednog problema, gde treba da se vide i tvoje ideje

**Kad pošalješ prompt za čuvanje, uradiću sledeće:**
- U `docs/analysis/<tvoj-github-uname>/` ide razgovor kao markdown, uključujući i moju ispravku o `GetPurchasedEntityIdsAsync`. SQL skripta za merenje ide u poseban fajl.
- Granu `analysis/<tvoj-github-uname>` pravim od `development`, u odvojenom radnom direktorijumu. Tako tvoje nekomitovane izmene na `platform/redizajn` ostaju netaknute i ne ulaze u commit.
- Posle push-a ispisujem punu adresu commita.

**Nastavljamo sa korakom 3.** Predlažem nalaze 1 i 2 zajedno: „Kupljene ture“ i indeks nad `Purchases`. Odgovori svojim rečima, makar i nesigurno:

1. Kupac je platio turu, a autor je zatim arhivirao. Da li kupac treba i dalje da je vidi u „Kupljenim turama“? Zašto?
2. Sa indeksom je 1.000 upita trajalo samo 3,4 ms. Zašto onda ipak nije dovoljno dodati samo indeks?

Posle toga prolazimo kroz rešenje i kako da ga objasniš za tri minuta. Ako te više zanima neki drugi nalaz, samo reci broj.

## Student

> 1. Treba da je vidi, jer je on kupio proizvod koji je sada njegov.
> 2. Indeks je mač sa dve oštrice, čitanje je ekstremno brzo, pisanje je sporo. Prilikom dodavanja indeksa, treba uraditi i dodatna ispitivanja da li je indeks uopšte potreban

## Agent

Oba odgovora vode dalje, a tvoj predlog da se proveri da li je indeks uopšte potreban vredi odmah izmeriti. Usput proveravam šta domen kaže o arhiviranim turama.

**1. Slažem se, a slaže se i domen.** U `Tour.cs:272` piše da arhiviranu turu vide autor i njeni kupci. Kupac dakle može da otvori arhiviranu turu preko linka, ali je nema u „Kupljenim turama“. Nalaz 1 je zato i **greška u ponašanju**, ne samo spor kod.

**2. Tačno je da indeks (*indeks*) ima cenu pri upisu, ali „sporo“ je prejako.** Izmerio sam po tvom predlogu, na 100.000 kupovina:

| | Bez indeksa | Sa indeksom |
|---|---|---|
| Upis jedne kupovine | 0,013 ms | 0,022 ms |
| Lista kupljenih, jedan upit | 5,4–17,8 ms* | 0,03–0,07 ms* |
| Prostor | tabela 18 MB | + 7 MB |

\* Raspon iz dva merenja; u drugom je tabela imala i obrisane redove.

Upis je oko 60% skuplji, ali to je 0,009 ms. Jedno čitanje uštedi bar 5 ms, koliko košta oko 600 dodatnih upisa. Uz to se kupuje retko, a kupovina se proverava stalno: pregled ture, slika tačke, pokretanje, recenzija. **Indeks je ovde opravdan.**

**Šta nedostaje u odgovoru:** indeks ubrzava svaki upit, ali ne smanjuje njihov broj. Mojih 3,4 ms je izmereno unutar baze. Preko veze i najprostiji upit traje oko 0,07 ms lokalno, pa je 1.000 upita bar 74 ms. Ako je baza na drugom serveru sa 1 ms kašnjenja, to je cela sekunda. Uz to, broj upita raste sa **svim turama na platformi**, a ne sa turama tog kupca.

### Rešenje

**Izmena 1, Exploration.Application** (radi vlasnik tog sloja):

```csharp
public async Task<List<PurchasedTourDto>> GetMyPurchasedToursAsync(Guid touristId)
{
    var purchasedIds = await _paymentApi.GetPurchasedEntityIdsAsync(touristId, ProductType.Tour);
    return await _executionReadRepository.GetPurchasedToursAsync(touristId, purchasedIds);
}
```

Nestaju petlja i filter na objavljene ture, pa se arhivirane pojavljuju same. `GetPublishedIdsAsync` tada više niko ne koristi i može da se obriše. Nisam našao test za ovu listu, pa treba dodati jedan: *kupljena arhivirana tura je na listi*.

**Izmena 2, Payment.Infrastructure** (tvoja): indeks `(BuyerId, EntityType, EntityId)` i migracija. `BuyerId` ide prvi jer oba upita filtriraju po kupcu, pa isti indeks služi i za listu i za `HasPurchasedAsync`. Za `HasAnyPurchaseAsync`, koji ne zna kupca, **ne pomaže**.

**Rezultat:** umesto 1 + N upita ostaju 2, bez obzira na broj tura.

### Odbrana u tri minuta

1. **Analiza:** performanse servera po 5 kriterijuma, sa pitanjem šta biva kad podaci porastu.
2. **Problem:** N+1 preko granice modula. Exploration ne sme da čita tabele Payment modula, pa je za svaku turu posebno pitao njegov ugovor (*Contracts*). Uz to, `Purchases` nema indeks, a arhivirane ture nestaju kupcu.
3. **Rešenje:** jedan grupni poziv kroz postojeći ugovor, plus indeks opravdan merenjem. Pouka je da ugovor između modula treba da ponudi **grupni upit**, jer `JOIN` preko granice nije dozvoljen.

**Provera pred odbranu:** zašto Exploration ne može jednostavno da uradi `JOIN` sa `Purchases`, kad su obe tabele u istoj bazi? Odgovori svojim rečima, pa pošalji prompt za čuvanje. Implementaciju zadatak ne traži, pa kod ne diram.

## Student

> Zato što bi to narušilo granicu modula, Exploration sme samo preko Contracts

## Agent

**Tačno.** Za odbranu dodaj i **zašto** granica postoji, jer je to verovatno sledeće pitanje:

- **Šta bi `JOIN` pokvario:** Exploration bi zavisio od toga kako Payment čuva podatke. Kad Payment tim preimenuje kolonu ili podeli tabelu, pukao bi tuđi modul. Ovako mogu da menjaju tabele slobodno, dok god ugovor (*Contracts*) važi.
- **Kako se granica čuva:** svaki modul ima svoju šemu i svoj `DbContext`, a Exploration sme da referencira samo `Payment.Contracts`. To proveravaju arhitekturni testovi u `Host.Tests`, i u CI-ju.
- **Koja je cena:** umesto jednog `JOIN`-a imamo 2 upita. To je svestan kompromis (*trade-off*): malo sporije, ali su moduli nezavisni. Problem nije bila granica, nego to što smo preko nje išli N puta umesto jednom.

Rečenica koju vredi zapamtiti: *„Granica modula košta jedan dodatni upit, a N+1 je nastao zato što smo ugovor koristili pogrešno.“*

Time su sva tri koraka gotova. Za kraj pošalji prompt iz zadatka, sa svojim GitHub korisničkim imenom umesto `MOJ-GITHUB-UNAME`:

> Sačuvaj kao markdown dokument ovu konverzaciju u direktorijum `docs/analysis/MOJ-GITHUB-UNAME`. Ako je usput generisan interesantan propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.
>
> Na kraju formiraj commit na grani analysis/MOJ-GITHUB-UNAME i uradi push. Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu.

## Student

> markovic-nemanja je userame
