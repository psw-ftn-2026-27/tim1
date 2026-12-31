export type TourDifficulty = 'Easy' | 'Moderate' | 'Hard';

export interface CurrentPositionDto {
  latitude: number;
  longitude: number;
  updatedAt: string;
}

export interface SaveCurrentPositionDto {
  latitude: number | null;
  longitude: number | null;
}

export type TourStatus = 'Draft' | 'Published' | 'Archived';

export type TransportMode = 'Walking' | 'Bicycle' | 'Car';

export interface TransportTimeDto {
  transport: TransportMode;
  minutes: number;
}

export interface GroupSizeDto {
  min: number;
  max: number;
}

export interface TourDto {
  id: string;
  authorId: string;
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  status: TourStatus;
  publishedAt: string | null;
  transportTimes: TransportTimeDto[];
  groupSize: GroupSizeDto;
  length: number;
}

export interface PricedTourDto {
  id: string;
  authorId: string;
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  status: TourStatus;
  publishedAt: string | null;
  transportTimes: TransportTimeDto[];
  groupSize: GroupSizeDto;
  length: number;
  price: number;
  firstKeypointLocation: CoordinateDto;
  summary: TourSummaryDto | null;
  visitWaitMinutes: number | null;
}

export interface WeekdayRunDto {
  firstDay: DayOfWeek;
  lastDay: DayOfWeek;
  from: string | null;
  to: string | null;
}

export interface TourSummaryDto {
  transport: TransportMode;
  estimatedMinutes: number;
  bestDepartures: WeekdayRunDto[];
}

export type TourSortOrder =
  | 'Newest'
  | 'DifficultyAscending'
  | 'DifficultyDescending'
  | 'PriceAscending'
  | 'PriceDescending';

export interface TourSearchDto {
  title: string | null;
  difficulties: TourDifficulty[];
  transports: TransportMode[];
  tags: string[];
  minPrice: number | null;
  maxPrice: number | null;
  minLength: number | null;
  maxLength: number | null;
  centerLatitude: number | null;
  centerLongitude: number | null;
  radiusKm: number | null;
  visitDate: string | null;
  visitDeparture: string | null;
  visitTransport: TransportMode | null;
  sort: TourSortOrder;
}

export interface CreateTourDto {
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  groupSize: GroupSizeDto;
}

export interface PublishTourDto {
  price: number;
}

export interface TourPreferenceDto {
  difficulties: TourDifficulty[];
  transport: TransportMode | null;
  tags: string[];
  opensSearch: boolean;
}

export interface CoordinateDto {
  latitude: number;
  longitude: number;
}

export interface KeypointDto {
  id: string;
  name: string;
  description: string;
  imageId: string;
  secret: string | null;
  location: CoordinateDto;
  publiclyVisible: boolean;
  legStory: string | null;
}

export interface KeypointPreviewDto {
  id: string;
  name: string;
  description: string;
  imageId: string;
  location: CoordinateDto;
  position: number;
  secret: string | null;
}

export interface TourPreviewDto {
  tour: TourDto;
  price: number | null;
  isAuthor: boolean;
  hasPurchased: boolean;
  keypointCount: number;
  keypoints: KeypointPreviewDto[];
}

export interface AddKeypointDto {
  name: string;
  description: string;
  imageId: string;
  secret: string | null;
  location: CoordinateDto;
  lengthKm: number;
  publiclyVisible: boolean;
}

export interface UpdateKeypointDto {
  name: string;
  description: string;
  imageId: string;
  secret: string | null;
  location: CoordinateDto;
  lengthKm: number;
}

export interface SetLegStoryDto {
  story: string;
}

export type StorypointKind = 'AtKeypoint' | 'OnTheWay';

export interface StorypointDto {
  id: string;
  keypointId: string;
  kind: StorypointKind;
  name: string;
  story: string;
  location: CoordinateDto;
  radiusMeters: number;
}

export interface AddStorypointDto {
  keypointId: string;
  kind: StorypointKind;
  name: string;
  story: string;
  location: CoordinateDto;
  radiusMeters: number;
}

export interface UpdateStorypointDto {
  keypointId: string;
  kind: StorypointKind;
  name: string;
  story: string;
  location: CoordinateDto;
  radiusMeters: number;
}

export interface SetTourLengthDto {
  lengthKm: number;
}

export interface MeasuredTransportTimeDto {
  transport: TransportMode;
  legSeconds: number[];
}

