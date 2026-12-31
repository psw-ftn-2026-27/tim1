# Analiza testova modula Payment

Stanje: grana `payment/nagrade-autora`, commit `591effa`, 30.12.2026.
Polazno pokretanje: **498/498 testova prolazi** (59 s). Brojevi linija u nalazima odnose se na ovaj commit.

**Posle analize zatvorene su rupe M1 i M2** (vidi „Rešenje za M1“ i „Rešenje za M2“); izmene su komitovane na grani `payment/test-automatskog-odobravanja`.

Kriterijumi 2–7 provereni su čitanjem. Kriterijum 1 proveren je sa pet ručnih mutacija (M1–M5): **3 uhvaćene, 2 preživele**.

Putanje testova su relativne u odnosu na `backend/Modules/Payment/Payment.Tests/`, a produkcione u odnosu na `backend/Modules/Payment/`.

Napomena o pristrasnosti: testove i seed-ove za grebanje kartica pisao je Claude, koji je radio i ovu analizu.

Ozbiljnost:

- **Kritična**: greška u novcu može proći neopaženo.
- **Visoka**: važno ponašanje nema zaštitu ili cela grupa testova može nasumično da padne.
- **Srednja**: rupa u zaštiti sa ograničenom posledicom.
- **Niska**: krhkost ili doslednost.

## Zaključak

Domenska pravila su uglavnom dobro zaštićena: granice su temeljne za premium pretplatu, poklon karticu, nagrade i savetnika za potražnju, a nijedan test ne proverava tekst izuzetka. Mutacije su potvrdile da prodaja uz poklon karticu, jednokratnost kupona i lični kupon imaju zaštitu. Potvrdile su i dve rupe: odobrena dopuna može da ne uplati novac, a plaćanje celog salda može da prestane da radi, i svih 498 testova i dalje prolazi.

Ostale slabosti su uglavnom van domena: automatsko odobravanje dopune, obaveštenja posle odluke administratora, logika na strani čitanja (potražnja, nagrade, kartica za grebanje) i jedan seed koji zavisi od brzine računara.

## Kriterijum 1: ručne mutacije

Svaka mutacija primenjena je posebno, projekat je izgrađen, pušten je ceo `Payment.Tests` (263 jedinična i 235 integracionih), a fajl vraćen preko `git checkout`. Mutacija je uhvaćena samo ako je pad posledica promenjenog pravila. Nijedan pad nije potekao od seed-a `ExpiredCoupon` ni od okruženja. Posle M1–M5 kod je ponovo izgrađen: 498/498 prolazi.

| # | Pravilo | Mutacija | Palo | Ishod |
|---|---|---|---|---|
| M1 | Automatski odobrena dopuna uplaćuje novac | `WalletFundingService.cs:60`: obrisano `wallet.Deposit(request.Amount);` | 0 | **preživela** |
| M2 | Kupac sme da potroši ceo saldo | `Wallet.cs:81`: `>` → `>=` | 0 | **preživela** |
| M3 | Prodavac dobija punu cenu i uz poklon karticu | `CartCheckout.cs:98`: `itemPrice` → `itemPrice - cardShare` | 2 | uhvaćena |
| M4 | Kupon se troši samo jednom | `Coupon.cs:63`: obrisano `UsedAt = now;` | 6 | uhvaćena |
| M5 | Tuđi lični kupon ne može da se iskoristi | `Coupon.cs:69`: uslov zamenjen sa `false` | 3 | uhvaćena |

### M1: preživela (kritično)

Zahtev dobija status „odobren“ i korisniku stiže obaveštenje da je novčanik dopunjen, a novac ne stiže. Nijedan integracioni test ne prolazi granu automatskog odobravanja, a jedinični testovi proveravaju samo `TopUpAutoApproval.CanApprove`, ne i šta servis uradi posle. Isti poziv kod ručnog odobravanja (`WalletRequestReviewService.cs`) je druga linija koda i ovom mutacijom nije proveravan.

### Rešenje za M1

Dodat je integracioni test `Top_up_that_meets_every_condition_is_approved_by_the_system_and_paid_into_the_wallet` (`Integration/WalletFunding/WalletFundingCommandTests.cs`). Proverava odgovor, status i odluku u bazi (`System`, rizik `Low`), raspoloživi i rezervisani saldo, tačno jednu novu transakciju `TopUp` i tačno jedno novo obaveštenje.

