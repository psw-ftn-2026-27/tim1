export type TransactionType =
  | 'TopUp'
  | 'Reservation'
  | 'Payout'
  | 'ReservationReturn'
  | 'Purchase'
  | 'Sale'
  | 'GiftCardPurchase'
  | 'SubscriptionPayment';

export type WalletRequestType = 'TopUp' | 'Withdrawal';

export type WalletRequestStatus = 'Pending' | 'Approved' | 'Rejected';

export interface WalletTransactionDto {
  occurredAt: string;
  type: TransactionType;
  amount: number;
  balanceAfter: number;
  productName: string | null;
}

export interface WalletRequestDto {
  id: string;
  type: WalletRequestType;
  amount: number;
  status: WalletRequestStatus;
  createdAt: string;
  rejectionReason: string | null;
}

export interface WalletOverviewDto {
  availableBalance: number;
  reservedBalance: number;
  transactions: WalletTransactionDto[];
  requests: WalletRequestDto[];
}

export interface RequestTopUpDto {
  amount: number;
}

export interface TopUpOutcomeDto {
  status: WalletRequestStatus;
}

export interface RequestWithdrawalDto {
  amount: number;
}

export type RiskLevel = 'Low' | 'Medium' | 'High' | 'Unknown';

export type RiskSignalKind =
  | 'PendingAmount'
  | 'TimeSinceFirstTransaction'
  | 'WithdrawalsAgainstTopUps'
  | 'UnspentTopUps'
  | 'RejectedRequests';

export type SkipReason =
  | 'NoApprovedRequests'
  | 'NoTransactions'
  | 'NoTopUpsAndNoEarnings'
  | 'NoTopUps'
  | 'NoResolvedRequests'
  | 'NotApplicable';

export type DecisionMaker = 'Administrator' | 'System';

export interface RiskSignalDto {
  kind: RiskSignalKind;
  value: number | null;
  contribution: number | null;
  skippedBecause: SkipReason | null;
  text: string;
}

export interface RiskAssessmentDto {
  level: RiskLevel;
  score: number;
  mainReason: string;
  signals: RiskSignalDto[];
}

export interface RequestHistoryDto {
  approvedCount: number;
  rejectedCount: number;
  pendingCount: number;
  firstTransactionAt: string | null;
  totalToppedUp: number;
  totalPaidOut: number;
  totalEarned: number;
}

export interface PendingRequestDto {
  id: string;
  type: WalletRequestType;
  submitterId: string;
  submitterName: string;
  amount: number;
  createdAt: string;
  risk: RiskAssessmentDto;
  history: RequestHistoryDto;
}

export interface DecidedRequestDto {
  id: string;
  type: WalletRequestType;
  submitterId: string;
  submitterName: string;
  amount: number;
  createdAt: string;
  status: WalletRequestStatus;
  rejectionReason: string | null;
  decidedBy: DecisionMaker | null;
  decidedAt: string | null;
  risk: RiskAssessmentDto | null;
}

export interface SimilarRequestDto {
  id: string;
  similarity: number;
  amount: number;
  outcome: WalletRequestStatus;
  reason: string;
  decidedAt: string;
}

export interface DecideRequestDto {
  seenLevel: RiskLevel;
}

export interface RejectRequestDto {
  reason: string;
  seenLevel: RiskLevel;
}

export type ProductType = 'Tour';

export type ProductSortOrder = 'Name' | 'DiscountDescending';

export interface ProductDto {
  id: string;
  type: ProductType;
  entityId: string;
  name: string;
  price: number;
  promotionalPrice: number | null;
  promotionPercent: number | null;
  promotionEndsAt: string | null;
  ownerId: string;
  ownerName: string;
  purchased: boolean;
  inCart: boolean;
  inWishlist: boolean;
}

export interface CartItemDto {
  type: ProductType;
  entityId: string;
  name: string;
  price: number;
  promotionalPrice: number | null;
  promotionPercent: number | null;
}

export interface CartDto {
  items: CartItemDto[];
  total: number;
  couponCode: string | null;
}

export interface ApplyCouponDto {
  code: string;
}

export interface ProductReferenceDto {
  type: ProductType;
  entityId: string;
}

export interface WishlistItemDto {
  type: ProductType;
  entityId: string;
  name: string;
  currentPrice: number;
  priceAtAddition: number;
  addedAt: string;
  inCart: boolean;
}

