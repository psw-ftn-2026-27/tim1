# DESIGN.md

Vizuelna i UX pravila za aplikaciju za biciklističke i obične ture po Srbiji.
Pročitaj ovaj fajl pre svake izmene frontenda. Ako je postojeći UI u suprotnosti sa njim, važi ovaj fajl.

## 1. Obim

- Menjamo izgled, raspored i UX. Funkcionalnosti, API pozivi, rute, uloge i validacija ostaju isti.
- Ako dobar UX zahteva promenu ponašanja ili backenda, prvo je predloži i sačekaj odgovor.
- Tekst u interfejsu ostaje na jeziku na kom je sada.
- Izgled je u `.dc.html` fajlovima iz handoff-a, a ponašanje, adrese i redosled rada u `HANDOFF.md`. Ako se dizajn i ovaj fajl razlikuju, važi dizajn.

## 2. Osećaj

Miran, konkretan, blago razigran. Razigranost nose putanja, predeo i pokret. Forme, tabele i cene su uvek mirne.

- Svaka akcija korisnika ima vidljiv odgovor na strani.
- Celine spaja priča: putanja, brda, šuma, reka. Sekcije se ne odvajaju pravougaonicima u boji.
- Korisniku se obraćamo na **ti**, nikad na Vi. Grupi u množini: „Spremni za narednu avanturu?“, „Krenimo!“.

Reference (preuzimamo principe, nikad njihove slike, fontove, logo ili tekst):

- **polarsteps.com**: jedna poruka po ekranu, puno praznog prostora, predmet pod uglom uz tekst koji se menja, kratke rukopisne beleške.
- **komoot.com, samo prvi ekran**: jedan vizual preko celog ekrana, veliki naslov, malo elemenata.
- **komoot.com, pretraga tura**: lista i mapa zajedno.
- **Ne preuzimamo** ostatak Komoot početne strane: previše nepovezanih sekcija.

## 3. Boje

Glavna boja je phthalo green, akcenat je mesing. Definiši ih kao CSS custom properties na jednom mestu. U komponentama ne koristi hex vrednosti direktno.

| Token | Vrednost | Upotreba |
|---|---|---|
| `--color-bg` | `#EFF3F0` | osnova, naizmenične sekcije |
| `--color-surface` | `#FFFFFF` | osnova, polja, paneli |
| `--color-primary` | `#123524` | phthalo: planeta, izabrani filteri, okviri |
| `--color-primary-light` | `#1F5139` | svetliji kraj gradijenta |
| `--color-primary-dark` | `#0A2318` | tamniji kraj gradijenta |
| `--color-text` | `#0A2016` | tekst, i preko mesinga |
| `--color-text-soft` | `#4A6156` | sporedni tekst |
| `--color-map` | `#D3E0D7` | kopno na svetlim kartama |
| `--color-line` | `#C9D5CB` | linije |
| `--color-accent` | `#C08F3A` | mesing: glavna akcija, izabrana ruta |
| `--color-accent-light` | `#CBA25B` | hover; mesing kao tekst na phthalu |
| `--color-accent-dark` | `#9F7730` | pritisnuto stanje |
| `--color-accent-tint` | `#F0E4D0` | pozadina izabranog reda |

- Odnos na celoj strani je oko 60/30/10: svetla osnova, phthalo, mesing. 10% je gornja granica za akcenat, ne cilj.
- Mesing nose glavna akcija, putanja i izabrana tura. „Prijavi se“ i filteri su phthalo, beli ili samo okvir. „Postani autor“ dobija mesing tek kad putanja stigne do njega.
- U jednom vidnom polju je jedna glavna akcija u mesingu.
- Hover je svetlija, a pritisnuto tamnija nijansa iste boje. Izuzetak su dugmad sa okvirom, koja se popune.
- Tekst preko mesinga je uvek `--color-text`, nikad beo. Mesing se ne koristi za tekst na svetloj pozadini.
- Gradijenti su dozvoljeni samo kroz nijanse iste boje.
- Preko fotografije ide tamni sloj boje `#0A2016`. Jačina se računa iz svetline slike, da beli tekst ima kontrast 4.5:1 (funkcija `tone()` u `Main.dc.html`).
- Boja nikad nije jedini nosilac značenja: težina ture i greška u formi imaju i tekst.

## 4. Tipografija

- **Figtree** (Google Fonts): naslovi 700–800, tekst 400–500.
- **Shantell Sans** (Google Fonts, variable): oznake do 4 reči, animirana reč u naslovu, papirna mapa i spomenar. Nikad za forme, cene ili dugmad.
- Oba fonta učitaj sa `latin-ext` i proveri `č ć ž š đ`.

