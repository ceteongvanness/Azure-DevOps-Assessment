import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'campaigns/new' },
  {
    path: 'campaigns/new',
    title: 'New campaign',
    loadComponent: () => import('./campaigns/campaign-form/campaign-form').then((m) => m.CampaignForm),
  },
  {
    path: 'campaigns/:id',
    title: 'Campaign',
    loadComponent: () => import('./campaigns/campaign-detail/campaign-detail').then((m) => m.CampaignDetail),
  },
  { path: '**', redirectTo: 'campaigns/new' },
];
