import { PageResult } from '../../../shared/api/page-result';

export type SocialChallengeStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface SocialChallengeDto {
  id: string;
  name: string;
  activeFrom: string;
  activeUntil: string;
  requiredParticipants: number;
  radiusMeters: number;
  experiencePoints: number;
  completionMessage: string;
  latitude: number;
  longitude: number;
  status: SocialChallengeStatus;
}

export interface CreateSocialChallengeDto {
  name: string;
  activeFrom: string;
  activeUntil: string;
  requiredParticipants: number;
  radiusMeters: number;
  experiencePoints: number;
  completionMessage: string;
  latitude: number | null;
  longitude: number | null;
}

export interface UpdateSocialChallengeDto {
  name: string;
  activeFrom: string;
  activeUntil: string;
  requiredParticipants: number;
  radiusMeters: number;
  experiencePoints: number;
  completionMessage: string;
  latitude: number | null;
  longitude: number | null;
}

export type QuizStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface QuizAnswerDto {
  text: string;
  isCorrect: boolean;
}

export interface QuizQuestionDto {
  id: string;
  text: string;
  answers: QuizAnswerDto[];
}

export interface QuizDto {
  id: string;
  name: string;
  instructions: string;
  experiencePoints: number;
  status: QuizStatus;
  createdAt: string;
  questions: QuizQuestionDto[];
  latitude: number | null;
  longitude: number | null;
}

export interface QuizSummaryDto {
  id: string;
  name: string;
  status: QuizStatus;
}

export interface QuizQuestionInputDto {
  id: string | null;
  text: string | null;
  answers: QuizAnswerDto[] | null;
}

export interface SaveQuizDto {
  name: string | null;
  instructions: string | null;
  experiencePoints: number | null;
  questions: QuizQuestionInputDto[] | null;
  latitude: number | null;
  longitude: number | null;
}

export type LocationChallengeStatus = 'Draft' | 'Published' | 'Retired' | 'Archived';

export interface LocationDto {
  latitude: number;
  longitude: number;
}

export interface HiddenPointDto {
  id: string;
  location: LocationDto;
  imageId: string;
}

export interface LocationChallengeDto {
  id: string;
  name: string;
  startLocation: LocationDto;
  experiencePoints: number;
  status: LocationChallengeStatus;
  hiddenPoints: HiddenPointDto[];
}

export interface LocationChallengeSummaryDto {
  id: string;
  name: string;
  hiddenPointCount: number;
  experiencePoints: number;
  status: LocationChallengeStatus;
}

export interface HiddenPointInputDto {
  location: LocationDto;
  imageId: string;
}

export interface SaveLocationChallengeDto {
  name: string;
  startLocation: LocationDto;
  experiencePoints: number;
  hiddenPoints: HiddenPointInputDto[];
}

export interface ChallengeOverviewItemDto {
  id: string;
  name: string;
  type: string;
  status: string;
  createdAt: string | null;
}

export interface ChallengeOverviewDto {
  page: PageResult<ChallengeOverviewItemDto>;
  hasChallenges: boolean;
}

export interface NearbyLocationChallengeDto {
  id: string;
  name: string;
  experiencePoints: number;
  distanceMeters: number;
  canActivate: boolean;
  isStarted: boolean;
}

export interface NearbyLocationChallengesDto {
  position: LocationDto | null;
  challenges: NearbyLocationChallengeDto[];
}

export interface SearchCircleDto {
  center: LocationDto;
  diameterMeters: number;
}

export interface AttemptPhotoDto {
  pointId: string;
  imageId: string;
  isDiscovered: boolean;
}

export interface LocationChallengeAttemptDto {
  id: string;
  challengeId: string;
  challengeName: string;
  circle: SearchCircleDto;
  photos: AttemptPhotoDto[];
  remainingPointCount: number;
  isSolved: boolean;
  startedAt: string;
  solvedAt: string | null;
  awardedExperiencePoints: number | null;
  compass: CompassReadingDto | null;
}

