import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'inicio' },
  {
    path: 'inicio',
    title: 'Inicio · FreelanceOps',
    loadComponent: () => import('./pages/inicio/inicio').then(m => m.Inicio),
  },
  {
    path: 'clientes',
    title: 'Clientes · FreelanceOps',
    loadComponent: () => import('./pages/clientes/clientes').then(m => m.Clientes),
  },
  {
    path: 'clientes/:id',
    title: 'Cliente · FreelanceOps',
    loadComponent: () => import('./pages/cliente-detalle/cliente-detalle').then(m => m.ClienteDetalle),
  },
  {
    path: 'cotizaciones',
    title: 'Cotizaciones · FreelanceOps',
    loadComponent: () => import('./pages/cotizaciones/cotizaciones').then(m => m.Cotizaciones),
  },
  {
    path: 'proyectos',
    title: 'Proyectos · FreelanceOps',
    loadComponent: () => import('./pages/proyectos/proyectos').then(m => m.Proyectos),
  },
  {
    path: 'proyectos/:id',
    title: 'Proyecto · FreelanceOps',
    loadComponent: () => import('./pages/proyecto-detalle/proyecto-detalle').then(m => m.ProyectoDetalle),
  },
  {
    path: 'vencimientos',
    title: 'Vencimientos · FreelanceOps',
    loadComponent: () => import('./pages/vencimientos/vencimientos').then(m => m.Vencimientos),
  },
  {
    path: 'reportes',
    title: 'Reportes · FreelanceOps',
    loadComponent: () => import('./pages/reportes/reportes').then(m => m.Reportes),
  },
  { path: '**', redirectTo: 'inicio' },
];
