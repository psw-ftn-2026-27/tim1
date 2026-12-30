# Modul Identity

Modul Identity je platformski modul zadužen za registraciju korisnika, prijavu i izdavanje JWT-a (JSON Web Token). Sastoji se od tri projekta. Projekat `Identity` sadrži sam modul, projekat `Identity.Contracts` njegov kontrakt prema ostalim modulima, a projekat `Identity.Tests` integracione testove. Studenti ovaj modul koriste kroz njegove krajnje tačke i kroz kontrakt, ali ga ne menjaju. Iz svojih modula smeju da referenciraju samo `Identity.Contracts`, nikako projekat `Identity`.

## Problem koji rešava

Skoro svaka krajnja tačka sistema mora da zna ko je prijavljeni korisnik. Podatak o korisniku je pri tome osetljiv, jer uz njega idu lozinka i uloge. Kada bi svaki modul sam vodio evidenciju korisnika, isti osetljivi podaci bi se ponavljali na više mesta i svaki tim bi morao da rešava iste bezbednosne probleme.

Zato o korisničkim nalozima brine jedan centralni modul. On proverava identitet korisnika pri prijavi i izdaje potpisan token u kome se nalaze identifikator korisnika, adresa elektronske pošte i uloge. Ostali moduli nikada ne pristupaju korisničkim nalozima. Prijavljenog korisnika poznaju samo preko vrednosti `UserId` koju kontroler čita iz tokena i prosleđuje aplikacionom sloju kao običan parametar.

Posao oko tokena podeljen je na dva mesta. Modul Identity izdaje token, a projekat `Host.Api` konfiguriše proveru tokena za sve pristigle zahteve. Zahvaljujući toj podeli, funkcionalni moduli o tokenima ne znaju ništa. Njima je dovoljan atribut `[Authorize]` na kontroleru i vrednost `UserId` iz zahteva.

## Odstupanje od strukture modula

Funkcionalni moduli imaju pet projekata, po jedan za svaki sloj. Modul Identity ima jedan projekat.

Podela na pet projekata postoji da bi štitila domenska pravila i granice između timova. Modul Identity nema domenska pravila koja bi štitio, jer čitavu logiku naloga, lozinki i uloga preuzima gotova biblioteka ASP.NET Core Identity. Nema ni granice između timova, jer modul u celosti pripada platformskom timu i nijedan drugi modul ga ne referencira. Pet projekata bi u ovoj situaciji bila nepotrebna apstrakcija. Ovaj modul ujedno prikazuje snagu modular monolit arhitekture, koja dozvoljava da pratimo različite arhitekture na nivou pojedinačnih modula.

## Elementi projekta Identity

Projekat je podeljen na tri direktorijuma koji odgovaraju slojevima funkcionalnog modula.

### Api

Sadrži klasu `IdentityController` sa sledećim krajnjim tačkama:

- `POST /api/identity/register` prima korisničko ime, adresu i lozinku, pravi nalog, dodeljuje mu ulogu `explorer`, šalje mejl sa linkom za potvrdu adrese i vraća token.
- `POST /api/identity/login` prima korisničko ime ili adresu elektronske pošte i lozinku i vraća token. Tekst sa znakom `@` traži se kao adresa, jer korisničko ime taj znak nema; tako se i nalozi napravljeni pre uvođenja korisničkih imena prijavljuju adresom.
- `POST /api/identity/email-confirmation` prima identifikator korisnika i token iz linka i potvrđuje adresu.
- `POST /api/identity/email-confirmation/resend` šalje prijavljenom korisniku nov link.
- `POST /api/identity/token` izdaje prijavljenom korisniku nov token prema trenutnom stanju naloga.
- `POST /api/identity/password/forgot` prima email adresu i, ako nalog postoji, šalje link za novu lozinku. Odgovor je uvek 204, pa se iz njega ne vidi ko je registrovan.
- `POST /api/identity/password/reset` prima identifikator korisnika, token iz linka i novu lozinku i postavlja je.
- `POST /api/identity/invitation/accept` prima identifikator korisnika, token iz pozivnice i prvu lozinku ugostitelja.

Registracija, prijava, potvrda adrese, oporavak lozinke i prihvatanje pozivnice su javni, jer im pristupaju korisnici koji nemaju token. Link iz mejla se može otvoriti i u browseru u kome niko nije prijavljen. Kontroler direktno koristi klasu `UserManager` iz biblioteke ASP.NET Core Identity, koja vrši ulogu aplikacionog servisa.

Sadrži i klasu koja definiše metodu `AddIdentityControllers` kojom `Host.Api` uključuje kontrolere ovog projekta, po istom obrascu kao kod funkcionalnih modula.

