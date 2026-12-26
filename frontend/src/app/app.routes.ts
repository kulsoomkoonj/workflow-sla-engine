import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/auth.guard';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/login/login.component').then((m) => m.LoginComponent)
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell.component').then((m) => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      { path: 'dashboard', loadComponent: () => import('./pages/dashboard/dashboard.component').then((m) => m.DashboardComponent) },
      { path: 'requests', loadComponent: () => import('./pages/requests/requests.component').then((m) => m.RequestsComponent) },
      { path: 'requests/new', loadComponent: () => import('./pages/request-form/request-form.component').then((m) => m.RequestFormComponent) },
      { path: 'requests/:id', loadComponent: () => import('./pages/request-detail/request-detail.component').then((m) => m.RequestDetailComponent) },
      {
        path: 'inbox',
        canActivate: [roleGuard(['Approver', 'Admin'])],
        loadComponent: () => import('./pages/inbox/inbox.component').then((m) => m.InboxComponent)
      },
      {
        path: 'templates',
        canActivate: [roleGuard(['Admin'])],
        loadComponent: () => import('./pages/templates/templates.component').then((m) => m.TemplatesComponent)
      },
      {
        path: 'templates/new',
        canActivate: [roleGuard(['Admin'])],
        loadComponent: () => import('./pages/template-editor/template-editor.component').then((m) => m.TemplateEditorComponent)
      },
      {
        path: 'templates/:id',
        canActivate: [roleGuard(['Admin'])],
        loadComponent: () => import('./pages/template-editor/template-editor.component').then((m) => m.TemplateEditorComponent)
      },
      {
        path: 'audit',
        canActivate: [roleGuard(['Admin', 'Approver'])],
        loadComponent: () => import('./pages/audit/audit.component').then((m) => m.AuditComponent)
      }
    ]
  },
  { path: '**', redirectTo: 'dashboard' }
];
