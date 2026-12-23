# Globalna pretraga u zaglavlju (`core/search/`)

Komponenta `app-global-search` stoji u zaglavlju (`app.html`) i vidi se samo prijavljenom
korisniku, jer `GET /api/search?q=` traži prijavu. Pripada platformskom timu; moduli je ne
uvoze. Tipovi u `search-api-types.ts` preslikavaju `Search.Application/GlobalSearch/*Dto`.

## Mapa grupa i ruta

Sve je na vrhu `global-search/global-search.ts`:

| Grupa | Naslov | Klik na pogodak | „Show all“ |
|---|---|---|---|
| `tours` | Tours | `/exploration?q=<naslov>` | `/exploration?q=<upit>` |
| `challenges` | Challenges | `/games/play/quizzes/<id>` ili `/games/location-challenges/<id>/attempt` | nema |
| `blogs` | Blogs | `/social/<id>` | `/social?q=<upit>` |
| `clubs` | Clubs | `/social/clubs/<id>` | `/social/clubs?q=<upit>` |

Grupa dela aplikacije u kom se korisnik nalazi ide na vrh liste (`topGroups`).

## Kako se dodaje grupa

1. Backend: nova `ISearchSource` sa novim imenom grupe (vidi `backend/Modules/Search/README.md`).
2. Ovde: ime grupe u `groupTitles`, ruta „Show all“ u `showAllPaths` (ako je ima), a u `hitLink`
   po jedan `case` za svaki tip pogotka. Po potrebi grupu dodajte i u `topGroups`.
