import { Injectable } from '@angular/core';

export interface WeatherLocation {
  latitude: number;
  longitude: number;
}

export type WeatherCondition =
  'Sunny' | 'Partly cloudy' | 'Cloudy' | 'Fog' | 'Rain' | 'Snow' | 'Thunderstorm';

export interface ForecastDay {
  // "yyyy-MM-dd", the day at the location
  date: string;
  condition: WeatherCondition;
  maxTemperature: number;
  minTemperature: number;
  maxWind: number;
  // In percent; null when the service has none for that day
  precipitationChance: number | null;
}

export interface ForecastHour {
  // "yyyy-MM-ddTHH:mm", the beginning of the hour, in the local time of the location
  start: string;
  temperature: number;
  precipitationChance: number | null;
}

export interface Forecast {
  // Today at the location is first
  days: ForecastDay[];
  hours: ForecastHour[];
  utcOffsetSeconds: number;
}

interface ForecastResponse {
  utc_offset_seconds: number;
  daily: {
    time: string[];
    weather_code: number[];
    temperature_2m_max: number[];
    temperature_2m_min: number[];
    wind_speed_10m_max: number[];
    precipitation_probability_max: (number | null)[];
  };
  hourly: {
    time: string[];
    temperature_2m: number[];
    precipitation_probability: (number | null)[];
  };
}

const FORECAST_DAYS = 16;
const KEEP_MS = 30 * 60 * 1000;

// The service describes the weather with the WMO codes, listed at https://open-meteo.com/en/docs
function toCondition(code: number): WeatherCondition {
  if (code <= 1) return 'Sunny';
  if (code === 2) return 'Partly cloudy';
  if (code === 3) return 'Cloudy';
  if (code <= 48) return 'Fog';
  if (code >= 95) return 'Thunderstorm';
  if ((code >= 71 && code <= 77) || code === 85 || code === 86) return 'Snow';
  return 'Rain';
}

// Reads the forecast from Open-Meteo, a public service without an account. It uses fetch and
// not HttpClient, because the auth interceptor would send the user's token along.
@Injectable({ providedIn: 'root' })
export class WeatherForecast {
  // One request per place in half an hour, however many times the pages ask.
  private readonly kept = new Map<string, { forecast: Promise<Forecast>; until: number }>();

  load(location: WeatherLocation): Promise<Forecast> {
    const place = `latitude=${location.latitude}&longitude=${location.longitude}`;
    const kept = this.kept.get(place);
    if (kept && kept.until > Date.now()) return kept.forecast;

    const forecast = this.request(place);
    this.kept.set(place, { forecast, until: Date.now() + KEEP_MS });
    // A failed request is not kept, so the next visit tries again.
    forecast.catch(() => this.kept.delete(place));
    return forecast;
  }

  private async request(place: string): Promise<Forecast> {
    const url =
      `https://api.open-meteo.com/v1/forecast?${place}&timezone=auto&forecast_days=${FORECAST_DAYS}` +
      '&daily=weather_code,temperature_2m_max,temperature_2m_min,wind_speed_10m_max,precipitation_probability_max' +
      '&hourly=temperature_2m,precipitation_probability';
    const response = await fetch(url, { credentials: 'omit' });
    if (!response.ok) {
      throw new Error('The weather service did not answer.');
    }

    const { daily, hourly, utc_offset_seconds }: ForecastResponse = await response.json();
    return {
      utcOffsetSeconds: utc_offset_seconds,
      days: daily.time.map((date, index) => ({
        date,
        condition: toCondition(daily.weather_code[index]),
        maxTemperature: Math.round(daily.temperature_2m_max[index]),
        minTemperature: Math.round(daily.temperature_2m_min[index]),
        maxWind: Math.round(daily.wind_speed_10m_max[index]),
        precipitationChance: daily.precipitation_probability_max[index],
      })),
      hours: hourly.time.map((start, index) => ({
        start,
        temperature: hourly.temperature_2m[index],
        // The service gives the chance for the hour before the stated time, so the chance for
        // the hour that begins now stands with the next one.
        precipitationChance: hourly.precipitation_probability[index + 1] ?? null,
      })),
    };
  }
}
