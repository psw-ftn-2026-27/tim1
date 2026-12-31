import { inject } from '@angular/core';
import { CanActivateFn, Router, Routes } from '@angular/router';
import { Auth } from '../../core/auth/auth';
import { AreaLeaderboard } from './challenge-exploration/area-leaderboard/area-leaderboard';
import { AreaProgress } from './challenge-exploration/area-progress/area-progress';
import { Explore } from './challenge-exploration/explore/explore';
import { ChallengeList } from './challenge-overview/challenge-list/challenge-list';
import { CreateExplorationArea } from './exploration-area-management/create-exploration-area/create-exploration-area';
import { EditExplorationArea } from './exploration-area-management/edit-exploration-area/edit-exploration-area';
import { ExplorationAreaStatistics } from './exploration-area-management/exploration-area-statistics/exploration-area-statistics';
import { ExplorationAreas } from './exploration-area-management/exploration-areas/exploration-areas';
import { CreateFoodPlace } from './food-place-management/create-food-place/create-food-place';
import { FoodPlaces } from './food-place-management/food-places/food-places';
import { GamesHome } from './games-home/games-home';
import { GastroChallengeDetails } from './gastro-challenge-browsing/gastro-challenge-details/gastro-challenge-details';
import { GastroChallenges } from './gastro-challenge-browsing/gastro-challenges/gastro-challenges';
import { EditChallengeEntry } from './gastro-challenge-entries/edit-challenge-entry/edit-challenge-entry';
import { EnterGastroChallenge } from './gastro-challenge-entries/enter-gastro-challenge/enter-gastro-challenge';
import { GastroChallengeRanking } from './gastro-challenge-ranking/gastro-challenge-ranking/gastro-challenge-ranking';
import { CompareDishes } from './gastro-challenge-tasting/compare-dishes/compare-dishes';
import { CreateGastroChallenge } from './gastro-challenge-management/create-gastro-challenge/create-gastro-challenge';
import { PostcardAlbum } from './postcards/postcard-album/postcard-album';
import { PostcardPage } from './postcards/postcard-page/postcard-page';
import { TourReward } from './tour-rewards/tour-reward/tour-reward';
import { QuestAnalytics } from './quest-analytics/quest-analytics/quest-analytics';
import { EditQuest } from './quest-management/edit-quest/edit-quest';
import { MyQuests } from './quest-management/my-quests/my-quests';
import { PendingQuests } from './quest-review/pending-quests/pending-quests';
import { ReviewQuest } from './quest-review/review-quest/review-quest';
import { PlayQuest } from './quest-playing/play-quest/play-quest';
import { PublishedQuests } from './quest-playing/published-quests/published-quests';
import { CreateLocationChallenge } from './location-challenge-management/create-location-challenge/create-location-challenge';
import { EditLocationChallenge } from './location-challenge-management/edit-location-challenge/edit-location-challenge';
import { LocationChallenges } from './location-challenge-management/location-challenges/location-challenges';
import { LocationChallengeAttempt } from './location-challenge-solving/location-challenge-attempt/location-challenge-attempt';
import { NearbyLocationChallenges } from './location-challenge-solving/nearby-location-challenges/nearby-location-challenges';
import { CreateQuiz } from './quiz-management/create-quiz/create-quiz';
import { EditQuiz } from './quiz-management/edit-quiz/edit-quiz';
import { Quizzes } from './quiz-management/quizzes/quizzes';
import { CreateSocialChallenge } from './social-challenge-management/create-social-challenge/create-social-challenge';
import { EditSocialChallenge } from './social-challenge-management/edit-social-challenge/edit-social-challenge';
import { AvailableQuizzes } from './quiz-playing/available-quizzes/available-quizzes';
import { PlayQuiz } from './quiz-playing/play-quiz/play-quiz';
import { DiscoveredPlaces } from './secret-restaurant/discovered-places/discovered-places';
import { PlaySecretRestaurant } from './secret-restaurant/play-secret-restaurant/play-secret-restaurant';
import { SocialChallenges } from './social-challenge-management/social-challenges/social-challenges';
import { AvailableSocialChallenges } from './social-challenge-participation/available-social-challenges/available-social-challenges';
import { PlaySocialChallenge } from './social-challenge-participation/play-social-challenge/play-social-challenge';

const requireAdministrator: CanActivateFn = () => {
  const auth = inject(Auth);
  return auth.user()?.roles.includes('administrator') === true
    ? true
    : inject(Router).createUrlTree(['/games']);
};

const requireExplorer: CanActivateFn = () => {
  const auth = inject(Auth);
  return auth.user()?.roles.includes('explorer') === true
    ? true
    : inject(Router).createUrlTree(['/games']);
};

const requireVenue: CanActivateFn = () => {
  const auth = inject(Auth);
  return auth.user()?.roles.includes('venue') === true
    ? true
    : inject(Router).createUrlTree(['/games']);
};

const requireGastroChallengeViewer: CanActivateFn = () => {
  const roles = inject(Auth).user()?.roles ?? [];
  return roles.includes('administrator') || roles.includes('explorer') || roles.includes('venue')
    ? true
    : inject(Router).createUrlTree(['/games']);
};

