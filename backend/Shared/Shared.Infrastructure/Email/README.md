# Deljeno slanje mejlova (serverski deo)

Ovaj direktorijum sadrži zajednički servis za slanje mejlova. Modul koji šalje mejl samo sastavi poruku iz svog šablona i preda je servisu. Kako i kada mejl stvarno ode, modul ne zna. Kod je u vlasništvu platformskog tima. Prvi korisnik je modul Identity, za potvrdu email adrese (`Identity/Core/EmailConfirmation.cs`). Modul Payment šalje račun posle kupovine (`Payment.Infrastructure/Receipts/`).

## Kako radi

| Klasa | Uloga |
|---|---|
| `IEmailSender` | Jedina metoda `Send(EmailMessage)` predaje mejl na slanje i odmah se vraća. |
| `EmailQueue` | Implementira `IEmailSender`. Mejl samo stavlja u red u memoriji, pa predaja nikad ne pada zbog mail servera. |
| `EmailDispatcher` | Pozadinski servis (`BackgroundService`) koji uzima mejlove iz reda i šalje ih kroz SMTP (`SmtpClient` iz .NET-a). Neuspelo slanje beleži u log i nastavlja sa sledećim mejlom. |
| `EmailTemplate` | Popunjava HTML šablon: oznake oblika `{{Link}}` zamenjuje vrednostima. Svaku vrednost kodira kao tekst (HTML encoding), pa ono što je korisnik upisao ne može da postane deo HTML-a u tuđem sandučetu. Za ponovljene delove (npr. red tabele po proizvodu) modul ima poseban mali šablon: svaki red popuni sa `Render`, spoji ih i preda glavnom šablonu kao gotov deo, drugim parametrom metode `Render`. Gotov deo se ne kodira ponovo, pa tu sme da ide samo izlaz metode `Render`. |
| `EmailSettings` | Podešavanja iz odeljka `Email` konfiguracije. |

`Host.Api` sve registruje jednim pozivom `AddEmail`. Postoji jedan red za celu aplikaciju.

Dva svojstva su posledica ovakvog rešenja, i oba su namerna:

- Korisnik ne čeka mail server, a greška pri slanju ne poništava operaciju modula. Registracija uspeva i kada mail server ne radi.
- Mejl koji je u redu kada se server ugasi se gubi. Zato svaka funkcionalnost koja šalje mejl nudi korisniku da ga zatraži ponovo, na primer dugme „Pošalji ponovo“ za link za potvrdu.

## Kako modul šalje mejl

1. Šablon je HTML fajl pored koda modula, ugrađen u projekat kao resurs (`<EmbeddedResource Include="...\*.html" />` u `.csproj`). Primer je `Identity/Core/Emails/ConfirmEmail.html`.
2. Modul jednom učita šablon sa `EmailTemplate.FromResource(assembly, "Namespace.Folder.Ime.html")`, a pri slanju ga popuni sa `Render`.
3. Modul preda poruku sa `IEmailSender.Send(new EmailMessage(prima, naslov, telo))`, tek posle uspešnog čuvanja svoje promene.

Modul sa slojevima (`Application`, `Infrastructure`) ne referencira `Shared.Infrastructure` iz aplikacionog sloja. Zato u `Application` deklariše svoj port (na primer `IReceiptMailer`), a u `Infrastructure` ga implementira adapterom nad `IEmailSender`, isto kao kod deljenog upload-a slika (`Images/README.md`). Identity je jedan projekat bez slojeva, pa `IEmailSender` koristi direktno.

Link u mejlu vodi na stranicu klijentske aplikacije. Njenu adresu daje `EmailSettings.ClientBaseUrl`, na primer `{ClientBaseUrl}/confirm-email?...`.

## Konfiguracija

Odeljak `Email` u `Host.Api/appsettings.Development.json` pokazuje na Mailpit na lokalnom računaru i lokalno se ne menja:

| Ključ | Lokalno | Značenje |
|---|---|---|
| `Host`, `Port` | `localhost`, `1025` | SMTP server |
| `EnableSsl` | `false` | šifrovana veza (TLS) |
| `Username`, `Password` | prazno | prijava na SMTP server; prazno znači bez prijave |
| `From` | `no-reply@explorer.dev` | adresa pošiljaoca |
| `ClientBaseUrl` | `http://localhost:4200` | adresa klijentske aplikacije za linkove |

Pravi SMTP server zahteva samo druge vrednosti, bez izmene koda. Lozinka se nikad ne upisuje u `appsettings` fajl, nego u promenljivu okruženja (`Email__Password`).

Mailpit hvata sve poslate mejlove i prikazuje ih na `http://localhost:8025`. Postupak instalacije je u protokolu `docs/protocols/podesavanje-radne-stanice.md`. Bez pokrenutog Mailpit-a aplikacija radi normalno, a neuspelo slanje se vidi u logu servera.

## Testovi

Integracioni testovi nikad ne šalju pravi mejl. `ExplorerApiFactory` u `Shared.Tests` zamenjuje `IEmailSender` klasom `RecordingEmailSender`, koja samo pamti predate mejlove. Test ih čita preko `Factory.Emails.SentTo(adresa)` i poredi broj sa brojem pročitanim u Arrange delu. Testovi za `EmailTemplate` su u `Identity.Tests/Unit/Email/`, jer je Identity prvi korisnik.
