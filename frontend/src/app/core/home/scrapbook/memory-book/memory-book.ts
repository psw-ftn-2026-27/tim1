import { Component, DestroyRef, ElementRef, afterNextRender, inject, signal } from '@angular/core';
import { BookStamp } from '../book-stamp/book-stamp';

// A book that opens when it comes into view, and then gets its stamp.
@Component({
  imports: [BookStamp],
  selector: 'app-memory-book',
  styleUrl: './memory-book.scss',
  templateUrl: './memory-book.html',
})
export class MemoryBook {
  protected readonly open = signal(false);

  constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef);
    const destroyRef = inject(DestroyRef);
    afterNextRender(() => {
      const observer = new IntersectionObserver(
        (entries) => {
          if (!entries.some((entry) => entry.isIntersecting)) return;
          observer.disconnect();
          this.open.set(true);
        },
        { rootMargin: '0px 0px -30% 0px' },
      );
      observer.observe(host.nativeElement);
      destroyRef.onDestroy(() => observer.disconnect());
    });
  }
}
