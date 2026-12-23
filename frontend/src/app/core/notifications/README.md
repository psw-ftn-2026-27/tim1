# Notifikacije u okviru aplikacije (`core/notifications/`)

Ovde je deo notifikacija koji se vidi na svakoj stranici: servis `Notifications` (veza sa
hubom i stanje), komponenta `notification-toasts` (toastovi u gornjem desnom uglu) i fajl
`hub-messages.ts`. Zvono je u `app.html`. Pripada platformskom timu. Stranice liste i
podešavanja su u modulu `modules/notifications/`.

## Kako radi

- Servis otvara vezu sa `/hubs/notifications` (paket `@microsoft/signalr`) kada se korisnik
  prijavi i zatvara je pri odjavi. To radi jedan `effect()` na korisniku iz `Auth`, jer veza
  živi van stabla komponenti. Token ide kroz `accessTokenFactory`, jer pregledač ne može da
  pošalje zaglavlje pri otvaranju WebSocket veze.
- Hub samo šalje dva događaja: `unreadCountChanged` (broj nepročitanih i da li ima hitna) i
  `notificationReceived` (nova ili spojena notifikacija, za toast). Servis ih prima kroz
  povratne funkcije (`connection.on`), bez RxJS-a.
- Broj nepročitanih se pri prijavi i posle svakog ponovnog povezivanja uzima preko REST-a
  (`GET /api/notifications/unread-summary`), jer su događaji dok veze nije bilo propušteni.
- Klik na toast ga uklanja, označava notifikaciju kao pročitanu preko REST-a i otvara njen
  link. `Normal` toast nestaje posle 5 sekundi, `High` ostaje dok ga korisnik ne zatvori.
- Servis broji notifikacije stigle uživo (`received`). Stranica liste u modulu `notifications`
  je jedina koja to čita: kad se broj promeni, ona ponovo učita listu, pa nova notifikacija
  odmah stoji u otvorenoj listi. To je izuzetak platforme opisan u `frontend/AGENTS.md`;
  moduli timova ne uvoze ništa iz `core/notifications`.

## Kopija tipova sa servera

`core/` ne sme da uvozi iz modula, pa `hub-messages.ts` drži svoju malu kopiju oblika sa
servera (`NotificationDto`, `NotificationActionDto`, `UnreadSummaryDto`), iako iste tipove ima
i `modules/notifications/api/`. Izmena tih DTO-a na serveru menja oba fajla u istoj izmeni.
