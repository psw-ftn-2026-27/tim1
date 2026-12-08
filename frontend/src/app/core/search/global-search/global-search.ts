import { httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormField, debounce, form } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { SearchGroupDto, SearchHitDto, SearchResultDto } from '../search-api-types';

// Kuda vodi pogodak: putanja i, ako treba, query parametri.
interface HitLink {
  path: string;
  query: Record<string, string>;
}

// Mapa grupa i ruta na jednom mestu. Rute modula su njihova javna površina,
// pa se ovde samo pišu kao tekst, bez uvoza koda iz modula.
const groupTitles: Record<string, string> = {
  tours: 'Tours',
  challenges: 'Challenges',
  blogs: 'Blogs',
  clubs: 'Clubs',
};

// Stranica "Show all"; grupa koja je nema (challenges) nije u mapi.
const showAllPaths: Record<string, string> = {
  tours: '/exploration',
  blogs: '/social',
  clubs: '/social/clubs',
};

// Koje grupe idu na vrh u kom delu aplikacije
const topGroups: Record<string, string[]> = {
  '/exploration': ['tours'],
  '/games': ['challenges'],
  '/social': ['blogs', 'clubs'],
};

const maxHitsPerGroup = 3;

@Component({
  imports: [FormField, RouterLink],
  selector: 'app-global-search',
  styleUrl: './global-search.scss',
  templateUrl: './global-search.html',
  host: {
    // Klik unutar komponente samo podiže zastavicu; klik bilo gde u dokumentu je proverava
    '(click)': 'clickedInside = true',
    '(document:click)': 'onDocumentClick()',
  },
})
export class GlobalSearch {
  private readonly router = inject(Router);
  protected clickedInside = false;

  private readonly model = signal({ text: '' });

  // Server se ne pita na svaki taster, nego tek posle pauze od 300 ms
  protected readonly form = form(this.model, (path) => {
    debounce(path.text, 300);
  });

  // Tekst bez razmaka na krajevima; ispod 2 znaka adresa je undefined, pa se server ne pita
  private readonly query = computed(() => this.form.text().value().trim());

  protected readonly result = httpResource<SearchResultDto>(() =>
    this.query().length < 2 ? undefined : `/api/search?q=${encodeURIComponent(this.query())}`,
  );

  protected readonly open = signal(false);
  // Označeni pogodak; dok nije izabran drugi (ili je stari nestao), označen je prvi
  private readonly highlighted = signal<string | null>(null);

  // Panel se vidi samo kad je otvoren i kad ima šta da pokaže
  protected readonly panelVisible = computed(() => this.open() && this.query().length >= 2);

  // Grupe kojima je trenutni deo aplikacije na vrhu, ostale u redosledu servera
  protected readonly groups = computed<SearchGroupDto[]>(() => {
    const groups = this.result.hasValue() ? this.result.value().groups : [];
    const url = this.currentUrl();
    const prefix = Object.keys(topGroups).find((p) => url === p || url.startsWith(p + '/') || url.startsWith(p + '?'));
    const top = prefix === undefined ? [] : topGroups[prefix];
    const rank = (g: SearchGroupDto) => (top.includes(g.group) ? top.indexOf(g.group) : top.length);
    // sort je stabilan: grupe istog ranga ostaju u redosledu servera
    return [...groups].sort((a, b) => rank(a) - rank(b));
  });

  // Prikazani pogoci, po grupama
  protected readonly shown = computed(() =>
    this.groups().map((g) => ({ group: g, hits: g.hits.slice(0, maxHitsPerGroup) })),
  );

  // Svi prikazani pogoci u jednom nizu: po njemu idu strelice
  private readonly flatHits = computed(() => this.shown().flatMap((s) => s.hits.map((hit) => ({ group: s.group.group, hit }))));

  protected readonly activeId = computed(() => {
    const flat = this.flatHits();
    const id = this.highlighted();
    if (id !== null && flat.some((f) => f.hit.id === id)) {
      return id;
    }
    return flat.length > 0 ? flat[0].hit.id : null;
  });

  protected readonly suggestion = computed(() =>
    this.result.hasValue() ? this.result.value().suggestion : null,
  );

  private readonly currentUrl = computed(() => {
    const navigation = this.router.lastSuccessfulNavigation();
    return navigation === null ? '' : this.router.serializeUrl(navigation.finalUrl ?? navigation.extractedUrl);
  });

  protected title(group: string): string {
    return groupTitles[group] ?? group;
  }

  protected hitId(hit: SearchHitDto): string {
    return 'search-hit-' + hit.id;
  }

  protected hasShowAll(group: string): boolean {
    return group in showAllPaths;
  }

  protected showAllLink(group: string): HitLink {
    return { path: showAllPaths[group], query: { q: this.query() } };
  }

  protected hitLink(hit: SearchHitDto): HitLink {
    switch (hit.type) {
      case 'Tour':
        return { path: '/exploration', query: { q: hit.title } };
      case 'Quiz':
        return { path: `/games/play/quizzes/${hit.id}`, query: {} };
      case 'LocationChallenge':
        return { path: `/games/location-challenges/${hit.id}/attempt`, query: {} };
      case 'Blog':
        return { path: `/social/${hit.id}`, query: {} };
      case 'Club':
        return { path: `/social/clubs/${hit.id}`, query: {} };
      // A hit type missing above opens the home page. Add a case for every new type (see README).
      default:
        return { path: '/', query: {} };
    }
  }

  protected onFocus(): void {
    this.open.set(true);
  }

  protected onKeydown(event: KeyboardEvent): void {
    const flat = this.flatHits();
    const current = flat.findIndex((f) => f.hit.id === this.activeId());
    switch (event.key) {
      case 'ArrowDown':
      case 'ArrowUp': {
        event.preventDefault();
        this.open.set(true);
        if (flat.length === 0) {
          return;
        }
        // Bez preskakanja: na kraju liste ostaje poslednji, na početku prvi
        const next = event.key === 'ArrowDown' ? Math.min(current + 1, flat.length - 1) : Math.max(current - 1, 0);
        this.highlighted.set(flat[next].hit.id);
        return;
      }
      case 'Enter':
        // Enter before the pause of 300 ms ends, or while the server answers, would open a hit of the
        // previous text, so it waits: the typed text must be the one the shown hits belong to.
        if (this.panelVisible() && current >= 0 && this.resultMatchesTypedText(event)) {
          event.preventDefault();
          const link = this.hitLink(flat[current].hit);
          this.router.navigate([link.path], { queryParams: link.query });
          this.finish();
        }
        return;
      case 'Escape':
        this.open.set(false);
        return;
    }
  }

  private resultMatchesTypedText(event: KeyboardEvent): boolean {
    const typedText = (event.target as HTMLInputElement).value.trim();
    return typedText === this.query() && !this.result.isLoading();
  }

  protected onInput(): void {
    this.open.set(true);
  }

  protected pick(suggestion: string): void {
    this.model.set({ text: suggestion });
    this.open.set(true);
  }

  // Posle otvaranja pogotka: lista se zatvara, polje se prazni
  protected finish(): void {
    this.open.set(false);
    this.highlighted.set(null);
    this.model.set({ text: '' });
  }

  protected onDocumentClick(): void {
    if (!this.clickedInside) {
      this.open.set(false);
    }
    this.clickedInside = false;
  }
}
