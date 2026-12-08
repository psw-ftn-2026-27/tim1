# Uključivanje sadržaja u globalnu pretragu

## Kada se primenjuje

Kada vaš modul ima sadržaj koji treba da se pojavi u globalnoj pretrazi iz zaglavlja aplikacije: nova vrsta sadržaja (npr. korisnički profili) ili nova vrsta postojećeg sadržaja. Isti postupak važi i kada postojeću pretragu na stranici svog modula želite da učinite otpornom na dijakritike i slovne greške; tada preskačete korake 4–6.

## Kako globalna pretraga radi

Pretragu sastavlja platformski modul `Search`, ali on ne čita vaše tabele. Vaš modul sam pretražuje svoj sadržaj i nudi ga kroz interfejs `ISearchSource` iz `Search.Contracts`. Detalji su u `backend/Modules/Search/README.md`, a pravila poklapanja (dijakritike, slovne greške, rangiranje) u `backend/Shared/Shared.Infrastructure/Search/README.md`. Pročitajte oba pre početka.

## Koraci

1. **Zahtev platformskom timu**, ako vaš modul još ne pretražuje. Platformski tim dodaje referencu na `Search.Contracts` u vaš `Application` projekat i poziv `builder.UseSmartSearch();` u vaš `DbContext`, i generiše migraciju (videti protokol [Zahtevi platformskom timu](zahtevi-platformskom-timu.md)). Moduli Exploration, Games i Social ovo već imaju.
2. **Odlučite šta je javno.** U pretragu ulazi samo sadržaj koji svaki korisnik sme da vidi: objavljen, aktivan. Nacrti, arhivirani i zatvoreni sadržaj ne ulaze. Ne pretražuju se polja koja otkrivaju nešto pre vremena (tajna ključne tačke, poruka posle izazova) ni lični podaci (email).
3. **Metoda pretrage u repozitorijumu za čitanje**, po uzoru na `TourReadRepository.SearchPublishedAsync` (Exploration). Naziv ide u `Title`, opis u `Description`, a polje kog nemate dobija `0`.
4. **Izvor u aplikacionom sloju:** klasa `<Sadržaj>SearchSource : ISearchSource` u folderu `<Sadržaj>Searching`. Klasa određuje ime grupe (malim slovima, množina, npr. `users`), ulogu koja je potrebna da bi se grupa videla (`null` za sve prijavljene) i tip pogotka (npr. `User`).
5. **Registracija** u `Add<Modul>Module`: `services.AddScoped<ISearchSource, <Sadržaj>SearchSource>();`.
6. **Testovi** u `<Modul>.Tests/Integration/<Sadržaj>Searching/`, po uzoru na `TourSearchQueryTests`: pronalaženje bez dijakritika, pronalaženje sa slovnom greškom i to da nejavni sadržaj nije pronađen.
7. **Frontend:** javite platformskom timu ime grupe, tip pogotka, stranicu na koju vodi pogodak i stranicu za „Prikaži sve“ (sa parametrom `?q=`). Grupu u padajuću listu u zaglavlju dodaje platformski tim.

## Šta nikada ne raditi

- Ne menjajte `Search.Contracts` da bi vaš izvor vratio dodatno polje. To je dogovor svih modula, pa takav zahtev ide platformskom timu.
- Ne pišite svoju normalizaciju teksta, pragove ili težine. Ako pravila ne odgovaraju vašem sadržaju, javite se platformskom timu, jer promena važi za sve module.
- Ne referencirajte drugi modul da biste pretražili njegov sadržaj. Svaki modul pretražuje samo svoju šemu.
