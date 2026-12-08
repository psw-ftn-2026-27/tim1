# Modul Search: globalna pretraga

Modul `Search` je platformski modul i u vlasništvu je platformskog tima. On sastavlja globalnu pretragu iz zaglavlja aplikacije (`GET api/search?q=`), a rezultate grupiše po vrsti sadržaja. Search **nema sopstvene podatke** i nikad ne pristupa tabelama drugih modula. Svaki modul pretražuje svoj sadržaj u svojoj šemi i nudi ga kroz interfejs `ISearchSource`, deklarisan u `Search.Contracts`.

## Zašto je strelica zavisnosti obrnuta

Kod drugih ugovora modul koji pita zavisi od modula koji odgovara (Exploration poziva `IPaymentApi`). Kod pretrage je obrnuto: Search deklariše interfejs, a moduli ga implementiraju i zavise od `Search.Contracts`. Search zato ne zna koji moduli postoje, nego dobija sve registrovane izvore (`IEnumerable<ISearchSource>`). Novi sadržaj se dodaje u pretragu bez ijedne izmene u Search modulu, i ne nastaje ciklus kakav bi nastao da Search referencira Exploration, Games i Social.

## Oblik modula

Modul ima istih šest projekata kao funkcionalni moduli, jer arhitektonski testovi učitavaju svaki sloj svakog modula:

- `Search.Contracts`: `ISearchSource` i tipovi koje izvori vraćaju (`SearchSourceResult`, `SearchHit`, `SearchSuggestion`).
- `Search.Application`: `GlobalSearchQueries`, koja poziva izvore, preskače one za koje korisnik nema ulogu, odbacuje prazne grupe i bira jedan predlog za „Da li ste mislili…?“.
- `Search.Api`: `GlobalSearchController`, dostupan samo prijavljenim korisnicima.
- `Search.Infrastructure`: samo `AddSearchModule`, bez baze, migracija i inicijalizatora.
- `Search.Domain`: prazan, jer Search nema domenska pravila.
- `Search.Tests`: integracioni testovi nad pravim podacima tri modula, koje unosi preko seed klasa tih modula.

## Grupe

| Grupa | Modul | Sadržaj | Vidi je |
|---|---|---|---|
| `tours` | Exploration | objavljene ture | svi prijavljeni |
| `challenges` | Games | objavljeni kvizovi i lokacijski izazovi (društveni ne: igrač nema stranicu za njih) | samo `explorer` |
| `blogs` | Social | objavljeni blogovi (arhivirani ne) | svi prijavljeni |
| `clubs` | Social | aktivni klubovi (zatvoreni ne) | svi prijavljeni |

Svaka grupa vraća najbolja tri pogotka (`GlobalSearchQueries.HitsPerGroup`) i ukupan broj pogodaka. Upit kraći od dva znaka ne pretražuje ništa. Frontend iz tipa i ID-ja pogotka zna na koju stranicu vodi klik.

## Kako se dodaje nov sadržaj u pretragu

Postupak za timove je u protokolu `docs/protocols/ukljucivanje-u-globalnu-pretragu.md`. Ukratko:

1. Ako modul još ne pretražuje: njegov `Application` projekat referencira `Search.Contracts`, a u `OnModelCreating` se doda `builder.UseSmartSearch();`, pa `dotnet ef` doda migraciju sa ekstenzijama. Obe izmene radi platformski tim.
2. U repozitorijumu za čitanje doda se metoda pretrage po uzoru na `TourReadRepository.SearchPublishedAsync`. Pravila poklapanja su u `Shared/Shared.Infrastructure/Search/README.md`. Pretražuje se samo javni sadržaj.
3. U `Application` se doda klasa `<Sadržaj>SearchSource : ISearchSource` u folderu slučaja korišćenja `<Sadržaj>Searching`. Klasa određuje ime grupe, potrebnu ulogu i mapiranje u ugovorne tipove.
4. U `Add<Modul>Module` se doda `services.AddScoped<ISearchSource, <Sadržaj>SearchSource>();`.
5. Integracioni testovi izvora idu u `<Modul>.Tests/Integration/<Sadržaj>Searching/`, a izvor se dobija iz DI kontejnera, kao u `TourSearchQueryTests`.
6. Na frontendu se nova grupa doda u `core/search` (naziv grupe, stranica za „Prikaži sve“ i stranica pogotka). To radi platformski tim.

Pretražuju se samo javna polja. Email adresa korisnika se nikad ne pretražuje, a buduća grupa „Korisnici“ pretražuje samo korisničko ime.
