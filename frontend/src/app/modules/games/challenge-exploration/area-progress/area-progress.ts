import { httpResource } from '@angular/common/http';
import { Component, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { formatDate } from '../../../../shared/util/format-date';
import { AreaProgressDto } from '../../api/games-api-types';

@Component({
  imports: [Map, RouterLink],
  selector: 'app-area-progress',
  styleUrl: './area-progress.scss',
  templateUrl: './area-progress.html',
})
export class AreaProgress {
  protected readonly areas = httpResource<AreaProgressDto[]>(() => '/api/games/exploration/areas');

  // The shared map cannot draw circles yet, so every area shows as its center.
  protected readonly centers = computed<MapPin[]>(() =>
    this.areas.hasValue() ? this.areas.value().map((area) => area.center) : [],
  );

  protected readonly formatDate = formatDate;

  // How much of the bar to fill, from 0 to 100.
  protected percent(count: number, total: number): number {
    return total === 0 ? 0 : (count / total) * 100;
  }
}
