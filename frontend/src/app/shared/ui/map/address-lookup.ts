import { Injectable } from '@angular/core';
import type { MapPin } from './map';

interface LookupResponse {
  address?: {
    road?: string;
    house_number?: string;
    postcode?: string;
    city?: string;
    town?: string;
    village?: string;
    municipality?: string;
  };
}

// Finds the address of a location with Nominatim, the public OpenStreetMap service. It uses
// fetch and not HttpClient, because the auth interceptor would send the user's token along.
@Injectable({ providedIn: 'root' })
export class AddressLookup {
  private nextRequestAt = 0;

  async findAddress(location: MapPin, signal: AbortSignal): Promise<string | null> {
    // The service allows one request a second; a click in the meantime aborts the waiting one.
    let waitMs = this.nextRequestAt - performance.now();
    while (waitMs > 0) {
      await new Promise<void>((resolve) => setTimeout(resolve, Math.ceil(waitMs)));
      signal.throwIfAborted();
      waitMs = this.nextRequestAt - performance.now();
    }
    this.nextRequestAt = performance.now() + 1000;

    const url =
      'https://nominatim.openstreetmap.org/reverse?format=jsonv2&accept-language=sr-Latn' +
      `&lat=${location.latitude}&lon=${location.longitude}`;
    const response = await fetch(url, { credentials: 'omit', signal });
    if (!response.ok) {
      throw new Error('Servis za adrese nije odgovorio.');
    }

    const { address }: LookupResponse = await response.json();
    if (!address) return null;

    const street = [address.road, address.house_number].filter(Boolean).join(' ');
    const place = address.city ?? address.town ?? address.village ?? address.municipality;
    const settlement = [address.postcode, place].filter(Boolean).join(' ');
    return [street, settlement].filter(Boolean).join(', ') || null;
  }
}
