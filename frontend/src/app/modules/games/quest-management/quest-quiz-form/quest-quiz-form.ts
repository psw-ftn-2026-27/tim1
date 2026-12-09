import { Component, computed, input, output, signal } from '@angular/core';
import { form, FormField } from '@angular/forms/signals';
import { Map as LocationMap, type MapPin } from '../../../../shared/ui/map/map';
import { SaveStartingQuizDto } from '../../api/games-api-types';

interface QuestionFields {
  id: string | null;
  text: string;
  answers: { text: string }[];
  correctAnswer: string;
}

export function emptyQuestion(): QuestionFields {
  return { id: null, text: '', answers: [{ text: '' }, { text: '' }], correctAnswer: '' };
}

export function createQuestQuizForm() {
  return form(signal({ location: null as MapPin | null, questions: [emptyQuestion()] }));
}

@Component({
  selector: 'app-quest-quiz-form',
  imports: [FormField, LocationMap],
  templateUrl: './quest-quiz-form.html',
  styleUrl: './quest-quiz-form.scss',
})
export class QuestQuizForm {
  readonly fields = input.required<ReturnType<typeof createQuestQuizForm>>();
  readonly pending = input(false);
  readonly error = input<string | null>(null);
  readonly save = output<SaveStartingQuizDto>();
  readonly cancelled = output<void>();

  protected readonly pins = computed<MapPin[]>(() => {
    const location = this.fields().location().value();
    return location ? [location] : [];
  });

  protected addQuestion(): void {
    this.fields().questions().value.update((questions) => [...questions, emptyQuestion()]);
  }

  protected removeQuestion(index: number): void {
    this.fields().questions().value.update((questions) =>
      questions.filter((_, position) => position !== index),
    );
  }

  protected addAnswer(questionIndex: number): void {
    this.fields().questions[questionIndex]!.answers().value.update((answers) => [
      ...answers,
      { text: '' },
    ]);
  }

  protected removeAnswer(questionIndex: number, answerIndex: number): void {
    this.fields().questions[questionIndex]!().value.update((question) => {
      const selected = question.correctAnswer === '' ? -1 : Number(question.correctAnswer);
      const correctAnswer =
        selected < 0 || selected === answerIndex
          ? ''
          : String(selected > answerIndex ? selected - 1 : selected);
      return {
        ...question,
        correctAnswer,
        answers: question.answers.filter((_, index) => index !== answerIndex),
      };
    });
  }

  protected submit(event: Event): void {
    event.preventDefault();
    if (this.pending()) return;
    const { location, questions } = this.fields()().value();
    this.save.emit({
      latitude: location?.latitude ?? null,
      longitude: location?.longitude ?? null,
      questions: questions.map(({ id, text, answers, correctAnswer }) => ({
        id,
        text: text.trim(),
        answers: answers.map((answer, index) => ({
          text: answer.text.trim(),
          isCorrect: correctAnswer === String(index),
        })),
      })),
    });
  }
}
