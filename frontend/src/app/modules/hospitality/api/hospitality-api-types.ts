export type VenueType = 'Restaurant' | 'Cafe' | 'Accommodation' | 'Other';

export type ApplicationStatus = 'Pending' | 'Accepted' | 'Rejected';

export interface SubmitApplicationDto {
  venueName: string;
  venueType: VenueType;
  address: string;
  latitude: number | null;
  longitude: number | null;
  contactName: string;
  email: string;
  phone: string;
  message: string | null;
}

export interface PartnershipApplicationSummaryDto {
  id: string;
  venueName: string;
  venueType: VenueType;
  address: string;
  contactName: string;
  submittedAt: string;
  status: ApplicationStatus;
}

export interface PartnershipApplicationDto {
  id: string;
  venueName: string;
  venueType: VenueType;
  address: string;
  latitude: number;
  longitude: number;
  contactName: string;
  email: string;
  phone: string;
  message: string | null;
  submittedAt: string;
  status: ApplicationStatus;
  decidedAt: string | null;
  rejectionReason: string | null;
}

export interface AcceptApplicationDto {
  username: string;
}

export interface RejectApplicationDto {
  reason: string;
}

export interface VenueDto {
  id: string;
  ownerId: string;
  name: string;
  type: VenueType;
  address: string;
  latitude: number;
  longitude: number;
  phone: string;
  hourlyCapacity: number | null;
}

export interface ChangeHourlyCapacityDto {
  hourlyCapacity: number;
}

export type NoticeStatus = 'Pending' | 'Confirmed' | 'Rejected' | 'Cancelled' | 'Expired';

export interface VenueNoticeDto {
  id: string;
  tourName: string;
  entryAt: string;
  people: number;
  status: NoticeStatus;
  canBeDecided: boolean;
}

export interface VenueNoticeHourDto {
  hour: number;
  occupied: number;
  notices: VenueNoticeDto[];
}

export interface VenueNoticesDayDto {
  day: string;
  capacity: number | null;
  hours: VenueNoticeHourDto[];
}