| Stil | Veličina | Line-height |
|---|---|---|
| Hero | `clamp(2.5rem, 7vw, 5rem)` | 1.05 |
| H2 | `clamp(1.75rem, 4vw, 2.75rem)` | 1.15 |
| H3 | `1.25rem` | 1.3 |
| Tekst | `1rem` do `1.125rem` | 1.6 |
| Rukopisna oznaka | `1rem` do `1.25rem` | 1.2 |

Dužina reda u tekstu je najviše 65 karaktera. Naslovi su sentence case.

Brojevi jedan ispod drugog (km, sati, cene): `font-variant-numeric: tabular-nums`, a jedinica u svojoj koloni stalne širine, da cifre stoje jedna ispod druge. Jedinica se uvek piše. Simbol bez teksta samo kad ga svi znaju (bicikl, pešak, lupa).

## 5. Raspored

- Mobile-first: prvo 375 px, zatim 768, 1024 i 1440 px.
- Razmaci: 4, 8, 12, 16, 24, 32, 48, 64, 96, 128 px.
- Između sekcija: 64 px na telefonu, 96 do 128 px na desktopu.
- Zaobljenja: 12 px za polja, 16 px za dugmad i slike, 24 px za velike panele.
- Senku imaju elementi koji lebde ili se pritiskaju: header, meni, dijalog, dugmad, kartice tura.
- Površine za dodir su najmanje 44 x 44 px.
- Ne stavljaj svaki sadržaj u karticu. Prvo probaj razmak, liniju ili promenu pozadine.

## 6. Početna strana

Redosled segmenata u `Main.dc.html`:

1. **Uvod sa planetom**, dugme „Krenimo!“. Zauzima ceo prvi ekran. Donja ivica je ravna i blago se zatalasa tek kad krene skrol.
2. **Istraži Srbiju**: lista mesta se vrti od prvog pokreta skrola, uspori na turi i otvori karticu. „Sledeća tura“ vrti ponovo, „Pogledaj turu“ otvara turu.
3. **Telefon pod uglom**: tri koraka vezana za skrol. Telefon i tekst menjaju strane.
4. **Samo ti i mapa**: papirna mapa se rasklapa skrolom, putanja je obiđe, kompas se zavrti na prelaz, lupa prati miš.
5. **Svaka tura je i igra**: razglednica koja se sklapa, radi bez naloga.
6. **Spomenar**: knjiga se otvori, pa udari pečat.
7. **Postani autor** i **forma za objekte**, zatim footer.

Ture, cene, imena, fotografije i tekst u spomenaru su primeri.

### Putanja

- Isprekidana linija u mesingu (`16 13`, debljina 5) koja se crta skrolom, sa tačkom na vrhu. Vrh je na oko 62% visine ekrana.
- Nikad ne prelazi preko teksta. Na telefonu ide uz ivicu.
- Kod mape ulazi u zalepljeni segment i obiđe mapu. Kod „Postani autor“ prođe ispod dugmeta, dugme se upali, a tačka izađe levo sa ekrana.
- Računa se iz položaja elemenata, pa se ponovo računa kad se promeni širina ili visina strane.

### Uvodna animacija

Uvod zauzima celu visinu ekrana (`100svh`). Traje 3,8 s posle pauze od 0,3 s. Procenti su deo tog trajanja.

| Deo | Šta se dešava |
|---|---|
| 0–58% | Zemlja sa satelitskom slikom se okreće od Amerike do Srbije |
| 20–80% | zum, dok Srbija ne ispuni prostor ispod naslova |
| 44–60% | satelitska slika se pretapa u kartu u phthalu |
| 54–70% | Srbija se boji u mesing |
| 70–83% | ulaze naslov i dugme: opacity i pomak od 16 px |
| 80–100% | pinovi iskaču jedan po jedan, nisu klikabilni |

- Srbija se crta kao jedna celina, bez unutrašnjih linija.
- Naslov i dugme su u HTML-u od početka, samo sakriveni, i pojavljuju se i ako slika ili WebGL ne rade.
- Klik, skrol ili taster odmah prelaze na završno stanje.
- „Krenimo!“ zumira u Srbiju i na istom mestu se nastavlja mapa sa turama. Povratak na početnu ide istim putem unazad.
- Animacija se pušta jednom po sesiji (`sessionStorage`). Posle toga se odmah prikazuje završno stanje.
- Uz `prefers-reduced-motion` odmah prikaži završno stanje.
- Bez WebGL-a prikaži istu animaciju u bojama palete.
- Dugme „Ponovi uvod“ postoji samo u preview-u. Ne prenosi ga u aplikaciju.

