import { Component, OnInit, Inject, PLATFORM_ID, ViewChild, ElementRef, ChangeDetectorRef, signal } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { FormsModule, NgForm } from '@angular/forms';
import { Router } from '@angular/router';

import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSnackBar } from '@angular/material/snack-bar';

import { MapPickerComponent } from '../../shared/components/map-picker/map-picker';
import { GeocodingService } from '../../services/geocoding';
import { PhotoUploadService } from '../../services/photo-upload';
import { buildLocation } from '../../utils/location';
import { ReportsService } from '../../services/reports';
import { TextFieldModule } from '@angular/cdk/text-field';

import { MatDialog } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import { ImageEditorDialogComponent } from '../../shared/components/image-editor-dialog/image-editor-dialog';

@Component({
  selector: 'app-report-form',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatButtonModule,
    MatIconModule,
    MatProgressSpinnerModule,
    TextFieldModule,
    MapPickerComponent
  ],
  templateUrl: './report-form.html',
  styleUrl: './report-form.scss'
})
export class ReportFormComponent implements OnInit {

  resolvingAddress = signal(false);
  locationAddress = signal('');

  // --- Validation limits (mirrors backend Constants.cs) ---
  readonly LIMITS = {
    reportTitle: 255,
    reportLocation: 150,
    reportDescription: 255,
  };

  // --- Front-end limit popup ---
  limitWarning: string | null = null;
  private limitWarningTimeout: any;

  private showLimitWarning(message: string): void {
    this.limitWarning = message;
    clearTimeout(this.limitWarningTimeout);
    this.limitWarningTimeout = setTimeout(() => {
      this.limitWarning = null;
      this.cdr.detectChanges();
    }, 2500);
    this.cdr.detectChanges();
  }

  private checkLimit(value: string, max: number, fieldLabel: string): void {
    if ((value || '').length >= max) {
      this.showLimitWarning(`${fieldLabel} cannot exceed ${max} characters.`);
    }
  }

  onTitleInput(): void {
    this.checkLimit(this.model.title, this.LIMITS.reportTitle, 'Title');
  }

  onDescriptionInput(): void {
    this.checkLimit(this.model.description, this.LIMITS.reportDescription, 'Description');
  }
  onTitleKeydown(event: KeyboardEvent): void {
  this.checkLimitOnKeydown(this.model.title, this.LIMITS.reportTitle, 'Title', event);
}

onDescriptionKeydown(event: KeyboardEvent): void {
  this.checkLimitOnKeydown(this.model.description, this.LIMITS.reportDescription, 'Description', event);
}

private checkLimitOnKeydown(value: string, max: number, fieldLabel: string, event: KeyboardEvent): void {
  // ignore control/navigation keys (backspace, delete, arrows, etc.)
  const isControlKey = event.key.length > 1 || event.ctrlKey || event.metaKey;
  if (isControlKey) return;

  if ((value || '').length >= max) {
    this.showLimitWarning(`${fieldLabel} cannot exceed ${max} characters.`);
  }
}
  onLocationPicked(coords: { lat: number; lng: number }): void {
    this.resolvingAddress.set(true);

    this.geocodingService.reverse(coords.lat, coords.lng).subscribe({
      next: (address) => {
        const text = address || `${coords.lat.toFixed(6)}, ${coords.lng.toFixed(6)}`;
        this.model.location = buildLocation(text, coords.lat, coords.lng);
        this.locationAddress.set(text);
        this.resolvingAddress.set(false);
      },
      error: () => {
        const text = `${coords.lat.toFixed(6)}, ${coords.lng.toFixed(6)}`;
        this.model.location = buildLocation(text, coords.lat, coords.lng);
        this.locationAddress.set(text);
        this.resolvingAddress.set(false);
      }
    });
  }

  submitting = false;

  // --- Photo handling (multiple) ---
  selectedFiles: File[] = [];
  previewUrls: string[] = [];
  photoError: string | null = null;

