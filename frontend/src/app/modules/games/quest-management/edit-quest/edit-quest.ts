import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { Component, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProtectedImage } from '../../../../shared/ui/protected-image/protected-image';
import { serverMessage } from '../../../../shared/util/server-message';
import {
  QuestDetailDto,
  QuestLocationStepDto,
  QuestStartingQuizDto,
  SaveQuestDto,
  SaveQuestLocationStepDto,
  SaveStartingQuizDto,
} from '../../api/games-api-types';
import { questStatusLabel } from '../my-quests/my-quests';
import { QuestDetailsForm, createQuestDetailsForm } from '../quest-details-form/quest-details-form';
import { QuestManagement } from '../quest-management';
import { QuestQuizForm, createQuestQuizForm, emptyQuestion } from '../quest-quiz-form/quest-quiz-form';
import { QuestStepForm, createQuestStepForm } from '../quest-step-form/quest-step-form';

type Editor = 'details' | 'quiz' | 'step' | 'order' | 'remove';

@Component({
  selector: 'app-edit-quest',
  imports: [ProtectedImage, QuestDetailsForm, QuestQuizForm, QuestStepForm, RouterLink],
  templateUrl: './edit-quest.html',
  styleUrl: './edit-quest.scss',
})
export class EditQuest {
  private readonly management = inject(QuestManagement);
  readonly id = input.required<string>();

  protected readonly quest = httpResource<QuestDetailDto>(() => '/api/games/quests/' + this.id());
  protected readonly statusLabel = questStatusLabel;
  protected readonly detailsFields = createQuestDetailsForm();
  protected readonly quizFields = createQuestQuizForm();
  protected readonly stepFields = createQuestStepForm();
  protected readonly editor = signal<Editor | null>(null);
  protected readonly selectedStep = signal<QuestLocationStepDto | null>(null);
  protected readonly arrangedSteps = signal<QuestLocationStepDto[]>([]);
  protected readonly pending = signal(false);
  protected readonly working = computed(() => this.pending() || this.quest.isLoading());
  protected readonly success = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly unavailable = computed(() => {
    const error = this.quest.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });
  protected readonly photoBaseUrl = computed(() => '/api/games/quests/' + this.id() + '/photos');
  protected readonly uploadPhoto = (file: File): Promise<string> =>
    this.management.uploadPhoto(this.id(), file);

  protected canSubmit(quest: QuestDetailDto): boolean {
    return this.readyQuiz(quest.startingQuiz) && quest.steps.length >= 2;
  }

  private readyQuiz(quiz: QuestStartingQuizDto | null): boolean {
    return (
      quiz !== null &&
      quiz.latitude !== null &&
      quiz.longitude !== null &&
      quiz.questions.length > 0 &&
      quiz.questions.every(
        (question) =>
          question.answers.length >= 2 &&
          question.answers.filter((answer) => answer.isCorrect).length === 1,
      )
    );
  }

  protected editDetails(quest: QuestDetailDto): void {
    this.detailsFields().reset({ name: quest.name, description: quest.description });
    this.open('details');
  }

  protected editQuiz(quiz: QuestStartingQuizDto | null): void {
    if (quiz) {
      const { latitude, longitude, questions } = quiz;
      this.quizFields().reset({
        location: latitude === null || longitude === null ? null : { latitude, longitude },
        questions: questions.map(({ id, text, answers }) => {
          const selected = answers.findIndex((answer) => answer.isCorrect);
          return {
            id,
            text,
            answers: answers.map((answer) => ({ text: answer.text })),
            correctAnswer: selected === -1 ? '' : String(selected),
          };
        }),
      });
    } else {
      this.quizFields().reset({
        location: null,
        questions: [emptyQuestion()],
      });
    }
    this.open('quiz');
  }

  protected editStep(step: QuestLocationStepDto | null): void {
    this.selectedStep.set(step);
    this.stepFields().reset({
      location: step ? { latitude: step.latitude, longitude: step.longitude } : null,
      task: step?.task ?? '',
      textClue: step?.textClue ?? '',
      photoId: step?.photoId ?? null,
    });
    this.open('step');
  }

  protected confirmRemoval(step: QuestLocationStepDto): void {
    this.selectedStep.set(step);
    this.open('remove');
  }

  protected arrangeSteps(steps: QuestLocationStepDto[]): void {
    this.arrangedSteps.set([...steps]);
    this.open('order');
  }

  protected moveStep(index: number, direction: number): void {
    const steps = [...this.arrangedSteps()];
    const next = index + direction;
    if (next < 0 || next >= steps.length) return;
    [steps[index], steps[next]] = [steps[next]!, steps[index]!];
    this.arrangedSteps.set(steps);
  }

  protected cancel(): void {
    this.error.set(null);
    this.editor.set(null);
  }

  protected saveDetails(dto: SaveQuestDto): Promise<void> {
    return this.save(
      () => this.management.update(this.id(), dto),
      'Podaci potrage su sačuvani.',
      'Podatke potrage nije moguće sačuvati.',
    );
  }

  protected saveQuiz(dto: SaveStartingQuizDto): Promise<void> {
    return this.save(
      () => this.management.saveStartingQuiz(this.id(), dto),
      'Početni kviz je sačuvan.',
      'Početni kviz nije moguće sačuvati.',
    );
  }

  protected saveStep(dto: SaveQuestLocationStepDto): Promise<void> {
    const step = this.selectedStep();
    return this.save(
      () =>
        step
          ? this.management.updateLocationStep(this.id(), step.id, dto)
          : this.management.addLocationStep(this.id(), dto),
      step ? 'Lokacijski korak je sačuvan.' : 'Lokacijski korak je dodat.',
      'Lokacijski korak nije moguće sačuvati.',
    );
  }

  protected removeStep(step: QuestLocationStepDto): Promise<void> {
    return this.save(
      () => this.management.removeLocationStep(this.id(), step.id),
      'Lokacijski korak je uklonjen.',
      'Lokacijski korak nije moguće ukloniti.',
    );
  }

  protected saveOrder(): Promise<void> {
    const stepIds = this.arrangedSteps().map((step) => step.id);
    return this.save(
      () => this.management.reorderSteps(this.id(), { stepIds }),
      'Redosled je sačuvan.',
      'Redosled koraka nije moguće sačuvati.',
    );
  }

  protected submit(): Promise<void> {
    return this.save(
      () => this.management.submitForReview(this.id()),
      'Potraga je poslata na pregled.',
      'Potragu nije moguće poslati na pregled.',
    );
  }

  private open(editor: Editor): void {
    this.error.set(null);
    this.success.set(null);
    this.editor.set(editor);
  }

  private async save(
    command: () => Promise<unknown>,
    success: string,
    fallback: string,
  ): Promise<void> {
    if (this.working()) return;
    this.pending.set(true);
    this.error.set(null);
    this.success.set(null);
    try {
      await command();
      this.editor.set(null);
      this.success.set(success);
      this.quest.reload();
    } catch (failure) {
      this.error.set(serverMessage(failure, fallback));
    } finally {
      this.pending.set(false);
    }
  }
}
