import { CoordinateDto, TourDifficulty, TransportMode } from '../api/exploration-api-types';
import { toKm } from './serbia-map/serbia-drawing';

// How the tour list and the opened tour show the same tour: Serbian names of the server's values,
// the nearest town and an illustration.

export const DIFFICULTY_LABELS: Record<TourDifficulty, string> = {
  Easy: 'Laka',
  Moderate: 'Umerena',
  Hard: 'Teška',
};

export const TRANSPORT_LABELS: Record<TransportMode, string> = {
  Walking: 'Peške',
  Bicycle: 'Bicikl',
  Car: 'Auto',
};

export const TRANSPORT_ICONS: Record<TransportMode, string> = {
  Walking:
    'M11.1 3.8a1.9 1.9 0 1 0 3.8 0a1.9 1.9 0 1 0-3.8 0M12.4 8.2L10.6 13.6L13.6 16.2L14.4 21.5M10.6 13.6L9.8 17L7 21.5M12.4 8.2L15 11.4L18 12.2M12.4 8.2L8.6 9.8L7.4 13M18.4 9.6V21.5',
  Bicycle:
    'M1.5 16.5a4 4 0 1 0 8 0a4 4 0 1 0-8 0M14.5 16.5a4 4 0 1 0 8 0a4 4 0 1 0-8 0M5.5 16.5L9 9.5H15.5L12 16.5H5.5M9 9.5L12 16.5M7.4 7H10M8 7L9 9.5M18.5 16.5L14.8 6H17.4',
  Car: 'M3 16.5V12.5L5.2 7.6A2 2 0 0 1 7 6.4H17A2 2 0 0 1 18.8 7.6L21 12.5V16.5ZM3 12.5H21M5 16.5V19M19 16.5V19M6.5 14.6H7.5M16.5 14.6H17.5',
};

export const TOWNS: { name: string; location: CoordinateDto }[] = [
  { name: 'Beograd', location: { latitude: 44.817, longitude: 20.457 } },
  { name: 'Novi Sad', location: { latitude: 45.255, longitude: 19.845 } },
  { name: 'Niš', location: { latitude: 43.321, longitude: 21.896 } },
  { name: 'Kragujevac', location: { latitude: 44.013, longitude: 20.912 } },
  { name: 'Užice', location: { latitude: 43.856, longitude: 19.849 } },
  { name: 'Zaječar', location: { latitude: 43.904, longitude: 22.284 } },
  { name: 'Subotica', location: { latitude: 46.1, longitude: 19.665 } },
  { name: 'Sombor', location: { latitude: 45.774, longitude: 19.112 } },
  { name: 'Zrenjanin', location: { latitude: 45.38, longitude: 20.39 } },
  { name: 'Vršac', location: { latitude: 45.12, longitude: 21.303 } },
  { name: 'Šabac', location: { latitude: 44.747, longitude: 19.69 } },
  { name: 'Valjevo', location: { latitude: 44.27, longitude: 19.885 } },
  { name: 'Smederevo', location: { latitude: 44.665, longitude: 20.93 } },
  { name: 'Čačak', location: { latitude: 43.891, longitude: 20.35 } },
  { name: 'Kraljevo', location: { latitude: 43.724, longitude: 20.689 } },
  { name: 'Kruševac', location: { latitude: 43.58, longitude: 21.327 } },
  { name: 'Novi Pazar', location: { latitude: 43.137, longitude: 20.515 } },
  { name: 'Leskovac', location: { latitude: 42.998, longitude: 21.946 } },
  { name: 'Pirot', location: { latitude: 43.153, longitude: 22.586 } },
  { name: 'Vranje', location: { latitude: 42.551, longitude: 21.9 } },
  { name: 'Kladovo', location: { latitude: 44.607, longitude: 22.613 } },
  { name: 'Priština', location: { latitude: 42.663, longitude: 21.165 } },
];

// The first places are offered as centres of the search.
export const SEARCH_TOWNS = TOWNS.slice(0, 6);

const NEAR_KM = 45;

// "U blizini: Novi Sad", or an empty text far from every town of the list.
export function nearbyTown(location: CoordinateDto): string {
  const [x, y] = toKm(location);
  const distances = TOWNS.map((town) => {
    const [townX, townY] = toKm(town.location);
    return { name: town.name, km: Math.hypot(x - townX, y - townY) };
  });
  const nearest = distances.reduce((best, town) => (town.km < best.km ? town : best));
  return nearest.km <= NEAR_KM ? `U blizini: ${nearest.name}` : '';
}

const ILLUSTRATIONS: { image: string; words: string[] }[] = [
  { image: 'monastery', words: ['manastir', 'crkv', 'istorij', 'kultur'] },
  { image: 'fortress', words: ['tvrđav', 'tvrdjav', 'kul', 'zamak'] },
  { image: 'river', words: ['rek', 'meand', 'dunav', 'drin'] },
  { image: 'peak', words: ['vrh', 'planin', 'uspon', 'hiking'] },
  { image: 'viewpoint', words: ['vidik', 'šum', 'prirod', 'nature'] },
  { image: 'village', words: ['sel', 'hran', 'gastro', 'food', 'vin'] },
  { image: 'gorge', words: ['klisur', 'kanjon'] },
  { image: 'city', words: ['grad', 'city', 'urban', 'muzej'] },
  { image: 'lake', words: ['jezer', 'lake', 'ptic', 'porodic'] },
];

// The server has no cover photograph in the list, so a tour gets an illustration by its tags;
// without a match its ID always picks the same one.
export function illustration(tour: { id: string; tags: string[] }): string {
  const tags = tour.tags.map((tag) => tag.toLowerCase());
  const matching = ILLUSTRATIONS.find(({ words }) =>
    words.some((word) => tags.some((tag) => tag.startsWith(word))),
  );
  const sum = Array.from(tour.id).reduce((total, letter) => total + letter.charCodeAt(0), 0);
  const { image } = matching ?? ILLUSTRATIONS[sum % ILLUSTRATIONS.length];
  return `/images/tours/${image}.jpg`;
}

const HOURS = new Intl.NumberFormat('sr-Latn-RS', { maximumFractionDigits: 1 });

export function formatHours(minutes: number): string {
  return HOURS.format(Math.max(0.5, Math.round(minutes / 30) / 2));
}

export function formatPrice(price: number): string {
  return price === 0 ? 'Besplatno' : `${price.toLocaleString('sr-Latn-RS')} EC`;
}

// "1 tura", "3 ture", "12 tura"
export function formatTourCount(count: number): string {
  const teen = count % 100 >= 11 && count % 100 <= 14;
  const few = !teen && count % 10 >= 2 && count % 10 <= 4;
  return `${count} ${few ? 'ture' : 'tura'}`;
}
