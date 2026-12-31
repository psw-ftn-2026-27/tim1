import { Routes } from '@angular/router';
import { Apply } from './partnership-applying/apply/apply';
import { ApplicationDetails } from './partnership-review/application-details/application-details';
import { Applications } from './partnership-review/applications/applications';
import { MyVenue } from './venue-overview/my-venue/my-venue';
import { VenueNotices } from './venue-notice-reviewing/venue-notices/venue-notices';

export const hospitalityRoutes: Routes = [
  { path: '', component: MyVenue },
  { path: 'notices', component: VenueNotices },
  { path: 'apply', component: Apply },
  { path: 'admin/applications', component: Applications },
  { path: 'admin/applications/:id', component: ApplicationDetails },
];
