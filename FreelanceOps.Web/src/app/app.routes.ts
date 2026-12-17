import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'clientes' },
  {
    path: 'clientes',
    title: 'Clientes · FreelanceOps',
    loadComponent: () => import('./pages/clientes/clientes').then(m => m.Clientes)
  },
  { path: '**', redirectTo: 'clientes' }
];
