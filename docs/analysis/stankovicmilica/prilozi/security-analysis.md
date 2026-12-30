# Analiza bezbednosti: modul Payment

- **Datum i verzija:** 30.12.2026, komit `e2da42f`
- **Obim:** vlasništvo nad resursom, uloge i javne akcije, novac i poslovna pravila
- **Način rada:** čitanje koda. Pokretanjem je proveren samo N1 i potreba za migracijom (odeljak 6). Produkcioni kod nije menjan.

**Oznake**

- **DOKAZANO**: napad je izveden testom nad pravom PostgreSQL bazom.
- **POTVRĐENO**: samo čitanjem koda. Ceo put zahteva je praćen kroz kod i nijedna zaštita ga ne zaustavlja. Ne znači da je napad izveden.
- **SUMNJA**: ishod zavisi od nečega što se čitanjem ne može utvrditi ili što napadač ne kontroliše.

Putanje su skraćene: `Api/`, `Application/`, `Domain/` i `Persistence/` znače `backend/Modules/Payment/Payment.Api/`, `Payment.Application/`, `Payment.Domain/` i `Payment.Infrastructure/Persistence/`.

## Zaključak

Korisnik **ne može** da pročita ili izmeni tuđe podatke menjanjem ID-ja: svih 50 akcija traži ulogu, a vlasništvo se proverava svuda gde je potrebno. Slaba tačka su **istovremeni zahtevi**. Modul nema zaštitu od njih nad novčanikom i kuponima, pa isti novac može da se potroši više puta. To je i dokazano testom.

| # | Nalaz | Ozbiljnost | Oznaka |
|---|---|---|---|
| N1 | Isti novac se troši više puta istovremenim zahtevima | Visoka | **DOKAZANO** |
| N2 | Dva kupca istovremeno iskoriste isti kupon | Srednja | POTVRĐENO |
| N3 | Ogroman iznos dopune blokira administratorsku listu zahteva | Srednja | POTVRĐENO |
| N4 | Kupac plati više od prikazane cene kad autor ukine promociju | Niska | POTVRĐENO |
| N5 | Poklon kartica se kupuje bez potvrđenog mejla | Niska | POTVRĐENO |
| N6 | Broj zahteva za dopunu na čekanju nije ograničen | Niska | POTVRĐENO |
| N7 | Dve istovremene odluke administratora o istoj isplati | Niska | SUMNJA |
| N8 | Pogađanje koda kupona bez ograničenja broja pokušaja | Niska | SUMNJA |
| N9 | Ista dopuna se odobri i uplati dvaput | Niska | SUMNJA |
| N10 | Istovremeno pravljenje prvog novčanika vraća grešku 500 | Niska | POTVRĐENO |

## 1. Sve akcije

Korisnik se svuda uzima iz tokena (`User.GetUserId()`), nikad iz zahteva. „Po korisniku iz tokena” znači da upit sam filtrira po vlasniku, pa nema tuđeg ID-ja koji bi se poslao.

### Istraživač (`explorer`)