export interface AvailableQuizDto {
  id: string;
  name: string;
  experiencePoints: number;
  hasLocation: boolean;
  inProgress: boolean;
}

export type QuizPlayKind = 'NotStarted' | 'InProgress' | 'Completed' | 'Unavailable';

export interface QuizPlayQuestionDto {
  id: string;
  text: string;
  answers: string[];
}

export interface QuizPlayStateDto {
  quizId: string;
  kind: QuizPlayKind;
  quizName: string | null;
  experiencePoints: number | null;
  latitude: number | null;
  longitude: number | null;
  question: QuizPlayQuestionDto | null;
  questionNumber: number | null;
  questionCount: number | null;
  points: number | null;
  lastAnswerWasCorrect: boolean | null;
  correctAnswers: number | null;
  percent: number | null;
  experiencePointsAwarded: number | null;
}

export interface ActivateQuizDto {
  latitude: number;
  longitude: number;
}

export interface AnswerQuestionDto {
  questionId: string;
  answerIndex: number;
}

export interface AvailableSocialChallengeDto {
  challengeId: string;
  name: string;
  activeFrom: string;
  activeUntil: string;
  requiredParticipants: number;
  experiencePoints: number;
}

export type SocialChallengeParticipationStatus =
  | 'Available'
  | 'Participating'
  | 'Completed'
  | 'Unavailable';

export interface SocialChallengeParticipationDto {
  challengeId: string;
  name: string | null;
  activeFrom: string | null;
  activeUntil: string | null;
  requiredParticipants: number | null;
  radiusMeters: number | null;
  experiencePoints: number | null;
  status: SocialChallengeParticipationStatus;
  executionId: string | null;
  activeParticipants: number;
  isPresent: boolean;
  completionMessage: string | null;
  completedAt: string | null;
  experiencePointsAwarded: number | null;
  latitude: number | null;
  longitude: number | null;
}

export interface SaveSocialChallengePositionDto {
  latitude: number | null;
  longitude: number | null;
}

export type QuestStatus = 'Draft' | 'SubmittedForReview' | 'Returned' | 'Published';

export interface SaveQuestDto {
  name: string | null;
  description: string | null;
  xpReward: number;
}

export interface SaveStartingQuizDto {
  latitude: number | null;
  longitude: number | null;
  questions: QuizQuestionInputDto[] | null;
}

export interface SaveQuestLocationStepDto {
  latitude: number;
  longitude: number;
  task: string | null;
  textClue: string | null;
  photoId: string | null;
}

export interface ReorderQuestStepsDto {
  stepIds: string[];
}

export interface QuestSummaryDto {
  id: string;
  name: string;
  description: string;
  status: QuestStatus;
}

export interface QuestDetailDto {
  id: string;
  name: string;
  description: string;
  xpReward: number;
  status: QuestStatus;
  returnReason: string | null;
  startingQuiz: QuestStartingQuizDto | null;
  steps: QuestLocationStepDto[];
}

export interface QuestStartingQuizDto {
  latitude: number | null;
  longitude: number | null;
  questions: QuizQuestionDto[];
}

export interface QuestLocationStepDto {
  id: string;
  position: number;
  latitude: number;
  longitude: number;
  task: string;
  textClue: string | null;
  photoId: string | null;
}

export interface QuestReviewSummaryDto {
  id: string;
  name: string;
  description: string;
  authorId: string;
}

export interface QuestReviewDetailDto {
  id: string;
  name: string;
  description: string;
  xpReward: number;
  authorId: string;
  status: QuestStatus;
  publishedAt: string | null;
  returnReason: string | null;
  startingQuiz: QuestStartingQuizDto | null;
  steps: QuestLocationStepDto[];
}

export interface ReturnQuestForRevisionDto {
  reason: string | null;
}

export type ChallengeType = 'Quiz' | 'Social' | 'Location' | 'Quest' | 'SecretRestaurant';