  private readonly MAX_SIZE_BYTES = 5 * 1024 * 1024;
  private readonly ALLOWED_TYPES = ['image/jpeg', 'image/png'];

  private readonly MAX_DIMENSION = 1600;
  private readonly JPEG_QUALITY = 0.8;

  previewGalleryOpen = false;
  previewGalleryIndex = 0;

  model = {
    title: '',
    location: '',
    description: '',
    category: null as number | null,
  };

  categories: any[] = [];

  constructor(
    private reportsService: ReportsService,
    private router: Router,
    private snackBar: MatSnackBar,
    private geocodingService: GeocodingService,
    private photoUploadService: PhotoUploadService,
    @Inject(PLATFORM_ID) private platformId: Object,
    private cdr: ChangeDetectorRef,
    private dialog: MatDialog
  ) {}

  ngOnInit(): void {
    if (isPlatformBrowser(this.platformId)) {
      this.loadCategories();
    }
  }

  categoryMeta: { [key: string]: { icon: string; label: string } } = {
    Roads: { icon: 'add_road', label: 'Roads' },
    Lighting: { icon: 'lightbulb', label: 'Lighting' },
    Sanitation: { icon: 'delete_outline', label: 'Sanitation' },
    Parks: { icon: 'park', label: 'Parks' },
    Signage: { icon: 'signpost', label: 'Signage' },
    Water: { icon: 'water_drop', label: 'Water' }
  };

  getCategoryMeta(category: string) {
    return this.categoryMeta[category] ?? { icon: 'category', label: 'Other' };
  }

  loadCategories(): void {
    this.reportsService.getCategories().subscribe({
      next: (data: any[]) => {
        this.categories = data;
      },
      error: (err) => {
        console.error('Eroare la încărcarea categoriilor:', err);
      }
    });
  }

  private compressImage(file: File): Promise<File> {
    return new Promise((resolve, reject) => {
      const img = new Image();
      const objectUrl = URL.createObjectURL(file);

      img.onload = () => {
        URL.revokeObjectURL(objectUrl);

        let { width, height } = img;
        const longestSide = Math.max(width, height);

        if (longestSide > this.MAX_DIMENSION) {
          const scale = this.MAX_DIMENSION / longestSide;
          width = Math.round(width * scale);
          height = Math.round(height * scale);
        }

        const canvas = document.createElement('canvas');
        canvas.width = width;
        canvas.height = height;
        const ctx = canvas.getContext('2d');

        if (!ctx) {
          reject(new Error('Canvas context not available'));
          return;
        }

        ctx.drawImage(img, 0, 0, width, height);

        canvas.toBlob(
          (blob) => {
            if (!blob) {
              reject(new Error('Compression failed'));
              return;
            }
            const compressedFile = new File(
              [blob],
              file.name.replace(/\.(png|jpe?g)$/i, '.jpg'),
              { type: 'image/jpeg' }
            );
            resolve(compressedFile);
          },
          'image/jpeg',
          this.JPEG_QUALITY
        );
      };

      img.onerror = () => {
        URL.revokeObjectURL(objectUrl);
        reject(new Error('Could not load image for compression'));
      };

      img.src = objectUrl;
    });
  }

  async onFileSelected(event: Event): Promise<void> {
  const input = event.target as HTMLInputElement;
  const files = input.files;
  this.photoError = null;

  if (!files || !files.length) return;

  for (let i = 0; i < files.length; i++) {
    const file = files[i];

    if (!this.ALLOWED_TYPES.includes(file.type)) {
      this.photoError = `"${file.name}" is not a JPG/PNG file and was skipped.`;
      continue;
    }

    const editedFile = await this.openImageEditor(file);
    if (!editedFile) continue; 

    try {
      const compressed = await this.compressImage(editedFile);

      if (compressed.size > this.MAX_SIZE_BYTES) {
        this.photoError = `"${file.name}" is still too large after compression and was skipped.`;
        continue;
      }

      this.selectedFiles.push(compressed);
      this.previewUrls.push(URL.createObjectURL(compressed));
      this.cdr.detectChanges();
    } catch (err) {
      console.error('Compression error:', err);
      this.photoError = `Could not process "${file.name}".`;
    }
  }

  input.value = '';
}

