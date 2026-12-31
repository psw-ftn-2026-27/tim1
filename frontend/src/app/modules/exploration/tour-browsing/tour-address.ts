import { TourDifficulty, TourSortOrder, TransportMode } from '../api/exploration-api-types';
import { SearchArea } from './serbia-map/serbia-map';
import { DIFFICULTY_LABELS, TRANSPORT_LABELS } from './tour-look';
import { TourCriteria } from './tour-search/tour-search';

// The filters of the tour list as the query of its address, so a list can be shared and refreshed.

// The visitor's own position is private, so an area around it never goes into the address.
export const MY_LOCATION = 'mene';

const SORT_ORDERS: TourSortOrder[] = [
  'Newest',
  'DifficultyAscending',
  'DifficultyDescending',
  'PriceAscending',
  'PriceDescending',
];

export interface TourAddress {
  criteria: TourCriteria;
  area: SearchArea | null;
}

export function writeAddress({ criteria: c, area }: TourAddress): string {
  const params = new URLSearchParams();
  const add = (name: string, value: string | number | null) => {
    if (value !== null && value !== '') params.append(name, String(value));
  };
  add('q', c.title);
  c.difficulties.forEach((difficulty) => add('difficulty', difficulty));
  c.transports.forEach((transport) => add('transport', transport));
  c.tags.forEach((tag) => add('tag', tag));
  add('minPrice', c.minPrice);
  add('maxPrice', c.maxPrice);
  add('minLength', c.minLength);
  add('maxLength', c.maxLength);
  add('date', c.visitDate);
  if (c.visitDate !== '') {
    add('departure', c.visitDeparture);
    add('visitTransport', c.visitTransport);
  }
  if (c.sort !== 'Newest') add('sort', c.sort);
  if (area !== null && area.name !== MY_LOCATION) {
    add('near', area.name);
    add('lat', area.center.latitude.toFixed(4));
    add('lon', area.center.longitude.toFixed(4));
    add('km', area.radiusKm);
  }
  return params.toString();
}

// Null when the address has no filter besides the text, so the saved taste may apply. Anyone can
// type an address, so a value that is not known is left out.
export function readAddress(query: string): TourAddress | null {
  const params = new URLSearchParams(query);
  if ([...params.keys()].every((name) => name === 'q')) return null;
  const number = (name: string) => {
    const value = params.get(name);
    return value === null || value === '' || !(Number(value) >= 0) ? null : Number(value);
  };
  const known = <T extends string>(name: string, values: readonly T[]): T[] =>
    values.filter((value) => params.getAll(name).includes(value));
  const transports = Object.keys(TRANSPORT_LABELS) as TransportMode[];
  const date = /^\d{4}-\d{2}-\d{2}$/.test(params.get('date') ?? '') ? params.get('date') : null;
  const time = /^\d{2}:\d{2}$/.test(params.get('departure') ?? '') ? params.get('departure') : null;

  const lat = number('lat');
  const lon = number('lon');
  const km = number('km');
  return {
    criteria: {
      title: params.get('q') ?? '',
      difficulties: known('difficulty', Object.keys(DIFFICULTY_LABELS) as TourDifficulty[]),
      transports: known('transport', transports),
      tags: params.getAll('tag'),
      minPrice: number('minPrice'),
      maxPrice: number('maxPrice'),
      minLength: number('minLength'),
      maxLength: number('maxLength'),
      visitDate: date ?? '',
      visitDeparture: date === null ? '' : (time ?? '10:00'),
      visitTransport: known('visitTransport', transports).at(0) ?? null,
      sort: known('sort', SORT_ORDERS).at(0) ?? 'Newest',
    },
    area:
      lat === null || lon === null || km === null || lat > 90 || lon > 180
        ? null
        : {
            name: params.get('near') ?? 'tačke na mapi',
            center: { latitude: lat, longitude: lon },
            radiusKm: Math.max(10, Math.min(200, km)),
          },
  };
}