export type CompassDirection =
  | 'North'
  | 'NorthEast'
  | 'East'
  | 'SouthEast'
  | 'South'
  | 'SouthWest'
  | 'West'
  | 'NorthWest';

export type DistanceBand = 'Near' | 'Medium' | 'Far';

export interface CompassReadingDto {
  direction: CompassDirection;
  band: DistanceBand;
}

export interface ChallengeTypeCountDto {
  type: ChallengeType;
  count: number;
}

export type ExplorationAreaStatus = 'Draft' | 'Published' | 'Archived';

export interface ExplorationAreaDto {
  id: string;
  name: string;
  description: string;
  center: LocationDto;
  radiusMeters: number;
  status: ExplorationAreaStatus;
  archivedAt: string | null;
  archivedChallengeIds: string[];
}

export interface ExplorationAreaSummaryDto {
  id: string;
  name: string;
  status: ExplorationAreaStatus;
  radiusMeters: number;
  challengeCount: number;
}

export interface SaveExplorationAreaDto {
  name: string;
  description: string;
  center: LocationDto;
  radiusMeters: number;
}

export interface ChallengeSolveRateDto {
  challengeId: string;
  name: string;
  type: ChallengeType;
  discoveredCount: number;
  solvedCount: number;
}

export interface ExplorationAreaStatisticsDto {
  areaId: string;
  areaName: string;
  status: ExplorationAreaStatus;
  challengeCount: number;
  challengesByType: ChallengeTypeCountDto[];
  discoveringPlayerCount: number;
  conqueredPercentage: number | null;
  averageMinutesToSolve: number | null;
  mostDiscoveredLeastSolved: ChallengeSolveRateDto | null;
}

export interface SaveExplorationPositionDto {
  latitude: number;
  longitude: number;
}

export type DiscoveredChallengeState = 'Discovered' | 'Available' | 'Solved';

export interface DiscoveredChallengeDto {
  id: string;
  name: string;
  type: ChallengeType;
  location: LocationDto;
  distanceMeters: number | null;
  state: DiscoveredChallengeState;
  discoveredAt: string;
}

export interface ExplorationSummaryDto {
  discoveredByType: ChallengeTypeCountDto[];
  discoveredCount: number;
  solvedCount: number;
  solvedPercentage: number;
  lastDiscoveredAt: string | null;
}

export interface ExplorationMapDto {
  position: LocationDto | null;
  challenges: DiscoveredChallengeDto[];
  compass: CompassReadingDto | null;
  summary: ExplorationSummaryDto;
}

export type AreaProgressStatus = 'Unexplored' | 'Exploring' | 'Explored' | 'Conquered';

export interface AreaProgressDto {
  areaId: string;
  name: string;
  description: string;
  center: LocationDto;
  radiusMeters: number;
  totalCount: number;
  discoveredCount: number;
  solvedCount: number;
  status: AreaProgressStatus;
  startedAt: string | null;
  exploredAt: string | null;
  conqueredAt: string | null;
}

export interface AreaLeaderboardEntryDto {
  rank: number;
  playerId: string;
  isCurrentPlayer: boolean;
  solvedCount: number;
  reachedAt: string;
  isConqueror: boolean;
}

export interface AreaLeaderboardDto {
  areaId: string;
  areaName: string;
  status: ExplorationAreaStatus;
  challengeCount: number;
  entries: PageResult<AreaLeaderboardEntryDto>;
}

export type QuestAttemptStatus = 'Active' | 'Completed' | 'Abandoned';

export interface PublishedQuestDto {
  id: string;
  name: string;
  description: string;
  latitude: number;
  longitude: number;
  xpReward: number;
}

export interface QuestPlayStateDto {
  quest: PublishedQuestDto;
  attempt: QuestAttemptStateDto | null;
}

