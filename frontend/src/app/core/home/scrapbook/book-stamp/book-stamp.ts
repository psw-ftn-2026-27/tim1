import { Component, input } from '@angular/core';

// The wooden stamp that comes down on the left page and leaves its mark.
@Component({
  host: { '[class.open]': 'open()' },
  selector: 'app-book-stamp',
  styleUrl: './book-stamp.scss',
  templateUrl: './book-stamp.html',
})
export class BookStamp {
  readonly open = input.required<boolean>();
}