  async replacePhoto(index: number, event: Event): Promise<void> {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.photoError = null;

    if (!this.ALLOWED_TYPES.includes(file.type)) {
      this.photoError = `"${file.name}" is not a JPG/PNG file.`;
      input.value = '';
      return;
    }

    try {
      const compressed = await this.compressImage(file);

      if (compressed.size > this.MAX_SIZE_BYTES) {
        this.photoError = `"${file.name}" is still too large after compression.`;
        input.value = '';
        return;
      }

      URL.revokeObjectURL(this.previewUrls[index]);
      this.selectedFiles[index] = compressed;
      this.previewUrls[index] = URL.createObjectURL(compressed);
      this.cdr.detectChanges();
    } catch (err) {
      console.error('Compression error:', err);
      this.photoError = `Could not process "${file.name}".`;
    }

    input.value = '';
  }

  removePhoto(index: number): void {
    URL.revokeObjectURL(this.previewUrls[index]);
    this.selectedFiles.splice(index, 1);
    this.previewUrls.splice(index, 1);
  }

  openPreviewGallery(index: number): void {
    this.previewGalleryIndex = index;
    this.previewGalleryOpen = true;
  }

  closePreviewGallery(): void {
    this.previewGalleryOpen = false;
  }

  nextPreviewImage(): void {
    this.previewGalleryIndex = (this.previewGalleryIndex + 1) % this.previewUrls.length;
  }

  prevPreviewImage(): void {
    this.previewGalleryIndex = (this.previewGalleryIndex - 1 + this.previewUrls.length) % this.previewUrls.length;
  }

  private showSuccess(message: string): void {
    this.snackBar.open(message, 'Close', {
      duration: 3000,
      panelClass: ['snackbar-success'],
    });
  }

  private showError(message: string): void {
    this.snackBar.open(message, 'Close', {
      duration: 5000,
      panelClass: ['snackbar-error'],
    });
  }

  private extractErrorMessage(err: any, fallback: string): string {
    const body = err?.error;
    if (!body) return fallback;

    if (typeof body === 'string') {
      return body.replace(/^"|"$/g, '') || fallback;
    }

    if (body.errors) {
      const firstKey = Object.keys(body.errors)[0];
      const firstMsg = firstKey ? body.errors[firstKey]?.[0] : null;
      if (firstMsg) return firstMsg;
    }

    if (Array.isArray(body) && body.length) {
      return body[0]?.errorMessage || body[0]?.message || fallback;
    }

    if (body.message) return body.message;
    if (body.title) return body.title;

    return fallback;
  }

  onSubmit(form: NgForm): void {
    if (form.invalid) {
      form.form.markAllAsTouched();
      this.showError('Please fill in all required fields correctly.');
      return;
    }

    this.submitting = true;

    this.reportsService.createReport(this.model).subscribe({
      next: (createdReport: any) => {
        const hasPhotos = this.selectedFiles.length > 0 && !!createdReport?.id;

        if (hasPhotos) {
          this.photoUploadService.uploadInBackground(createdReport.id, this.selectedFiles);
        }

        this.submitting = false;
        this.showSuccess(
          hasPhotos ? 'Report submitted. Photos are uploading…' : 'Report submitted successfully!'
        );
        this.router.navigate(['/reports']);
      },
      error: (err) => {
        this.submitting = false;
        console.error('Create report error:', err);
        this.showError(this.extractErrorMessage(err, 'Report could not be created.'));
      }
    });
  }

  onCancel(): void {
    this.router.navigate(['/reports']);
  }

  private openImageEditor(file: File): Promise<File | null> {
  const dialogRef = this.dialog.open(ImageEditorDialogComponent, {
    data: { file }
  });
  return firstValueFrom(dialogRef.afterClosed());
}
}