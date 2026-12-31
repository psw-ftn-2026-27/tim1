# Modul Hospitality

Platformski modul za saradnju sa ugostiteljskim objektima. Vlasnik objekta šalje prijavu bez naloga, administrator je prihvata ili odbija, a prihvaćen ugostitelj dobija nalog i vidi svoj objekat.

## Tok

1. Posetilac popunjava formu na `/hospitality/apply`. `PartnershipApplyingService` čuva prijavu, šalje mejl potvrde i obaveštava administratore.
2. Administrator otvara prijavu na `/hospitality/admin/applications` i odlučuje. Odluka je konačna.
3. Odbijanje šalje obrazloženje mejlom. Prihvatanje otvara nalog i objekat i šalje pozivnicu.
4. Ugostitelj linkom iz pozivnice postavlja lozinku i na `/hospitality` vidi svoj objekat.

## Prihvatanje i dva modula

Nalog pripada modulu Identity, sa kojim Hospitality nema zajedničku transakciju. Zato je redosled u `PartnershipReviewService.AcceptAsync` bitan:

1. `application.Accept` odbija već obrađenu prijavu, pre nego što nastane nalog.
2. `CreateVenueAccountAsync` pravi nalog čiji je ID jednak ID-ju prijave.
3. Prijava i objekat se čuvaju zajedno.
4. `SendVenueInvitationAsync` šalje link.

Ako treći korak ne uspe, prijava ostaje na čekanju, a administrator je ponovo prihvata. Identity tada nalazi isti nalog i ne pravi drugi. Pri tome ostaje prvo uneto korisničko ime.

## Javna forma

Prijavu može da pošalje svako, a ona šalje mejl na adresu koju niko nije proverio. Zato:

- broj zahteva sa jedne mrežne adrese je ograničen (`RateLimitPolicies.PublicForm`);
- mejl potvrde ne ponavlja ništa što je podnosilac uneo, da forma ne bi prenosila tuđ tekst;
- jedna adresa ima najviše jednu prijavu na čekanju, što čuva i filtrirani jedinstveni indeks u bazi.

## Demo podaci

U razvojnom okruženju `HospitalityModuleInitializer` pri pokretanju upisuje tri izmišljena objekta sa kojima platforma već sarađuje: restoran u Beogradu, smeštaj u Sremskoj Mitrovici i kafić u Rumi. Upisuju se jednom, i u bazu u kojoj već ima prijava.

Nalozi demo ugostitelja nemaju lozinku. Da biste se prijavili kao neki od njih, kao administrator otvorite njegovu prijavu, kliknite „Pošalji nov link“ i u Mailpitu postavite lozinku.

## Ograničenja

- Ako dva administratora istovremeno odluče o istoj prijavi, važi poslednja sačuvana odluka.
- Ugostitelji se pojavljuju u pretrazi korisnika (`SearchUsersAsync`) i mogu da pozovu akcije koje traže samo prijavu, bez određene uloge.
- Kada aplikacija bude iza proxy servera, treba podesiti prosleđivanje adresa. Bez toga svi posetioci dele jedno ograničenje.

## Kontrakt

`IHospitalityApi` daje drugim modulima podatke o objektima: `GetVenueByOwnerAsync` vraća objekat jednog vlasnika, `GetVenuesAsync` više objekata po njihovim ID-jevima, a `GetAllVenuesAsync` sve objekte, poređane po nazivu.

Svaki objekat (`VenueInfoDto`) nosi ID, vlasnika, naziv, vrstu, adresu, koordinate i kapacitet po satu, odnosno koliko turista sa tura objekat prima po satu. Kapacitet je `null` kada ga vlasnik nije uneo, a 0 kada objekat trenutno ne prima turiste sa tura. Kontrakt ne sadrži telefon, jer ga nijedan modul nije tražio.