| Ruta (`/api/payment/...`) | Prima ID | Gde se proverava vlasništvo |
|---|---|---|
| `GET cart` | ne | po korisniku iz tokena, `Persistence/ShoppingCarts/ShoppingCartRepository.cs:18` |
| `GET cart/item-count` | ne | po korisniku iz tokena, `Persistence/ShoppingCarts/ShoppingCartReadRepository.cs:28` |
| `POST cart/items` | proizvod | nema provere; nije potrebna, proizvod je javna ponuda. Korpa je korisnikova: `ShoppingCartRepository.cs:18` |
| `DELETE cart/items/{type}/{entityId}` | proizvod | briše samo iz svoje korpe, `ShoppingCartRepository.cs:18` |
| `PUT cart/coupon` | kod kupona | `Domain/Coupons/Coupon.cs:69`, samo za kupon sa primaocem |
| `DELETE cart/coupon` | ne | po korisniku iz tokena, `ShoppingCartRepository.cs:18` |
| `GET cart/price` | kod kupona, kartica | kupon `Domain/Coupons/Coupon.cs:69`, kartica `Domain/GiftCards/GiftCard.cs:63` |
| `GET cart/usable-gift-cards` | ne | po korisniku iz tokena, `Persistence/GiftCards/GiftCardReadRepository.cs:41` |
| `POST cart/checkout` (+ potvrđen mejl) | kod kupona, kartica | kupon `Coupon.cs:69`, kartica `GiftCard.cs:63` |
| `GET coupons` | ne | po korisniku iz tokena, `Persistence/Coupons/CouponReadRepository.cs:22` |
| `GET coupons/owned-products` | ne | po korisniku iz tokena, `Persistence/Products/ProductReadRepository.cs:129` |
| `POST coupons` | proizvod (opciono) | `Domain/Coupons/CouponIssuance.cs:25` |
| `GET gift-cards/created` | ne | po korisniku iz tokena, `GiftCardReadRepository.cs:19` |
| `GET gift-cards/received` | ne | po korisniku iz tokena, `GiftCardReadRepository.cs:24` |
| `GET gift-cards/received/valid-count` | ne | po korisniku iz tokena, `GiftCardReadRepository.cs:32` |
| `GET gift-cards/recipients` | ne (tekst pretrage) | nema provere; namerno, vraća samo ID i ime za prikaz |
| `GET gift-cards/recipients/{recipientId}` | korisnik | nema provere; namerno, vraća samo ID i ime za prikaz |
| `POST gift-cards` | primalac | nema provere; nije potrebna, primalac je po prirodi drugi korisnik. Plaća se iz svog novčanika: `Application/GiftCards/GiftCardsService.cs:52` |
| `GET products` | ne | nema provere; javna ponuda za istraživače |
| `GET promotions` | ne | po korisniku iz tokena, `Persistence/Promotions/PromotionReadRepository.cs:21` |
| `GET promotions/owned-products` | ne | po korisniku iz tokena, `ProductReadRepository.cs:129` |
| `GET promotions/{promotionId}` | promocija | `Application/Promotions/PromotionsQueries.cs:43` |
| `POST promotions` | proizvod | `Domain/Promotions/PromotionScheduling.cs:22` |
| `PUT promotions/{promotionId}` | promocija | `Application/Promotions/PromotionsService.cs:67` |
| `POST promotions/{promotionId}/stop` | promocija | `PromotionsService.cs:67` |
| `GET analytics` | ne | po korisniku iz tokena, `ProductReadRepository.cs:150` |
| `GET analytics/{tourId}` | tura | `ProductReadRepository.cs:160` |
| `GET scratch-cards/today` | ne | po korisniku iz tokena, `Persistence/ScratchCards/ScratchCardReadRepository.cs:20` |
| `POST scratch-cards/today` (+ potvrđen mejl) | ne | po korisniku iz tokena, `Persistence/ScratchCards/ScratchCardRepository.cs:19` |
| `GET scratch-rewards` | ne | po korisniku iz tokena, `Persistence/ScratchRewards/ScratchRewardReadRepository.cs:21` |
| `GET scratch-rewards/offer` | ne | po korisniku iz tokena, `ProductReadRepository.cs:139` |
| `POST scratch-rewards` | proizvod | `Domain/ScratchRewards/ScratchRewardOffering.cs:28` |
| `POST scratch-rewards/{rewardId}/withdraw` | nagrada | `Application/ScratchRewards/ScratchRewardsService.cs:51` |
| `GET wishlist` | ne | po korisniku iz tokena, `Persistence/Wishlists/WishlistReadRepository.cs:19` |
| `POST wishlist/items` | proizvod | nema provere; nije potrebna, proizvod je javna ponuda. Lista je korisnikova: `Persistence/Wishlists/WishlistRepository.cs:18` |
| `DELETE wishlist/items/{type}/{entityId}` | proizvod | briše samo sa svoje liste, `WishlistRepository.cs:18` |

### Istraživač i ugostitelj (`explorer`, `venue`)

| Ruta | Prima ID | Gde se proverava vlasništvo |
|---|---|---|
| `GET wallet` | ne | po korisniku iz tokena, `Persistence/Wallets/WalletReadRepository.cs:24, 147, 153` |
| `POST wallet/top-up-requests` | ne | po korisniku iz tokena, `Persistence/Wallets/WalletRepository.cs:28` |
| `POST wallet/withdrawal-requests` | ne | po korisniku iz tokena, `WalletRepository.cs:28` |

### Ugostitelj (`venue`)

| Ruta | Prima ID | Gde se proverava vlasništvo |
|---|---|---|
| `GET premium-subscription` | ne | po korisniku iz tokena, `Persistence/PremiumSubscriptions/PremiumSubscriptionRepository.cs:19` |
| `POST premium-subscription/trial` | ne | isto |
| `POST premium-subscription/paid-months` | ne | isto, novčanik `WalletRepository.cs:28` |