### Core

Sadrži klase koje opisuju korisnika i token. Klasa `ApplicationUser` predstavlja korisnika i nasleđuje gotovu klasu `IdentityUser`. Dodaje joj samo polje `RegisteredAt`, vreme registracije. Prazno polje znači da je nalog napravljen pre uvođenja potvrde adrese. Klasa `JwtSettings` sadrži podešavanja tokena koja se čitaju iz konfiguracije, poput ključa za potpisivanje i roka važenja. Klasa `JwtTokenFactory` od korisnika i njegovih uloga pravi potpisan token. Token nosi identifikator korisnika u polju `sub`, adresu elektronske pošte u polju `email`, korisničko ime u polju `name`, oznaku `email_verified` (`true` kada je adresa potvrđena) i po jedno polje za svaku ulogu.

Klasa `EmailConfirmation` šalje link za potvrdu adrese i potvrđuje nalog kada se link vrati. Token u linku pravi i proverava biblioteka ASP.NET Core Identity. Važi 24 sata i samo dok se ne promeni `SecurityStamp` korisnika. Zato slanje novog linka menja `SecurityStamp`, pa raniji linkovi prestaju da važe. Šablon mejla je `Emails/ConfirmEmail.html`, a šalje se kroz deljeni servis iz `Shared/Shared.Infrastructure/Email/`. Klasa `UnconfirmedAccountRemoval` briše naloge koji nisu potvrđeni u roku od 7 dana od registracije.

Klasa `PasswordReset` šalje link za novu lozinku i postavlja je kada se link vrati. Token pravi klasa `PasswordResetTokenProvider`, poseban dobavljač tokena sa rokom od 1 sata, jer podrazumevani dobavljač ima jedan rok za sve namene, a potvrda adrese traži 24 sata. Postavljanje lozinke menja `SecurityStamp`, pa iskorišćen link i svi raniji prestaju da važe. Uspešan oporavak potvrđuje i adresu, jer je link stigao na nju. Posle promene korisniku stiže mejl o promeni. Šabloni su `Emails/ResetPassword.html` i `Emails/PasswordChanged.html`.

Klasa `VenueInvitation` otvara nalog ugostitelju čiju je prijavu administrator prihvatio (modul Hospitality). Nalog dobija ulogu `venue` i nema lozinku, a vlasnik je postavlja sam, linkom iz mejla. Tako lozinka nikada ne putuje mejlom. Token pravi `VenueInvitationTokenProvider` sa rokom od 7 dana. Nov link i postavljena lozinka menjaju `SecurityStamp`, pa raniji linkovi prestaju da važe. Prva lozinka ujedno potvrđuje adresu. `UnconfirmedAccountRemoval` preskače naloge bez lozinke, inače bi obrisao ugostitelja koji još nije otvorio link. Šablon je `Emails/VenueInvitation.html`.

Korisnik sa nepotvrđenom adresom može da se prijavi. Krajnje tačke drugih modula koje to zahtevaju odbijaju ga pravilom `[Authorize(Policy = AuthorizationPolicies.ConfirmedEmail)]` iz `Shared.Api`, koje proverava oznaku `email_verified` u tokenu. Danas ga nose naplata korpe (Payment), nov komentar na blogu i objava bloga (Social). Odbijen zahtev dobija 403 sa naslovom „Potvrdite email adresu da biste nastavili.“ (`ConfirmedEmailResultHandler` u `Host.Api`), koji frontend prikazuje kao i svaku drugu grešku. Test odbijanja koristi `Factory.CreateClientWithUnconfirmedEmailFor(userId, role)`.

Klasa `UsernameRules` opisuje kakvo može da bude korisničko ime: 3 do 20 slova bez dijakritika, cifara, donjih crta i tačaka. Bez znaka `@` ime ne može da liči na adresu. Pravilo se proverava pri registraciji, promeni imena i otvaranju naloga ugostitelju. Nalozi napravljeni pre uvođenja korisničkih imena imali su adresu kao ime, pa im metoda `FromEmail` pravi ispravno ime od dela adrese ispred `@`: briše nedozvoljene znakove, skraćuje ime na 20 znakova, a imenu kraćem od 3 znaka dodaje prefiks `user_`. Jedinstvenost imena, bez obzira na velika i mala slova, proverava sama biblioteka ASP.NET Core Identity.

Ovde su i DTO klase koje krajnje tačke primaju i vraćaju. Klase `RegisterDto` i `LoginDto` opisuju zahteve, a klasa `AccessTokenDto` odgovor sa tokenom.