Zašto ranije nijedan test nije došao do uplate: automatsko odobravanje traži novčanik sa istorijom od bar 7 dana, a sve transakcije u seed-u nastajale su u trenutku pokretanja.

- **Seed:** novčanik sa uplatom od 200 staroj 8 dana i tri dopune po 100 koje je odobrio administrator.
- **Produkcioni kod:** `Wallet.Deposit` i konstruktor `Transaction` primaju opcioni trenutak uplate. Bez njega se uzima trenutno vreme, kao i ranije, pa se postojeći pozivi ne menjaju. Model baze je isti (`has-pending-model-changes` ne nalazi izmene).

| Provera | Rezultat |
|---|---|
| Ispravan kod | Payment 499/499, novi test prolazi |
| M1 (obrisan `Deposit`) | pada samo novi test: saldo 200 umesto 250 |
| Dupla uplata (dva poziva `Deposit`) | pada samo novi test: saldo 300 umesto 250 |
| Posle vraćanja koda, celo rešenje | 2104/2104 |

Ostaje otvoreno:

- Test pokriva jedan zahtev. Zaštita od istovremenih izmena novčanika (concurrency token) nije nađena, pa bi dva istovremena zahteva možda mogla da prođu limit od 100. To nije provereno.
- Uplata posle ručnog odobravanja (`WalletRequestReviewService`) je druga putanja i nije mutirana.
- Obaveštenja posle odluke administratora i dalje nisu proverena (kriterijum 3).

### M2: preživela (visoko)

Kupac čiji je saldo jednak ceni ne može da kupi. `Unit/Wallets/WalletTests.cs:192-199` proverava samo iznos veći od salda (5000 na 4000), a nijedan test ne plaća tačno ceo saldo.

Predlog testa: novčanik sa 1200, `PayFor` od 1200, saldo je 0.

### Rešenje za M2

Dodat je jedinični test `Payment_of_the_whole_available_balance_is_accepted` (`Unit/Wallets/WalletTests.cs`). Novčanik ima 4000 raspoloživo i 1000 rezervisano, a plaća se 4000. Test proverava da je raspoloživi saldo 0, da je rezervisani ostao 1000 i da postoji tačno jedna transakcija `Purchase` od 4000. Produkcioni kod nije menjan.

| Provera (31.12.2026.) | Rezultat |
|---|---|
| Ispravan kod | Payment 500/500, novi test prolazi |
| M2 (`>` → `>=` u `Wallet.PayFor`) | 499/500, pada samo novi test: „A payment cannot exceed the available balance.“ |
| Posle vraćanja koda | Payment 500/500 |

Povlačenje celog raspoloživog iznosa (`ReserveForWithdrawal`) i dalje nije testirano.

### M3: uhvaćena (2 pada)

| Test | Zašto je pao |
|---|---|
| `Unit/Purchases/CartCheckoutTests.cs:171` `Gift_card_lowers_only_what_the_buyer_pays...` | Prodavac dobio 200 umesto 1200. |
| `Integration/Checkout/CheckoutCommandTests.cs:186` `Cart_bought_with_a_coupon_and_a_gift_card...` | Saldo prodavca 668 umesto 768. |

### M4: uhvaćena (6 padova, od toga 3 direktna)

Direktni, proveravaju samo pravilo da potrošen kupon ostaje potrošen:

| Test | Zašto je pao |
|---|---|
| `Unit/Coupons/CouponTests.cs:68` `Used_coupon_cannot_be_used_again` | Drugo trošenje nije odbijeno. |
| `Unit/Purchases/CartCheckoutTests.cs:193` `Coupon_lowers_the_price...` | `UsedAt` je ostao prazan posle kupovine. |
| `Integration/Checkout/CheckoutCommandTests.cs:194` `Cart_bought_with_a_coupon_and_a_gift_card...` | `UsedAt` u bazi je prazan posle kupovine. |

Posredni: seed pravi „iskorišćen kupon“ pozivom iste mutirane metode `Use`, pa kupon u bazi nije ni bio iskorišćen.

| Test | Zašto je pao |
|---|---|
| `Integration/Checkout/CheckoutCommandTests.cs:259` `Used_coupon_stops_the_purchase...` | 204 umesto 400. |
| `Integration/Checkout/CheckoutQueryTests.cs:69` `Used_coupon_the_cart_remembers...` | 200 umesto 400. |
| `Integration/ScratchCards/ScratchCardsQueryTests.cs:23` `Todays_card_is_shown...` | Status `Valid` umesto `Used`. |