### Administrator (`administrator`)

Vlasništvo se ne proverava jer administrator radi sa zahtevima svih korisnika. Zaštita je uloga na `Api/WalletRequestReviewController.cs:10`.

| Ruta (`/api/payment/wallet/requests/...`) | Prima ID | Vlasništvo |
|---|---|---|
| `GET pending` | ne | nema provere; namerno |
| `GET decided` | ne | nema provere; namerno |
| `GET top-ups/{id}/similar` | zahtev | nema provere; namerno |
| `GET withdrawals/{id}/similar` | zahtev | nema provere; namerno |
| `POST top-ups/{id}/approve` | zahtev | nema provere; namerno |
| `POST top-ups/{id}/reject` | zahtev | nema provere; namerno |
| `POST withdrawals/{id}/approve` | zahtev | nema provere; namerno |
| `POST withdrawals/{id}/reject` | zahtev | nema provere; namerno |

## 2. Odgovori na pitanja o novcu

| | Kupovina | Novčanik | Poklon kartice | Kuponi |
|---|---|---|---|---|
| **Ko računa cenu** | server, u trenutku plaćanja (`Domain/Purchases/CartCheckout.cs:56`). Zahtev nema polje za cenu (`Application/Checkout/CheckoutDto.cs:4`) | korisnik bira iznos, stanje računa server | korisnik bira iznos, isti iznos se skida iz novčanika (`GiftCardsService.cs:59-60`) | procenat bira vlasnik proizvoda, popust računa server (`Domain/Purchases/CartPricing.cs:68`) |
| **Negativni iznosi** | odbijeni (`Domain/Products/Product.cs:55`, `Domain/Wallets/Wallet.cs:71`) | odbijeni, i nula (`Wallet.cs:27, 38`; `Domain/TopUpRequests/TopUpRequest.cs:31`). **Nema gornje granice, N3** | dozvoljen je ceo broj od 10 do 1000 (`GiftCard.cs:30`) | dozvoljeno je 1–100% (`Coupon.cs:36`) |
| **Dvaput, jedan za drugim** | odbijeno (`CartCheckout.cs:50`) | odluka o zahtevu je konačna (`TopUpRequest.cs:44`) | odbijeno (`GiftCard.cs:68`) | odbijeno (`Coupon.cs:80`) |
| **Dva istovremena zahteva** | ista korpa: drugi zahtev pada (vidi 4) | **isti novac se troši dvaput, N1** | kupovina: **N1**; trošenje: drugi zahtev pada | **otvoren kupon prolazi dvaput, N2** |

## 3. Nalazi

### Zajednički uzrok za N1, N2, N7, N9 i N10

Van baze znanja: ovo je *trka* (engl. *race condition*). Dva zahteva pročitaju isto staro stanje, oba prođu proveru, pa oba upišu rezultat. Domensko pravilo je ispravno, ali svaki zahtev proverava **svoju kopiju** objekta u memoriji.

U kodu:

- `Persistence/Wallets/WalletConfiguration.cs:15-25` i `Persistence/Coupons/CouponConfiguration.cs:14-19` nemaju oznaku verzije reda. Nema je ni u ostatku modela.
- Payment nigde ne otvara eksplicitnu transakciju niti zaključava red. `Shared/Shared.Infrastructure/ModuleDbContextExtensions.cs:13` ne menja podrazumevana podešavanja baze.
- EF zato upisuje izračunatu vrednost (`SET AvailableBalance = 0 WHERE Id = ...`), a ne razliku (`AvailableBalance - 100`). Drugi upis prepiše prvi.

Ograničenje u bazi „stanje ne sme ispod nule” ne bi pomoglo, jer oba zahteva upisuju ispravnu vrednost 0.

### N1. Isti novac se troši više puta — VISOKA, DOKAZANO

- **Mesto:** `Application/GiftCards/GiftCardsService.cs:52-71`, provera `Domain/Wallets/Wallet.cs:125`, uzrok `Persistence/Wallets/WalletConfiguration.cs:15`
- **Napadač:** istraživač sa novcem u novčaniku i saučesnikom (drugim nalogom)
- **Zahtev:** sa stanjem od 100 EC istovremeno poslati više puta
  ```
  POST /api/payment/gift-cards
  { "recipientId": "<nalog saučesnika>", "amount": 100, "message": "" }
  ```
