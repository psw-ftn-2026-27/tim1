import { ApplicationStatus, VenueType } from './api/hospitality-api-types';

// Natpisi za vrednosti sa servera; koriste ih sve stranice modula
export const VENUE_TYPE_LABELS: Record<VenueType, string> = {
  Restaurant: 'Restoran',
  Cafe: 'Kafić',
  Accommodation: 'Smeštaj',
  Other: 'Ostalo',
};

export const STATUS_LABELS: Record<ApplicationStatus, string> = {
  Pending: 'Na čekanju',
  Accepted: 'Prihvaćena',
  Rejected: 'Odbijena',
};

export const STATUS_BADGES: Record<ApplicationStatus, string> = {
  Pending: 'badge badge--warning',
  Accepted: 'badge badge--success',
  Rejected: 'badge badge--danger',
};
