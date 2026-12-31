# Bezbednosna analiza aplikacije Explorer

Datum: 2026-12-31. Grana: `analysis/MarkoMile`. Analizu sproveo: Marko Milenković.

Pitanje analize: **može li neko da vidi ili promeni nešto što ne bi smeo** — ne da li
kod izgleda uredno. Ozbiljnost je ocenjena kao da je aplikacija javno dostupna (dogovoreno).

## Kako je analiza sprovedena (da bi se mogla ponoviti)

- Radjeno nad ovom kopijom i lokalno pokrenutom aplikacijom. Nijedan drugi server nije diran.
- Izolacija: posebna baza `explorer_bezbednost` (baza `explorer` nije dirana), server na portu
  5100, lažni SMTP sakupljač na 1125, poseban folder za slike. Portovi 5000/4200 nisu dirani.
- Metod: pokrenut je nalog za svaku ulogu (neprijavljen, nepotvrđen email, `explorer`, `venue`,
  `administrator`) i poslato je po jedan zahtev na svih 274 krajnje tačke, pa su napravljeni
  resursi jednog korisnika i traženi/menjani tokenom drugog. Novac i istovremeni zahtevi su
  provereni paralelnim pozivima, uz poređenje stanja u bazi sa zbirom transakcija.
- Svaki nalaz je dokazan: zahtev, očekivani i stvarni odgovor, stanje u bazi, ponavljanje i
  kontrolna proba u kojoj vlasnik uspeva. Napadačke skripte se čuvaju lokalno (van repozitorijuma)
  dok se propusti ne isprave.
- Ovaj dokument ne sadrži lozinke, ključeve, tokene ni lične podatke.

## Sažetak nalaza

| # | Ozbiljnost | Nalaz | Status |
|---|---|---|---|
| 1 | Visoka | Dvostruko trošenje novčanika (Payment) — nema kontrole konkurentnosti | Dokazano |
| 2 | Srednja–visoka | Prijava nema ograničenje broja pokušaja (brute force) | Dokazano |
| 3 | Srednja | Token preživljava promenu lozinke i produžava se bez kraja | Dokazano |
| 4 | Srednja (uslovno) | Razvojni ključ za potpis i lozinka baze u javnom repozitorijumu | Dokazano / uslovno |
| 5 | Niska (osmatranje) | Token u `localStorage` pojačava svaki XSS do preuzimanja naloga | Osmatranje |

Model vlasništva i uloga je proveren opsežno i **drži se** — vidi odeljak „Provereno i ispravno".

---

## Nalaz 1 — Dvostruko trošenje novčanika (Visoka)

**Gde:** modul Payment, agregat `Wallet`
(`backend/Modules/Payment/Payment.Domain/Wallets/Wallet.cs`) i servisi koji ga čuvaju
(`GiftCardsService`, `CheckoutService`, `WalletFundingService`).

**Šta sam dokazao.** Nalog sa stanjem 500 EC poslao je 20 istovremenih zahteva za kupovinu
poklon-kartice od po 50 EC (ukupno traženo 1000 EC). Server je sve prihvatio (20× `204`), u bazi
je nastalo **20 kartica u vrednosti 1000 EC**, a primalac ih ima kao upotrebljive. Novčanik je
pritom ostao na **400 EC** (umesto da bude ispražnjen i da većina zahteva bude odbijena). Vrednost
je stvorena ni iz čega; EC se kroz prodaju i isplatu pretvara u realnu vrednost, pa je šteta
stvarna, a ne samo u statistici.

**Uzrok.** `Wallet.PayForGiftCard` proverava `amount > AvailableBalance`, ali agregat `Wallet`
nema ni verziju reda (optimistička blokada) ni pesimističku bravu. Pri istovremenim zahtevima sve
transakcije pročitaju isto stanje, sve prođu proveru, a poslednje čuvanje pregazi ostala
(*lost update*). Isti koren pogađa i isplate (`withdrawal-requests`): 10 paralelnih zahteva za
isplatu od po 100 EC na novčaniku od 300 EC svi su prihvaćeni.

**Zašto ovde a ne drugde.** Moduli Games i Exploration isti problem rešavaju bravom po redu, npr.
`backend/Modules/Games/Games.Infrastructure/Persistence/Quests/QuestRepository.cs:33`
(`SELECT 1 … FOR UPDATE`) i
`backend/Modules/Exploration/Exploration.Infrastructure/Persistence/TourExecutions/TourExecutionRepository.cs:43`
(`pg_advisory_xact_lock`). Payment tu zaštitu nema. Checkout jedne korpe je slučajno zaštićen
jedinstvenim indeksom korpe (paralelni checkout jedne korpe daje 500 i ne naplaćuje dvaput), ali
poklon-kartice i isplate nisu.

**Ispravka (opis u prilogu, kod se ne menja na ovoj grani).** Dodati `Wallet`-u token
konkurentnosti (xmin / `IsRowVersion`) u `WalletConfiguration` ili bravu po novčaniku u
repozitorijumu, po uzoru na Games/Exploration. Detalji u `predlozi-resenja.md`.

## Nalaz 2 — Prijava bez ograničenja broja pokušaja (Srednja–visoka)

**Gde:** `backend/Modules/Identity/Identity/Api/IdentityController.cs`, akcija `login`
(takođe `register` i `password/forgot`).

**Šta sam dokazao.** 30 uzastopnih pogrešnih prijava za isti nalog vratilo je 30× `401`, nijedan
`429`. Nema usporavanja ni zaključavanja naloga, pa su napad rečnikom i *credential stuffing*
mogući. Ograničivač brzine u `Host.Api` postoji, ali je primenjen samo na javnu formu za prijavu
saradnje (`RateLimitPolicies.PublicForm`), ne i na prijavu.