- **Posledica:** svaki zahtev vidi 100 EC i napravi karticu od 100 EC, a stanje na kraju bude 0. Novac nastaje ni iz čega. Saučesnik karticama kupuje napadačeve ture, a prodavac dobija **punu cenu** u novčanik (`CartCheckout.cs:98`). Isplatu odobrava administrator, ali procena rizika prihod od prodaje smatra pokrićem za isplatu (`Domain/Requests/WalletRequestRiskAssessor.cs:80`), pa neće upozoriti na poreklo novca.
- **Ista rupa:** svake dve različite radnje nad istim novčanikom, npr. kartica i naplata korpe ili kartica i zahtev za isplatu. Pogađa i poštene korisnike: ako dva kupca istovremeno kupe od istog prodavca, jedna zarada može da nestane.
- **Pokušaj obaranja:** jedinstveni indeks nad novčanikom (`WalletConfiguration.cs:17`) sprečava samo dva novčanika istog vlasnika. Middleware ne ograničava ove zahteve. Pre ove analize nijedan Payment test nije slao istovremene zahteve.
- **Šta je dokazano, a šta nije:** pokretanjem je dokazana kombinacija ture i poklon kartice. Više kartica odjednom, kartica uz isplatu i izvlačenje novca preko saučesnika potvrđeni su samo čitanjem.
- **Rešenje:** izabrana je oznaka verzije reda (`xmin`). Obim ispravke je u odeljku 7.

### N2. Isti kupon iskoriste dva kupca — SREDNJA, POTVRĐENO

- **Mesto:** `Application/Checkout/CheckoutService.cs:82-96`, provera `Domain/Coupons/Coupon.cs:59-64`, uzrok `Persistence/Coupons/CouponConfiguration.cs:14`
- **Napadač:** dva istraživača (ili jedan sa dva naloga) koji znaju isti kod
- **Zahtev:** oba naloga imaju u korpi proizvod na koji kupon važi i istovremeno pošalju
  ```
  POST /api/payment/cart/checkout
  { "couponCode": "ABCD2345", "giftCardId": null }
  ```
- **Posledica:** oba dobiju popust, a kupon od 100% znači dve besplatne ture. Štetu trpi prodavac. Komentar u `Coupon.cs:56` obećava da kupon važi najviše jednom.
- **Pokušaj obaranja:** ne važi za kupone sa primaocem (greb-greb), jer njih koristi samo jedan korisnik, čija korpa slučajno štiti (vidi 4). Jedinstveni indeks postoji nad kodom, ali ne nad upotrebom kupona.
- **Rešenje:** ista oznaka verzije nad `Coupon`. Druga mogućnost je jedinstveni indeks nad kuponom u tabeli kupovina, za redove koji imaju kupon.

### N3. Ogroman iznos blokira administratorsku listu — SREDNJA, POTVRĐENO

- **Mesto:** `Domain/TopUpRequests/TopUpRequest.cs:31` (nema gornje granice), pad u `Domain/Requests/WalletRequestRiskAssessor.cs:104`, lista u `Application/WalletRequestReview/WalletRequestReviewQueries.cs:59-64`
- **Napadač:** istraživač ili ugostitelj sa novim nalogom
- **Zahtev:** dva puta poslati najveći `decimal`, pa jednom običan iznos
  ```
  POST /api/payment/wallet/top-up-requests
  { "amount": 79228162514264337593543950335 }
  ```
- **Posledica:** dok korisnik nema odobrenih dopuna, zbir se ne računa (`WalletRequestRiskAssessor.cs:99-102`), pa se svi zahtevi sačuvaju. Kada administrator odobri običan iznos, sabiranje dva ogromna premaši opseg tipa `decimal`. `GET wallet/requests/pending` tada vraća 500 za **zahteve svih korisnika**. Ni odbijanje spornih zahteva ne radi, jer poziva istu procenu (`WalletRequestReviewService.cs:58`), pa je potrebna ručna izmena baze.
- **Pokušaj obaranja:** kolona je `numeric` bez ograničenja, a DTO nema validaciju. Ako administrator prvo odbije ogromne zahteve, napad propada. Nalog koji već ima odobrenu dopunu može da izazove isto i bez administratora, sa dva istovremena zahteva.
- **Rešenje:** najveći dozvoljeni iznos u konstruktoru `TopUpRequest`, uz jedinični test granice.

