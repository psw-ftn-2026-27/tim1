import { Component, computed, input, signal } from '@angular/core';
import { JourneyState } from '../journey';
import { Scenery } from '../scenery/scenery';

const DOMES = 2;

// Three steps told by a phone that turns with the scroll. The home page's journey moves the phone;
// this component shows the text and the screen of the current step.
@Component({
  imports: [Scenery],
  selector: 'app-phone-story',
  styleUrl: './phone-story.scss',
  templateUrl: './phone-story.html',
})
export class PhoneStory {
  readonly state = input.required<JourneyState>();

  protected readonly answer = signal<number | null>(null);
  protected readonly answers = [1, 2, 3];
  protected readonly question = computed(() => {
    if (this.answer() === null) return 'Koliko kupola vidiš?';
    return this.answer() === DOMES ? 'Tačno! Dve kupole.' : 'Nije, pogledaj još jednom.';
  });

  protected isRight(answer: number): boolean {
    return this.answer() === answer && answer === DOMES;
  }

  protected isWrong(answer: number): boolean {
    return this.answer() === answer && answer !== DOMES;
  }
}
