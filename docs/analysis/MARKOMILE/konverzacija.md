# Bezbednosna analiza — zapis razgovora

Uređen (kurirani) zapis razgovora u kome je sprovedena bezbednosna analiza aplikacije Explorer.
Veran je po sadržaju; izostavljene su samo lozinke, ključevi, tokeni i lični podaci (repo je javan).
Polirani rezultati su u pratećim datotekama ovog direktorijuma (`izvestaj.md`,
`predlozi-resenja.md`, `handover-nalaz-2.md`), a alat u `skripte/`.

Datum: 2026-12-30/31. Grana: `analysis/MarkoMile`.

---

## 1. Zahtev i okvir

Tražena je analiza bezbednosti cele aplikacije (server, klijent, baza, konfiguracija), sa
naglaskom na pitanje: **može li neko da vidi ili promeni nešto što ne bi smeo** — ne samo da li
kod izgleda uredno. Pre pokretanja analize traženo je objašnjenje šta ima smisla analizirati baš
u ovoj aplikaciji, zašto, i kako bi se svaki nalaz **dokazao** umesto pretpostavio, uz predlog
obima za oko sat vremena.

Okvir za ceo rad:
- Samo nad ovom kopijom projekta i lokalno pokrenutom aplikacijom; ništa na drugim serverima.
- Portovi 5000 i 4200 zauzeti drugom kopijom — koristiti druge; po potrebi posebna baza; bazu
  `explorer` ne dirati.
- Ne menjati kod aplikacije na ovoj grani; predloge rešenja opisati ili sačuvati kao prilog.
- Repo je javan — u dokumente ne ulaze lozinke, ključevi, tokeni ni lični podaci.

## 2. Plan analize (pre pokretanja)

Dogovoreno šta se analizira i kako se dokazuje:

1. **Tuđi podaci preko ID-ja (IDOR).** 166 od 274 tačke ima ID u adresi; autor i kupac dele ulogu
   `explorer`, pa ih razdvaja samo provera vlasnika u servisu. Dokaz: korisnik A napravi podatak,
   B ga traži/menja svojim tokenom; poredi se odgovor i stanje u bazi, uz kontrolnu probu u kojoj
   vlasnik uspeva.
2. **Novac i istovremeni zahtevi.** Games/Exploration zaključavaju redove; u Payment nije nađeno
   ni zaključavanje ni verzija reda. Dokaz: paralelni zahtevi, pa poređenje stanja novčanika sa
   zbirom transakcija.
3. **Prerano otkriven sadržaj** (nacrti, plaćene ture, skrivene lokacije, tačni odgovori).
4. **Nalozi i tokeni** (ograničenje prijava, trajanje/poништavanje tokena).
5. **Klijent** (token u `localStorage`, HTML iz korisničkog teksta).
6. **Baza i konfiguracija** (razvojni ključ i lozinka u repou, nalog `postgres`).

Dogovorene dve odluke: (1) ozbiljnost se meri kao da je aplikacija javno dostupna; (2) u javni
dokument idu opis, uticaj i rešenje, a gotove napadačke skripte se čuvaju lokalno dok se propusti
ne isprave. Definicija kada je nešto „nalaz" (dokazano) naspram „sumnje" je takođe dogovorena.

## 3. Priprema izolovanog okruženja

- Posebna baza `explorer_bezbednost` (baza `explorer` nije dirana).
- Server na portu 5100, lažni SMTP sakupljač na 1125, poseban folder za slike, Google Analytics
  isključen. Portovi 5000/4200 nisu dirani.
- Napravljeni nalozi za svaku ulogu i pomoćni alat za slanje zahteva, parsiranje mejlova,
  registraciju i prijavu (vidi `skripte/`).

## 4. Tok analize i rezultati

- **Matrica pristupa** (po jedan zahtev na svih 274 tačke iz 5 uloga): samo 7 anonimnih tačaka,
  sve namerne; razdvajanje uloga odgovara kontrolerima.
