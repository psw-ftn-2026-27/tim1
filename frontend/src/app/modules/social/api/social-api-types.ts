export type BlogStatus = 'Draft' | 'Published' | 'Archived';

export type VoteType = 'Upvote' | 'Downvote';

export interface CommentDto {
  id: string;
  userId: string;
  text: string;
  createdAt: string;
}

export interface BlogDto {
  id: string;
  authorId: string;
  authorName: string | null;
  title: string;
  description: string;
  createdAt: string;
  lastModifiedAt: string;
  images: string[];
  status: BlogStatus;
  comments: CommentDto[];
  score: number;
}

export interface BlogDetailDto {
  id: string;
  authorId: string;
  authorName: string | null;
  title: string;
  description: string;
  createdAt: string;
  lastModifiedAt: string;
  images: string[];
  status: BlogStatus;
  comments: BlogCommentDetailDto[];
  score: number;
  myVote: VoteType | null;
}

export interface BlogCommentDetailDto {
  id: string;
  userId: string;
  text: string;
  createdAt: string;
  lastModifiedAt: string;
  authorName: string | null;
  canEditOrDelete: boolean;
}

export interface VoteDto {
  type: VoteType;
}

export interface CreateBlogDto {
  title: string;
  description: string;
  images: string[] | null;
}

export interface UpdateBlogDto {
  title: string;
  description: string;
  images: string[] | null;
}

export interface CreateCommentDto {
  text: string;
}

export interface UpdateCommentDto {
  text: string;
}

export type ClubStatus = 'Active' | 'Closed';

export interface ClubDto {
  id: string;
  ownerId: string;
  name: string;
  description: string;
  images: string[];
  status: ClubStatus;
}

export interface CreateClubDto {
  name: string;
  description: string;
  images: string[] | null;
}

export interface UpdateClubDto {
  name: string;
  description: string;
  images: string[] | null;
}

export type FollowRequestStatus = 'Pending' | 'Accepted' | 'Rejected';

export interface FollowRequestDto {
  id: string;
  recipientId: string;
  recipientDisplayName: string;
  status: FollowRequestStatus;
  createdAt: string;
}

export interface UserToFollowDto {
  id: string;
  displayName: string;
}

export interface ReceivedFollowRequestDto {
  id: string;
  senderId: string;
  senderDisplayName: string;
  status: FollowRequestStatus;
  createdAt: string;
}

export interface FollowerDto {
  id: string;
  userId: string;
  displayName: string;
  isFollowedByUser: boolean;
  hasPendingRequest: boolean;
}

export interface FollowingDto {
  id: string;
  userId: string;
  displayName: string;
}

export interface FollowCountsDto {
  followerCount: number;
  followingCount: number;
}

export type ClubRole = 'Owner' | 'Moderator' | 'Member';

export interface ClubMemberDto {
  userId: string;
  displayName: string;
  role: ClubRole;
}

export type MembershipStatus = 'NotMember' | 'PendingRequest' | 'Member';

export interface MyMembershipDto {
  status: MembershipStatus;
  role: ClubRole | null;
}

export interface MembershipRequestDto {
  userId: string;
  displayName: string | null;
  createdAt: string;
}

export interface UserToInviteDto {
  id: string;
  displayName: string;
}

export interface SentInvitationDto {
  userId: string;
  userDisplayName: string;
  createdAt: string;
}

export interface MyInvitationDto {
  clubId: string;
  clubName: string;
  createdAt: string;
}

export type FollowRelation = 'None' | 'FollowsVisitor' | 'Requested' | 'Following';

export interface ProfileDto {
  userId: string;
  displayName: string;
  firstName: string | null;
  lastName: string | null;
  biography: string;
  pictureId: string | null;
  followerCount: number;
  followingCount: number;
  experiencePoints: number;
  relation: FollowRelation;
  followRequestId: string | null;
}

export interface EditProfileDto {
  firstName: string | null;
  lastName: string | null;
  biography: string | null;
  pictureId: string | null;
}

export type ChallengeType = 'Quiz' | 'Social' | 'Location' | 'Quest';

export interface ChallengeCountDto {
  type: ChallengeType;
  count: number;
}

export interface MonthlyExperienceDto {
  month: string;
  experiencePoints: number;
}

export interface TravelStatisticsDto {
  currentStreak: number;
  longestStreak: number;
  completedTourCount: number;
  reachedKeypointCount: number;
  solvedChallenges: ChallengeCountDto[];
  experienceByMonth: MonthlyExperienceDto[];
}

export type PostcardFrame = 'Gilded' | 'Botanical' | 'Copper' | 'Walnut' | 'Porcelain' | 'Airmail';

export interface MyPostcardDto {
  id: string;
  sessionId: string;
  tourId: string;
  tourName: string;
  completedAt: string;
  hasPhoto: boolean;
  horizontalOffset: number;
  verticalOffset: number;
  zoom: number;
  message: string;
  frameDesign: PostcardFrame | null;
}

export interface VisiblePostcardDto {
  id: string;
  tourId: string;
  tourName: string;
  completedAt: string;
  hasPhoto: boolean;
  horizontalOffset: number;
  verticalOffset: number;
  zoom: number;
  message: string;
  frameDesign: PostcardFrame | null;
}

export type NoteColor = 'Yellow' | 'Pink' | 'Blue' | 'White';

export type StickerKind = 'Compass' | 'Mountain' | 'Tent' | 'Plane';

export interface PlacementDto {
  page: number;
  x: number;
  y: number;
  tilt: number;
  layer: number;
}

export interface ScrapbookPostcardDto {
  postcardId: string;
  placement: PlacementDto;
}

export interface ScrapbookNoteDto {
  text: string;
  color: NoteColor;
  placement: PlacementDto;
}

export interface ScrapbookStickerDto {
  kind: StickerKind;
  placement: PlacementDto;
}

export interface ScrapbookDto {
  postcards: ScrapbookPostcardDto[];
  notes: ScrapbookNoteDto[];
  stickers: ScrapbookStickerDto[];
}