**Ispravka.** Dodati ograničenje po IP adresi i/ili po nalogu na `login` (i `password/forgot`).

## Nalaz 3 — Token se ne poništava i produžava se bez kraja (Srednja)

**Gde:** izdavanje i provera JWT-a
(`backend/Modules/Identity/Identity/Core/JwtTokenFactory.cs`, `backend/Host.Api/Program.cs`),
tačka `POST /api/identity/token`.

**Šta sam dokazao.** Token izdat pre promene lozinke i dalje radi posle nje (`200` na
`/api/payment/wallet`), i tim starim tokenom se može izdati **nov** token
(`POST /api/identity/token` → `200`). Pošto se svako osvežavanje produžava za pun rok važenja,
ukraden ili procureo token znači praktično trajan pristup, a promena lozinke ga ne prekida.

**Napomena.** Deo ovoga je poznati kompromis *stateless* JWT-a; problematično je baš to što
osvežavanje produžava bez kraja i što promena lozinke ne poništava postojeće tokene.

**Ispravka.** Uneti i proveravati sigurnosni pečat (`SecurityStamp`) u tokenu, ili ograničiti
lanac osvežavanja. Opis u prilogu.

## Nalaz 4 — Razvojni ključ i lozinka baze u javnom repozitorijumu (Srednja, uslovno)

**Gde:** `backend/Host.Api/appsettings.Development.json` (u git-u od uvođenja).

**Šta sam dokazao.** Ključ za potpis tokena i lozinka baze su u praćenoj datoteci. Tim ključem sam
na lokalnoj kopiji ručno sastavio administratorski token i njime izveo radnju koju sme samo
administrator (kreiranje kviza, `200`). Ko god pokrene javno dostupnu aplikaciju sa tim ključem
(ili ga ponovo upotrebi) dozvoljava svakome da iskuje administratorski token.

**Zašto „uslovno".** Sam naziv ključa jasno kaže da je samo za razvoj, pa su autori svesni namene; rizik
se ostvaruje tek ako produkcija ne postavi svoj ključ. Lozinka je lokalna razvojna, ali je loša
navika držati je u repozitorijumu.

**Ispravka.** Produkcijski ključ i lozinku čitati iz okruženja / tajni, nikada iz praćene datoteke,
i nikada ne koristiti razvojni ključ van razvoja.

## Nalaz 5 — Token u `localStorage` (Niska, osmatranje)

Token stoji u `localStorage` (`frontend/src/app/core/auth/auth.ts`). Sam po sebi nije propust, ali
pretvara svaki XSS u preuzimanje naloga, što je ozbiljnije uz nalaze 2 i 3. Jedino mesto gde
korisnički tekst postaje HTML je opis bloga
(`frontend/src/app/modules/social/blog-reading/blog-description/blog-description.html`,
`[innerHTML]` nad izlazom `marked`). Angular podrazumevano čisti `[innerHTML]`, a nigde se ne
koristi `bypassSecurityTrust*`, pa stored-XSS tu izgleda sprečen. **Nije potvrđeno u pravom
pregledaču** jer je port klijenta (4200) zauzet; preporuka je kratka provera u pregledaču.

---

## Sumnje (nisu izazvane, navode se odvojeno)

- Paralelni checkout i paralelni top-up vraćaju HTTP `500` (uopšten „An unexpected error
  occurred.") umesto čistog `409`/ponavljanja. Nije bezbednosna rupa (stanje ostaje ispravno), ali
  je isti koren kao nalaz 1 i stvara buku; vredi urednije rešiti kad se sređuje konkurentnost.

## Provereno i ispravno

- **Vlasništvo i prava (IDOR).** Ciljano testirano na turama, nacrtima, keypoint-ima, anketama,
  blogovima, komentarima, klubovima, promocijama, questovima, sesijama, razglednicama, nagradama,
  recenzijama i notifikacijama: tuđe čitanje i izmena vraćaju `404`/`403`, radnje nad tuđim
  resursom su odbijene, a stanje u bazi se ne menja (potvrđeno i za odgovore `400`).
- **Tajne i prerano otkrivanje.** Tajne tačke vidi samo autor; kupac vidi sve tačke ali bez tajni;
  stranac vidi samo javne tačke. Nacrti se ne pojavljuju u globalnoj pretrazi ni u listi objavljenih.
- **Uloge.** Samo 7 krajnjih tačaka radi bez prijave (registracija, prijava, potvrda/reset lozinke,
  prijava saradnje) — sve namerno. Razdvajanje `explorer`/`venue`/`administrator` odgovara kontrolerima.
- **SQL injekcija.** Upiti su parametrizovani (EF Core; `ExecuteSqlInterpolated` i `EF.Functions.ILike`
  vezuju parametre). Pokušaji injekcije u pretrazi ne menjaju rezultat.
- **Slike.** Potpis se proverava i slika se ponovo kodira: ne-slika → `400`, prevelika → `413`,
  SVG → `400`.
- **Mejlovi.** Vrednosti u šablonima se HTML-kodiraju (`EmailTemplate`).
- **Greške.** `500` vraća uopšten `ProblemDetails`, bez traga steka i internih detalja.

## Van obima / nije provereno

- Testovi opterećenja i obaranje servera (dogovoreno van obima).
- Potvrda sprečenosti XSS-a u pravom pregledaču (port klijenta zauzet) — vidi nalaz 5.
- Bezbednost isporuke mejlova i SignalR kanala preko mreže (lokalno su van dometa ove analize).