export interface SetTransportTimesDto {
  times: MeasuredTransportTimeDto[];
}

export interface SetKeypointVisibilityDto {
  publiclyVisible: boolean;
}

export type TourExecutionStatus = 'Active' | 'Completed' | 'Abandoned';

export interface StartTourExecutionDto {
  tourId: string;
}

export interface ExecutionKeypointDto {
  id: string;
  name: string;
  description: string;
  imageId: string;
  location: CoordinateDto;
  reached: boolean;
  secret: string | null;
  legStory: string | null;
}

export interface DiscoveredStorypointDto {
  id: string;
  name: string;
  story: string;
  location: CoordinateDto;
}

export interface TourExecutionDto {
  id: string;
  tourId: string;
  tourName: string;
  status: TourExecutionStatus;
  endedAt: string | null;
  requiredKeypointCountAtCompletion: number | null;
  startPosition: CoordinateDto;
  nextKeypointId: string | null;
  keypoints: ExecutionKeypointDto[];
  discoveredStorypoints: DiscoveredStorypointDto[];
  earlierStorypoints: DiscoveredStorypointDto[];
  undiscoveredStorypointLocations: CoordinateDto[];
}

export interface CollectionKeypointDto {
  id: string;
  name: string;
  legStory: string | null;
  onTheWayStorypoints: DiscoveredStorypointDto[];
  atKeypointStorypoints: DiscoveredStorypointDto[];
}

export interface StoryCollectionDto {
  tourName: string;
  status: TourExecutionStatus;
  discoveredStorypointCount: number;
  storypointCount: number;
  keypoints: CollectionKeypointDto[];
}

export interface TourStoryCollectionDto {
  tourName: string;
  lastCompletedExecutionId: string | null;
  discoveredStorypointCount: number;
  storypointCount: number;
  keypoints: CollectionKeypointDto[];
}

export interface CreateTourReviewDto {
  tourId: string;
  rating: number;
  comment: string;
  imageIds: string[];
}

export interface UpdateTourReviewDto {
  rating: number;
  comment: string;
  imageIds: string[];
}

export interface TourReviewDto {
  id: string;
  tourId: string;
  rating: number;
  comment: string;
  imageIds: string[];
  completionPercentage: number;
  createdAt: string;
  lastModifiedAt: string;
}

export type TourReviewSortOrder = 'Newest' | 'Oldest' | 'HighestRating' | 'LowestRating';

export interface TourReviewListItemDto {
  id: string;
  authorId: string;
  authorName: string;
  rating: number;
  comment: string;
  imageIds: string[];
  completionPercentage: number;
  createdAt: string;
  lastModifiedAt: string;
}

export interface ReviewedTourDto {
  id: string;
  name: string;
  description: string;
  difficulty: TourDifficulty;
  tags: string[];
  length: number;
}

export interface TourRatingDto {
  averageRating: number | null;
  reviewCount: number;
  ratingCounts: number[];
}

export interface TourReviewOverviewDto {
  tour: ReviewedTourDto;
  rating: TourRatingDto;
}

export interface PurchasedTourDto {
  id: string;
  name: string;
  description: string;
  difficulty: TourDifficulty;
  status: TourStatus;
  activeExecutionId: string | null;
  hasStoryCollection: boolean;
}

export interface CompletedTourExecutionDto {
  id: string;
  tourName: string;
  completedAt: string;
}

export interface StatisticsTourDto {
  id: string;
  name: string;
  status: TourStatus;
}

export interface TourStatisticsOverviewDto {
  sessionCount: number;
  completedPercentage: number;
  tours: StatisticsTourDto[];
}

export interface KeypointStatisticsDto {
  id: string;
  name: string;
  location: CoordinateDto;
  reachedCount: number;
  reachedPercentage: number;
  averageSecondsFromPrevious: number | null;
}

export interface TourStatisticsDto {
  tourId: string;
  tourName: string;
  startedCount: number;
  completedCount: number;
  abandonedCount: number;
  averageDurationSeconds: number | null;
  dropOffKeypointId: string | null;
  keypoints: KeypointStatisticsDto[];
}

export type TourSurveyStatus = 'Published' | 'Closed' | 'Deleted';

export interface CreateTourSurveyDto {
  name: string;
  description: string;
}

export interface TourSurveyDto {
  id: string;
  name: string;
  description: string;
  status: TourSurveyStatus;
}

export type TourSurveyAnswerFilter = 'All' | 'Answered' | 'Unanswered';

