# Alat korišćen u bezbednosnoj analizi

Pomoćne skripte kojima je analiza sprovedena. Namena im je **provera (audit) i priprema
okruženja**, ne napad. Pisane su za jednokratnu upotrebu nad **izolovanim** okruženjem.

## Pravila korišćenja

- Nikada ne pokretati protiv baze `explorer` ni protiv instance na portovima 5000/4200.
- Napraviti posebnu bazu i pokrenuti server na slobodnom portu (vidi `server.sh`, podrazumevano
  port 5100 i baza `explorer_bezbednost`).
- Skripte čitaju razvojne pristupne podatke iz `backend/Host.Api/appsettings.Development.json`
  **u trenutku izvršavanja**; nijedna lozinka ni ključ nisu upisani u ove datoteke.
- Potrebno: Python sa paketima `requests` (i `psycopg` nije nužan — baza se čita preko `psql`),
  lokalni PostgreSQL, pokrenut .NET host.

## Datoteke

- `smtp.py` — minimalni SMTP sakupljač (hvata potvrdne/reset mejlove lokalno).
- `server.sh` — pokreće već izgrađen host na izolovanom portu/bazi/folderu za slike.
- `q.sh` — `psql` nad izolovanom bazom (podrazumevano `explorer_bezbednost`).
- `lib.py` — klijent za zahteve: registracija, prijava, parsiranje linkova iz mejlova.
- `setup.py` — pomoćnici: generisanje slike, pravljenje ture, dopuna novčanika, kupovina.
- `seed.py` — pravi resurse jednog korisnika za cross-user provere.
- `matrix.py` — matrica pristupa: po jedan zahtev na svaku tačku iz svih uloga (nalaženje
  nenamerno otvorenih tačaka).
- `idor.py` — provera vlasništva: drugi korisnik pokušava da pročita/izmeni tuđe resurse;
  očekuje se odbijanje. Koristan kao regresioni test autorizacije.

## Namerno izostavljeno

`conc.py` (dokaz koncepta za nalaz 1 — stvaranje vrednosti paralelnim trošenjem novčanika) **nije**
u repozitorijumu. Čuva se lokalno dok se propust u modulu Payment ne ispravi, da gotov napad ne bi
bio javno dostupan protiv nepopravljene instance.
