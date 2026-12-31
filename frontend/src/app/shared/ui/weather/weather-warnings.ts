import { ForecastHour } from './weather-forecast';

export const LIKELY_PRECIPITATION = 60;
export const HEAT_TEMPERATURE = 32;

export interface WeatherWarnings {
  // The affected hours as text, "14:00–17:00" or "08:00–09:00, 15:00–18:00"; null when there are none
  precipitation: string | null;
  heat: string | null;
}

export function findWarnings(hours: ForecastHour[]): WeatherWarnings {
  return {
    precipitation: describeHours(
      hours,
      (hour) => (hour.precipitationChance ?? 0) >= LIKELY_PRECIPITATION,
    ),
    heat: describeHours(hours, (hour) => hour.temperature >= HEAT_TEMPERATURE),
  };
}

// Joins neighbouring hours into one stretch.
function describeHours(
  hours: ForecastHour[],
  isAffected: (hour: ForecastHour) => boolean,
): string | null {
  const stretches: { from: number; to: number }[] = [];
  hours.forEach((hour, index) => {
    if (!isAffected(hour)) return;
    const last = stretches.at(-1);
    if (last && last.to === index - 1) {
      last.to = index;
    } else {
      stretches.push({ from: index, to: index });
    }
  });
  if (stretches.length === 0) return null;

  return stretches
    .map(({ from, to }) => `${hours[from].start.slice(11)}–${endOf(hours[to])}`)
    .join(', ');
}

function endOf(hour: ForecastHour): string {
  const end = Number(hour.start.slice(11, 13)) + 1;
  return `${end.toString().padStart(2, '0')}:00`;
}