Ovi padovi jesu posledica promenjenog pravila, ali ne dokazuju da bi ti testovi uhvatili grešku u samom odbijanju. Mutacija je uhvaćena i bez njih.

### M5: uhvaćena (3 pada)

| Test | Zašto je pao |
|---|---|
| `Unit/Coupons/CouponTests.cs:47` `Coupon_made_for_one_user_refuses_another` | Izuzetak nije bačen. |
| `Integration/Checkout/CheckoutCommandTests.cs:80` `Coupon_made_for_another_user_is_refused...` | Kupovina prošla (204 umesto 400). |
| `Integration/ShoppingCarts/ShoppingCartCommandTests.cs:221` `Coupon_made_for_another_user_is_not_remembered...` | Kupon upamćen u korpi (204 umesto 400). |

## Kriterijum 2: pravi nivo testa

| Ozb. | Mesto | Problem | Predlog |
|---|---|---|---|
| Visoka | `Integration/DemandAnalytics/DemandAnalyticsQueryTests.cs:31-48`; `Payment.Infrastructure/Persistence/Products/ProductReadRepository.cs:183-185` | Prozori od 14 i 30 dana (ustaljeni dodavači, skorašnje i ranije kupovine) postoje samo u upitu i nijedan test ih ne proverava. `Assessment`, `PotentialRevenue` i `Conversion` iz odgovora nigde se ne proveravaju. | Integracioni testovi upita sa seed redovima sa obe strane svake granice, i jedan koji proverava procenu u odgovoru. |
| Visoka | `Payment.Infrastructure/Persistence/ScratchRewards/ScratchRewardReadRepository.cs:42-45` | Status nagrade na listi autora (povučena, zakazana, u toku, završena) računa se u upitu, a `GET /scratch-rewards` nema nijedan test. | Dodati `ScratchRewardsQueryTests`. |
| Srednja | `Payment.Infrastructure/Persistence/ScratchRewards/ScratchRewardReadRepository.cs:57-64` | Upit ponavlja pravilo izvlačenja („mirrors ScratchCardDraw“), a testiran je samo filter „sopstvena tura“ (`Integration/ScratchCards/ScratchCardsQueryTests.cs:63-70`). Filteri za kupljenu turu, povučenu i potrošenu nagradu nisu testirani, pa se dve kopije pravila mogu razići. | Po jedan test upita za svaki filter. |
| Srednja | `Integration/BaseIntegrationTest.cs:17-21`; `Payment.Application/ScratchCards/ScratchCardsQueries.cs:29-33` | Testovima je danas uvek dan grebanja, pa se ponašanje van tog dana ne testira: prazna ponuda i prikaz ranijeg važećeg kupona (`GetLatestValidCouponAsync`). | Posebna fabrika sa drugim danom grebanja i seed sa karticom od ranijeg datuma. |
| Niska | `Payment.Application/WalletRequestReview/WalletRequestReviewQueries.cs:79-85` | Pravilo redosleda zahteva živi u upitnoj klasi, pa se može testirati samo kroz bazu. Razrešenje jednakog rezultata (stariji zahtev prvi) nije testirano. | Izdvojiti redosled u domen i pokriti jediničnim testom. |

## Kriterijum 3: stanje u bazi i posledice

| Ozb. | Mesto | Problem | Predlog |
|---|---|---|---|
| ~~Kritična~~ **Rešeno** | `Integration/WalletFunding/WalletFundingCommandTests.cs` (ceo fajl); `Payment.Application/WalletFunding/WalletFundingService.cs:57-72` | Nema integracionog testa u kome sistem sam odobri dopunu. Uplata u novčanik, zapis odluke i obaveštenje nisu provereni. Jedinični testovi pokrivaju samo odgovor `CanApprove`. | Seed novčanika sa istorijom od 7 dana i 3 odobrenja, zatim test koji proverava status, saldo, transakciju i obaveštenje. Za istoriju treba videti kako seed može da zada stariji datum transakcije. |
| Visoka | `Integration/WalletRequestReview/WalletRequestReviewCommandTests.cs:20, 49, 74, 103` | Nijedna od četiri odluke ne proverava da je vlasnik dobio obaveštenje, iako to `backend/AGENTS.md` traži. Jedina provera (`:176-196`) utvrđuje da obaveštenja *nema*, pa prolazi i ako se nikada ne šalju. | U svaki od četiri testa dodati poređenje broja obaveštenja, kao u `GiftCardsCommandTests.cs:28-38`. |
| Niska | `Integration/ScratchCards/ScratchCardsCommandTests.cs:77-84` | Odbijanje nepotvrđene adrese ne proverava da kartica i kupon nisu nastali. | Dodati proveru broja kartica i kupona. |
| Niska | `Integration/Checkout/CheckoutCommandTests.cs:50-86` | Test tuđeg kupona proverava samo novčanike, ne i kupovine i `UsedAt` kupona. | Dodati obe provere. |

