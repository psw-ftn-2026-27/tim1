# Handover: ograničenje pokušaja prijave (Nalaz 2)

Namenjeno agentu/razvijaču koji implementira rešenje. Dokument je samostalan — ne traži
pristup razgovoru iz kojeg je nastao. Sve reference su na `backend/`.

## 1. Cilj

Sprečiti neograničene pokušaje prijave (brute force / credential stuffing / password spraying)
dodavanjem **dva sloja**: ograničenje brzine po IP adresi na krajnjim tačkama za nalog i
zaključavanje naloga posle više neuspelih prijava. Ponašanje za uspešnu prijavu i tačnu lozinku
ostaje nepromenjeno.

## 2. Zašto (kontekst)

Bezbednosna analiza je dokazala: 30 uzastopnih pogrešnih prijava za isti nalog vraća 30× `401`,
nijedan `429`, nalog ostaje otvoren. `POST /api/identity/login` nema ni ograničenje brzine ni
zaključavanje — `UserManager.CheckPasswordAsync` ne broji neuspehe. Ograničivač brzine u projektu
postoji, ali je primenjen samo na formu za prijavu saradnje.

## 3. Obim i ograničenja (OBAVEZNO pročitati pre izmene)

- **Platformske datoteke.** Sve izmene su u kodu platformskog tima (`Identity`, `Host.Api`,
  `Shared.Api`, `appsettings*`). Ovo je izmena koja se dogovara sa platformskim timom; ovaj
  dokument je taj „flag". Ne menjati ništa van spiska u odeljku 5.
- **Grana.** Raditi na novoj grani iz `development` (npr. `platform/rate-limit-prijave`).
  **Ne** raditi na grani `analysis/MarkoMile` (tamo kod ostaje nepromenjen).
- **Bez novih biblioteka.** Koriste se ugrađeni ASP.NET Core rate limiting i ASP.NET Core Identity
  lockout — oba već u projektu. Ne dodavati NuGet pakete (`Directory.Packages.props` se ne dira).
- **Najmanja izmena.** Pratiti postojeće obrasce (`PublicFormRateLimit.cs`, `RateLimitPolicies.cs`).
  Ne uvoditi nove apstrakcije.
- **Bez migracije.** Kolone `AccessFailedCount`, `LockoutEnabled`, `LockoutEnd` već postoje u
  `identity."AspNetUsers"` (standardni Identity model). Provereno. Ne generisati migraciju.
- **Poruka greške ostaje neutralna.** `401` za prijavu mora u svim slučajevima (nepostojeći nalog,
  pogrešna lozinka, zaključan nalog) imati **istu** poruku, da se ne odaje koji nalozi postoje.
  To je već tako; ne menjati.

## 4. Ponašanje koje se traži (prihvatni kriterijumi)

1. Više od dozvoljenog broja pokušaja prijave sa iste IP adrese u prozoru vraća `429`
   (`ProblemDetails`), umesto `401`.
2. Posle `MaxFailedAccessAttempts` neuspelih prijava za isti nalog, dalji pokušaji za taj nalog
   se odbijaju `401` čak i uz tačnu lozinku, dok ne prođe `DefaultLockoutTimeSpan`.
3. Tačna lozinka pre praga i dalje uspeva i **poništava** brojač neuspeha.
4. Poruka `401` je ista u sva tri slučaja (nepostojeći nalog / pogrešna lozinka / zaključan nalog).
5. `POST /api/identity/password/forgot` je takođe pod ograničenjem brzine (da se ne zasipa pošta).
6. Postojeće ponašanje forme za saradnju (`PublicForm`) i svih drugih tačaka ostaje nepromenjeno.
7. Postoji integracioni test koji dokazuje tačke 2 i 3 (vidi odeljak 7).

## 5. Izmene po datotekama

### 5.1 `Shared/Shared.Api/RateLimitPolicies.cs` — nova konstanta

Dodati konstantu uz postojeću `PublicForm`:
```csharp
public static class RateLimitPolicies
{
    /// <summary>A few requests an hour from one network address; the next one gets 429.</summary>
    public const string PublicForm = "PublicForm";

    /// <summary>A few login/forgot attempts per few minutes from one network address; the next one gets 429.</summary>
    public const string Authentication = "Authentication";
}
```

### 5.2 `Host.Api/PublicFormRateLimit.cs` — druga politika u istom limiteru

U istom `AddRateLimiter(options => { ... })` bloku dodati politiku `Authentication`
(kratak prozor, po IP adresi, isti obrazac kao `PublicForm`). Učitati brojeve iz konfiguracije,
po ugledu na postojeći `PublicFormRequestsPerHour`. Promeniti i `OnRejected` poruku u neutralnu
(jer pokriva i prozor od sat vremena i kratak prozor za prijavu).

