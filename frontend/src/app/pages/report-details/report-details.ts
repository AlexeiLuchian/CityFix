import { Component, OnInit, Inject, PLATFORM_ID, ChangeDetectorRef, signal, effect } from '@angular/core';
import { isPlatformBrowser, CommonModule } from '@angular/common';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { PhotoUploadService } from '../../services/photo-upload';
import { ActivatedRoute, Router } from '@angular/router';
import { forkJoin } from 'rxjs';

import { MapPickerComponent } from '../../shared/components/map-picker/map-picker';
import { GeocodingService } from '../../services/geocoding';
import { parseLocation, buildLocation } from '../../utils/location';

import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatSnackBar } from '@angular/material/snack-bar';
import { FormsModule, NgForm } from '@angular/forms';

import { ReportsService } from '../../services/reports';
import { LocationAddressPipe } from '../../utils/location-address-pipe';
import { UsersService } from '../../services/users';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { GenerateReportService } from '../../services/generateReport/generateReportService';
import { CurrentUserService } from '../../services/currentUser/currentUserService ';
import { MatDialog } from '@angular/material/dialog';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog/confirm-dialog';

import { firstValueFrom } from 'rxjs';
import { ImageEditorDialogComponent } from '../../shared/components/image-editor-dialog/image-editor-dialog';


@Component({
  selector: 'app-report-details',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatCardModule,
    MatIconModule,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  LocationAddressPipe,
  MapPickerComponent,
  MatProgressSpinnerModule
  ],
  templateUrl: './report-details.html',
  styleUrl: './report-details.scss',
})
export class ReportDetailsComponent implements OnInit {
  report: any = null;
  history: any[] = [];
  images: any[] = [];
  comments: any[] = [];
  reporterName: string = '';

  loading = true;
  notFound = false;
  duplicating = false;
  postingComment = false;

  isAdmin = false;
  ownershipChecked = false;

  previewGalleryOpen = false;
  previewGalleryIndex = 0;

  currentImageIndex = 0;
  galleryOpen = false;

  commentText = '';

  private readonly DUPLICATE_MARKER = '+1 (am si eu problema asta)';

  // --- Validation limits (mirrors backend Constants.cs) ---
  readonly LIMITS = {
    reportTitle: 255,
    reportLocation: 150,
    reportDescription: 255,
    commentContent: 255,
  };

  // --- Front-end limit popup (shown the moment the user hits the max length) ---
  limitWarning: string | null = null;
  private limitWarningTimeout: any;

  selectedFiles: File[] = [];
  previewUrls: string[] = [];
  photoError: string | null = null;
  uploadingPhoto = false;

  private readonly MAX_SIZE_BYTES = 5 * 1024 * 1024;
  private readonly ALLOWED_TYPES = ['image/jpeg', 'image/png'];

  categories: any[] = [];
  isOwnReport = false;

  editing = false;
  editModel = {
    title: '',
    location: '',
    description: '',
    category: null as number | null
  };

  deleting = false;

  categoryMeta: { [key: string]: { icon: string; label: string } } = {
    Roads: { icon: 'add_road', label: 'Roads' },
    Lighting: { icon: 'lightbulb', label: 'Lighting' },
    Sanitation: { icon: 'delete_outline', label: 'Sanitation' },
    Parks: { icon: 'park', label: 'Parks' },
    Signage: { icon: 'signpost', label: 'Signage' },
    Water: { icon: 'water_drop', label: 'Water' },
  };

  statusMeta: { [key: string]: { label: string; className: string } } = {
    Submitted: { label: 'Submitted', className: 'status-submitted' },
    InProgress: { label: 'In Progress', className: 'status-inprogress' },
    Resolved: { label: 'Resolved', className: 'status-resolved' },
  };

