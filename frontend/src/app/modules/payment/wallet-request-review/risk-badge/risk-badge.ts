import { Component, computed, input } from '@angular/core';
import { RiskLevel } from '../../api/payment-api-types';

const LEVEL_LABELS: Record<RiskLevel, string> = {
  Low: 'nizak rizik',
  Medium: 'srednji rizik',
  High: 'visok rizik',
  Unknown: 'rizik nepoznat',
};

const LEVEL_BADGES: Record<RiskLevel, string> = {
  Low: 'badge--success',
  Medium: 'badge--warning',
  High: 'badge--danger',
  Unknown: 'badge--info',
};

// Oznaka nivoa rizika: boja i tekst
@Component({
  selector: 'app-risk-badge',
  template: `<span class="badge" [class]="badge()">{{ label() }}</span>`,
})
export class RiskBadge {
  readonly level = input.required<RiskLevel>();

  protected readonly label = computed(() => LEVEL_LABELS[this.level()]);
  protected readonly badge = computed(() => LEVEL_BADGES[this.level()]);
}
