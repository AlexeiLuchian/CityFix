import {
  Component,
  OnInit,
  OnDestroy,
  Inject,
  PLATFORM_ID,
  ChangeDetectorRef,
  effect,
  ViewChild,
  ElementRef,
} from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatPaginatorModule, MatPaginatorIntl, PageEvent } from '@angular/material/paginator';
import { MatIconModule } from '@angular/material/icon';
import { MatRadioModule } from '@angular/material/radio';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { CustomPaginatorIntl } from '../../shared/custom-paginator-intl/custom-paginator-intl';

import { ReportsService } from '../../services/reports';
import { PhotoUploadService } from '../../services/photo-upload';
import { LocationAddressPipe } from '../../utils/location-address-pipe';
import { ReportsMapComponent } from '../../shared/components/reports-map/reports-map';
import { Router } from '@angular/router';
import { RouterModule } from '@angular/router';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    MatInputModule,
    MatButtonModule,
    MatPaginatorModule,
    MatIconModule,
    MatRadioModule,
    MatProgressSpinnerModule,
    RouterModule,
    LocationAddressPipe,
    ReportsMapComponent,
  ],
  templateUrl: './reports.html',
  styleUrl: './reports.scss',
  providers: [{ provide: MatPaginatorIntl, useClass: CustomPaginatorIntl }],
})

export class ReportsComponent implements OnInit, OnDestroy {
  @ViewChild('contentSection') contentSection?: ElementRef<HTMLElement>;

  isUploading(reportId: string): boolean {
    return this.photoUpload.uploadingIds().includes(reportId);
  }

  totalReports = 0;
  reports: any[] = [];
  mapReports: any[] = [];

  page = 1;
  pageSize = 6;

  keyword = '';
  location = '';

  category: string | null = null;
  status: string | null = null;

  sortBy = '';

  categories: any[] = [];

  statuses = [
    { value: 'Submitted', name: 'Submitted' },
    { value: 'InProgress', name: 'In Progress' },
    { value: 'Resolved', name: 'Resolved' },
  ];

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

  // debounce handles for the free-text inputs (keyword / location)
  private keywordDebounce: any;
  private locationDebounce: any;
  private readonly DEBOUNCE_MS = 400;

  getCategoryMeta(category: string) {
    return this.categoryMeta[category] ?? { icon: 'category', label: 'Other' };
  }

  getStatusMeta(status: string) {
    return this.statusMeta[status] ?? { label: 'Unknown', className: '' };
  }

  // used to style the status pill filters without relying on exact statusMeta keys
  statusPillClass(name: string): string {
    return 'pill-' + name.replace(/\s+/g, '').toLowerCase();
  }

  addReport() {
    this.router.navigate(['/reports/add']);
  }

  private lastBatchCount = 0;

  constructor(
    private reportsService: ReportsService,
    @Inject(PLATFORM_ID) private platformId: Object,
    private cdr: ChangeDetectorRef,
    private router: Router,
    private photoUpload: PhotoUploadService,
  ) {
    this.lastBatchCount = this.photoUpload.completedBatches();

    effect(() => {
      const done = this.photoUpload.completedBatches();
      if (done > this.lastBatchCount) {
        this.lastBatchCount = done;
        if (isPlatformBrowser(this.platformId)) {
          this.loadReports();
        }
      }
    });
  }

  ngOnInit(): void {
    if (isPlatformBrowser(this.platformId)) {
      this.loadReports();
      this.loadCategories();
    }
  }

  ngOnDestroy(): void {
    clearTimeout(this.keywordDebounce);
    clearTimeout(this.locationDebounce);
  }

  loadCategories(): void {
    this.reportsService.getCategories().subscribe({
      next: (data: any[]) => {
        this.categories = data;
        this.cdr.detectChanges();
      },
      error: (err) => {
        console.error('Eroare la încărcarea categoriilor:', err);
      },
    });
  }

  loadReports(): void {
    this.loadMapReports();

    this.reportsService
      .getReports({
        page: this.page,
        pageSize: this.pageSize,
        keyword: this.keyword,
        location: this.location,
        category: this.category,
        status: this.status,
        sortBy: this.sortBy,
      })
      .subscribe({
        next: (response: any) => {
          this.reports = response.items ?? response.Items ?? [];
          this.totalReports = response.totalCount ?? response.TotalCount ?? 0;
          this.cdr.detectChanges();
        },
        error: (err) => {
          console.error('API Error:', err);
        },
      });
  }