### Infrastructure

Sadrži pristup bazi i uključivanje modula u aplikaciju. Klasa `IdentityModuleDbContext` nasleđuje gotov kontekst biblioteke ASP.NET Core Identity i smešta njegove tabele u šemu `identity`, po pravilu da svaki modul ima svoju šemu. Direktorijum `Migrations` sadrži migracije te šeme.

Metoda `AddIdentityModule` registruje sve delove modula i jedino je mesto koje `Host.Api` poziva pored metode `AddIdentityControllers`. Klasa `IdentityModuleInitializer` se izvršava pri pokretanju aplikacije. Ona primenjuje migracije i upisuje uloge `administrator`, `explorer` i `venue` ako već ne postoje, pa aplikacija posle pokretanja uvek ima spremnu šemu i uloge. Uz to označava kao potvrđene sve naloge bez vremena registracije, jer su napravljeni pre uvođenja potvrde adrese. Nalozima čije ime sadrži `@` jednokratno dodeljuje ime iz `UsernameRules.FromEmail`, a zauzetom imenu dodaje najmanji slobodan broj. Drugo pokretanje ne nalazi nijedan takav nalog. Demo nalozi se prave kao potvrđeni, sa imenima `admin1`, `admin2` i `explorer1` do `explorer3`.

Klasa `UnconfirmedAccountsCleanup` u direktorijumu `Cleanup` je pozadinski servis. Pri pokretanju i zatim jednom dnevno poziva `UnconfirmedAccountRemoval`, po istom obrascu kao čišćenje u modulu Notifications.

## Projekat Identity.Contracts

Sadrži interfejs `IIdentityApi` kroz koji ostali moduli saznaju i menjaju imena korisnika, a da ne dodiruju korisničke naloge. Metoda `SearchUsersAsync` prima tekst, broj strane i veličinu strane, pa vraća jednu stranu korisnika i ukupan broj pronađenih. Prazan tekst vraća sve korisnike, a svaki drugi tekst sužava rezultate na korisnike čije korisničko ime sadrži taj tekst, bez obzira na velika i mala slova. Metoda `GetUsersAsync` prima skup identifikatora i vraća korisnike koje nađe, a nepoznate identifikatore izostavlja bez greške. Metoda `GetEmailAsync` vraća adresu korisnika ili `null` za nepostojećeg, za module koji korisniku šalju mejl. Metoda `GetAdministratorIdsAsync` vraća identifikatore administratora, da bi modul mogao da ih obavesti. Metoda `ChangeUsernameAsync` menja korisničko ime naloga. Odbija ime koje ne poštuje `UsernameRules` i ime koje već ima drugi nalog, bez obzira na velika i mala slova. Isto ime ne menja ništa, a korisnik sme da promeni samo veličinu slova u svom imenu. `SecurityStamp` ostaje isti, pa linkovi već poslati mejlom i dalje važe. Ko sme da promeni ime proverava modul koji metodu poziva. Metode `CreateVenueAccountAsync` i `SendVenueInvitationAsync` otvaraju nalog ugostitelju i šalju mu pozivnicu. Identifikator naloga bira pozivalac, pa ponovljen poziv ne pravi drugi nalog. Ime za prikaz je korisničko ime, nikada adresa.

Korisnika opisuje `IdentityUserDto` sa identifikatorom i imenom za prikaz, a stranu `IdentityUserPageDto`. Kontrakt implementira klasa `IdentityApi` u projektu `Identity`, jer modul nema aplikacioni sloj. Projekat ne referencira ništa, a ostali moduli smeju da referenciraju samo njega.

## Projekat Identity.Tests

Projekat sadrži integracione testove koji šalju prave HTTP zahteve krajnjim tačkama registracije i prijave i proveravaju odgovore, uključujući sadržaj vraćenog tokena. Ovo je jedini projekat koji te dve krajnje tačke testira, jer su jedino ovde one predmet testa. Testovi ostalih modula prijavljenog korisnika dobijaju direktno od test infrastrukture, bez prolaska kroz modul Identity.

Početni podaci ovog projekta imaju jednu posebnost. U funkcionalnim modulima početni podaci nastaju pozivom domenskih konstruktora. Korisnički nalog se u pravom radu pravi kroz klasu `UserManager`, koja usput računa heš lozinke i normalizovane kolone. Mehanizam za vraćanje baze na početno stanje upisuje redove direktno u bazu i taj korak zaobilazi, pa klasa `UserSeed` te vrednosti popunjava sama. Identifikator korisnika dolazi iz klase `WellKnownUsers`, tako da testovi svih modula govore o istim korisnicima.
