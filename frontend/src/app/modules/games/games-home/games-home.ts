import { httpResource } from '@angular/common/http';
import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../../core/auth/auth';
import { SecretRestaurantDto } from '../api/games-api-types';

@Component({
  imports: [RouterLink],
  selector: 'app-games-home',
  styleUrl: './games-home.scss',
  templateUrl: './games-home.html',
})
export class GamesHome {
  private readonly auth = inject(Auth);

  protected readonly isAdministrator = computed(
    () => this.auth.user()?.roles.includes('administrator') ?? false,
  );
  protected readonly isExplorer = computed(
    () => this.auth.user()?.roles.includes('explorer') ?? false,
  );

  // Without enough places the game cannot be played, so its tile does not appear.
  private readonly secretRestaurant = httpResource<SecretRestaurantDto>(() =>
    this.isExplorer() ? '/api/games/secret-restaurant/today' : undefined,
  );
  protected readonly showSecretRestaurant = computed(
    () => this.secretRestaurant.hasValue() && this.secretRestaurant.value().isAvailable,
  );
}
