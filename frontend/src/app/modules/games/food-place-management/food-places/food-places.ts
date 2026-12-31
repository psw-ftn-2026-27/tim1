import { httpResource } from '@angular/common/http';
import { Component, computed, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { PlaceInterestDto } from '../../api/games-api-types';
import { KITCHEN_KIND_NAMES } from '../../secret-restaurant/place-picker/place-picker';

const MONTH_NAME = new Intl.DateTimeFormat('sr-Latn-RS', { month: 'long', year: 'numeric' });

@Component({
  imports: [RouterLink],
  selector: 'app-food-places',
  styleUrl: './food-places.scss',
  templateUrl: './food-places.html',
})
export class FoodPlaces {
  // 0 is this month, -1 the previous one, and so on.
  protected readonly monthOffset = signal(0);

  // The first day of the shown month.
  private readonly firstDay = computed(() => {
    const today = new Date();
    return new Date(today.getFullYear(), today.getMonth() + this.monthOffset(), 1);
  });
  protected readonly monthName = computed(() => MONTH_NAME.format(this.firstDay()));

  protected readonly interest = httpResource<PlaceInterestDto[]>(() => {
    const firstDay = this.firstDay();
    return `/api/games/food-places/interest?year=${firstDay.getFullYear()}&month=${firstDay.getMonth() + 1}`;
  });

  protected readonly kindNames = KITCHEN_KIND_NAMES;

  protected decimal(value: number): string {
    return value.toFixed(1).replace('.', ',');
  }
}
