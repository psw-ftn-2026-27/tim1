import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { formatAmount } from '../../../../shared/util/format-amount';
import { MyEntryDto, MyEntryObstacle } from '../../api/games-api-types';

// Why the owner cannot enter the challenge, shown in place of the button.
const obstacleMessages: Record<MyEntryObstacle, string> = {
  NoVenue: 'Nemaš objekat koji može da se prijavi.',
  AlreadyEntered: 'Tvoj objekat je već prijavljen u ovaj izazov.',
  Ended: 'Izazov je završen.',
  OutsideArea: 'Tvoj objekat nije u području ovog izazova.',
  FreeAccountLimit:
    'Sa besplatnim nalogom objekat može da učestvuje samo u jednom izazovu u toku.',
};

// The owner's own entry, or the way to enter. The page keeps whether the withdrawal
// confirmation is open and runs the command.
@Component({
  imports: [ProtectedImage, RouterLink],
  selector: 'app-my-entry',
  styleUrl: './my-entry.scss',
  templateUrl: './my-entry.html',
})
export class MyEntry {
  readonly challengeId = input.required<string>();
  // Already formatted for display.
  readonly endsAt = input.required<string>();
  readonly myEntry = input.required<MyEntryDto>();
  readonly confirming = input(false);
  readonly pending = input(false);
  readonly confirmingChange = output<boolean>();
  readonly withdraw = output<void>();

  protected readonly formatAmount = formatAmount;

  protected readonly obstacleMessage = computed(() => {
    const obstacle = this.myEntry().obstacle;
    return obstacle === null ? null : obstacleMessages[obstacle];
  });
}
