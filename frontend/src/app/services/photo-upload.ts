import { Injectable, signal } from '@angular/core';
import { forkJoin } from 'rxjs';
import { MatSnackBar } from '@angular/material/snack-bar';

import { ReportsService } from './reports';

@Injectable({ providedIn: 'root' })
export class PhotoUploadService {
  pending = signal(0);
  completedBatches = signal(0);
  uploadingIds = signal<string[]>([]);

  constructor(
    private reportsService: ReportsService,
    private snackBar: MatSnackBar
  ) {}

  uploadInBackground(reportId: string, files: File[]): void {
  if (!files.length) return;

  this.pending.update(n => n + files.length);
  this.uploadingIds.update(ids => [...ids, reportId]);

  const uploads = files.map((file) => {
    const formData = new FormData();
    formData.append('file', file);
    return this.reportsService.uploadImage(reportId, formData);
  });

  forkJoin(uploads).subscribe({
    next: () => {
      this.pending.update(n => Math.max(0, n - files.length));
      this.uploadingIds.update(ids => ids.filter(id => id !== reportId));
      this.completedBatches.update(n => n + 1);
      this.snackBar.open(
        files.length === 1 ? 'Photo uploaded.' : `${files.length} photos uploaded.`,
        'Close',
        { duration: 3000, panelClass: ['snackbar-success'] }
      );
    },
    error: () => {
      this.pending.update(n => Math.max(0, n - files.length));
      this.uploadingIds.update(ids => ids.filter(id => id !== reportId));
      this.snackBar.open('Report saved, but photo upload failed.', 'Close', {
        duration: 5000,
        panelClass: ['snackbar-error']
      });
    }
  });
}
}