  statusOrder = ['Submitted', 'InProgress', 'Resolved'];

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private reportsService: ReportsService,
    private usersService: UsersService,
    private currentUsersService: CurrentUserService,
    private generateReportService: GenerateReportService,
    private snackBar: MatSnackBar,
    private cdr: ChangeDetectorRef,
    private geocoding: GeocodingService,
    private dialog: MatDialog,
    @Inject(PLATFORM_ID) private platformId: Object,
    private photoUpload: PhotoUploadService,
  ) {
    effect(() => {
      const uploading = this.photoUpload.uploadingIds().includes(this.report?.id);
      if (!uploading && this.wasUploading && this.report?.id) {
        this.wasUploading = false;
        this.loadAll(this.report.id);
      }
      this.wasUploading = uploading;
    });
  }

  private wasUploading = false;

  get isUploadingPhotos(): boolean {
    return !!this.report && this.photoUpload.uploadingIds().includes(this.report.id);
  }

  statusOptions = ['Submitted', 'InProgress', 'Resolved'];

  changeStatus(newStatus: string): void {
    if (!this.report || newStatus === this.report.status) return;

    this.reportsService.changeStatus(this.report.id, newStatus).subscribe({
      next: () => {
        this.showSuccess(`Status changed to ${this.getStatusMeta(newStatus).label}.`);
        this.loadAll(this.report.id);
      },
      error: () => this.showError('Could not change the status.'),
    });
  }

  deleteComment(comment: any): void {
    const ref = this.dialog.open(ConfirmDialogComponent, {
      data: {
        title: 'Delete comment?',
        message: 'This comment will be permanently removed.',
        confirmText: 'Delete',
        danger: true,
      },
    });

    ref.afterClosed().subscribe((confirmed) => {
      if (!confirmed) return;

      this.reportsService.deleteComment(this.report.id, comment.id).subscribe({
        next: () => {
          this.comments = this.comments.filter((c) => c.id !== comment.id);
          this.cdr.detectChanges();
          this.showSuccess('Comment deleted.');
        },
        error: () => this.showError('Could not delete the comment.'),
      });
    });
  }

  editLat: number | null = null;
  editLng: number | null = null;
  editLocationText = signal('');
  resolvingEditAddress = signal(false);

  onEditLocationPicked(coords: { lat: number; lng: number }): void {
    this.resolvingEditAddress.set(true);
    this.geocoding.reverse(coords.lat, coords.lng).subscribe({
      next: (address) => {
        const text = address || `${coords.lat.toFixed(6)}, ${coords.lng.toFixed(6)}`;
        this.editModel.location = buildLocation(text, coords.lat, coords.lng);
        this.editLocationText.set(text);
        this.resolvingEditAddress.set(false);
      },
      error: () => {
        const text = `${coords.lat.toFixed(6)}, ${coords.lng.toFixed(6)}`;
        this.editModel.location = buildLocation(text, coords.lat, coords.lng);
        this.editLocationText.set(text);
        this.resolvingEditAddress.set(false);
      }
    });
  }

  ngOnInit(): void {
    if (isPlatformBrowser(this.platformId)) {
      this.loadCategories(); // <-- FIX: was never called before
      this.route.paramMap.subscribe(params => {
        const id = params.get('id');
        if (id) {
          this.loadAll(id);
        }
      });
    }
  }

  loadCategories(): void {
    this.reportsService.getCategories().subscribe({
      next: (data: any[]) => {
        this.categories = data;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Error loading categories', err);
      }
    });
  }

  loadAll(id: string): void {
    this.loading = true;
    this.ownershipChecked = false;

    this.reportsService.getReportById(id).subscribe({
      next: (report) => {
        this.report = report;
        this.loading = false;
        this.checkAlreadyConfirmed(id);
        this.cdr.detectChanges();

        if (report.userId) {
          this.loadReporterName(report.userId);
        }
        if (!this.ownershipChecked) this.checkOwnership();
      },
      error: (err) => {
        this.loading = false;
        this.notFound = err?.status === 404;
        console.error('Error loading report:', err);
        this.cdr.detectChanges();
      },
    });

    this.reportsService.getHistory(id).subscribe({
      next: (history) => {
        this.history = history;
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Error loading history:', err),
    });

    this.reportsService.getImages(id).subscribe({
      next: (images) => {
        this.images = images;
        this.currentImageIndex = 0;
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Error loading images:', err),
    });

    this.loadComments(id);
  }

  private loadComments(id: string): void {
    this.reportsService.getComments(id).subscribe({
      next: (allComments) => {
        this.comments = allComments;
        this.cdr.detectChanges();
      },
      error: (err) => console.error('Error loading comments:', err),
    });
  }

  private loadReporterName(userId: string): void {
    this.usersService.getUserById(userId).subscribe({
      next: (user) => {
        this.reporterName = user.name || user.Name || 'Unknown user';
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Error loading reporter info:', err);
        this.reporterName = 'Unknown user';
        this.cdr.detectChanges();
      },
    });
  }

  getCategoryMeta(category: string) {
    return this.categoryMeta[category] ?? { icon: 'category', label: 'Other' };
  }

  getStatusMeta(status: string) {
    return this.statusMeta[status] ?? { label: 'Unknown', className: '' };
  }

  getStatusStepIndex(status: string): number {
    return this.statusOrder.indexOf(status);
  }

  isStepDone(step: string): boolean {
    if (!this.report) return false;
    return this.getStatusStepIndex(step) <= this.getStatusStepIndex(this.report.status);
  }

  private checkOwnership(): void {
    this.ownershipChecked = true;
    if (!isPlatformBrowser(this.platformId)) return;
    const currentUserId = localStorage.getItem('userId');
    if (!currentUserId) return;

    this.currentUsersService.getUser().subscribe({
      next: (user) => {
        if (!user) return;
        this.isAdmin = user.isAdmin;
        this.isOwnReport = currentUserId === this.report?.userId || this.isAdmin;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Error loading current user info:', err);
      }
    });
  }

  // --- Toast helpers (backend / async errors -> green success, red error) ---

  private showSuccess(message: string): void {
    this.snackBar.open(message, 'Close', {
      duration: 3000,
      panelClass: ['snackbar-success'],
    });
  }

  private showError(message: string): void {
    this.snackBar.open(message, 'Close', {
      duration: 4500,
      panelClass: ['snackbar-error'],
    });
  }

  // Extracts a readable message from an HttpErrorResponse, regardless of
  // whether the backend sent a plain string, a FluentValidation-style
  // ValidationProblemDetails object, or a custom { message } shape.
  private extractErrorMessage(err: any, fallback: string): string {
    const body = err?.error;

    if (!body) return fallback;

    if (typeof body === 'string') {
      // sometimes ASP.NET wraps plain text in quotes
      return body.replace(/^"|"$/g, '') || fallback;
    }

    if (body.errors) {
      // ValidationProblemDetails: { errors: { Field: ["msg1", "msg2"] } }
      const firstKey = Object.keys(body.errors)[0];
      const firstMsg = firstKey ? body.errors[firstKey]?.[0] : null;
      if (firstMsg) return firstMsg;
    }

    if (Array.isArray(body) && body.length) {
      // some FluentValidation setups return an array of { errorMessage }
      return body[0]?.errorMessage || body[0]?.message || fallback;
    }

    if (body.message) return body.message;
    if (body.title) return body.title;

    return fallback;
  }

  // --- Front-end limit popup ---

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
    this.checkLimit(this.editModel.title, this.LIMITS.reportTitle, 'Title');
  }

  onLocationInput(): void {
    this.checkLimit(this.editModel.location, this.LIMITS.reportLocation, 'Location');
  }

  onDescriptionInput(): void {
    this.checkLimit(this.editModel.description, this.LIMITS.reportDescription, 'Description');
  }

  onCommentInput(): void {
    this.checkLimit(this.commentText, this.LIMITS.commentContent, 'Comment');
  }

  // --- Edit ---

  startEdit(): void {
    if (!this.categories.length) {
      this.loadCategories();
    }
    this.editModel = {
      title: this.report.title,
      location: this.report.location,
      description: this.report.description,
      category: this.getCategoryId(this.report.category)
    };

    const parsed = parseLocation(this.report.location);
    this.editLat = parsed.lat;
    this.editLng = parsed.lng;
    this.editLocationText.set(parsed.address);

    this.editing = true;
  }

  cancelEdit(): void {
    this.editing = false;
  }

  saveEdit(form: NgForm): void {
  if (form.invalid) {
    form.form.markAllAsTouched();
    this.showError('Please fill in all required fields correctly.');
    return;
  }

  if (!this.report?.id) return;

  const payload = {
    ...this.report,
    title: this.editModel.title,
    location: this.editModel.location,
    description: this.editModel.description,
    category: this.editModel.category
  };

  this.reportsService.updateReport(this.report.id, payload).subscribe({
    next: () => {
      this.editing = false;
      this.showSuccess('Report updated successfully!');
      this.loadAll(this.report.id);
    },
    error: (err) => {
      console.error('Update error:', err);
      this.showError(this.extractErrorMessage(err, 'Could not update report. Please try again.'));
    }
  });
}

  private getCategoryId(categoryName: string): number | null {
    const found = this.categories.find((c: any) => c.name === categoryName);
    return found ? found.id : null;
  }

  deleteReport(): void {
  if (!this.report?.id || this.deleting) return;

  this.askDeleteConfirmation(
    'Are you sure you want to delete this report? This cannot be undone.',
    () => {
      this.deleting = true;
      this.reportsService.deleteReport(this.report.id).subscribe({
        next: () => {
          this.showSuccess('Report deleted.');
          this.router.navigate(['/reports']);
        },
        error: (err) => {
          this.deleting = false;
          console.error('Delete error:', err);
          this.showError(this.extractErrorMessage(err, 'Could not delete report. Please try again.'));
        }
      });
    }
  );
}

  get mainImageUrl(): string {
    if (this.images.length) {
      return this.images[this.currentImageIndex]?.path;
    }
    return this.report?.mainImageUrl || 'https://placehold.co/800x400?text=No+Image';
  }

  prevMainImage(event?: Event): void {
    event?.stopPropagation();
    if (!this.images.length) return;
    this.currentImageIndex = (this.currentImageIndex - 1 + this.images.length) % this.images.length;
  }

  nextMainImage(event?: Event): void {
    event?.stopPropagation();
    if (!this.images.length) return;
    this.currentImageIndex = (this.currentImageIndex + 1) % this.images.length;
  }

  openGallery(): void {
    if (!this.images.length) return;
    this.galleryOpen = true;
  }

  closeGallery(): void {
    this.galleryOpen = false;
  }

  postComment(): void {
    const text = this.commentText.trim();
    if (!text || !this.report?.id || this.postingComment) return;

    if (text.length > this.LIMITS.commentContent) {
      this.showLimitWarning(`Comment cannot exceed ${this.LIMITS.commentContent} characters.`);
      return;
    }

    this.postingComment = true;
    this.reportsService.addComment(this.report.id, text).subscribe({
      next: () => {
        this.postingComment = false;
        this.commentText = '';
        this.showSuccess('Comment posted!');
        this.loadComments(this.report.id);
      },
      error: (err) => {
        this.postingComment = false;
        console.error('Post comment error:', err);
        this.showError(this.extractErrorMessage(err, 'Could not post comment. Please try again.'));
      },
    });
  }

  postQuickDuplicate(): void {
    if (!this.report?.id || this.duplicating || this.alreadyConfirmed) return;

    this.duplicating = true;
    this.reportsService.duplicateReport(this.report.id).subscribe({
      next: () => {
        this.duplicating = false;
        this.markAsConfirmed(this.report.id);
        this.showSuccess('Thanks for confirming this issue!');
        this.loadComments(this.report.id);
      },
      error: (err) => {
        this.duplicating = false;
        console.error('Duplicate error:', err);
        this.showError(this.extractErrorMessage(err, 'Something went wrong. Please try again.'));
      },
    });
  }

  isDefaultComment(content: string): boolean {
    return content === this.DUPLICATE_MARKER;
  }

  private readonly MAX_DIMENSION = 1600;
  private readonly JPEG_QUALITY = 0.8;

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
      if (!ctx) { reject(new Error('Canvas context not available')); return; }

      ctx.drawImage(img, 0, 0, width, height);
      canvas.toBlob(
        (blob) => {
          if (!blob) { reject(new Error('Compression failed')); return; }
          resolve(new File([blob], file.name.replace(/\.(png|jpe?g)$/i, '.jpg'), { type: 'image/jpeg' }));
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
    if (file.size > this.MAX_SIZE_BYTES) {
      this.photoError = `"${file.name}" is too large (max 5MB) and was skipped.`;
      continue;
    }

    const editedFile = await this.openImageEditor(file);
    if (!editedFile) continue;

    try {
      const compressed = await this.compressImage(editedFile);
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

  removeSelectedPhoto(index: number): void {
    this.selectedFiles.splice(index, 1);
    this.previewUrls.splice(index, 1);
  }

  uploadSelectedPhotos(): void {
    if (!this.selectedFiles.length || !this.report?.id) return;

    this.uploadingPhoto = true;

    const uploads = this.selectedFiles.map((file) => {
      const formData = new FormData();
      formData.append('file', file);
      return this.reportsService.uploadImage(this.report.id, formData);
    });

    forkJoin(uploads).subscribe({
      next: () => {
        this.uploadingPhoto = false;
        this.selectedFiles = [];
        this.previewUrls = [];
        this.showSuccess('Photos added successfully!');
        this.reportsService.getImages(this.report.id).subscribe({
          next: (images) => {
            this.images = images;
            this.currentImageIndex = this.images.length - 1;
            this.cdr.detectChanges();
          },
        });
      },
      error: (err) => {
        this.uploadingPhoto = false;
        console.error('Photo upload error:', err);
        this.showError(this.extractErrorMessage(err, 'Could not upload one or more photos. Please try again.'));
      },
    });
  }

  goBack(): void {
    this.router.navigate(['/reports']);
  }

  getStepDate(step: string): string | null {
    if (this.history?.length) {
      const entry = this.history.find((h: any) => {
        const s = h.status;
        if (typeof s === 'string') {
          return s.toLowerCase() === step.toLowerCase();
        }
        return this.statusOrder[s - 1] === step;
      });
      if (entry) return entry.changedAt;
    }

    if (step === 'Submitted' && this.report?.createdAt) {
      return this.report.createdAt;
    }

    return null;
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

  replaceSelectedPhoto(index: number, event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;

    this.photoError = null;

    if (!this.ALLOWED_TYPES.includes(file.type)) {
      this.photoError = `"${file.name}" is not a JPG/PNG file.`;
      input.value = '';
      return;
    }
    if (file.size > this.MAX_SIZE_BYTES) {
      this.photoError = `"${file.name}" is too large (max 5MB).`;
      input.value = '';
      return;
    }

    URL.revokeObjectURL(this.previewUrls[index]);

    this.selectedFiles[index] = file;
    this.previewUrls[index] = URL.createObjectURL(file);

    input.value = '';
  }

  alreadyConfirmed = false;

  private getConfirmedReportsKey(): string {
  const userId = localStorage.getItem('userId') || 'anonymous';
  return `confirmedReports_${userId}`;
}

  private checkAlreadyConfirmed(reportId: string): void {
    if (!isPlatformBrowser(this.platformId)) return;
    const confirmed = JSON.parse(localStorage.getItem(this.getConfirmedReportsKey()) || '[]');
    this.alreadyConfirmed = confirmed.includes(reportId);
  }

  private markAsConfirmed(reportId: string): void {
    if (!isPlatformBrowser(this.platformId)) return;
    const confirmed = JSON.parse(localStorage.getItem(this.getConfirmedReportsKey()) || '[]');
    if (!confirmed.includes(reportId)) {
      confirmed.push(reportId);
      localStorage.setItem(this.getConfirmedReportsKey(), JSON.stringify(confirmed));
    }
    this.alreadyConfirmed = true;
  }

  generatingPdf = false;

  generatePdf(): void {
    if (this.generatingPdf) return;
    this.generatingPdf = true;

    this.generateReportService.generateReportDetail({
      report: this.report,
      reporterName: this.reporterName,
      history: this.history,
      images: this.images,
      commentCount: this.comments.length,
      categoryMeta: this.categoryMeta,
      statusMeta: this.statusMeta,
    })
    .then(() => {
      this.generatingPdf = false;
      this.cdr.detectChanges();
    })
    .catch((err: any) => {
      this.generatingPdf = false;
      this.cdr.detectChanges();
      console.error('PDF generation failed:', err);
      this.showError('Could not generate PDF. Please try again.');
    });
  }

  deleteImage(imageId: string): void {
  this.askDeleteConfirmation(
    'Delete this photo? This cannot be undone.',
    () => {
      this.reportsService.deleteImage(imageId).subscribe({
        next: () => {
          this.images = this.images.filter((img: any) => img.id !== imageId);
          if (this.currentImageIndex >= this.images.length) {
            this.currentImageIndex = Math.max(0, this.images.length - 1);
          }
          this.showSuccess('Photo deleted.');
          this.cdr.detectChanges();
        },
        error: (err) => {
          console.error('Delete image error:', err);
          this.showError(this.extractErrorMessage(err, 'Could not delete photo.'));
        }
      });
    }
  );
}

  // --- Custom delete confirmation popup ---
deleteConfirmOpen = false;
private deleteConfirmAction: (() => void) | null = null;
deleteConfirmMessage = '';

private askDeleteConfirmation(message: string, onConfirm: () => void): void {
  this.deleteConfirmMessage = message;
  this.deleteConfirmAction = onConfirm;
  this.deleteConfirmOpen = true;
}

confirmDelete(): void {
  this.deleteConfirmOpen = false;
  if (this.deleteConfirmAction) {
    this.deleteConfirmAction();
    this.deleteConfirmAction = null;
  }
}

cancelDelete(): void {
  this.deleteConfirmOpen = false;
  this.deleteConfirmAction = null;
}

private openImageEditor(file: File): Promise<File | null> {
  const dialogRef = this.dialog.open(ImageEditorDialogComponent, {
    data: { file }
  });
  return firstValueFrom(dialogRef.afterClosed());
}

editingImageId: string | null = null;

async editExistingImage(img: any): Promise<void> {
  if (this.editingImageId) return; // previne click-uri duble suprapuse
  this.editingImageId = img.id;

  try {
    const response = await fetch(img.path);
    const blob = await response.blob();
    const originalFile = new File([blob], 'photo.jpg', { type: blob.type || 'image/jpeg' });

    const editedFile = await this.openImageEditor(originalFile);
    if (!editedFile) { this.editingImageId = null; return; }

    const compressed = await this.compressImage(editedFile);

    const formData = new FormData();
    formData.append('file', compressed);

    this.reportsService.uploadImage(this.report.id, formData).subscribe({
      next: () => {
        this.cdr.detectChanges();
        this.reportsService.deleteImage(img.id).subscribe({
          next: () => {
            this.cdr.detectChanges();
            this.reportsService.getImages(this.report.id).subscribe({
              next: (images) => {
                this.images = images;
                this.editingImageId = null;
                this.cdr.detectChanges();
                this.showSuccess('Photo updated!');
              }
            });
          },
          error: (err) => {
            this.editingImageId = null;
            console.error('Delete old image error:', err);
            this.showError('New photo uploaded, but could not remove the old one.');
          }
        });
      },
      error: (err) => {
        this.editingImageId = null;
        console.error('Upload edited image error:', err);
        this.showError(this.extractErrorMessage(err, 'Could not upload edited photo.'));
      }
    });
  } catch (err) {
    this.editingImageId = null;
    console.error('Edit existing image error:', err);
    this.showError('Could not load photo for editing.');
  }
}
}