## Kriterijum 4: odbijanja

Većina kontrolera ima `[Authorize]` na klasi, pa jedan test uloge čuva atribut za sve akcije. Zato su niže ocenjene akcije koje nemaju sopstveni test, ali dele atribut sa testiranim.

| Ozb. | Mesto | Šta nedostaje | Predlog |
|---|---|---|---|
| Visoka | `Payment.Api/ScratchRewardsController.cs` (`GET` lista i `GET offer`) | Nema **nijednog** testa, ni uspešnog ni odbijenog. Nije proveren filter po vlasniku, pa bi autor mogao da vidi tuđe nagrade. | Test „vidi samo svoje“ i test uloge. |
| Srednja | `Payment.Api/GiftCardsController.cs` (`GET recipients/{recipientId}`) | Nema nijednog testa, uključujući 404 za nepostojećeg korisnika. | Uspešan i 404 test. |
| Srednja | `Payment.Application/ShoppingCarts/ShoppingCartService.cs:84-90, 105-108` | Primena i uklanjanje kupona: nema testa za nepostojeći kod (404) ni za kupca bez korpe (404). | Po jedan test. |
| Srednja | `Payment.Application/Checkout/CheckoutService.cs:69-72` | Kupovina bez korpe (404) nije testirana. | Jedan test. |
| Niska | `Integration/Checkout/CheckoutQueryTests.cs`, `GiftCards/GiftCardsQueryTests.cs`, `PremiumSubscriptions/PremiumSubscriptionsQueryTests.cs`, `WalletFunding/WalletFundingQueryTests.cs`, `Wishlists/WishlistQueryTests.cs` | Nema nijednog testa anonimnog korisnika ni pogrešne uloge. | Po jedan test uloge u svakoj klasi. |
| Niska | `Integration/ShoppingCarts/ShoppingCartCommandTests.cs:227-257` | `PUT` i `DELETE cart/coupon` nemaju test anonimnog korisnika, a `DELETE` ni test uloge. | Dopuniti. |

## Kriterijum 5: granice

| Ozb. | Mesto | Netestirana granica | Predlog |
|---|---|---|---|
| Visoka | `Unit/Wallets/WalletTests.cs:192-199`; `Wallet.cs:81, 43` | Povlačenje **celog** raspoloživog iznosa (za plaćanje, poklon karticu i pretplatu test postoji). | Test: iznos jednak saldu prolazi. |
| Srednja | `Unit/Wallets/WalletTests.cs`; `Wallet.cs:27, 61, 108` | Isplata i vraćanje preko rezervisanog iznosa, kao i uplata nule, nisu testirani. | Po jedan test odbijanja. |
| Srednja | `Unit/Coupons/CouponTests.cs:34-37`; `Unit/ScratchRewards/ScratchCalendarTests.cs:30-31`; `Coupon.cs:93` | Sam trenutak isteka kupona. Test ide do 22:59:00, a kupon ističe u 22:59:59. | `StatusAt(ExpiresAt)` je `Valid`, a otkucaj posle `Expired`. |
| Srednja | `Unit/Requests/WalletRequestRiskAssessorTests.cs:53-90`; `WalletRequestRiskAssessor.cs:15-17` | Pragovi rizika (odnos iznosa 1 i 5, 30 dana) nisu vezani ni za jedan jedinični test, a od rizika zavisi automatsko odobravanje. | `[Theory]` za doprinos na 1, 5 i 30 dana. |
| Niska | `Unit/Coupons/CouponTests.cs:11-20`; `Unit/Promotions/PromotionTests.cs:26-35` | Odbijaju se 0 i 101, a prihvatanje ivičnih 1 i 100 nije provereno (kupon 100 pokriva `CartPricingTests.cs:234-243`). | `[Theory]` kao `ScratchRewardTests.cs:29-38`. |
| Niska | `Unit/Requests/TopUpAutoApprovalTests.cs:147-158` | Prozor od 24 h testiran je na 24 h i 1 minut, ne na samoj ivici. | Slučaj tačno na 24 h. |

