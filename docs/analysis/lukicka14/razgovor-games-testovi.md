# Analiza efektivnosti automatskih testova u Games modulu

Razgovor o kriterijumima, nalazima i eksperimentu sa izostavljenim upisom XP-a. Pregledani kod je u [commitu 8ef0322](https://github.com/psw-ftn-2026-27/tim1/commit/8ef032286682f6820883619d9aaeb22f2a91ce0e). [Prototip integracionog testa](zavrsetak-lokacijskog-izazova.md) sačuvan je zasebno.

## Korisnik

Želim da sprovedemo analizu efektivnosti automatskih testova u Games modulu, odnosno da proverimo da li testovi stvarno štite od regresija ili samo povećavaju code coverage.

Pomozi mi da definišem konkretne kriterijume prema kojima ćemo analizirati postojeće testove. Objasni šta treba da posmatramo, kako da prepoznamo loše testove i kako da proverimo da li pokrivaju bitna poslovna pravila i granične slučajeve.

Koristi odgovarajuće skillove i uzmi u obzir arhitekturu našeg projekta. Budi konkretan i sažet. Za sada nemoj menjati kod niti pokretati samu analizu.

## Asistent · tok rada

Proveriću koje smernice i lekcije repozitorijum ima za testiranje, pa ću ih pretočiti u kriterijume za Games modul.

## Asistent

Krenite od **očekivanog ponašanja u Games modulu**. Za svako važno pravilo pitajte: **Koju konkretnu grešku bi postojeći test otkrio i koja bi provera pala?** Code coverage pokazuje koji je kod izvršen. Odgovor na ovo pitanje pokazuje koliko vas test štiti od regresije.

| Kriterijum | Šta posmatrati | Znak slabog testa |
|---|---|---|
| **Poslovni ishod** | Provera potvrđuje očekivani rezultat, promenu stanja ili razlog odbijanja koji je važan za scenario. | Test prođe čim se metoda izvrši bez izuzetka ili čim API vrati `2xx`, iako je rezultat pogrešan. |
| **Pravi nivo testa** | Pravila agregata i računanje rezultata, ako ih modul ima, proveravajte jediničnim testovima. HTTP ugovor, dozvole i upis proveravajte integraciono kroz API i testni PostgreSQL. Kod odbijene komande proverite i da li je relevantno stanje ostalo isto. Ako drugi modul zavisi od ishoda igre, posmatrajte ponašanje kroz Games `Contracts`. | Test sa lažnim repozitorijumom poziva `SaveChangesAsync` i time se smatra dokazanim da je izmena sačuvana. |
| **Otpornost na refaktorisanje** | Test proverava ponašanje preko javnog ulaza i može da preživi promenu interne strukture. | Pada zbog redosleda internih poziva ili preformulisane poruke čiji tekst nije deo ugovora. |
| **Pouzdanost i održavanje** | Iz pripreme se vidi šta određuje ishod. Test prolazi samostalno i brzina mu odgovara nivou provere. | Zavisi od redosleda izvršavanja, podataka koje je izmenio drugi test ili pripreme koja skriva bitne ulaze. |

Kriterijumi se oslanjaju na lekcije o [kvalitetu testa](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/docs/knowledge-base/testovi/2-aspekti-kvaliteta-testa.md) i [integracionim scenarijima](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/docs/knowledge-base/testovi/4-integracioni-testovi.md).

Van baze znanja: Za budući pregled koristite jedan red po scenariju — **pravilo → ulaz ili početno stanje → očekivani ishod → postojeći test → provera koja bi pala**. Pravila uzmite iz zahteva. Za svako važno pravilo tražite dozvoljeni i odbijeni slučaj. Gde postoji prag, proverite vrednosti neposredno ispod, tačno na i neposredno iznad njega. Gde postoji promena stanja, proverite i ponovljenu radnju ako je njeno ponašanje propisano.

Na primer, **ako** je lokacija prihvatljiva na udaljenosti *do uključivo 50 m*, testovi na 49 m i 51 m mogu oba proći i kada kod greškom koristi `< 50` umesto `≤ 50`. Provera ishoda na **tačno 50 m** hvata tu regresiju. Ako za važan scenario ne možete da navedete koja bi provera pala, zabeležite ga kao prazninu u zaštiti.

Kod i postojeće testove nisam pregledao niti pokretao.

## Korisnik

Sada sprovedi analizu automatskih testova u Games modulu prema kriterijumima koje smo definisali. Obuhvati domenske i integracione testove, sa fokusom na poslovna pravila, granične slučajeve, promene stanja, dozvole i ponovljene zahteve.



Pronađi konkretne primere slabih ili nedostajućih testova i za svaki navedi:

- lokaciju u kodu;
- koje poslovno pravilo nije dovoljno zaštićeno;
- primer regresije koja bi prošla postojeće testove;
- predlog poboljšanja.

Izdvoji pet najznačajnijih problema prema njihovom uticaju na funkcionalnost. Nemoj se oslanjati samo na code coverage, već na stvarne provere očekivanog ponašanja.



Koristi odgovarajuće skillove i bazu znanja projekta. Nemoj još menjati kod.

## Asistent · tok rada

Pregledaću domenske i integracione testove Games modula, uporediti njihove provere sa pravilima u kodu i rangirati pet praznina po uticaju na funkcionalnost.

## Asistent · tok rada

Integracioni testovi za skrivene lokacije proveravaju odbijene zahteve, dok uspešan završetak i dodelu XP-a proveravaju domenski testovi. Sada proveravam slične praznine kod vlasništva nad pokušajem i ponovljenih zahteva. Lokalni PostgreSQL trenutno nije dostupan.

## Asistent

**Najveća praznina je uspešno rešavanje izazova sa skrivenim lokacijama.** Domenski testovi proveravaju otkrivanje tačaka i obračun XP-a, ali nijedan integracioni test ne potvrđuje da uspešan zahtev sačuva završetak i nagradu. Nasuprot tome, Quest već ima test koji proverava paralelne potvrde poslednjeg koraka i tačno jednu dodelu XP-a. [QuestPlayingCommandTests.cs](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Tests/Integration/QuestPlaying/QuestPlayingCommandTests.cs#L154)

Rangirao sam pet nalaza prema posledicama po igrača. Regresije ispod su hipotetičke, procenjene čitanjem koda i postojećih provera.

| Prioritet i lokacija | Pravilo i regresija koja bi prošla | Predlog poboljšanja |
|---|---|---|
| **1. Završetak lokacijskog izazova** · [servis](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Application/LocationChallengeSolving/LocationChallengeSolvingService.cs#L73) · [testovi komandi](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Tests/Integration/LocationChallengeSolving/LocationChallengeSolvingCommandTests.cs#L58) | Poslednja pronađena tačka završava pokušaj i upisuje XP. Ako servis izostavi upis rezultata, domen i dalje vrati ispravan rezultat, a test čitanja prođe jer učitava već završen pokušaj iz početnih podataka. | Pođi od pokušaja kome nedostaje jedna tačka. Posle uspešnog HTTP zahteva proveri da su tačka i `SolvedAt` sačuvani i da postoji tačno jedan rezultat sa očekivanim XP-om za tog igrača i izazov. |
| **2. Vlasništvo nad pokušajem kviza** · [repozitorijum](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Infrastructure/Persistence/QuizAttempts/QuizAttemptRepository.cs#L16) · [test odgovaranja](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Tests/Integration/QuizPlaying/QuizPlayingCommandTests.cs#L42) | Igrač može da odgovara samo u svom pokušaju. Ako upit filtrira samo po kvizu, drugi prijavljeni igrač mogao bi da odgovori u tuđem pokušaju. Postojeći uspešan test šalje odgovor kao vlasnik, a provere uloge ne razlikuju dva igrača iste uloge. | Pošalji validan odgovor kao drugi `explorer`. Očekuj `404` i proveri da su odgovori, stanje pokušaja i broj rezultata ostali isti. |
| **3. Ponovna aktivacija završenog kviza** · [servis](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Application/QuizPlaying/QuizPlayingService.cs#L40) · [domenski test](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Tests/Unit/QuizAttempts/QuizActivationTests.cs#L43) | Završen kviz mora da odbije aktivaciju. Ako servis prosledi `null` umesto sačuvanog rezultata, domen može da vrati uspešan nastavak postojećeg pokušaja. Domenski test i dalje prolazi jer sam prosleđuje rezultat. | Aktiviraj već završen kviz iz početnih podataka. Očekuj `400` i proveri da postojeći pokušaj i rezultat ostaju isti i da nema novih zapisa. |
| **4. Vremenski prozor društvenog izazova** · [domensko pravilo](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Domain/SocialChallenges/SocialChallenge.cs#L105) · [test dostupnosti](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Tests/Integration/SocialChallengeParticipation/SocialChallengeParticipationCommandTests.cs#L105) | Objavljen izazov je dostupan od trenutka otvaranja do trenutka zatvaranja, bez uključivanja kraja. Promena `>=` u `>` odbila bi igrača tačno na početku. Postojeći test nedostupnosti koristi nacrt, a ne objavljen izazov na granici prozora. | Dodaj parametrizovan domenski test sa fiksnim vremenom neposredno pre i tačno na početku, neposredno pre i tačno na kraju. |
| **5. Tačno 5 m od skrivene tačke** · [domensko pravilo](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Domain/LocationChallengeAttempts/LocationDiscovery.cs#L33) · [domenski testovi](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Tests/Unit/LocationChallengeAttempts/LocationDiscoveryTests.cs#L17) | Tačka se otkriva i na tačno 5 m. Promena `<=` u `<` prošla bi postojeće provere, koje koriste udaljenosti unutar i izvan radijusa. | Dodaj slučaj sa koordinatama koje daju tačno 5 m. Proveri da je odgovarajuća tačka zaista dodata među otkrivene. |

Analiza prati projektnu podelu na domenske provere pravila i integracione provere HTTP odgovora i sačuvanog stanja. [Kvalitet testa](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/docs/knowledge-base/testovi/2-aspekti-kvaliteta-testa.md) · [Integracioni testovi](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/docs/knowledge-base/testovi/4-integracioni-testovi.md)

Iz postojećeg builda prošlo je **320 domenskih testova**. Novo prevođenje se nije završilo uspešno, a integracione testove nisam pokrenuo jer lokalni PostgreSQL nije bio dostupan. Kod nisam menjao.

## Korisnik

Želim da se detaljnije fokusiramo na prvi problem, završetak izazova sa skrivenim lokacijama.

Objasni mi kroz konkretan kod kako trenutno funkcioniše završetak izazova i dodela XP-a, šta postojeći testovi proveravaju i zašto ne bi otkrili izostavljanje upisa rezultata u bazu.

Predloži integracioni test koji bi pokrio ovaj problem, sa jasnim početnim stanjem, akcijom i očekivanim ishodom.

Praktično proveri da li bi postojeći testovi propustili takvu regresiju i da li bi je predloženi test otkrio. Koristi izolovano okruženje za privremene izmene i nakon eksperimenta vrati kod u prvobitno stanje.

Nemoj trajno menjati implementaciju niti praviti commit.

## Asistent · tok rada

Pratiću tok od HTTP zahteva do upisa XP-a, pa ću u izolovanoj kopiji proveriti postojeće testove i predloženi test sa uklonjenim upisom rezultata.

## Asistent · tok rada

Privremeni PostgreSQL je pokrenut u zasebnom direktorijumu. Test koristi postojeći pokušaj kome nedostaje samo pozorište i posebno proverava sačuvani završetak pokušaja i zapis o XP-u.

## Asistent · tok rada

Testovi sada rade nad privremenim PostgreSQL-om. Prvo pokrećem ceo Games skup sa neizmenjenim servisom, a zatim ću ponoviti isti skup sa izostavljenim upisom XP-a i uporediti ishode po testu.

## Asistent · tok rada

Sa neizmenjenim servisom prošlo je svih 645 testova, uključujući predloženi. Izolovana kopija se zatim uspešno prevela sa uklonjenim upisom rezultata i sada se isti skup izvršava nad tom verzijom.

## Asistent

**Svih 644 postojećih Games testova prošlo je i bez upisa XP-a.** Predloženi integracioni test prošao je sa originalnim kodom i bio je jedini koji je pao kada sam izostavio upis.

### Kako se izazov završava

`POST /api/games/location-challenges/{id}/attempt/check` učitava pokušaj prijavljenog igrača i njegovu sačuvanu poziciju. `LocationDiscovery.Check` pronalazi još neotkrivene tačke na najviše 5 m. Kada `Discover` evidentira poslednju tačku, postavlja `SolvedAt`, a `Check` vraća `ChallengeCompletion` sa XP vrednošću izazova. [Kontroler](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Api/LocationChallengeSolvingController.cs#L38) · [LocationDiscovery.cs](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Domain/LocationChallengeAttempts/LocationDiscovery.cs#L20) · [LocationChallengeAttempt.cs](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Domain/LocationChallengeAttempts/LocationChallengeAttempt.cs#L43)

Servis zatim dodaje rezultat u EF kontekst i čuva ga zajedno sa promenom pokušaja. [LocationChallengeSolvingService.cs](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Application/LocationChallengeSolving/LocationChallengeSolvingService.cs#L92)

```csharp
var completion = _discovery.Check(challenge, attempt, new Location(position.Latitude, position.Longitude));
if (completion is not null)
{
    _completionRepository.Add(completion);
}

await _unitOfWork.SaveChangesAsync();
```

Bez poziva `Add`, `SaveChangesAsync` i dalje sačuva otkrivene tačke i `SolvedAt`, a HTTP zahtev vrati `204`. U tabeli `ChallengeCompletions` tada nema reda iz kog API čita dodeljeni XP. [LocationChallengeAttemptReadRepository.cs](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Infrastructure/Persistence/LocationChallengeAttempts/LocationChallengeAttemptReadRepository.cs#L43)

### Zašto postojeći testovi propuštaju regresiju

- **Domenski test** proverava `SolvedAt` i XP na vraćenom objektu `ChallengeCompletion`. Tu se provera završava. [LocationDiscoveryTests.cs](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Tests/Unit/LocationChallengeAttempts/LocationDiscoveryTests.cs#L78)
- **Integracioni test čitanja** proverava prikaz XP-a iz rezultata koji je već upisan kao početni podatak. **Testovi komande** proveravaju odbijene zahteve, pa ne stižu do upisa nagrade. [Test čitanja](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Tests/Integration/LocationChallengeSolving/LocationChallengeSolvingQueryTests.cs#L68) · [Testovi komande](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Tests/Integration/LocationChallengeSolving/LocationChallengeSolvingCommandTests.cs#L58)

### Predloženi integracioni test

1. **Početno stanje.** Koristi `SquareAttemptWithTheTheatreLeft`. Igraču nedostaje samo tačka kod pozorišta i nema rezultat za taj izazov. Sačuvaj njegovu poziciju na toj tački preko javnog Exploration API-ja. [Početni podaci](https://github.com/psw-ftn-2026-27/tim1/blob/8ef032286682f6820883619d9aaeb22f2a91ce0e/backend/Modules/Games/Games.Tests/Integration/Seeds/LocationChallengeAttemptSeed.cs#L37)
2. **Akcija.** Kao vlasnik pokušaja pošalji jedan `POST` na `/attempt/check`.
3. **Očekivani ishod.** Proveri `204`, pa iz novog `GamesDbContext` učitaj pokušaj i potvrdi da su sve tačke otkrivene i da je `SolvedAt` sačuvan. Za tog igrača i izazov zahtevaj **tačno jedan** `ChallengeCompletion` tipa `Location`, sa 70 XP i vremenom završetka jednakim `SolvedAt`.

U eksperimentu je sa originalnim servisom prošlo **645 od 645** testova. Sa izostavljenim `Add` prošle su i provere statusa `204` i sačuvanog pokušaja, a novi test je pao na `ContainSingle()` jer je upit za rezultat vratio **nula redova**.

Eksperiment je izveden u izolovanoj kopiji sa zasebnim PostgreSQL-om. Vratio sam servis, proverio da odgovara originalu i uklonio privremeno okruženje. Radno stablo je čisto i nema novog commita.

## Korisnik

Sačuvaj kao markdown dokument ovu konverzaciju u direktorijum \`docs/analysis/MOJ-GITHUB-UNAME\`. Ako je usput generisan interesantan propratni sadržaj (npr. prototipovi ili skripte za analizu), sačuvaj njih odvojeno.\
\
Na kraju formiraj commit na grani analysis/MOJ-GITHUB-UNAME i uradi push. Zatim ispiši ovde u konzolu punu adresu commita na centralnom repozitorijumu. Primer: https\://github.com/Clean-CaDET/tutor/commit/9d3f671042e91bda63e20dfdbe9c31204f9d6b12\
