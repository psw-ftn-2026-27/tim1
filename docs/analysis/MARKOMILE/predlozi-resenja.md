# Predlozi rešenja (prilog)

Opisi, ne izmene koda. Svaka izmena je u vlasništvu označenog tima; stavke uz `Host.Api`,
`appsettings*`, `Identity` i `*.Infrastructure` su platformske i rešavaju se dogovorom sa
platformskim timom. Redosled po prioritetu.

## 1. Novčanik: kontrola konkurentnosti (Payment tim)

Cilj: dve istovremene izmene istog novčanika ne smeju obe da prođu.

Dve mogućnosti, bira se jedna i primeni dosledno na sve puteve koji menjaju `Wallet`
(kupovina poklon-kartice, checkout, dopuna, isplata, pretplata):

- **Optimistička blokada (preporuka, najmanja izmena).** Dodati `Wallet`-u token konkurentnosti u
  `Payment.Infrastructure/Persistence/Wallets/WalletConfiguration.cs`, npr. PostgreSQL `xmin`:
  `builder.UseXminAsConcurrencyToken();`. Tada drugo čuvanje istog reda baca
  `DbUpdateConcurrencyException`. Servis taj izuzetak hvata i vraća čist odgovor (409 / poruka
  „pokušajte ponovo"), umesto sadašnjeg `500`.
- **Pesimistička brava, po uzoru na druge module.** Uvesti `WithWalletLockAsync(ownerId, …)` u
  repozitorijum i obmotati telo servisa, isto kao
  `Games.Infrastructure/.../Quests/QuestRepository.cs:33` (`FOR UPDATE`) ili
  `Exploration.Infrastructure/.../TourExecutions/TourExecutionRepository.cs:43`
  (`pg_advisory_xact_lock`).

Napomena: isti token/brava rešava i bučne `500` iz sumnji (paralelni checkout/top-up).

## 2. Ograničenje broja prijava (platformski tim, uz Identity)

- U `Host.Api` definisati politiku brzine za prijavu (npr. nekoliko pokušaja u minuti po IP adresi,
  po uzoru na postojeći `PublicForm` u `Host.Api/PublicFormRateLimit.cs`) i dodati je kao novu
  stavku u `Shared.Api/RateLimitPolicies.cs`.
- Označiti `login` (i `password/forgot`) u `IdentityController` tom politikom. Razmotriti i
  privremeno zaključavanje naloga posle više neuspeha (ASP.NET Identity to podržava preko
  `MaxFailedAccessAttempts`/`Lockout`).

## 3. Poništavanje i trajanje tokena (platformski tim, Identity)

- U token uneti sigurnosni pečat naloga (`SecurityStamp`) kao zahtev (claim) u
  `JwtTokenFactory.CreateToken`, a pri potpisivanju u `Host.Api/Program.cs` ga proveravati (npr.
  kroz `OnTokenValidated`), tako da izmena pečata (promena lozinke, odjava svih uređaja) obori
  stare tokene.
- Ograničiti lanac osvežavanja `POST /api/identity/token` (apsolutni rok ili pravi refresh-token sa
  evidencijom), da osvežavanje ne produžava pristup bez kraja.

## 4. Tajne van repozitorijuma (platformski tim)

- Produkcijski `Jwt:Key` i lozinku baze čitati iz promenljivih okruženja ili tajni, nikada iz
  praćene datoteke. Razvojni ključ ostaje samo za razvoj; nikada se ne koristi u produkciji.
- Opciono: izmestiti i lokalnu razvojnu lozinku baze iz `appsettings.Development.json` (npr. u
  `.workspace`/okruženje), da loša navika ne pređe u produkciju.

## 5. Čuvanje tokena na klijentu (platformski tim, `core/auth`)

- Osmotreno, niska ozbiljnost. Ako se kasnije uvodi kolačić, razmotriti `HttpOnly`/`SameSite`
  kolačić umesto `localStorage`. Do tada: kratka provera u pravom pregledaču da Angularovo
  čišćenje `[innerHTML]` zaista sprečava stored-XSS u opisu bloga.