export const gamesRoutes: Routes = [
  { path: '', component: GamesHome },
  { path: 'tour-rewards/:sessionId', component: TourReward, canActivate: [requireExplorer] },
  { path: 'postcards', component: PostcardAlbum, canActivate: [requireExplorer] },
  { path: 'postcards/:sessionId', component: PostcardPage, canActivate: [requireExplorer] },
  { path: 'quests', component: MyQuests, canActivate: [requireExplorer] },
  { path: 'quests/review', component: PendingQuests, canActivate: [requireAdministrator] },
  { path: 'quests/review/:id', component: ReviewQuest, canActivate: [requireAdministrator] },
  { path: 'quests/play', component: PublishedQuests, canActivate: [requireExplorer] },
  { path: 'quests/play/:id', component: PlayQuest, canActivate: [requireExplorer] },
  { path: 'quests/:id/edit', component: EditQuest, canActivate: [requireExplorer] },
  { path: 'quests/:id/analytics', component: QuestAnalytics, canActivate: [requireExplorer] },
  { path: 'challenges', component: ChallengeList, canActivate: [requireAdministrator] },
  { path: 'quizzes', component: Quizzes, canActivate: [requireAdministrator] },
  { path: 'quizzes/new', component: CreateQuiz, canActivate: [requireAdministrator] },
  { path: 'quizzes/:id/edit', component: EditQuiz, canActivate: [requireAdministrator] },
  { path: 'play/quizzes', component: AvailableQuizzes, canActivate: [requireExplorer] },
  { path: 'play/quizzes/:id', component: PlayQuiz, canActivate: [requireExplorer] },
  { path: 'play/social-challenges', component: AvailableSocialChallenges, canActivate: [requireExplorer] },
  { path: 'play/social-challenges/:id', component: PlaySocialChallenge, canActivate: [requireExplorer] },
  { path: 'social-challenges', component: SocialChallenges },
  { path: 'social-challenges/new', component: CreateSocialChallenge },
  { path: 'social-challenges/:id/edit', component: EditSocialChallenge },
  {
    path: 'location-challenges',
    component: LocationChallenges,
    canActivate: [requireAdministrator],
  },
  {
    path: 'location-challenges/new',
    component: CreateLocationChallenge,
    canActivate: [requireAdministrator],
  },
  {
    path: 'location-challenges/:id/edit',
    component: EditLocationChallenge,
    canActivate: [requireAdministrator],
  },
  {
    path: 'location-challenges/nearby',
    component: NearbyLocationChallenges,
    canActivate: [requireExplorer],
  },
  {
    path: 'location-challenges/:id/attempt',
    component: LocationChallengeAttempt,
    canActivate: [requireExplorer],
  },
  {
    path: 'exploration-areas',
    component: ExplorationAreas,
    canActivate: [requireAdministrator],
  },
  {
    path: 'exploration-areas/new',
    component: CreateExplorationArea,
    canActivate: [requireAdministrator],
  },
  {
    path: 'exploration-areas/:id/edit',
    component: EditExplorationArea,
    canActivate: [requireAdministrator],
  },
  {
    path: 'exploration-areas/:id/statistics',
    component: ExplorationAreaStatistics,
    canActivate: [requireAdministrator],
  },
  { path: 'food-places', component: FoodPlaces, canActivate: [requireAdministrator] },
  { path: 'food-places/new', component: CreateFoodPlace, canActivate: [requireAdministrator] },
  { path: 'secret-restaurant', component: PlaySecretRestaurant, canActivate: [requireExplorer] },
  {
    path: 'secret-restaurant/discovered',
    component: DiscoveredPlaces,
    canActivate: [requireExplorer],
  },
  {
    path: 'gastro-challenges',
    component: GastroChallenges,
    canActivate: [requireGastroChallengeViewer],
  },
  {
    path: 'gastro-challenges/new',
    component: CreateGastroChallenge,
    canActivate: [requireAdministrator],
  },
  {
    path: 'gastro-challenges/:id',
    component: GastroChallengeDetails,
    canActivate: [requireGastroChallengeViewer],
  },
  {
    path: 'gastro-challenges/:id/ranking',
    component: GastroChallengeRanking,
    canActivate: [requireGastroChallengeViewer],
  },
  {
    path: 'gastro-challenges/:id/entry/new',
    component: EnterGastroChallenge,
    canActivate: [requireVenue],
  },
  {
    path: 'gastro-challenges/:id/entry/edit',
    component: EditChallengeEntry,
    canActivate: [requireVenue],
  },
  {
    path: 'gastro-challenges/:id/comparison',
    component: CompareDishes,
    canActivate: [requireExplorer],
  },
  { path: 'explore', component: Explore, canActivate: [requireExplorer] },
  { path: 'explore/areas', component: AreaProgress, canActivate: [requireExplorer] },
  {
    path: 'explore/areas/:id/leaderboard',
    component: AreaLeaderboard,
    canActivate: [requireExplorer],
  },
];