export interface QuestAttemptStateDto {
  id: string;
  status: QuestAttemptStatus;
  startedAt: string;
  completedAt: string | null;
  abandonedAt: string | null;
  quizExperiencePoints: number | null;
  awardedExperiencePoints: number | null;
  currentQuestion: QuestPlayQuestionDto | null;
  currentLocationStep: QuestPlayLocationStepDto | null;
}

export interface QuestPlayQuestionDto {
  id: string;
  text: string;
  answers: string[];
  number: number;
  totalCount: number;
}

export interface QuestPlayLocationStepDto {
  id: string;
  position: number;
  task: string;
  textClue: string | null;
  photoId: string | null;
}

export interface SubmitQuestQuizAnswerDto {
  questionId: string;
  answerIndex: number;
}

export interface ConfirmQuestLocationDto {
  stepId: string;
}

export type QuestAttemptStepKind = 'Quiz' | 'Location';

export interface QuestAnalyticsDto {
  questId: string;
  startedAttemptsCount: number;
  activeAttemptsCount: number;
  completionRatePercent: number | null;
  medianDurationSeconds: number | null;
  mostAbandonedSteps: QuestStepAbandonmentDto[];
  stepAverages: QuestStepAverageDto[];
}

export interface QuestStepAbandonmentDto {
  stepType: QuestAttemptStepKind;
  contentId: string;
  position: number;
  stepLabel: string;
  abandonmentCount: number;
}

export interface QuestStepAverageDto {
  stepType: QuestAttemptStepKind;
  contentId: string;
  position: number;
  stepLabel: string;
  averageDurationSeconds: number | null;
}

export type KitchenKind = 'Bakery' | 'Cafe' | 'PastryShop' | 'Grill' | 'HomeCooking' | 'Fish';

export type DishLabel =
  | 'Hot'
  | 'Cold'
  | 'Sweet'
  | 'EatenByHand'
  | 'EatenWithSpoon'
  | 'FromTheOven'
  | 'Grilled'
  | 'Fried'
  | 'ForSharing';

export type DistanceRing = 'Within300Meters' | 'Within1Kilometer' | 'Within3Kilometers' | 'Farther';

export interface CreateFoodPlaceDto {
  name: string;
  location: LocationDto;
  kind: KitchenKind;
  dishName: string;
  dishDescription: string;
  labels: DishLabel[];
  photoId: string;
}

export interface PlaceInterestDto {
  foodPlaceId: string;
  name: string;
  kind: KitchenKind;
  dishName: string;
  seenCount: number;
  discoveredCount: number;
  averageGuesses: number | null;
  directionsCount: number;
  arrivalCount: number;
  arrivalRatePercent: number | null;
}

export interface SecretRestaurantDto {
  isAvailable: boolean;
  places: GuessablePlaceDto[];
  round: GuessingRoundDto | null;
}

export interface GuessablePlaceDto {
  id: string;
  name: string;
  location: LocationDto;
  kind: KitchenKind;
  dishName: string;
  labels: DishLabel[];
}

export interface GuessingRoundDto {
  id: string;
  guesses: GuessDto[];
  remainingGuesses: number;
  photoStep: number;
  isFinished: boolean;
  isSolved: boolean;
  points: number;
  secret: SecretPlaceDto | null;
  statistics: DayStatisticsDto | null;
}

export interface GuessDto {
  number: number;
  foodPlaceId: string;
  isCorrect: boolean;
  sharedLabelCount: number;
  ring: DistanceRing | null;
}

export interface SecretPlaceDto {
  id: string;
  name: string;
  location: LocationDto;
  kind: KitchenKind;
  dishName: string;
  dishDescription: string;
}

export interface DayStatisticsDto {
  playerCount: number;
  solvedCount: number;
  averageGuesses: number | null;
}

export interface GuessPlaceDto {
  foodPlaceId: string;
}

export interface DiscoveredPlacesDto {
  position: LocationDto | null;
  places: DiscoveredPlaceDto[];
}

export interface DiscoveredPlaceDto {
  roundId: string;
  name: string;
  location: LocationDto;
  dishName: string;
  dishDescription: string;
  discoveredAt: string;
  visitUntil: string;
  arrivedAt: string | null;
}

