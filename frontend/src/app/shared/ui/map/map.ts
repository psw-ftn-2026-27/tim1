import {
  Component,
  DestroyRef,
  ElementRef,
  afterNextRender,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import {
  circle,
  divIcon,
  featureGroup,
  icon,
  latLng,
  latLngBounds,
  map,
  marker,
  polyline,
  tileLayer,
} from 'leaflet';
import type {
  DivIcon,
  FeatureGroup,
  Icon,
  Map as LeafletMap,
  LeafletMouseEvent,
  Marker,
} from 'leaflet';
import { AddressLookup } from './address-lookup';
import { MapRouting } from './map-routing';

// What a pin marks: an ordinary place, a tour's keypoint, the tourist's position, or a storypoint
// before and after it is discovered. A map that tells storypoints apart uses 'way-storypoint' for
// those on the way to a keypoint. Every kind has its own shape, not only its own color.
export type MapPinKind =
  | 'default'
  | 'keypoint'
  | 'position'
  | 'storypoint'
  | 'way-storypoint'
  | 'discovered-storypoint';

export interface MapPin {
  latitude: number;
  longitude: number;
  // Without a kind the pin is 'default'.
  kind?: MapPinKind;
  // The number written on a 'keypoint' pin, or on a 'storypoint' or 'way-storypoint' pin instead of
  // its dot; the other kinds do not show it.
  number?: number;
  // Text shown when the pin is hovered, tapped or focused. A click on a pin with a label does not
  // go through to the map.
  label?: string;
  // Makes one pin stand out: a highlighted pin is above the others, and a faded one is pale. A
  // highlighted 'storypoint' or 'way-storypoint' pin is also larger.
  emphasis?: 'highlighted' | 'faded';
  // Draws a circle of this radius around the pin; without it there is no circle.
  radiusMeters?: number;
}

export type MapRouteMode = 'Walking' | 'Bicycle' | 'Car';

export interface MapRouteRequest {
  points: readonly MapPin[];
  mode: MapRouteMode;
}

const pinIcon = icon({
  iconUrl: 'leaflet/marker-icon.png',
  iconRetinaUrl: 'leaflet/marker-icon-2x.png',
  shadowUrl: 'leaflet/marker-shadow.png',
  iconSize: [25, 41],
  iconAnchor: [12, 41],
  shadowSize: [41, 41],
});

// Leaflet creates these elements, so the component's styles do not reach them; the colors are
// tokens written in the drawing itself.
function drawnIcon(shape: string, size = 28): DivIcon {
  return divIcon({
    html: `<svg aria-hidden="true" width="${size}" height="${size}" viewBox="0 0 28 28">${shape}</svg>`,
    className: '',
    iconSize: [size, size],
    iconAnchor: [size / 2, size / 2],
  });
}

// A red circle with the keypoint's number
function keypointIcon(number: number | undefined): DivIcon {
  return drawnIcon(
    '<circle cx="14" cy="14" r="12" style="fill: var(--color-danger-solid); stroke: var(--color-danger-solid-text); stroke-width: 2" />' +
      `<text x="14" y="18.5" text-anchor="middle" style="fill: var(--color-danger-solid-text); font-size: 13px; font-weight: 700">${number ?? ''}</text>`,
  );
}

// A diamond with a dot, or with the number of the keypoint it belongs to
function storypointIcon(number: number | undefined, highlighted: boolean): DivIcon {
  return drawnIcon(
    '<path d="M14 2 26 14 14 26 2 14z" style="fill: var(--color-accent); stroke: var(--color-accent-text); stroke-width: 2" />' +
      (number === undefined
        ? '<circle cx="14" cy="14" r="3.5" style="fill: var(--color-accent-text)" />'
        : `<text x="14" y="18" text-anchor="middle" style="fill: var(--color-accent-text); font-size: 12px; font-weight: 700">${number}</text>`),
    highlighted ? 40 : 28,
  );
}

// A triangle with a dot, or with the number of the keypoint it leads to
function wayStorypointIcon(number: number | undefined, highlighted: boolean): DivIcon {
  return drawnIcon(
    '<path d="M14 2 27 25H1z" style="fill: var(--color-accent); stroke: var(--color-accent-text); stroke-width: 2; stroke-linejoin: round" />' +
      (number === undefined
        ? '<circle cx="14" cy="17.5" r="3.5" style="fill: var(--color-accent-text)" />'
        : `<text x="14" y="22" text-anchor="middle" style="fill: var(--color-accent-text); font-size: 12px; font-weight: 700">${number}</text>`),
    highlighted ? 40 : 28,
  );
}

// Leaflet reads a string as HTML, so the label goes in as plain text: people write these names.
function labelContent(label: string): HTMLElement {
  const content = document.createElement('span');
  content.textContent = label;
  return content;
}

function iconOf(kind: MapPinKind, number: number | undefined, highlighted: boolean): Icon | DivIcon {
  if (kind === 'keypoint') return keypointIcon(number);
  if (kind === 'storypoint') return storypointIcon(number, highlighted);
  if (kind === 'way-storypoint') return wayStorypointIcon(number, highlighted);
  return pinIcons[kind];
}

const pinIcons: Record<Exclude<MapPinKind, 'keypoint' | 'storypoint' | 'way-storypoint'>, Icon | DivIcon> = {
  default: pinIcon,
  // A round dot with a ring
  position: drawnIcon(
    '<circle cx="14" cy="14" r="9" style="fill: var(--color-alert-info-border); stroke: var(--color-text-strong); stroke-width: 3" />',
  ),
  // A square with a check mark
  'discovered-storypoint': drawnIcon(
    '<rect x="3" y="3" width="22" height="22" rx="3" style="fill: var(--color-state-published); stroke: var(--color-state-published-bg); stroke-width: 2" />' +
      '<path d="m8 14.5 4 4 8-9" style="fill: none; stroke: var(--color-state-published-bg); stroke-width: 3" />',
  ),
};

@Component({
  selector: 'app-map',
  templateUrl: './map.html',
  styleUrl: './map.scss',
})
export class Map {
  readonly pins = input.required<readonly MapPin[]>();
  readonly routeRequest = input<MapRouteRequest | null>(null);
  readonly selectionEnabled = input(false);
  readonly showSelectionPin = input(true);
  // When set, the view fits only the first time the map has pins; after that neither pins nor a
  // route move it. Otherwise it fits on every change of the pins and on every new route.
  readonly fitOnce = input(false);
  readonly routeLengthKm = output<number | null>();
  // Seconds per leg between consecutive pins, for the mode on screen; null while there is no route.
  readonly routeLegDurationsSeconds = output<number[] | null>();
  readonly locationSelected = output<MapPin>();
  // When enabled, the map looks up the address of every selected location. addressFound is
  // emitted only when there is one; the consumer decides whether to use it.
  readonly addressLookupEnabled = input(false);
  readonly addressFound = output<string>();

  protected readonly tileLoadFailed = signal(false);
  protected readonly routeStatus = signal<'idle' | 'loading' | 'not-found' | 'error'>('idle');
  protected readonly addressStatus = signal<'idle' | 'loading' | 'not-found'>('idle');
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly destroyRef = inject(DestroyRef);
  // After a click the map must stay where it is, so the pin remains under the cursor.
  private keepView = false;
  // True once the view has been fitted to the pins, for fitOnce.
  private fitted = false;
  private readonly routing = inject(MapRouting);
  private readonly addressLookup = inject(AddressLookup);
  private addressRequest: AbortController | null = null;
  private readonly mapView = signal<{
    map: LeafletMap;
    markers: FeatureGroup;
    route: FeatureGroup;
  } | null>(null);

  constructor() {
    afterNextRender(() => {
      const container = this.host.nativeElement.querySelector<HTMLElement>('.map');
      if (!container) return;

      const view = map(container);
      const markers = featureGroup().addTo(view);
      const route = featureGroup().addTo(view);
      const tiles = tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution:
          '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
      });

      let loadedTile = false;
      tiles.on('loading', () => (loadedTile = false));
      tiles.on('tileload', () => {
        loadedTile = true;
        this.tileLoadFailed.set(false);
      });
      tiles.on('load', () => this.tileLoadFailed.set(!loadedTile));
      tiles.addTo(view);

      let selectedPin: Marker | undefined;
      // Leaflet emits the map click after release and suppresses it after dragging.
      view.on('click', ({ latlng }: LeafletMouseEvent) => {
        if (!this.selectionEnabled()) return;
        this.keepView = true;
        this.locationSelected.emit({ latitude: latlng.lat, longitude: latlng.lng });
        if (this.addressLookupEnabled()) {
          void this.findAddress({ latitude: latlng.lat, longitude: latlng.lng });
        }
        if (!this.showSelectionPin()) return;

        if (selectedPin) {
          selectedPin.setLatLng(latlng);
        } else {
          selectedPin = marker(latlng, {
            icon: pinIcon,
            interactive: false,
            keyboard: false,
            alt: 'Izabrana lokacija',
            zIndexOffset: 1000,
          }).addTo(view);
        }
      });

      this.destroyRef.onDestroy(() => {
        this.addressRequest?.abort();
        view.remove();
      });
      this.mapView.set({ map: view, markers, route });
    });

    // Leaflet owns the map container's contents, so update its markers when the input changes.
    effect(() => {
      const view = this.mapView();
      if (!view) return;

      view.markers.clearLayers();
      // Built from the places and radii: a drawn circle has no bounds until the map has a view.
      const bounds = latLngBounds([]);
      for (const { latitude, longitude, kind = 'default', number, label, emphasis, radiusMeters } of this.pins()) {
        const location = latLng(latitude, longitude);
        // A click on a circle, or on a storypoint or position without a label, goes through to the
        // map, so it can choose a place there.
        const clickable = kind === 'default' || kind === 'keypoint' || label !== undefined;
        const pin = marker(location, {
          icon: iconOf(kind, number, emphasis === 'highlighted'),
          opacity: emphasis === 'faded' ? 0.45 : 1,
          zIndexOffset: emphasis === 'highlighted' ? 1000 : 0,
          interactive: clickable,
          keyboard: clickable,
        }).addTo(view.markers);
        if (label !== undefined) {
          pin.bindTooltip(labelContent(label), { direction: 'top', offset: [0, -14] });
        }
        if (radiusMeters === undefined) {
          bounds.extend(location);
        } else {
          circle(location, {
            radius: radiusMeters,
            color: 'var(--color-accent)',
            weight: 2,
            interactive: false,
          }).addTo(view.markers);
          // toBounds takes the side of the square around the place.
          bounds.extend(location.toBounds(radiusMeters * 2));
        }
      }

      if (this.fitOnce() && this.fitted) return;
      if (this.keepView && bounds.isValid()) return;
      if (bounds.isValid()) {
        this.fitted = true;
        view.map.fitBounds(bounds, { padding: [24, 24], maxZoom: 15, animate: false });
      } else {
        view.map.setView([44, 21], 6);
      }
    });

    effect((onCleanup) => {
      const view = this.mapView();
      const request = this.routeRequest();
      if (!view) return;

      view.route.clearLayers();
      this.routeLengthKm.emit(null);
      this.routeLegDurationsSeconds.emit(null);
      if (!request || request.points.length < 2) {
        this.routeStatus.set('idle');
        return;
      }

      const controller = new AbortController();
      onCleanup(() => controller.abort());
      this.routeStatus.set('loading');
      void this.showRoute(view, request, controller.signal);
    });
  }

  // A new click cancels the lookup of the previous one, so an old answer never replaces a new one.
  private async findAddress(location: MapPin): Promise<void> {
    this.addressRequest?.abort();
    const controller = new AbortController();
    this.addressRequest = controller;
    this.addressStatus.set('loading');
    try {
      const address = await this.addressLookup.findAddress(location, controller.signal);
      if (controller.signal.aborted) return;

      this.addressStatus.set(address === null ? 'not-found' : 'idle');
      if (address !== null) this.addressFound.emit(address);
    } catch {
      if (!controller.signal.aborted) this.addressStatus.set('not-found');
    }
  }

  private async showRoute(
    view: { map: LeafletMap; route: FeatureGroup },
    request: MapRouteRequest,
    signal: AbortSignal,
  ): Promise<void> {
    try {
      const result = await this.routing.findRoute(request, signal);
      if (signal.aborted || this.routeRequest() !== request) return;

      if (result === null) {
        this.routeStatus.set('not-found');
        this.routeLengthKm.emit(null);
        this.routeLegDurationsSeconds.emit(null);
        return;
      }

      const line = polyline(result.coordinates).addTo(view.route);
      if (!this.fitOnce()) {
        view.map.fitBounds(line.getBounds(), { padding: [24, 24], maxZoom: 15, animate: false });
      }
      this.routeStatus.set('idle');
      this.routeLengthKm.emit(result.lengthKm);
      this.routeLegDurationsSeconds.emit(result.legDurationsSeconds);
    } catch {
      if (signal.aborted || this.routeRequest() !== request) return;

      view.route.clearLayers();
      this.routeStatus.set('error');
      this.routeLengthKm.emit(null);
      this.routeLegDurationsSeconds.emit(null);
    }
  }
}
