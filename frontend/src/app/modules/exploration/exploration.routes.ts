import { inject, isDevMode } from '@angular/core';
import { Router } from '@angular/router';
import { Auth } from '../../core/auth/auth';
import { PositionTest } from './user-positioning/position-test/position-test';
import { Routes } from '@angular/router';
import { CreateTour } from './tour-authoring/create-tour/create-tour';
import { CreateTourFromSurvey } from './tour-authoring/create-tour-from-survey/create-tour-from-survey';
import { AddKeypoint } from './keypoint-authoring/add-keypoint/add-keypoint';
import { EditKeypoint } from './keypoint-authoring/edit-keypoint/edit-keypoint';
import { AddStorypoint } from './storypoint-authoring/add-storypoint/add-storypoint';
import { EditStorypoint } from './storypoint-authoring/edit-storypoint/edit-storypoint';
import { DeparturePlan } from './departure-planning/departure-plan/departure-plan';
import { TourAvailability } from './keypoint-availability-editing/tour-availability/tour-availability';
import { EditTour } from './tour-authoring/edit-tour/edit-tour';
import { MyTours } from './tour-authoring/my-tours/my-tours';
import { TourList } from './tour-browsing/tour-list/tour-list';
import { TourPreview } from './tour-browsing/tour-preview/tour-preview';
import { TourMap } from './tour-browsing/tour-map/tour-map';
import { PurchasedTours } from './tour-executing/purchased-tours/purchased-tours';
import { StoryCollection } from './tour-executing/story-collection/story-collection';
import { TourStoryCollection } from './tour-executing/tour-story-collection/tour-story-collection';
import { TourSession } from './tour-executing/tour-session/tour-session';
import { TourPreferences } from './tour-preference-editing/tour-preferences/tour-preferences';
import { StatisticsOverview } from './tour-statistics/statistics-overview/statistics-overview';
import { TourStatisticsDetails } from './tour-statistics/tour-statistics-details/tour-statistics-details';
import { ReviewTour } from './tour-reviewing/review-tour/review-tour';
import { TourReviews } from './tour-reviewing/tour-reviews/tour-reviews';
import { MySurveys } from './tour-survey-authoring/my-surveys/my-surveys';
import { CreateSurvey } from './tour-survey-authoring/create-survey/create-survey';
import { PublishedSurveys } from './tour-survey-responding/published-surveys/published-surveys';
import { RespondSurvey } from './tour-survey-responding/respond-survey/respond-survey';
import { SurveyResults } from './tour-survey-results/survey-results/survey-results';
import { MyBookings } from './tour-scheduling/my-bookings/my-bookings';

export const explorationRoutes: Routes = [
  { path: '', component: TourList },
  {
    path: 'position-test',
    component: PositionTest,
    canActivate: [
      () =>
        (isDevMode() && inject(Auth).user()?.roles.includes('explorer')) ||
        inject(Router).createUrlTree(['/exploration']),
    ],
  },
  { path: 'mine', component: MyTours },
  { path: 'create', component: CreateTour },
  { path: 'create/from-survey/:surveyId', component: CreateTourFromSurvey },
  { path: 'tour/:id', component: TourPreview },
  { path: 'tour/:id/edit', component: EditTour },
  { path: 'tour/:id/add-keypoint', component: AddKeypoint },
  { path: 'tour/:id/keypoint/:keypointId/edit', component: EditKeypoint },
  { path: 'tour/:id/keypoint/:keypointId/add-storypoint', component: AddStorypoint },
  { path: 'tour/:id/storypoint/:storypointId/edit', component: EditStorypoint },
  { path: 'tour/:id/availability', component: TourAvailability },
  { path: 'tour/:id/collection', component: TourStoryCollection },
  { path: 'tour/:id/plan', component: DeparturePlan },
  { path: 'preferences', component: TourPreferences },
  { path: 'purchased', component: PurchasedTours },
  { path: 'bookings', component: MyBookings },
  { path: 'map', component: TourMap },
  { path: 'execution/:id', component: TourSession },
  { path: 'execution/:id/collection', component: StoryCollection },
  { path: 'stats', component: StatisticsOverview },
  { path: 'stats/:tourId', component: TourStatisticsDetails },
  { path: 'tour/:id/review', component: ReviewTour },
  { path: 'tour/:id/reviews', component: TourReviews },
  { path: 'surveys', component: MySurveys },
  { path: 'surveys/create', component: CreateSurvey },
  { path: 'surveys/published', component: PublishedSurveys },
  { path: 'surveys/:id/respond', component: RespondSurvey },
  { path: 'surveys/:id/results', component: SurveyResults },
];
