# Modul Notifications

Modul Notifications je platformski modul koji korisniku javlja šta se desilo a tiče se njega: uplata, poziv u klub, zahtev za praćenje, izazov. Ima oblik funkcionalnog modula (`Api`, `Application`, `Contracts`, `Domain`, `Infrastructure`, `Tests`), jer ima sopstvena domenska pravila, ali pripada platformskom timu. Ostali moduli ga koriste samo kroz `Notifications.Contracts`.

Modul čuva notifikacije u šemi `notifications`, isporučuje ih uživo preko SignalR huba na putanji `/hubs/notifications` i nudi krajnje tačke pod `api/notifications` za listu, broj nepročitanih, čitanje, brisanje, akcije i podešavanja.

## Kada poslati notifikaciju

Pošaljite notifikaciju kada se u vašem modulu desi nešto što se tiče drugog korisnika, a on to ne bi saznao bez obilaženja vašeg modula. Primeri su odobrena uplata, poziv u klub ili novi zahtev za praćenje. Ne šaljite notifikaciju korisniku o radnji koju je upravo sam izvršio, jer on rezultat već vidi na ekranu.

## Kako se šalje

Vaš `Application` projekat referencira `Notifications.Contracts`. Referencu dodaje platformski tim, kao i svaku drugu izmenu `.csproj` datoteke. Servis zatim u konstruktoru dobija `INotificationsApi` i poziva `SendAsync` **posle** svog `SaveChangesAsync`:

```csharp
_clubRepository.Add(invitation);
await _unitOfWork.SaveChangesAsync();

await _notificationsApi.SendAsync(new NotificationRequest(
    [invitation.InviteeId],
    NotificationType.Club,
    "Poziv u klub",
    $"Pozvani ste u klub {club.Name}.",
    Link: $"/social/clubs/{club.Id}"));
```

Redosled je bitan. Svaki modul ima svoj `DbContext`, pa zajednička transakcija ne postoji. Kada pošaljete posle čuvanja, greška pri slanju ne poništava vašu sačuvanu promenu. Ako upis ili isporuka notifikacije ne uspe, `SendAsync` grešku zabeleži u log i ne baca je dalje, pa vaša operacija i dalje vraća uspeh. Poziv zato ne obmotavajte u `try/catch`. Grešku u svom zahtevu (na primer predugačak tekst) videćete u logu backenda.

Zahtev bez primalaca se odbija. Svaki primalac dobija svoju notifikaciju. Primalac koji je u podešavanjima isključio tip ne dobija ništa, osim za tip `Payment`, koji ne može da se isključi. Modul Notifications ne proverava da li primaoci postoje.

Pravila zahteva (`NotificationRequest`):

- naslov je obavezan i ima najviše 100 znakova, a tekst je obavezan i ima najviše 500 znakova;
- `Priority` je `Normal` ili `High`. `High` je za ono što korisnik ne sme da propusti: prikazuje se crvenom bojom, a njen toast ostaje dok ga korisnik ne zatvori;
- najviše 2 akcije, sa različitim ključevima i nepraznim nazivima.

## Kako izabrati link

`Link` je gotova frontend ruta vašeg modula i počinje znakom `/`, na primer `/social/clubs/{id}`. Rute su ionako javna površina frontend modula. Ako objekat kasnije nestane, notifikacija ostaje, a klik vodi na stranicu „nije pronađeno“ vašeg modula. Notifikacija bez linka je dozvoljena; klik je tada samo označava kao pročitanu.

## Kako izabrati ključ grupe

`GroupKey` spaja slične notifikacije. Ako primalac već ima nepročitanu notifikaciju sa istim ključem, nova se ne pravi. Postojećoj se zamene naslov, tekst i prioritet, brojač se poveća, a vreme se pomeri na trenutak slanja. Korisnik vidi jednu notifikaciju sa oznakom „+N slične“, a u broju nepročitanih ona se računa jednom. Kada korisnik pročita grupisanu notifikaciju, sledeća sa istim ključem pravi novu.

Ključ sastavite iz vrste događaja i identifikatora objekta, tako da obuhvati samo ono što zaista treba spojiti, na primer `blog-{blogId}-comments` za komentare na jedan blog. Ključ počnite nazivom svog modula ili njegovog objekta, da se ne bi slučajno poklopio sa ključem drugog modula. Notifikacija sa akcijama ne sme da ima ključ grupe.

## Kako dodati akcije

Akcija je dugme na notifikaciji koje izvršava radnju bez odlaska na drugu stranicu, na primer „Prihvati“ na zahtevu za praćenje. Notifikacija sa akcijama mora da ima `ReferenceId`, identifikator objekta na koji se akcije odnose:

```csharp
await _notificationsApi.SendAsync(new NotificationRequest(
    [request.FolloweeId],
    NotificationType.Follow,
    "Zahtev za praćenje",
    $"{followerName} želi da vas prati.",
    Link: "/social/follow-requests",
    ReferenceId: request.Id,
    Actions: [new("accept", "Prihvati"), new("reject", "Odbij")]));
```

Radnju izvršava modul koji je vlasnik domena, a ne Notifications. Taj modul u svom `Application` sloju implementira `INotificationActionHandler` iz `Notifications.Contracts` i registruje ga u svom `Add<Name>Module`. Primer je `FollowRequestActionHandler` u modulu Social (skraćeno):

