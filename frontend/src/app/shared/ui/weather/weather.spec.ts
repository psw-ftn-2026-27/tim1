import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { Weather, WeatherVisit } from './weather';

const location = { latitude: 45.229, longitude: 19.864 };
const days = Array.from({ length: 16 }, (_, index) => `2027-05-${13 + index}`);

// Rain is likely on the first day between 14:00 and 17:00; the service states the chance for the
// hour before, so the values stand at 15, 16 and 17.
function forecastResponse(): Response {
  const time = days.flatMap((day) =>
    Array.from({ length: 24 }, (_, hour) => `${day}T${hour.toString().padStart(2, '0')}:00`),
  );
  return Response.json({
    utc_offset_seconds: 7200,
    daily: {
      time: days,
      weather_code: days.map((_, index) => (index === 0 ? 61 : 0)),
      temperature_2m_max: days.map(() => 21.4),
      temperature_2m_min: days.map(() => 12.6),
      wind_speed_10m_max: days.map(() => 22.1),
      precipitation_probability_max: days.map((_, index) => (index === 0 ? 80 : 5)),
    },
    hourly: {
      time,
      temperature_2m: time.map(() => 20),
      precipitation_probability: time.map((_, index) => (index >= 15 && index <= 17 ? 80 : 0)),
    },
  });
}

describe('Weather', () => {
  const request = vi.fn<typeof fetch>();
  let fixture: ComponentFixture<Weather>;

  async function show(visit: WeatherVisit | null = null): Promise<string> {
    fixture.componentRef.setInput('location', location);
    fixture.componentRef.setInput('visit', visit);
    await fixture.whenStable();
    await new Promise((resolve) => setTimeout(resolve));
    await fixture.whenStable();
    return (fixture.nativeElement as HTMLElement).textContent.replace(/\s+/g, ' ');
  }

  beforeEach(() => {
    // 10:30 at the location
    vi.useFakeTimers({ toFake: ['Date'], now: new Date('2027-05-13T08:30:00Z') });
    vi.stubGlobal('fetch', request);
    request.mockImplementation(async () => forecastResponse());
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    fixture = TestBed.createComponent(Weather);
  });

  afterEach(() => {
    request.mockReset();
    vi.unstubAllGlobals();
    vi.useRealTimers();
  });

  it('prikazuje pet dana i upozorenje za ostatak dana', async () => {
    const text = await show();

    expect(fixture.nativeElement.querySelectorAll('.day')).toHaveLength(5);
    expect(text).toContain('Today');
    expect(text).toContain('Rain is likely today 14:00–17:00.');
  });

  it('ne upozorava na sate koji su prošli', async () => {
    vi.setSystemTime(new Date('2027-05-13T15:10:00Z'));

    expect(await show()).not.toContain('is likely');
  });

  it('upozorava samo kada kiša pada tokom obilaska', async () => {
    expect(await show({ date: days[0], from: 720, to: 920 })).toContain(
      'Rain is likely 14:00–16:00, while you are on the tour.',
    );
    expect(await show({ date: days[0], from: 480, to: 840 })).not.toContain('is likely');
    expect(await show({ date: days[0], from: 720, to: null })).not.toContain('is likely');
  });

  it('javlja da za daleki dan nema prognoze', async () => {
    const text = await show({ date: '2027-07-01', from: 720, to: 920 });

    expect(text).toContain('There is a forecast only for today and the next 15 days.');
  });

  it('prikazuje poruku kada servis ne odgovori, a sledeći put pokušava ponovo', async () => {
    request.mockRejectedValueOnce(new TypeError('Failed to fetch'));

    expect(await show()).toContain('The forecast is not available right now.');

    fixture.componentRef.setInput('location', { ...location });
    expect(await show()).toContain('Today');
  });

  it('zadržava prognozu dok lokacija nije poznata i za isto mesto pita samo jednom', async () => {
    await show();
    fixture.componentRef.setInput('location', null);
    await fixture.whenStable();
    expect(fixture.nativeElement.textContent).toContain('Today');

    fixture.componentRef.setInput('location', { ...location });
    await fixture.whenStable();
    expect(request).toHaveBeenCalledTimes(1);
    expect(request.mock.calls[0][0]).toContain('latitude=45.229&longitude=19.864');
    expect(request.mock.calls[0][1]).toEqual({ credentials: 'omit' });
  });
});
