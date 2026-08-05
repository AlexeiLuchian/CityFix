import { Component, OnInit, Inject, PLATFORM_ID, signal } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { RouterModule, Router } from '@angular/router';

import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';

import { AuthService } from '../../../services/auth';
import { CurrentUserService } from '../../../services/currentUser/currentUserService ';

@Component({
  selector: 'app-header',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    MatToolbarModule,
    MatButtonModule,
    MatIconModule,
    MatMenuModule
  ],
  templateUrl: './header.html',
  styleUrls: ['./header.scss']
})
export class HeaderComponent implements OnInit {

  userName: string = '';
  isAdmin = signal(false);

  constructor(
    private router: Router,
    private authService: AuthService,
    @Inject(PLATFORM_ID) private platformId: Object,
    private currentUserService: CurrentUserService
  ) {}


  ngOnInit(): void {
    if (isPlatformBrowser(this.platformId)) {
      this.userName = localStorage.getItem('userName') || 'User';

      this.currentUserService.getUser().subscribe({
        next: (user) => this.isAdmin.set(!!user?.isAdmin),
        error: () => this.isAdmin.set(false),
      });
    }
  }

  onLogout(): void {
    if (isPlatformBrowser(this.platformId)) {
      console.log('Logging out...');
      this.authService.logout().subscribe({
        next: () => {
          this.clearLocalSession();
        },
        error: () => {
          console.error('Logout failed:');
          this.clearLocalSession();
        }
      });
    }
  }
  private clearLocalSession(): void {
  this.currentUserService.clearCache();
  localStorage.removeItem('userName');
  localStorage.removeItem('userId');
  this.router.navigate(['/']);
}
}