```csharp
public sealed class FollowRequestActionHandler : INotificationActionHandler
{
    public NotificationType Type => NotificationType.Follow;

    public async Task HandleAsync(Guid userId, string actionKey, Guid referenceId)
    {
        // Zahtev je već rešen ili povučen na stranicama modula Social: smatra se završenim
        var request = await _followRequestRepository.GetByIdAsync(referenceId);
        if (request is null || !request.IsPending())
        {
            return;
        }

        await (actionKey switch
        {
            "accept" => _followRequestingService.AcceptFollowRequestAsync(userId, referenceId),
            "reject" => _followRequestingService.RejectFollowRequestAsync(userId, referenceId),
            _ => throw new DomainException($"A follow request has no action {actionKey}."),
        });
    }
}
```

Korisnik isti zahtev može da reši i na stranici vašeg modula. Zato handler prvo proveri da li je stvar već rešena i tada samo završi, bez greške, pa se notifikacija razreši, a dugmad nestanu. Za tu proveru agregat izlaže upitnu metodu (`IsPending`, `HasPendingInvitation`).

```csharp
services.AddScoped<INotificationActionHandler, FollowRequestActionHandler>();
```

Kada korisnik klikne dugme, Notifications proveri da je notifikacija njegova, da ima tu akciju i da još nije razrešena. Zatim među registrovanim handlerima nađe onaj za tip notifikacije i pozove `HandleAsync` sa korisnikom, ključem akcije i `ReferenceId`. Tek posle uspešnog poziva notifikaciju čuva kao razrešenu i pročitanu. Ako vaš servis baci `DomainException`, notifikacija ostaje nerazrešena, a korisnik ispod dugmadi vidi poruku iz izuzetka. Zato poruka treba da bude razumljiva korisniku. Za tip bez registrovanog handlera razrešavanje se odbija.

Vaš handler čuva promenu u svom `DbContext`-u, a Notifications zatim čuva razrešenu notifikaciju u svom. To su dve odvojene transakcije, kao kod svakog poziva između modula. Ako drugo čuvanje ne uspe, radnja je izvršena, a notifikacija ostaje nerazrešena sa dugmadima. Sledeći klik tada ne pravi grešku, jer handler stvar koja je već rešena smatra završenom.

Handler obrće strelicu zavisnosti. Notifications zavisi samo od interfejsa iz svog kontrakta, a vaš modul ga implementira, pa Notifications ne zna ni za jedan modul. Svaki tip ima najviše jedan handler, u modulu koji je vlasnik tog tipa.

## Ko šta šalje

Spisak postojećih slanja. Kada tvoj modul doda novo, dopiši ga ovde, da timovi vide šta korisnik već dobija.

| Modul | Servis | Događaj | Primalac | Tip | Napomena |
|---|---|---|---|---|---|
| Payment | `WalletRequestReviewService` | dopuna odobrena / odbijena | vlasnik novčanika | `Payment` | odbijanje je `High` |
| Payment | `WalletRequestReviewService` | isplata odobrena / odbijena | vlasnik novčanika | `Payment` | odbijanje je `High` |
| Payment | `GiftCardsService` | kupljena poklon kartica | primalac kartice | `Payment` | |
| Social | `FollowRequestingService` | zahtev za praćenje (na čekanju) | primalac zahteva | `Follow` | akcije `accept` / `reject`, `FollowRequestActionHandler` |
| Social | `ClubInvitingService` | poziv u klub | pozvani | `Club` | akcije `accept` / `decline`, `ClubInvitationActionHandler` |
| Social | `ClubMembershipService` | zahtev za članstvo | vlasnik kluba | `Club` | grupiše se po klubu |
| Social | `ClubMembershipService` | zahtev prihvaćen / odbijen | podnosilac | `Club` | |
| Social | `ClubRolesService` | moderator / vlasništvo / uklanjanje | član | `Club` | |
| Social | `BlogAuthoringService` | objavljen blog | pratioci autora | `Announcement` | jedan poziv za sve pratioce |
| Games | `QuizPlayingService` | završen kviz | igrač | `Challenge` | |
| Games | `LocationChallengeSolvingService` | završen lokacijski izazov | igrač | `Challenge` | |
| Hospitality | `PartnershipApplyingService` | nova prijava za saradnju | svi administratori | `Partnership` | |

Jedan tip ima najviše jedan handler akcija u celom sistemu. Social zato ima po jedan handler za `Follow` i za `Club`; ako drugi modul želi akcije na tipu koji već ima handler, to je dogovor sa platformskim timom.

## Kako zatražiti nov tip

Tipovi su zatvoren skup (`NotificationType`: `Payment`, `Club`, `Announcement`, `Challenge`, `Follow`, `Partnership`), jer podešavanja moraju da znaju sve tipove. Nov tip je izmena kontrakta i dogovara se sa platformskim timom. Uz zahtev navedite koji događaji ga koriste, da li korisnik sme da ga isključi i da li će imati akcije (i koji modul će biti vlasnik handlera).

## Isporuka uživo

Posle čuvanja Notifications šalje dva događaja svim otvorenim konekcijama primaoca: `notificationReceived` sa novom ili spojenom notifikacijom i `unreadCountChanged` sa brojem nepročitanih i podatkom da li je među njima neka `High`. Broj nepročitanih šalje i posle čitanja, razrešavanja i brisanja, pa se zvono usklađuje u svim tabovima i uređajima. Hub samo šalje; sve radnje korisnika idu preko REST-a.

Aplikacioni sloj isporučuje kroz interfejs `INotificationDelivery`, koji implementira klasa `HubNotificationDelivery` u projektu `Notifications.Api`, pored huba. Interfejs obrće strelicu, pa aplikacioni sloj ne zavisi od SignalR-a. Pregledač ne može da pošalje zaglavlje pri otvaranju WebSocket konekcije, pa `Host.Api` za hub čita token iz parametra `access_token`, i to samo na putanji `/hubs/notifications`.

Isporuka kroz hub se ne testira automatski, jer bi testovi tražili paket SignalR klijenta. Proverava se ručno, u dva taba.