- **Vlasništvo (IDOR):** ciljani cross-user testovi nad turama, nacrtima, keypoint-ima, anketama,
  blogovima, komentarima, klubovima, promocijama, questovima, sesijama, razglednicama, nagradama,
  recenzijama i notifikacijama. Tuđe čitanje/izmena → `404`/`403`, stanje u bazi se ne menja.
  Svih 7 automatskih „kandidata za nalaz" pokazalo se kao lažni pozitivi (potvrđeno iz baze:
  tajne vidi samo autor, klub ostao aktivan, članstvo nije prihvaćeno itd.).
- **Novac (dokazan nalaz):** nalog sa 500 EC je sa 20 paralelnih zahteva izdao 20 poklon-kartica
  u vrednosti 1000 EC; novčanik ostao na 400 EC (stvaranje vrednosti ni iz čega). Uzrok: `Wallet`
  u Payment nema ni verziju reda ni bravu, za razliku od Games/Exploration. Checkout i top-up su
  otporni (višak dobije `500`).
- **Nalozi i tokeni (dokazano):** prijava nema ograničenje (30 pogrešnih → 0× `429`); stari token
  vredi i posle promene lozinke i može da izda nov (lanac se produžava).
- **Konfiguracija (dokazano, uslovno):** razvojni ključ za potpis i lozinka baze su u javnom repou;
  ručno sastavljenim administratorskim tokenom (potpisan tim ključem) izvedena je na lokalnoj kopiji
  radnja koju sme samo administrator.
- **Provereno i ispravno:** SQL (parametrizovano), slike (potpis + ponovno kodiranje: ne-slika 400,
  prevelika 413, SVG odbijen), mejlovi (HTML-kodirani), pretraga (ne vraća nacrte), `500` ne cure
  detalje, klijentski HTML iz bloga Angular čisti (nije potvrđeno u pregledaču — port 4200 zauzet).

Napomena o postupku: jedna međuporuka asistenta je usred rada prekinuta bezbednosnim filterom;
posao je nastavljen normalno i to nije uticalo na nalaze.

## 5. Sažetak nalaza

| # | Ozbiljnost | Nalaz | Status |
|---|---|---|---|
| 1 | Visoka | Dvostruko trošenje novčanika (Payment nema kontrolu konkurentnosti) | Dokazano |
| 2 | Srednja–visoka | Prijava bez ograničenja broja pokušaja | Dokazano |
| 3 | Srednja | Token preživljava promenu lozinke i produžava se bez kraja | Dokazano |
| 4 | Srednja (uslovno) | Razvojni ključ i lozinka baze u javnom repozitorijumu | Dokazano/uslovno |
| 5 | Niska (osmatranje) | Token u `localStorage` pojačava svaki XSS | Osmatranje |

Detalji, dokazi i predlozi rešenja: `izvestaj.md` i `predlozi-resenja.md`.

## 6. Produbljivanje nalaza 2 i handover

Na traženje je detaljno objašnjen nalaz 2 (prijava bez ograničenja): šta ne valja (nema ni
ograničenja brzine ni zaključavanja naloga; `CheckPasswordAsync` ne broji neuspehe), zašto je
opasno (brute force / credential stuffing / password spraying, pojačano nalazom 3), i rešenje u
dva sloja (ograničenje brzine po IP-u + zaključavanje naloga kroz ASP.NET Identity), sa
kompromisima (NAT, botnet, DoS zaključavanjem, neutralna poruka).

Zatim je napravljen samostalan **handover** (`handover-nalaz-2.md`) koji drugi agent može da
implementira bez pristupa razgovoru: tačne izmene po datotekama, prihvatni kriterijumi, provera i
definicija gotovog. Potvrđeno je da kolone za zaključavanje već postoje (nema migracije) i da se
ne uvodi nijedna nova biblioteka.

## 7. Čišćenje

Na kraju analize ugašeni su server, SMTP i obrisana je baza `explorer_bezbednost`. Baza `explorer`
i portovi 5000/4200 nisu dirani; kod aplikacije na ovoj grani nije menjan.