### N4. Kupac plati više od prikazane cene — NISKA, POTVRĐENO

- **Mesto:** `Application/Checkout/CheckoutDto.cs:4`, `Domain/Purchases/CartCheckout.cs:56`
- **Napadač:** autor ture
- **Zahtev:** kupac gleda korpu sa popustom od 90%, a autor pre plaćanja pošalje `POST /api/payment/promotions/{promotionId}/stop`
- **Posledica:** kupac klikne na kupovinu uz prikazanih 10 EC, a skine mu se 100 EC, bez upozorenja.
- **Pokušaj obaranja:** osnovna cena ne može da se promeni posle objave (`Exploration.Domain/Tours/Tour.cs:189`), pa ostaje samo promocija. Računanje cene u trenutku plaćanja je namerna i ispravna odluka (`CheckoutService.cs:60-62`). Nedostaje samo provera da se kupac slaže sa njom.
- **Rešenje:** klijent šalje cenu koju je kupac video, a server odbija kupovinu ako se razlikuje od izračunate. Server tu cenu **ne koristi** za naplatu.

### N5. Poklon kartica bez potvrđenog mejla — NISKA, POTVRĐENO

- **Mesto:** `Api/GiftCardsController.cs:53`; poređenje sa `Api/CheckoutController.cs:36`
- **Napadač:** istraživač sa nepotvrđenom adresom
- **Zahtev:** `POST /api/payment/gift-cards`, kao u N1
- **Posledica:** zaobilazi se pravilo iz `backend/AGENTS.md` da kupovina traži potvrđen mejl. Račun ide na neproverenu adresu.
- **Pokušaj obaranja:** potreban je novac u novčaniku, a prve dopune novog naloga odobrava administrator. `Identity/README.md` među zaštićenim akcijama navodi samo naplatu korpe, pa je moguće da je propust u dogovoru, a ne u kodu.
- **Rešenje:** dodati `ConfirmedEmail` na akciju, ili dokumentovati zašto ga nema.

### N6. Neograničen broj zahteva za dopunu — NISKA, POTVRĐENO

- **Mesto:** `Application/WalletFunding/WalletFundingService.cs:41-64`, `WalletRequestReviewQueries.cs:44`
- **Napadač:** istraživač ili ugostitelj
- **Zahtev:** `POST /api/payment/wallet/top-up-requests` sa `{ "amount": 1 }`, hiljadama puta
- **Posledica:** administratorska lista nema stranice, pa postaje spora i neupotrebljiva.
- **Pokušaj obaranja:** ograničenje broja zahteva postoji samo za javnu formu (`RateLimitPolicies.PublicForm`).
- **Rešenje:** najveći broj zahteva na čekanju po novčaniku, npr. 3.

### N7. Dve istovremene odluke o isplati — NISKA, SUMNJA

- **Mesto:** `Application/WalletRequestReview/WalletRequestReviewService.cs:67-96`
- **Ko:** dva administratora, nenamerno; napadač to ne kontroliše
- **Zahtev:** istovremeno `POST .../withdrawals/{id}/approve` i `POST .../withdrawals/{id}/reject`
- **Posledica:** isplata se zabeleži, a iznos se vrati u novčanik.
- **Zašto sumnja:** kod to dozvoljava, ali je potrebno da se dve odluke poklope u kratkom periodu.
- **Rešenje:** ista oznaka verzije kao za N1, nad novčanikom **i nad zahtevima**. Zašto novčanik nije dovoljan, objašnjava N9.

### N8. Pogađanje koda kupona — NISKA, SUMNJA

- **Mesto:** `Api/CheckoutController.cs:23`, `Application/Checkout/CheckoutDiscounts.cs:32`
- **Napadač:** istraživač sa skriptom
- **Zahtev:** `GET /api/payment/cart/price?couponCode=...` sa nasumičnim kodovima
- **Posledica:** odgovor 404 znači da kod ne postoji, a 400 da postoji ali ne važi za ovu korpu. Pogođen otvoren kupon može da se iskoristi.
- **Zašto sumnja:** kod ima 8 znakova iz azbuke od 32 (oko 1,1 bilion, tj. 10¹², mogućnosti) i pravi ga kriptografski generator (`Coupon.cs:51`). Isplativost zavisi od broja aktivnih kupona i brzine servera.
- **Rešenje:** ograničiti broj pokušaja po korisniku. Nije hitno.