Trenutni početak metode:
```csharp
        var requestsPerHour = configuration.GetValue("RateLimiting:PublicFormRequestsPerHour", 5);

        return services.AddRateLimiter(options =>
        {
            options.AddPolicy(RateLimitPolicies.PublicForm, context => RateLimitPartition.GetFixedWindowLimiter(
```
Dodati pre `return` čitanje nova dva ključa:
```csharp
        var requestsPerHour = configuration.GetValue("RateLimiting:PublicFormRequestsPerHour", 5);
        var authPermitLimit = configuration.GetValue("RateLimiting:AuthenticationPermitLimit", 10);
        var authWindowMinutes = configuration.GetValue("RateLimiting:AuthenticationWindowMinutes", 5);
```
Unutar `options => { ... }`, odmah posle `AddPolicy(RateLimitPolicies.PublicForm, ...)` bloka, dodati:
```csharp
            options.AddPolicy(RateLimitPolicies.Authentication, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = authPermitLimit,
                    Window = TimeSpan.FromMinutes(authWindowMinutes)
                }));
```
Zameniti `OnRejected` poruku:
```csharp
            // staro:
            title: "Poslali ste previše zahteva. Pokušajte ponovo za sat vremena.")
            // novo (neutralno, jer pokriva oba prozora):
            title: "Poslali ste previše zahteva. Pokušajte ponovo kasnije.")
```
(Ovo je tekst koji frontend prikazuje korisniku — provera da li se negde očekuje baš stara poruka
nije potrebna; frontend prikazuje `title` kakav stigne.)

### 5.3 `Host.Api/appsettings.json` i `appsettings.Development.json` — konfiguracija

U `appsettings.json`, objekat `"RateLimiting"` trenutno ima samo `PublicFormRequestsPerHour`.
Dodati dva ključa (produkcione vrednosti):
```json
  "RateLimiting": {
    "PublicFormRequestsPerHour": 5,
    "AuthenticationPermitLimit": 10,
    "AuthenticationWindowMinutes": 5
  }
```
U `appsettings.Development.json`, gde `PublicFormRequestsPerHour` već stoji na 100 da testovi ne
budu kočeni, dodati visok limit iz istog razloga:
```json
  "RateLimiting": {
    "PublicFormRequestsPerHour": 100,
    "AuthenticationPermitLimit": 1000,
    "AuthenticationWindowMinutes": 5
  }
```

### 5.4 `Modules/Identity/Identity/Infrastructure/IdentityModuleExtensions.cs` — lockout opcije

U lambdi `AddIdentityCore<ApplicationUser>(options => { ... })` dodati tri reda (uz postojeće):
```csharp
        services.AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // Reset links expire after one hour, so they get a provider of their own.
                options.Tokens.PasswordResetTokenProvider = PasswordResetTokenProvider.ProviderName;

                // Account lockout against brute force: after a few failures the account is
                // blocked for a short, self-expiring window.
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                options.Lockout.AllowedForNewUsers = true;
            })
```
`TimeSpan` se u ovoj datoteci već koristi (`DataProtectionTokenProviderOptions.TokenLifespan`),
pa nema novog `using`-a. Postojeći nalozi imaju `LockoutEnabled = true` (podrazumevano u Identity).

### 5.5 `Modules/Identity/Identity/Api/IdentityController.cs` — brojanje neuspeha + oznaka brzine

Dodati `using Microsoft.AspNetCore.RateLimiting;` uz ostale `using`-e.

Na vrh metode `Login` dodati `[EnableRateLimiting(RateLimitPolicies.Authentication)]` i izmeniti
telo tako da broji neuspehe i poštuje zaključavanje. Trenutno telo:
```csharp
    [HttpPost("login")]
    public async Task<ActionResult<AccessTokenDto>> Login(LoginDto dto)
    {
        // A username never holds an @, so the text with one is an e-mail address.
        var user = dto.UsernameOrEmail.Contains('@')
            ? await _userManager.FindByEmailAsync(dto.UsernameOrEmail)
            : await _userManager.FindByNameAsync(dto.UsernameOrEmail);
        if (user is null || !await _userManager.CheckPasswordAsync(user, dto.Password))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid username, email or password.");
        }

        return new AccessTokenDto(_tokenFactory.CreateToken(user, await _userManager.GetRolesAsync(user)));
    }
```
Zameniti celom verzijom:
```csharp
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    [HttpPost("login")]
    public async Task<ActionResult<AccessTokenDto>> Login(LoginDto dto)
    {
        // The same answer in every failure case, so the form tells nothing about which accounts exist.
        const string invalid = "Invalid username, email or password.";

        // A username never holds an @, so the text with one is an e-mail address.
        var user = dto.UsernameOrEmail.Contains('@')
            ? await _userManager.FindByEmailAsync(dto.UsernameOrEmail)
            : await _userManager.FindByNameAsync(dto.UsernameOrEmail);
        if (user is null)
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: invalid);
        }

        // A locked-out account is refused with the same answer as a wrong password, so the
        // lockout itself is not visible to an anonymous caller.
        if (await _userManager.IsLockedOutAsync(user))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: invalid);
        }

        if (!await _userManager.CheckPasswordAsync(user, dto.Password))
        {
            // Counts the failure and locks the account once the threshold is reached.
            await _userManager.AccessFailedAsync(user);
            return Problem(statusCode: StatusCodes.Status401Unauthorized, title: invalid);
        }

        // A successful sign-in clears the failure counter.
        await _userManager.ResetAccessFailedCountAsync(user);
        return new AccessTokenDto(_tokenFactory.CreateToken(user, await _userManager.GetRolesAsync(user)));
    }
```
Na metodu `ForgotPassword` takođe dodati oznaku (telo se ne menja):
```csharp
    [EnableRateLimiting(RateLimitPolicies.Authentication)]
    [HttpPost("password/forgot")]
    public async Task<ActionResult> ForgotPassword(ForgotPasswordDto dto)
```

