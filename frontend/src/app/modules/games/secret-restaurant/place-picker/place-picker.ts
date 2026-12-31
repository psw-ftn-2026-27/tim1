import { Component, input, output } from '@angular/core';
import { DishLabel, GuessablePlaceDto, KitchenKind } from '../../api/games-api-types';

export const KITCHEN_KIND_NAMES: Record<KitchenKind, string> = {
  Bakery: 'Pekara',
  Cafe: 'Kafe',
  PastryShop: 'Poslastičarnica',
  Grill: 'Roštilj',
  HomeCooking: 'Domaća kuhinja',
  Fish: 'Riblji restoran',
};

export const DISH_LABEL_NAMES: Record<DishLabel, string> = {
  Hot: 'toplo',
  Cold: 'hladno',
  Sweet: 'slatko',
  EatenByHand: 'jede se rukama',
  EatenWithSpoon: 'jede se kašikom',
  FromTheOven: 'iz rerne',
  Grilled: 'sa roštilja',
  Fried: 'prženo',
  ForSharing: 'za deljenje',
};

// The places a player can guess. The labels are shown, because the hints count them.
@Component({
  selector: 'app-place-picker',
  styleUrl: './place-picker.scss',
  templateUrl: './place-picker.html',
})
export class PlacePicker {
  readonly places = input.required<GuessablePlaceDto[]>();
  readonly triedIds = input.required<string[]>();
  readonly selectedId = input.required<string | null>();
  readonly disabled = input(false);
  readonly picked = output<string>();

  protected readonly kindNames = KITCHEN_KIND_NAMES;
  protected readonly labelNames = DISH_LABEL_NAMES;
}