### N9. Ista dopuna se uplati dvaput — NISKA, SUMNJA

Isti problem kao N7, ali za dopune: dve odluke o jednom zahtevu.

- **Mesto:** `Application/WalletRequestReview/WalletRequestReviewService.cs:40-47`
- **Ko:** dva administratora, nenamerno; napadač to ne kontroliše
- **Zahtev:** dva puta `POST .../top-ups/{id}/approve`, skoro istovremeno
- **Tok:** prvi zahtev pročita dopunu „na čekanju”. Drugi je u tom trenutku odobri i sačuva. Prvi tek tada pročita novčanik, sa već uvećanim stanjem, pa uplati još jednom.
- **Posledica:** korisnik dobija dvostruki iznos.
- **Zašto oznaka samo nad `Wallet` ne pomaže:** novčanik je pročitan svež, pa njegova verzija odgovara. Zastareo je *zahtev*, a njega niko ne proverava.
- **Razlika od N7:** kod isplate isti redosled uglavnom zaustavlja provera rezervisanog iznosa (`Domain/Wallets/Wallet.cs:60, 108`). Prolazi samo ako korisnik ima još jednu rezervaciju dovoljne visine. Dopuna nema takvu drugu proveru.
- **Zašto sumnja:** redosled je moguć u kodu, ali traži poklapanje u vrlo kratkom periodu i nije pokrenut.
- **Rešenje:** `xmin` i nad `TopUpRequest` i `WithdrawalRequest`.

### N10. Istovremeno pravljenje prvog novčanika — NISKA, POTVRĐENO

- **Mesto:** `Application/WalletFunding/WalletFundingService.cs:43-48`; isti obrazac u `CheckoutService.cs:142-147`, `GiftCardsService.cs:52-57` i `PremiumSubscriptionsService.cs:42-47`
- **Ko:** korisnik bez novčanika, npr. dvostrukim klikom; nije napad
- **Zahtev:** dva istovremena `POST /api/payment/wallet/top-up-requests`
- **Posledica:** oba naprave novčanik, a jedinstveni indeks (`WalletConfiguration.cs:17`) odbije drugi. Podaci ostaju ispravni, ali korisnik dobija 500. Isto može da pogodi kupca kada prodavac još nema novčanik.
- **Zašto `xmin` ne pomaže:** nov red nema prethodnu verziju. EF baca `DbUpdateException`, a ne `DbUpdateConcurrencyException`.
- **Rešenje:** grešku jedinstvenog indeksa takođe prevesti u 409.

## 4. Šta je dobro zaštićeno

Sve u ovom odeljku je utvrđeno čitanjem koda, ne pokretanjem.

- **Vlasništvo:** identitet dolazi samo iz tokena. Tuđa promocija i nagrada vraćaju 404, pa se ne otkriva ni da postoje.
- **Cena:** klijent ne može da je pošalje. Pregled i naplata koriste isti `CartPricing`.
- **Poklon kartica:** može da je potroši samo primalac, a tuđ ID kartice je beskoristan (`GiftCard.cs:63`).
- **Sopstveni proizvod:** ne može da se kupi (`Wallet.cs:76`), pa autor ne može direktno sam sebi da prebacuje novac.
- **Greb-greb kartice:** jedinstveni indeksi čuvaju pravilo i kod istovremenih zahteva (`Persistence/ScratchCards/ScratchCardConfiguration.cs:17-19`). Ovo je dobar uzor za N2.
- **Sve ili ništa:** svaka komanda ima jedno čuvanje, pa neuspela kupovina ne ostavlja delimičan trag.

**Oboreni napadi**

- **Dvostruka naplata iste korpe, ili ista poklon kartica dvaput.** Oba zahteva brišu iste stavke korpe. Drugi ne nađe red za brisanje, EF prijavi grešku i cela transakcija se poništava. Zaštita je **slučajna**: ako se promeni način pražnjenja korpe, nestaje. Zato je vredi pokriti testom.
- **Dva istovremena zahteva za isplatu celog stanja.** Rezervisano ostane 100, a ne 200, pa odobravanje drugog zahteva pada (`Wallet.cs:60`). Novac nije izgubljen za platformu, ali drugi zahtev ostaje zaglavljen.
- **Zaobilaženje dnevnog limita automatske dopune istovremenim zahtevima.** Više zahteva može da bude odobreno, ali upisi prepisuju jedan drugi, pa stanje ne raste preko limita. Istorija i stanje se tada ne slažu.