export interface PublishGastroChallengeDto {
  name: string;
  dish: string;
  city: string;
  endsAt: string;
  center: LocationDto;
  radiusMeters: number;
}

export interface OngoingGastroChallengeDto {
  id: string;
  name: string;
  dish: string;
  city: string;
  endsAt: string;
}

export interface FinishedGastroChallengeDto {
  id: string;
  name: string;
  dish: string;
  city: string;
  endsAt: string;
}

export interface GastroChallengeDto {
  name: string;
  dish: string;
  city: string;
  startsAt: string;
  endsAt: string;
  center: LocationDto;
  radiusMeters: number;
  isOngoing: boolean;
}

export interface GastroChallengeEntryDto {
  id: string;
  dishName: string;
  description: string;
  price: number;
  imageId: string;
  venueName: string;
  venueAddress: string;
  venueLocation: LocationDto;
}

export type MyEntryObstacle =
  | 'NoVenue'
  | 'AlreadyEntered'
  | 'Ended'
  | 'OutsideArea'
  | 'FreeAccountLimit';

export interface EnteredDishDto {
  dishName: string;
  description: string;
  price: number;
  imageId: string;
  canBeChanged: boolean;
}

export interface MyEntryDto {
  venueName: string | null;
  venueAddress: string | null;
  entry: EnteredDishDto | null;
  obstacle: MyEntryObstacle | null;
}

export interface SaveEntryDto {
  dishName: string;
  description: string;
  price: number;
  imageId: string;
}

export interface MyTastingsDto {
  tastedEntryIds: string[];
  nextTastingAt: string | null;
  hasPendingComparison: boolean;
}

export interface RecordTastingDto {
  entryId: string;
  position: LocationDto;
}

export type ComparisonObstacle = 'NothingPending' | 'Ended';

export interface ComparedDishDto {
  entryId: string;
  dishName: string;
  imageId: string;
  venueName: string;
}

export interface PendingComparisonDto {
  dishes: ComparedDishDto[];
  obstacle: ComparisonObstacle | null;
}

export interface ChooseBetterDishDto {
  entryId: string;
}

export type NoWinnerReason = 'Ongoing' | 'NotEnoughExplorers';

export interface RankedEntryDto {
  entryId: string;
  dishName: string;
  imageId: string;
  venueName: string;
  place: number | null;
  winPercentage: number | null;
  wins: number;
  losses: number;
  explorerCount: number;
  isWinner: boolean;
}

export interface GastroChallengeRankingDto {
  name: string;
  dish: string;
  city: string;
  endsAt: string;
  isOngoing: boolean;
  minExplorers: number;
  entries: RankedEntryDto[];
  noWinnerReason: NoWinnerReason | null;
}

export interface DuelDto {
  opponentEntryId: string;
  opponentVenueName: string;
  wins: number;
  losses: number;
}

export interface TourRewardDto {
  tourId: string;
  firstCompletedSessionId: string;
  experiencePointsAwarded: number;
}

export interface TourRewardStatusDto {
  sessionId: string;
  tourId: string;
  tourName: string;
  completedAt: string;
  claimableExperiencePoints: number | null;
  reward: TourRewardDto | null;
}

export type PostcardFrame = 'Gilded' | 'Botanical' | 'Copper' | 'Walnut' | 'Porcelain' | 'Airmail';

export interface SavePostcardDto {
  photoId: string | null;
  horizontalOffset: number;
  verticalOffset: number;
  zoom: number;
  message: string | null;
  frameDesign: PostcardFrame | null;
}

export interface PostcardDto {
  id: string;
  sessionId: string;
  tourId: string;
  tourName: string;
  completedAt: string;
  photoId: string | null;
  horizontalOffset: number;
  verticalOffset: number;
  zoom: number;
  message: string;
  frameDesign: PostcardFrame | null;
}