export interface PublishedTourSurveyDto {
  id: string;
  name: string;
  description: string;
  answered: boolean;
}

export interface TourSurveyResponseDto {
  difficulties: TourDifficulty[];
  tags: string[];
  location: CoordinateDto;
  transport: TransportMode | null;
}

export interface RespondableTourSurveyDto {
  id: string;
  name: string;
  description: string;
  response: TourSurveyResponseDto | null;
}

export interface DifficultyVotesDto {
  difficulty: TourDifficulty;
  votes: number;
}

export interface TagVotesDto {
  tag: string;
  votes: number;
}

export interface TransportCountDto {
  transport: TransportMode;
  count: number;
}

export interface DemandedAreaDto {
  center: CoordinateDto;
  responseCount: number;
}

export interface TourSurveyResultsDto {
  name: string;
  description: string;
  difficultyVotes: DifficultyVotesDto[];
  tagVotes: TagVotesDto[];
  transportDistribution: TransportCountDto[];
  locations: CoordinateDto[];
  mostDemandedArea: DemandedAreaDto | null;
}

export interface TourSurveyAnswerDto {
  difficulties: TourDifficulty[];
  tags: string[];
  location: CoordinateDto;
  transport: TransportMode | null;
}

export type DayOfWeek =
  | 'Sunday'
  | 'Monday'
  | 'Tuesday'
  | 'Wednesday'
  | 'Thursday'
  | 'Friday'
  | 'Saturday';

export interface OpeningIntervalDto {
  day: DayOfWeek;
  from: string;
  to: string;
}

export interface AvailabilityExceptionDto {
  date: string;
  from: string | null;
  to: string | null;
}

export interface AvailabilityDto {
  alwaysOpen: boolean;
  stayMinutes: number;
  weeklyHours: OpeningIntervalDto[];
  exceptions: AvailabilityExceptionDto[];
}

export interface KeypointAvailabilityDto {
  keypointId: string;
  keypointName: string;
  availability: AvailabilityDto;
}

export type StopStatus = 'Open' | 'Waited' | 'Skipped';

export interface OpenPeriodDto {
  from: string;
  to: string;
}

export interface PlannedStopDto {
  position: number;
  name: string | null;
  arrivalMinute: number;
  waitMinutes: number;
  stayMinutes: number;
  status: StopStatus;
  openPeriods: OpenPeriodDto[];
}

export interface DepartureWindowDto {
  from: string;
  to: string;
}

export interface TourAreaDto {
  center: CoordinateDto;
  radiusMeters: number;
}

export interface DeparturePlanDto {
  tourId: string;
  tourName: string;
  date: string;
  departure: string;
  transport: TransportMode;
  measuredTransports: TransportMode[];
  stops: PlannedStopDto[];
  finishMinute: number;
  totalWaitMinutes: number;
  skippedCount: number;
  window: DepartureWindowDto | null;
  nextFullDay: string | null;
  area: TourAreaDto;
  venueStops: VenueStopDto[];
  suggestion: SuggestedDepartureDto | null;
  isBuyer: boolean;
}

export interface VenueStopDto {
  position: number;
  venueName: string;
  entryMinute: number;
  hasRoom: boolean | null;
}

export interface SuggestedDepartureDto {
  date: string;
  departure: string;
}

export interface BookTourDto {
  tourId: string;
  date: string;
  departure: string;
  transport: TransportMode | null;
  people: number;
}

export type NoticeStatus = 'Pending' | 'Confirmed' | 'Rejected' | 'Cancelled' | 'Expired';

export interface VenueNoticeDto {
  venueId: string;
  venueName: string | null;
  entryAt: string;
  status: NoticeStatus;
}

export interface TourBookingDto {
  id: string;
  tourId: string;
  tourName: string;
  departure: string;
  transport: TransportMode;
  people: number;
  notices: VenueNoticeDto[];
  offersSuggestion: boolean;
  suggestion: SuggestedDepartureDto | null;
}

export interface TourSuggestionDto {
  difficulty: TourDifficulty;
  tags: string[];
  location: CoordinateDto;
}

export interface CreateTourFromSurveyDto {
  tour: CreateTourDto;
  keypoint: AddKeypointDto;
}

export interface PremiumVenueDto {
  id: string;
  name: string;
  type: string;
  address: string;
}

export interface LinkedVenueDto {
  name: string;
  type: string;
  address: string;
}

export interface LinkKeypointToVenueDto {
  venueId: string;
}
