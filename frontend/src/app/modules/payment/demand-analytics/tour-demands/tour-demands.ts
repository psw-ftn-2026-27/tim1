import { httpResource } from '@angular/common/http';
import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { formatAmount } from '../../../../shared/util/format-amount';
import { TourDemandDto } from '../../api/payment-api-types';

@Component({
  imports: [RouterLink, RouterLinkActive],
  selector: 'app-tour-demands',
  styleUrl: './tour-demands.scss',
  templateUrl: './tour-demands.html',
})
export class TourDemands {
  // Server vraća samo ture čiji je korisnik vlasnik (P1) i samo zbirne brojeve (P2).
  protected readonly tours = httpResource<TourDemandDto[]>(() => '/api/payment/analytics');

  protected readonly formatAmount = formatAmount;
}