export type GiftCardStatus = 'Valid' | 'Used' | 'Expired';

export interface GiftCardDto {
  id: string;
  creatorId: string;
  creatorDisplayName: string;
  recipientId: string;
  recipientDisplayName: string;
  amount: number;
  message: string;
  expiresAt: string;
  status: GiftCardStatus;
}

export interface PurchaseGiftCardDto {
  recipientId: string;
  amount: number;
  message: string;
}

export interface RecipientDto {
  id: string;
  displayName: string;
}

export type CouponStatus = 'Valid' | 'Used' | 'Expired';

export interface CouponDto {
  id: string;
  code: string;
  percent: number;
  expiresAt: string;
  productName: string | null;
  status: CouponStatus;
}

export interface OwnedProductDto {
  id: string;
  name: string;
}

export interface CreateCouponDto {
  productId: string | null;
  percent: number;
  expiresAt: string;
}

export type PromotionStatus = 'Scheduled' | 'Running' | 'Past' | 'Cancelled';

export interface PromotionDto {
  id: string;
  productId: string;
  productName: string;
  percent: number;
  startsAt: string;
  endsAt: string;
  status: PromotionStatus;
}

export interface StartPromotionDto {
  productId: string;
  percent: number;
  startsAt: string;
  endsAt: string;
}

export interface ChangePromotionDto {
  percent: number;
  startsAt: string;
  endsAt: string;
}

export interface CheckoutDto {
  couponCode: string | null;
  giftCardId: string | null;
}

export interface PriceDto {
  total: number;
  couponDiscount: number;
  couponProductName: string | null;
  cardDiscount: number;
  finalPrice: number;
  cardLost: number;
}

export interface UsableGiftCardDto {
  id: string;
  amount: number;
  expiresAt: string;
}

export type DemandAssessmentKind = 'Suggestions' | 'SellingWell' | 'NotEnoughData' | 'Neutral';

export type SuggestionKind = 'Discount' | 'PriceReview' | 'Bundle';

export type DemandMinimum = 'SettledAdders' | 'CatalogTours' | 'EarlierPurchases';

export interface TourDemandDto {
  tourId: string;
  name: string;
  waiting: number;
  everAdded: number;
  purchasedFromWishlist: number;
  conversion: number | null;
  potentialRevenue: number;
}

export interface DemandFigureDto {
  name: string;
  value: number;
}

export interface SuggestionDto {
  kind: SuggestionKind;
  reason: string;
  figures: DemandFigureDto[];
}

export interface MissingMinimumDto {
  what: DemandMinimum;
  has: number;
  needs: number;
}

export interface DemandAssessmentDto {
  kind: DemandAssessmentKind;
  suggestions: SuggestionDto[];
  missingMinimums: MissingMinimumDto[];
}

export interface DailyPurchasesDto {
  day: string;
  purchases: number;
}

export interface TourDemandDetailsDto {
  name: string;
  assessment: DemandAssessmentDto;
  dailyPurchases: DailyPurchasesDto[];
}

export type ScratchRewardStatus = 'Scheduled' | 'Running' | 'Finished' | 'Withdrawn';

export interface ScratchRewardDto {
  id: string;
  productName: string;
  percent: number;
  scratchDate: string;
  givenCount: number;
  quantity: number;
  status: ScratchRewardStatus;
}

export interface OfferRewardDto {
  productId: string;
  percent: number;
  quantity: number;
}

export interface RewardOfferDto {
  scratchDate: string;
  tours: OwnedProductDto[];
}

export interface PremiumSubscriptionDto {
  isPremium: boolean;
  trialEndsAt: string | null;
  canStartTrial: boolean;
  monthlyPrice: number;
  expiresAt: string | null;
  isPaid: boolean;
  isExpiringSoon: boolean;
  availableBalance: number;
}

export interface ScratchCouponDto {
  tourId: string;
  tourName: string;
  percent: number;
  code: string;
  expiresAt: string;
  status: CouponStatus;
  tourOwned: boolean;
}

export interface ScratchCardDto {
  isScratchDay: boolean;
  nextScratchDate: string;
  maxPercent: number | null;
  samePercent: boolean;
  couponExpiresAt: string | null;
  coupon: ScratchCouponDto | null;
}
