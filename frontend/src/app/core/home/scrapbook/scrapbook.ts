import { Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Auth } from '../../auth/auth';
import { MemoryBook } from './memory-book/memory-book';

@Component({
  imports: [MemoryBook, RouterLink],
  selector: 'app-scrapbook',
  styleUrl: './scrapbook.scss',
  templateUrl: './scrapbook.html',
})
export class Scrapbook {
  private readonly auth = inject(Auth);

  protected readonly target = computed(() =>
    this.auth.user()?.roles.includes('explorer') ? '/games/postcards' : '/register',
  );
}
