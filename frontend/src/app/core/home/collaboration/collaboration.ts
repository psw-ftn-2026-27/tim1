import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../auth/auth';
import { Scenery } from '../scenery/scenery';

@Component({
  imports: [RouterLink, Scenery],
  selector: 'app-collaboration',
  styleUrl: './collaboration.scss',
  templateUrl: './collaboration.html',
})
export class Collaboration {
  private readonly auth = inject(Auth);

  // The path has reached the button "Postani autor", so the button lights up.
  readonly reached = input.required<boolean>();

  protected readonly authorTarget = computed(() =>
    this.auth.user()?.roles.includes('explorer') ? '/exploration/create' : '/register',
  );
}
