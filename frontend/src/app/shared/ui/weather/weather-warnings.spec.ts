import { describe, expect, it } from 'vitest';
import type { ForecastHour } from './weather-forecast';
import { findWarnings } from './weather-warnings';

function hour(start: number, precipitationChance: number | null, temperature = 20): ForecastHour {
  return {
    start: `2027-05-13T${start.toString().padStart(2, '0')}:00`,
    precipitationChance,
    temperature,
  };
}

describe('findWarnings', () => {
  it('spaja susedne sate u jedan raspon', () => {
    const warnings = findWarnings([hour(13, 59), hour(14, 60), hour(15, 80), hour(16, 10)]);

    expect(warnings).toEqual({ precipitation: '14:00–16:00', heat: null });
  });

  it('navodi svaki raspon posebno, a kraj dana kao 24:00', () => {
    const warnings = findWarnings([hour(21, 70), hour(22, 0), hour(23, 70)]);

    expect(warnings.precipitation).toBe('21:00–22:00, 23:00–24:00');
  });

  it('upozorava na vrućinu od 32 stepena', () => {
    const warnings = findWarnings([hour(12, 0, 31.9), hour(13, 0, 32), hour(14, 0, 35)]);

    expect(warnings).toEqual({ precipitation: null, heat: '13:00–15:00' });
  });

  it('ne upozorava kada servis nema verovatnoću', () => {
    expect(findWarnings([hour(12, null)])).toEqual({ precipitation: null, heat: null });
  });
});