  private loadMapReports(): void {
    this.reportsService
      .getReports({
        page: 1,
        pageSize: 1000,
        keyword: this.keyword,
        location: this.location,
        category: this.category,
        status: this.status,
        sortBy: this.sortBy,
      })
      .subscribe({
        next: (response: any) => {
          this.mapReports = response.items ?? response.Items ?? [];
          this.cdr.detectChanges();
        },
        error: (err) => {
          console.error('Map load error:', err);
        },
      });
  }

  onMapReportClicked(id: string): void {
    this.router.navigate(['/reports', id]);
  }

  setSortBy(value: string): void {
    this.sortBy = value;
    this.page = 1;
    this.loadReports();
  }

  // called instantly by radio filters (category / status)
  onFilterChange(): void {
    this.page = 1;
    this.loadReports();
  }

  // called on every keystroke in the "keyword" field, debounced
  onKeywordChange(): void {
    clearTimeout(this.keywordDebounce);
    this.keywordDebounce = setTimeout(() => {
      this.page = 1;
      this.loadReports();
    }, this.DEBOUNCE_MS);
  }

  // called on every keystroke in the "location" field, debounced
  onLocationChange(): void {
    clearTimeout(this.locationDebounce);
    this.locationDebounce = setTimeout(() => {
      this.page = 1;
      this.loadReports();
    }, this.DEBOUNCE_MS);
  }

  resetFilters() {
    clearTimeout(this.keywordDebounce);
    clearTimeout(this.locationDebounce);
    this.keyword = '';
    this.location = '';
    this.category = null;
    this.status = null;
    this.sortBy = '';
    this.page = 1;
    this.loadReports();
  }

  onPageChange(event: PageEvent): void {
    this.page = event.pageIndex + 1;
    this.pageSize = event.pageSize;
    this.loadReports();
    this.contentSection?.nativeElement.scrollTo({ top: 0, behavior: 'smooth' });
  }

  nextPage() {
    this.page++;
    this.loadReports();
  }

  previousPage() {
    if (this.page > 1) {
      this.page--;
      this.loadReports();
    }
  }

  // --- Quick "I have this problem too" from the card list ---
duplicatingIds = new Set<string>();

private getConfirmedReportsKey(): string {
  const userId = localStorage.getItem('userId') || 'anonymous';
  return `confirmedReports_${userId}`;
}

isAlreadyConfirmed(reportId: string): boolean {
  if (!isPlatformBrowser(this.platformId)) return false;
  const confirmed = JSON.parse(localStorage.getItem(this.getConfirmedReportsKey()) || '[]');
  return confirmed.includes(reportId);
}

private markAsConfirmed(reportId: string): void {
  if (!isPlatformBrowser(this.platformId)) return;
  const confirmed = JSON.parse(localStorage.getItem(this.getConfirmedReportsKey()) || '[]');
  if (!confirmed.includes(reportId)) {
    confirmed.push(reportId);
    localStorage.setItem(this.getConfirmedReportsKey(), JSON.stringify(confirmed));
  }
}

quickConfirm(reportId: string, event: Event): void {
  event.stopPropagation(); // don't navigate to details when clicking this button

  if (this.isAlreadyConfirmed(reportId) || this.duplicatingIds.has(reportId)) return;

  this.duplicatingIds.add(reportId);
  this.cdr.detectChanges(); // show "Confirming..." immediately

  this.reportsService.duplicateReport(reportId).subscribe({
    next: () => {
      this.duplicatingIds.delete(reportId);
      this.markAsConfirmed(reportId);

      // update the comment count shown on the card without a full reload
      const report = this.reports.find((r: any) => r.id === reportId);
      if (report) {
        report.commentsCount = (report.commentsCount || 0) + 1;
      }

      this.cdr.detectChanges(); // show "Already confirmed" immediately
    },
    error: (err) => {
      this.duplicatingIds.delete(reportId);
      console.error('Duplicate error:', err);
      this.cdr.detectChanges();
    }
  });
}

}
