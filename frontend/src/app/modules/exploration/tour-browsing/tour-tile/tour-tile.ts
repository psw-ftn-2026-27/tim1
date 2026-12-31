import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { formatLength } from '../../../../shared/util/format-length';
import { PricedTourDto } from '../../api/exploration-api-types';
import {
  DIFFICULTY_LABELS,
  TRANSPORT_ICONS,
  TRANSPORT_LABELS,
  formatHours,
  formatPrice,
  illustration,
  nearbyTown,
} from '../tour-look';

@Component({
  imports: [RouterLink],
  selector: 'app-tour-tile',
  styleUrl: './tour-tile.scss',
  templateUrl: './tour-tile.html',
})
export class TourTile {
  readonly tour = input.required<PricedTourDto>();

  protected readonly formatLength = formatLength;
  protected readonly formatHours = formatHours;
  protected readonly transportIcons = TRANSPORT_ICONS;
  protected readonly transportLabels = TRANSPORT_LABELS;
  protected readonly image = computed(() => `url('${illustration(this.tour())}')`);
  protected readonly nearby = computed(() => nearbyTown(this.tour().firstKeypointLocation));
  protected readonly time = computed(() => this.tour().transportTimes.at(0) ?? null);
  protected readonly bottom = computed(() => {
    const { difficulty, price, visitWaitMinutes } = this.tour();
    const parts = [DIFFICULTY_LABELS[difficulty], price === 0 ? 'besplatno' : formatPrice(price)];
    if (visitWaitMinutes !== null && visitWaitMinutes > 0)
      parts.push(`čekanje ${visitWaitMinutes} min`);
    return parts.join(', ');
  });
}
