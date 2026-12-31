import { Routes } from '@angular/router';
import { Login } from './auth/login/login';
import { Register } from './auth/register/register';
import { ConfirmEmail } from './auth/confirm-email/confirm-email';
import { ForgotPassword } from './auth/forgot-password/forgot-password';
import { ResetPassword } from './auth/reset-password/reset-password';
import { AcceptInvitation } from './auth/accept-invitation/accept-invitation';

export const routes: Routes = [
  { path: '', loadComponent: () => import('./home/home').then((m) => m.Home) },
  { path: 'login', component: Login },
  { path: 'register', component: Register },
  { path: 'confirm-email', component: ConfirmEmail },
  { path: 'forgot-password', component: ForgotPassword },
  { path: 'reset-password', component: ResetPassword },
  { path: 'accept-invitation', component: AcceptInvitation },
  {
    path: 'examples',
    loadChildren: () => import('./examples/examples.routes').then((m) => m.exampleRoutes),
  },
  {
    path: 'exploration',
    loadChildren: () =>
      import('../modules/exploration/exploration.routes').then((m) => m.explorationRoutes),
  },
  {
    path: 'games',
    loadChildren: () => import('../modules/games/games.routes').then((m) => m.gamesRoutes),
  },
  {
    path: 'social',
    loadChildren: () => import('../modules/social/social.routes').then((m) => m.socialRoutes),
  },
  {
    path: 'payment',
    loadChildren: () => import('../modules/payment/payment.routes').then((m) => m.paymentRoutes),
  },
  {
    path: 'notifications',
    loadChildren: () =>
      import('../modules/notifications/notifications.routes').then((m) => m.notificationsRoutes),
  },
  {
    path: 'hospitality',
    loadChildren: () =>
      import('../modules/hospitality/hospitality.routes').then((m) => m.hospitalityRoutes),
  },
];
