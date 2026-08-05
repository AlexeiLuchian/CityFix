import { Component, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import { AuthService } from '../../services/auth';
import { Router } from '@angular/router';
import { RouterModule } from '@angular/router';

import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDividerModule } from '@angular/material/divider';
import { MatSnackBar } from '@angular/material/snack-bar';

@Component({
  selector: 'app-landing',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatDividerModule,
    RouterModule
  ],
  templateUrl: './landing.html',
  styleUrls: ['./landing.scss']
})
export class LandingComponent {
  loginData = {
    email: '',
    password: ''
  };
  registerData = {
    name: '',
    email: '',
    password: '',
    confirmPassword: ''
  };

  errorMessage = signal('');
  registerErrorMessage = signal('');
  registerErrors = signal<{ name?: string; email?: string; password?: string; confirmPassword?: string }>({});
  loginErrors = signal<{ email?: string; password?: string }>({});
  showRegisterModal = signal(false);
  isLoading = signal(false);

  showPassword = signal(false);
  showConfirmPassword = signal(false);
  showLoginPassword = signal(false);

  constructor(private authService: AuthService, private router: Router, private snackBar: MatSnackBar) {}

  togglePasswordVisibility(): void {
    this.showPassword.set(!this.showPassword());
  }

  toggleConfirmPasswordVisibility(): void {
    this.showConfirmPassword.set(!this.showConfirmPassword());
  }

  toggleLoginPasswordVisibility(): void {
    this.showLoginPassword.set(!this.showLoginPassword());
  }

  onSignIn(): void {
    this.errorMessage.set('');
    this.loginErrors.set({});
    this.isLoading.set(true);

    this.authService.login(this.loginData).subscribe({
      next: (response) => {
        const userName = response.userName || 'User';
        localStorage.setItem('userName', userName);
        localStorage.setItem('userId', response.userId);

        this.isLoading.set(false);
        this.snackBar.open(`Welcome, ${userName}!`, 'Close', {
          duration: 2500,
          horizontalPosition: 'right',
          verticalPosition: 'bottom',
          panelClass: ['snackbar-success']
        });
        this.router.navigate(['/dashboard']);
      },
      error: (error) => {
        this.isLoading.set(false);

        let body = error?.error;
        if (typeof body === 'string') {
          try { body = JSON.parse(body); } catch { }
        }

        if (error?.status === 429) {
          this.errorMessage.set('Too many login attempts. Please try again later.');
        } else if (body?.errors) {
          this.loginErrors.set({
            email: body.errors['Email']?.[0],
            password: body.errors['Password']?.[0]
          });
        } else {
          this.snackBar.open('Invalid email or password.', 'Close', {
            duration: 4000,
            horizontalPosition: 'right',
            verticalPosition: 'bottom',
            panelClass: ['snackbar-error']
          });
        }
      }
    });
  }

  onForgotPassword(event: Event): void {
    event.preventDefault();
  }

  onCreateAccount(): void {
    this.showRegisterModal.set(true);
    this.registerErrorMessage.set('');
    this.registerErrors.set({});
    this.registerData = { name: '', email: '', password: '', confirmPassword: '' };
    this.showPassword.set(false);
    this.showConfirmPassword.set(false);
  }

  onRegisterDone(): void {
    this.registerErrorMessage.set('');
    this.registerErrors.set({});

    const errors: { name?: string; email?: string; password?: string; confirmPassword?: string } = {};

    if (!this.registerData.name || this.registerData.name.length < 3) {
      errors.name = 'Name must be at least 3 characters.';
    } else if (this.registerData.name.length > 20) {
      errors.name = 'Name cannot exceed 20 characters.';
    }

    if (!this.registerData.email) {
      errors.email = 'Email is required.';
    } else if (this.registerData.email.length > 254) {
      errors.email = 'Email is too long.';
    }

    if (!this.registerData.password || this.registerData.password.length < 12) {
      errors.password = 'Password must be at least 12 characters.';
    } else if (this.registerData.password.length > 50) {
      errors.password = 'Password is too long.';
    }

    if (this.registerData.password !== this.registerData.confirmPassword) {
      errors.confirmPassword = 'Passwords do not match.';
    }

    if (Object.keys(errors).length > 0) {
      this.registerErrors.set(errors);
      return; 
    }

    this.isLoading.set(true);

    const payload = {
      name: this.registerData.name,
      email: this.registerData.email,
      password: this.registerData.password
    };

    this.authService.register(payload).subscribe({
      next: () => {
        this.isLoading.set(false);
        this.showRegisterModal.set(false);
        this.snackBar.open('Registration successful! You can now log in.', 'Close', {
          duration: 4000,
          horizontalPosition: 'right',
          verticalPosition: 'bottom',
          panelClass: ['snackbar-success']
        });
      },
      error: (error) => {
        this.isLoading.set(false);

        let body = error?.error;
        if (typeof body === 'string') {
          try { body = JSON.parse(body); } catch { }
        }

        const validationErrors = body?.errors;

        if (error?.status === 429) {
          this.registerErrorMessage.set('Too many attempts. Please try again in a minute.');
        } else if (validationErrors) {
          this.registerErrors.set({
            name: validationErrors['Name']?.[0],
            email: validationErrors['Email']?.[0],
            password: validationErrors['Password']?.[0]
          });
        } else {
          this.registerErrorMessage.set('Registration failed. Please try again.');
        }
      }
    });
  }

  goToLogin(): void {
    this.showRegisterModal.set(false);
    this.registerData = { name: '', email: '', password: '', confirmPassword: ''   };
    this.registerErrorMessage.set('');
  }
}