## 5. Tri nalaza za detaljnu diskusiju

1. **N1, dvostruko trošenje novca.** Ima najveću posledicu i najvažniju pouku: `Wallet` je ispravno napisan i testiran, a sistem ipak nije bezbedan. Rešenje nosi pravi kompromis: oznaka verzije odbija i poštene kupce koji istovremeno kupuju od istog prodavca, a zaključavanje ih tera da čekaju.
2. **N2, dvostruki kupon.** Isti uzrok, ali drugačija odbrana. Zanimljivo je poređenje tri slična slučaja: greb-greb kartica je zaštićena namerno, poklon kartica slučajno, a kupon nikako. Pitanje za diskusiju: koje pravilo sme da čuva agregat, a koje mora baza?
3. **N3, ogroman iznos.** Potpuno drugačija vrsta: nema krađe ni trke, već jedan korisnik svojim ispravnim zahtevom onemogućava rad administratoru. Pokazuje da „veće od nule” nije cela validacija i zašto jedan loš red ne sme da obori celu listu.

N4 je dobra rezerva ako diskusija treba da ide ka proizvodnim odlukama, jer je tu ponašanje namerno, a pitanje je šta dugujemo kupcu.

## 6. Šta je dokazano pokretanjem

Sve što nije u ovom odeljku utvrđeno je samo čitanjem koda.

**N1.** Test `Simultaneous_purchases_of_a_tour_and_a_gift_card_cannot_spend_the_same_money` (`CheckoutCommandTests.cs`) radi nad PostgreSQL 18.3. Kupac ima 1000 EC i istovremeno kupuje turu i poklon karticu, svaku od 900 EC. Barijera zadržava čuvanje dok oba `DbContext`-a ne pročitaju stanje, pa ishod ne zavisi od sreće. Test je pao isto u svih 5 pokretanja.

Uzrok je proveren privremenim poređenjem, čiji je kod obrisan:

| Slučaj | Odgovori | Stanje | Dobijeno |
|---|---|---|---|
| Jedan za drugim | 204, 400 | 100 | 1 tura |
| Istovremeno | 204, 204 | 100 | 1 tura i 1 kartica |
| Istovremeno, uz `xmin` nad `Wallet` samo u testu | 500, 204 | 100 | 1 kartica |

**Migracija za `xmin`.** Isprobana je na privremenoj kopiji projekta. Bez migracije EF prijavljuje da se model promenio. Napravljena migracija u C# kodu sadrži `AddColumn("xmin")`, ali njen SQL samo upisuje red u istoriju migracija, bez `ALTER TABLE`. Da se aplikacija bez migracije ne bi podigla, sledi iz ponašanja `MigrateAsync`; to nije pokrenuto.

## 7. Obim ispravke za N1

**Odluka:** optimistički pristup sa `xmin`. Čitanjem je utvrđeno da sve komande koje menjaju novčanik idu kroz `SaveChangesAsync`. Nema direktnog SQL-a, `ExecuteUpdate` poziva ni okidača. Ko ubuduće doda `ExecuteUpdate` nad novčanikom, zaobilazi zaštitu.

1. **Verzija reda:** `xmin` nad `Wallet`, `TopUpRequest` i `WithdrawalRequest`, uz jednu migraciju napravljenu alatom. `AddColumn` se ne briše ručno. Zatvara N1, N7 i N9.
2. **Odgovor 409:** `ExceptionHandlingMiddleware` prevodi sudar verzija i grešku jedinstvenog indeksa (N10). Fajl je platformski i važi za sve module, pa je potreban dogovor. Predlog poruke: „Izmena nije sačuvana jer su se podaci u međuvremenu promenili. Osvežite stranicu i pokušajte ponovo.”
3. **Klijent:** korpa posle neuspele kupovine ponovo učitava podatke. Poruku sa servera već prikazuje.
4. **Testovi:** N1 test treba da traži baš 409, jer bi sada prošao i sa 500. Dodati test za N9.

**Nije u obimu:** N2, jer `Coupon` traži svoju oznaku verzije, i automatsko ponavljanje zahteva. Sudar može da pogodi i kupce koji istovremeno kupuju od istog prodavca. Ako 409 postane čest, prvo razmotriti ograničeno ponavljanje.

## Nije pokriveno

Ostali moduli, klijent, konfiguracija i kriterijumi 4–7. N2 i N3 još nisu provereni pokretanjem.
