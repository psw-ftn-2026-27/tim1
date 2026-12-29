import { Component, computed, input } from '@angular/core';
import { RiskAssessmentDto } from '../../api/payment-api-types';

@Component({
  selector: 'app-risk-details',
  styleUrl: './risk-details.scss',
  templateUrl: './risk-details.html',
})
export class RiskDetails {
  readonly risk = input.required<RiskAssessmentDto>();

  protected readonly counted = computed(() =>
    this.risk().signals.filter((signal) => signal.skippedBecause === null),
  );
  protected readonly skipped = computed(() =>
    this.risk().signals.filter((signal) => signal.skippedBecause !== null),
  );
}
