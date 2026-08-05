import { Component, OnInit, Inject, PLATFORM_ID, signal } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';

import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTabsModule } from '@angular/material/tabs';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatDialog } from '@angular/material/dialog';

import { UsersService } from '../../services/users';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog/confirm-dialog';
import { AdminStatsComponent } from './admin-stats/admin-stats';

interface AdminUser {
  id: string;
  name: string;
  email: string;
  isAdmin: boolean;
}

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [
    CommonModule,
    MatCardModule,
    MatIconModule,
    MatButtonModule,
    MatProgressSpinnerModule,
    MatTabsModule,
    AdminStatsComponent,
  ],
  templateUrl: './admin.html',
  styleUrl: './admin.scss',
})
export class AdminComponent implements OnInit {
  users = signal<AdminUser[]>([]);
  loading = signal(false);
  currentUserId = '';

  constructor(
    private usersService: UsersService,
    private snackBar: MatSnackBar,
    private dialog: MatDialog,
    @Inject(PLATFORM_ID) private platformId: Object,
  ) {}

  ngOnInit(): void {
    if (isPlatformBrowser(this.platformId)) {
      this.currentUserId = localStorage.getItem('userId') || '';
      this.loadUsers();
    }
  }

  loadUsers(): void {
    this.loading.set(true);
    this.usersService.getAllUsers().subscribe({
      next: (data) => {
        this.users.set(data ?? []);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.snackBar.open('Could not load users.', 'Close', { duration: 4000 });
      },
    });
  }

  toggleAdmin(user: AdminUser): void {
    const next = !user.isAdmin;
    this.usersService.setAdmin(user.id, next).subscribe({
      next: () => {
        this.users.update((list) =>
          list.map((u) => (u.id === user.id ? { ...u, isAdmin: next } : u))
        );
        this.snackBar.open(
          next
            ? `${user.name} is now an admin. It takes effect on their next login.`
            : `${user.name} is no longer an admin. It takes effect on their next login.`,
          'Close',
          { duration: 5000 }
        );
      },
      error: () => {
        this.snackBar.open('Could not update the role.', 'Close', { duration: 4000 });
      },
    });
  }

  deleteUser(user: AdminUser): void {
    const ref = this.dialog.open(ConfirmDialogComponent, {
      data: {
        title: 'Delete user?',
        message: `"${user.name}" and all of their reports will be permanently removed. This cannot be undone.`,
        confirmText: 'Delete',
        danger: true,
      },
    });

    ref.afterClosed().subscribe((confirmed) => {
      if (!confirmed) return;

      this.usersService.deleteUser(user.id).subscribe({
        next: () => {
          this.users.update((list) => list.filter((u) => u.id !== user.id));
          this.snackBar.open(`${user.name} was deleted.`, 'Close', { duration: 3000 });
        },
        error: () => {
          this.snackBar.open('Could not delete the user.', 'Close', { duration: 4000 });
        },
      });
    });
  }

  isSelf(user: AdminUser): boolean {
    return user.id === this.currentUserId;
  }
}
