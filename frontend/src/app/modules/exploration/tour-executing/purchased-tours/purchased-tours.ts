import { DatePipe } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Auth } from '../../../../core/auth/auth';
import { PageResult } from '../../../../shared/api/page-result';
import { serverMessage } from '../../../../shared/util/server-message';
import { CompletedTourExecutionDto, PurchasedTourDto } from '../../api/exploration-api-types';
import { TourExecuting } from '../tour-executing';

@Component({
  imports: [DatePipe, RouterLink],
  selector: 'app-purchased-tours',
  styleUrl: './purchased-tours.scss',
  templateUrl: './purchased-tours.html',
})
export class PurchasedTours {
  private readonly tourExecuting = inject(TourExecuting);
  private readonly router = inject(Router);
  private readonly auth = inject(Auth);
  private readonly historyPageSize = 10;

  protected readonly tours = httpResource<PurchasedTourDto[]>(
    () => '/api/exploration/tour-executions/purchased-tours',
  );
  protected readonly isExplorer = computed(() => this.auth.user()?.roles.includes('explorer') === true);
  protected readonly historyOpen = signal(false);
  protected readonly historyPage = signal(1);
  protected readonly history = httpResource<PageResult<CompletedTourExecutionDto>>(() =>
    this.isExplorer() && this.historyOpen()
      ? {
          url: '/api/exploration/tour-executions/completed',
          params: { page: this.historyPage(), pageSize: this.historyPageSize },
        }
      : undefined,
  );
  protected readonly historyPageCount = computed(() =>
    this.history.hasValue() ? Math.ceil(this.history.value().totalCount / this.historyPageSize) : 0,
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