Angular:

- Kugla se crta na canvas-u, a satelitska slika malim WebGL shader-om. `globe.gl` i Three.js nisu potrebni.
- Satelitsku sliku učitaj odvojeno od ostatka strane i napravi manju verziju za telefon.
- Render petlju drži van Angular change detection-a i pokreći je samo u browseru.
- U `ngOnDestroy` zaustavi petlju i oslobodi WebGL resurse. Kad se animacija završi, petlja staje.

## 7. Pokret

- Mikrointerakcije: 150–300 ms. Ulazak elemenata: 400–700 ms. Easing: `cubic-bezier(0.22, 1, 0.36, 1)`.
- Animiraj `transform`, `opacity` i `clip-path`. Vrednosti vezane za skrol se izglađuju, ne skaču.
- Animacija krene čim se segment pojavi, ne kad stigne do sredine.
- **Morph**: tura raste iz elementa na koji je kliknuto (kartica, pin ili dugme) i pri zatvaranju se vraća u njega. Otvaranje 680 ms, zatvaranje 520 ms. Slika, mesto i naziv su isti elementi od početka do kraja.
- **Učitavanje** je skeleton u obliku prave stranice, ne spinner.
- Na radnim ekranima (forme, profili, administracija) koristi samo mikrointerakcije i dugmad iz odeljka 8.
- Uz `prefers-reduced-motion: reduce` nema pomeranja ni zuma, a sav sadržaj je vidljiv.

## 8. Zajednički delovi

### Dugmad

Jedna komponenta za sva dugmad (klasa `.taster` u dizajnu).

| Stanje | Izgled |
|---|---|
| Mirno | donja ivica 4 px u tamnijoj nijansi iste boje |
| Hover | gore 2 px, uvećanje 1.025, svetlina 1.07. Bez strelica i bez pomeranja teksta |
| Pritisnuto | dole 4 px, ivica nestane, najmanje 150 ms da se vidi i kratak dodir |
| Klik | tri tanka prstena sa mesta klika; tastaturom iz sredine |
| Okvir | na hover se popuni sleva nadesno |
| Slanje | tekst na dugmetu: „Šaljem...“, pa potvrda |

### Header

- Logo i ime levo, meni i prijava desno. Klik na logo vodi na početnu, a na početnoj na vrh.
- Skloni se kad se skroluje nadole, vrati se kad se krene nagore. Miš uz gornju ivicu ga spusti.
- Na telefonu „Meni“ otvara meni preko celog ekrana, iz samog dugmeta.
- Isto ponašanje ima traka u prozoru ture. Znak u logu je privremen.

### Pretraga i lista tura (`Ture.dc.html`)

- Lista i mapa zajedno. Na telefonu se lista vuče preko mape.
- Na mapi su na početku samo pinovi. Prelaz preko kartice približi mapu i iscrta celu putanju, a odlazak vrati pogled.
- Aktivni filteri se vide na svojim dugmadima i mogu pojedinačno da se obrišu.
- Prazan rezultat kaže šta korisnik može da uradi i ima dugme „Prikaži sve ture“.

### Prozor ture

- Slika, ključni podaci, putanja i cena pre dugog opisa. Na telefonu su cena i kupovina zalepljeni pri dnu.

### Ostali ekrani

- **Autori i ugostitelji**: gušći i mirniji prikaz, isti tokeni, bez predela.
- Svaki ekran sa podacima ima stanja: učitavanje, prazno, greška.
- Greška u formi stoji uz polje i kaže kako da se ispravi.

## 9. Zabranjeno

- gradijenti između različitih boja, glassmorphism, sjaj, zamućene obojene mrlje
- emoji kao ikonice; ikonica iznad svakog naslova
- niz od tri iste kartice sa ikonicom, naslovom i rečenicom
- hover koji podiže karticu na koju ne može da se klikne
- isti fade-up na svakoj sekciji
- izmišljene brojke, ocene, utisci korisnika ili partneri
- fraze poput „otključaj“, „vrhunsko iskustvo“, „na sledeći nivo“
- stock fotografije koje nisu iz Srbije; bez fotografije koristi mapu rute

## 10. Kada je ekran gotov

- [ ] postojeće funkcionalnosti rade kao pre
- [ ] pregledan na 375, 768, 1024 i 1440 px, bez horizontalnog skrola
- [ ] radi tastaturom, fokus je vidljiv
- [ ] kontrast teksta je najmanje 4.5:1
- [ ] radi uz `prefers-reduced-motion`
- [ ] ispunjene su stavke za taj ekran iz `HANDOFF.md`
- [ ] nema stavki iz odeljka 9
