import { Routes } from '@angular/router';
import { LandingComponent } from './pages/landing/landing';
import { AuthLayoutComponent } from './shared/layouts/auth-layout/auth-layout';
import { MainLayout } from './shared/layouts/main-layout/main-layout';
import { DashboardComponent } from './pages/dashboard/dashboard';
import { ReportsComponent } from './pages/reports/reports';
import { ReportFormComponent } from './pages/report-form/report-form';
import { ReportDetailsComponent } from './pages/report-details/report-details';
import { AboutUsComponent } from './pages/about-us/about-us';
import { ContactUsComponent } from './pages/contact-us/contact-us';
import { AdminComponent } from './pages/admin/admin';
import { authGuard, guestGuard } from './guards/auth-guard';
import { adminGuard } from './guards/admin-guard';
import { ForgotPassword } from './pages/forgot-password/forgot-password';
import { ResetPassword } from './pages/reset-password/reset-password';
import { NotFound } from './pages/not-found/not-found';

export const routes: Routes = [
  // Default route - redirect to landing page
  {
    path: '',
    redirectTo: 'landing',
    pathMatch: 'full'
  },
  
//   Public routes (without Header and Logout button) - these routes will be accessible without login
  {
    path: '',
    component: AuthLayoutComponent,
    canActivate: [guestGuard],
    children: [
      { path: 'landing', component: LandingComponent },
      { path: 'forgot-password', component: ForgotPassword },
      { path: 'reset-password', component: ResetPassword }
    ]
  },

  // Protected routes (with Header and Logout button) - these routes will be accessible only after login
 {
    path: '',
    component: MainLayout,
    canActivate: [authGuard],
    children: [
      { path: 'dashboard', component: DashboardComponent },
      { path: 'reports', component: ReportsComponent },
      { path: 'reports/add', component: ReportFormComponent },
      { path: 'reports/:id', component: ReportDetailsComponent },
      { path: 'reports/:id/edit', component: ReportFormComponent },
       { path: 'about-us', component: AboutUsComponent },
       { path: 'contact-us', component: ContactUsComponent },
       { path: 'admin', component: AdminComponent, canActivate: [adminGuard] }
    ]
  },

  {
    path: '**',
    component: NotFound
  }
 ];