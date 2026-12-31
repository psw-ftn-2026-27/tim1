# Bezbednosna analiza aplikacije Explorer — MarkoMile

Rezultat bezbednosne analize sprovedene nad lokalnom kopijom aplikacije (grana
`analysis/MarkoMile`, decembar 2026). Pitanje analize: **može li neko da vidi ili promeni nešto
što ne bi smeo**, a ne da li kod izgleda uredno. Ozbiljnost je ocenjena kao da je aplikacija
javno dostupna.

## Sadržaj

- [`konverzacija.md`](konverzacija.md) — uređen zapis razgovora/toka analize.
- [`izvestaj.md`](izvestaj.md) — nalazi s dokazima, sumnje, „provereno i ispravno", van obima.
- [`predlozi-resenja.md`](predlozi-resenja.md) — predlozi ispravki po timovima.
- [`handover-nalaz-2.md`](handover-nalaz-2.md) — samostalno uputstvo za implementaciju rešenja za
  nalaz 2 (ograničenje prijava).
- [`skripte/`](skripte/) — alat korišćen u analizi (audit i priprema okruženja). Vidi
  `skripte/README.md`.

## Sažetak nalaza

| # | Ozbiljnost | Nalaz |
|---|---|---|
| 1 | Visoka | Dvostruko trošenje novčanika (Payment nema kontrolu konkurentnosti) |
| 2 | Srednja–visoka | Prijava bez ograničenja broja pokušaja (brute force) |
| 3 | Srednja | Token preživljava promenu lozinke i produžava se bez kraja |
| 4 | Srednja (uslovno) | Razvojni ključ i lozinka baze u javnom repozitorijumu |
| 5 | Niska (osmatranje) | Token u `localStorage` pojačava svaki XSS |

Model vlasništva i uloga je opsežno proveren i **drži se**.

## Napomene

- Dokumenti ne sadrže lozinke, ključeve, tokene ni lične podatke (repo je javan).
- Runnable PoC za nalaz 1 (stvaranje vrednosti dvostrukim trošenjem) **nije** u repozitorijumu;
  čuva se lokalno dok se propust ne ispravi. U `skripte/` je samo nenaoružani audit/harness.
- Analiza i dokumenti nisu menjali kod aplikacije na grani `analysis/MarkoMile`.