## Kriterijum 6: sat i kalendar

| Ozb. | Mesto | Problem | Predlog |
|---|---|---|---|
| Visoka | `Integration/Seeds/ScratchCardSeed.cs:47-51`; `Coupon.cs:41` | `ExpiredCoupon` se pravi sa rokom `UtcNow + 1 ms`, a konstruktor ponovo čita sat. Ako između prođe više od 1 ms (npr. pauza sakupljača smeća), baca izuzetak u statičkoj inicijalizaciji i **padaju svi integracioni testovi**. | Dati `Coupon` konstruktor sa parametrom `now`, kao što ga ima `Promotion.cs:32` (izmena produkcionog koda). |
| Niska | `Integration/BaseIntegrationTest.cs:19`; `Integration/Seeds/ScratchRewardSeed.cs:36` | Dan grebanja i seed određuju se jednom po pokretanju. Ako pokretanje pređe ponoć u Srbiji, testovi grebanja padaju. | Prihvatiti i dokumentovati, ili dati aplikaciji zamenljiv sat. |
| Niska | `Integration/WalletRequestReview/WalletRequestReviewQueryTests.cs:37-40` | Očekivani nivo „srednji“ važi jer je rezultat za dlaku ispod praga, zavisno od vremena proteklog od seed-a. | Izabrati seed vrednosti dalje od praga. |
| Niska | `Integration/DemandAnalytics/DemandAnalyticsQueryTests.cs:61-63` | Pada ako se ponoć po UTC dogodi između pravljenja seed-a i zahteva. | Očekivani dan uzeti iz seed kupovine. |
| Niska | `Unit/Requests/SimilarRequestFinderTests.cs:87-89` | `Thread.Sleep(10)` da bi se dva trenutka razlikovala. | Zadati vreme odluke (`RequestDecision.BySystem` ga prima, `ByAdministrator` ne). |

## Kriterijum 7: otpornost na refaktorisanje

| Ozb. | Mesto | Problem | Predlog |
|---|---|---|---|
| Srednja | `Integration/ProductCatalog/ProductCatalogQueryTests.cs:134-136, 218-219, 237-238` | Tačan spisak i broj proizvoda iz seed-a. Nov proizvod obara test bez promene koda. | `Contain` i `NotContain`, ili očekivanje izvesti iz `ProductSeed.All`. |
| Niska | `Integration/ProductCatalog/ProductCatalogQueryTests.cs:161` | `Items.Last()` zavisi od abecednog reda imena dve ture bez popusta. | Proveriti da su sve ture bez popusta iza tura sa popustom. |
| Niska | `Integration/Coupons/CouponsCommandTests.cs:30-32, 53`; `ScratchRewards/ScratchRewardsCommandTests.cs:34`; `Promotions/PromotionsCommandTests.cs:38, 78` | Nov red se prepoznaje po procentu ili isključivanjem poznatih seed redova. | Uporediti identifikatore pre i posle akcije. |
| Niska | `Integration/WalletRequestReview/WalletRequestReviewQueryTests.cs:47` | Proverava tekst za korisnika („Korisnik nema istoriju“). | Proveriti nivo rizika i da razlog nije prazan. |
| Niska | `Unit/ScratchCards/ScratchCardDrawTests.cs:100-111` | Lažni `Random` vezuje test za poziv `Next(int)` i redosled nagrada. | Prihvatljivo, ali zapisati kao svesnu zavisnost. |
| Niska | `Integration/ProductCatalog/ProductCatalogQueryTests.cs:283` | Ime kaže „finds nothing“, a test očekuje izuzetak. | Preimenovati. |

## Predloženi redosled popravki

1. ~~Automatsko odobravanje dopune, integracioni test (M1).~~ Urađeno.
2. ~~Plaćanje celog salda, jedinični test (M2).~~ Urađeno.
3. Seed `ExpiredCoupon`.
4. Obaveštenja posle odluke administratora.
5. Testovi upita za nagrade autora i potražnju.
6. Ostale granice novčanika i isteka kupona.
