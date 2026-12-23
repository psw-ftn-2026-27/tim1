import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { serverMessage } from '../../../../shared/util/server-message';
import { PurchasedTourDto } from '../../api/exploration-api-types';
import { TourExecuting } from '../tour-executing';

@Component({
  imports: [RouterLink],
  selector: 'app-purchased-tours',
  styleUrl: './purchased-tours.scss',
  templateUrl: './purchased-tours.html',
})
export class PurchasedTours {
  private readonly tourExecuting = inject(TourExecuting);
  private readonly router = inject(Router);

  protected readonly tours = httpResource<PurchasedTourDto[]>(
    () => '/api/exploration/tour-executions/purchased-tours',
  );

  protected readonly pending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected async start(tourId: string): Promise<void> {
    this.pending.set(true);
    this.error.set(null);
    try {
      const executionId = await this.tourExecuting.start({ tourId });
      await this.router.navigate(['/exploration/execution', executionId]);
    } catch (failure) {
      // 404: the tourist has no saved position yet.
      this.error.set(
        failure instanceof HttpErrorResponse && failure.status === 404
          ? 'Prvo postavi svoju poziciju u simulatoru pozicije, pa pokreni turu.'
          : serverMessage(failure, 'Turu nije moguće pokrenuti.'),
      );
      this.tours.reload();
    } finally {
      this.pending.set(false);
    }
  }
}
