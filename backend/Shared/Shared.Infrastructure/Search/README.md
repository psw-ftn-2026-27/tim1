# Pametna pretraga: zajednička pravila poklapanja

Ovaj direktorijum na jednom mestu određuje kako pretraga upoređuje tekst i kako rangira pogotke. Koriste ga repozitorijumi za čitanje u modulima, kako za globalnu pretragu (modul `Search`), tako i za pretrage na stranicama modula. Kod je u vlasništvu platformskog tima. Kako modul uključuje svoj sadržaj u globalnu pretragu opisuje `backend/Modules/Search/README.md`.

## Šta pretraga podnosi

- **Velika i mala slova i dijakritike:** „sabac“ pronalazi „Šabac“, a „KALEMEGDAN“ pronalazi „Kalemegdan“.
- **„dj“ umesto „đ“:** „djerdap“ pronalazi „Đerdap“.
- **Slovne greške:** „kalemgdan“ pronalazi „Kalemegdan“. Poređenje se vrši po trigramima, odnosno po delovima od tri uzastopna slova, pa reč sa jednim pogrešnim slovom i dalje ima većinu delova zajedničkih sa tačnom rečju.
- **Deo naziva:** „lepenski“ pronalazi „Lepenski vir“, jer se upit traži *unutar* teksta, a ne poredi sa celim tekstom.

Ćirilica nije podržana, jer je sadržaj platforme na latinici i engleskom.

## Delovi

| Klasa | Šta radi |
|---|---|
| `SearchText.Normalize` | Svodi tekst na oblik za poređenje: mala slova, bez dijakritika, „dj“ kao „d“. Ista metoda radi u C#-u, a unutar LINQ upita EF je prevodi u SQL `replace(unaccent(lower(tekst)), 'dj', 'd')`. |
| `SearchModelBuilderExtensions.UseSmartSearch` | Jedan red u `OnModelCreating` modula. Uključuje PostgreSQL ekstenzije `unaccent` i `pg_trgm` i registruje prevod metode `Normalize` u SQL. |
| `SearchCandidate` | Red koji repozitorijum projektuje iz svoje tabele: šta je red (ID, tip, naziv, opis) i koliko je svako polje slično upitu. |
| `SearchRanking` | Pragovi i težine, filter `IsCandidate` i metoda `Rank`, koja od kandidata pravi rangirane pogotke i bira reč za „Da li ste mislili…?“. |

## Kako se piše upit u repozitorijumu

Uzor je `TourReadRepository.SearchPublishedAsync` u modulu Exploration:

1. Upit se normalizuje u C#-u: `var query = SearchText.Normalize(text.Trim());`.
2. Iz **javnog** sadržaja (objavljenog, aktivnog) projektuje se `SearchCandidate`. Sličnost polja računa `EF.Functions.TrigramsWordSimilarity(query, SearchText.Normalize(polje))`, što je PostgreSQL funkcija `word_similarity`. Polje kog sadržaj nema dobija `0`.
3. Zatim se primeni `.Where(SearchRanking.IsCandidate)` i učita lista. Filter radi u bazi, pa se u memoriju učitavaju samo redovi koji mogu da budu pogodak.
4. `SearchRanking.Rank(text, candidates)` vraća pogotke od najboljeg ka najslabijem i predloženu reč. Repozitorijum ih mapira u DTO svog aplikacionog sloja.

Rangiranje se radi u C#-u, a ne u SQL-u, da bi pravilo bilo napisano jednom i bilo čitljivo. Cena je to što se u memoriju učitavaju svi pogoci jedne vrste sadržaja, a to je kod ovolike količine podataka zanemarljivo.

## Pravila rangiranja

| Polje | Težina | Primeri |
|---|---|---|
| Naziv | ×3 | naziv ture, kviza, kluba; naslov bloga |
| Sporedni naziv | ×2 | nazivi javnih ključnih tačaka ture |
| Opis | ×1 | opis ture, kluba i bloga; instrukcije kviza; tagovi ture |

- Ocena pogotka je najveća otežana sličnost njegovih polja. Naziv koji počinje upitom dobija dodatak, pa takav pogodak uvek ide prvi.
- Red je pogodak kada je bar jedno polje slično najmanje `MatchThreshold` (0,3).
- „Da li ste mislili…?“ predlaže pojedinačnu reč iz naziva čija je sličnost najmanje `SuggestionThreshold` (0,2). Predlog postoji samo za upit od jedne reči. Sličnost 1 znači da je upit već postojeća reč, pa se tada ništa ne predlaže.

Pragovi i težine su prva procena. Podešavaju se samo ovde, a promena važi za sve module odjednom.

## Ekstenzije baze

`unaccent` i `pg_trgm` nisu deo osnovne instalacije PostgreSQL-a. Nalaze se u paketu `contrib`, koji Windows instalacija i Docker image `postgres` (koristi ga CI) već imaju, dok na Linuxu ponekad mora da se instalira posebno (protokol „Podešavanje radne stanice“). Svaki modul koji pretražuje uključuje ekstenzije u svojoj migraciji naredbom `CREATE EXTENSION IF NOT EXISTS`, pa redosled migracija modula nije bitan. Ekstenzije su zajedničke za celu bazu, pa vraćanje (`Down`) migracije jednog modula uklanja ekstenzije i ostalim modulima. Zato se takva migracija ne vraća dok bar jedan drugi modul pretražuje.