Napomena: u `Program.cs` je `app.UseRateLimiter()` već pre `UseAuthentication/UseAuthorization`
(oko linije 135), pa `[EnableRateLimiting]` na anonimnoj tački radi. Ništa se u `Program.cs` ne menja.

## 6. Odluke i kompromisi koje treba sačuvati

- **Dva sloja su namerna.** Samo IP sloj zaobilaze botneti (mnogo adresa) i kažnjava korisnike iza
  istog NAT-a; samo lockout omogućava spraying preko mnogo adresa i ciljani DoS nad poznatim
  nalogom. Zajedno se dopunjuju. Ne izbacivati nijedan.
- **DoS zaključavanjem** (napadač namerno zaključa tuđi nalog) je ograničen kratkim, samo-isticajućim
  prozorom (15 min). Ne praviti trajno zaključavanje.
- **Brojevi** (IP 10/5min, nalog 5/15min) su polazni; mogu se menjati samo kroz konfiguraciju/opcije,
  ne kroz novu logiku.
- **Neutralna poruka** `401` je bezbednosna mera, ne previd.

## 7. Provera (kako dokazati da radi)

Lokalno, bez diranja baze `explorer` ni portova 5000/4200:

- Pokrenuti host na slobodnom portu uz zasebnu bazu (npr. `ASPNETCORE_URLS=http://127.0.0.1:5100`,
  `ConnectionStrings__Database` ka novoj bazi, `ASPNETCORE_ENVIRONMENT=Development`). Jednom
  registrovati nalog.
- **Lockout (tačke 2–4):** privremeno postaviti `RateLimiting:AuthenticationPermitLimit` visoko
  (da IP sloj ne zasmeta), pa poslati 5 prijava sa pogrešnom lozinkom → 6. pokušaj vraća `401`
  i sa **tačnom** lozinkom. Sačekati prozor (ili u testu skratiti) → prijava ponovo radi. Pre
  praga, tačna lozinka uspeva i poništava brojač.
- **IP ograničenje (tačka 1):** postaviti `AuthenticationPermitLimit` nisko (npr. 5) i poslati više
  prijava → posle praga stiže `429 ProblemDetails`.

Preporučeni trajni test: integracioni test u `Modules/Identity/Identity.Tests` (koristi prave
krajnje tačke). Pošto `ExplorerApiFactory` pokreće Development (gde je limit visok), test za lockout
je deterministički bez podešavanja; za test IP-`429` u fabrici pregaziti
`UseSetting("RateLimiting:AuthenticationPermitLimit", "5")`. Dodati bar test lockout-a:
5 pogrešnih → 6. pokušaj `401` uz tačnu lozinku, pa posle isteka prozora uspeh.

## 8. Van obima ovog zadatka

Ostali nalazi analize se rešavaju zasebno i **nisu** deo ovog zadatka:
- Nalaz 1 (dvostruko trošenje novčanika u Payment — kontrola konkurentnosti).
- Nalaz 3 (JWT se ne poništava promenom lozinke i produžava se bez kraja).
- Nalaz 4 (razvojni ključ/lozinka u repozitorijumu).
- Nalaz 5 (token u `localStorage`).

## 9. Definicija gotovog

- Izmene iz odeljka 5 primenjene na novoj grani iz `development`.
- `dotnet build` i `dotnet test` prolaze (rešenje tretira upozorenja kao greške).
- Novi integracioni test iz odeljka 7 prolazi.
- Ručna provera tačaka 1–4 iz odeljka 4 odrađena.
- Nije dodata nijedna NuGet zavisnost i nije generisana migracija.
