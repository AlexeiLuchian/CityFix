import { Component, OnDestroy, OnInit, Inject, PLATFORM_ID, ChangeDetectorRef } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';

import { ReportsService } from '../../services/reports';
import { LocationAddressPipe } from '../../utils/location-address-pipe';

interface StatCard {
  label: string;
  value: number;
  icon: string;
  iconClass: string;
}

interface DashboardAction {
  title: string;
  description: string;
  icon: string;
  iconClass: string;
  route?: string;
  highlighted?: boolean;
  comingSoon?: boolean;
}

interface ReportCard {
  id: string;
  title: string;
  description: string;
  location: string;
  createdAt: string;
  commentsCount: number;
  category: string;
  status: string;
  mainImageUrl: string;
}

// Backend-ul serializeaza CategoryEnum/StatusEnum ca string (ex. "Submitted", "Roads"),
// nu ca numere -- confirmat de codul colegei din reports.ts (getCategoryMeta/getStatusMeta
// sunt apelate direct cu report.category / report.status ca string).
const CATEGORY_LABELS: Record<string, { label: string; icon: string }> = {
  Roads: { label: 'Roads', icon: 'add_road' },
  Lighting: { label: 'Lighting', icon: 'lightbulb' },
  Sanitation: { label: 'Sanitation', icon: 'delete_outline' },
  Parks: { label: 'Parks', icon: 'park' },
  Signage: { label: 'Signage', icon: 'signpost' },
  Water: { label: 'Water', icon: 'water_drop' },
};

// Acelasi className ca in reports.ts al colegei, ca stilul badge-urilor sa fie identic
// pe dashboard si pe pagina de reports.
const STATUS_LABELS: Record<string, { label: string; cssClass: string }> = {
  Submitted: { label: 'Submitted', cssClass: 'status-submitted' },
  InProgress: { label: 'In Progress', cssClass: 'status-inprogress' },
  Resolved: { label: 'Resolved', cssClass: 'status-resolved' },
};

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    MatCardModule,
    MatIconModule,
    MatButtonModule,
    MatProgressSpinnerModule,
    LocationAddressPipe
  ],
  templateUrl: './dashboard.html',
  styleUrls: ['./dashboard.scss'],
})
export class DashboardComponent implements OnInit, OnDestroy {
  userName = 'User';
  imagesLoading = true;

  statCards: StatCard[] = [];
  recentReports: ReportCard[] = [];

  currentSlide = 0;
  isSlideshowPaused = false;
  private slideInterval: ReturnType<typeof setInterval> | null = null;
  private isBrowser = false;

  readonly actionCards: DashboardAction[] = [
    {
      title: 'File New Report',
      description: 'Submit a new issue to city services',
      icon: 'add',
      iconClass: 'white-box',
      route: '/reports/add',
      highlighted: true
    },
    {
      title: 'Browse Reports',
      description: 'View, filter, and search all issues',
      icon: 'list_alt',
      iconClass: 'light-blue-box',
      route: '/reports'
    },
    {
      title: 'About the Project',
      description: 'Meet the team behind CityFix',
      icon: 'info',
      iconClass: 'purple-box',
      route: '/about-us'
    },
    {
      title: 'Contact Us',
      description: 'Send feedback or ask a question',
      icon: 'mail', 
      iconClass: 'orange-box',
      route: '/contact-us'
    }
  ];

  constructor(
    private reportsService: ReportsService,
    @Inject(PLATFORM_ID) private platformId: Object, private cdr: ChangeDetectorRef
  ) {
    this.isBrowser = isPlatformBrowser(this.platformId);
  }

  ngOnInit(): void {
    if (this.isBrowser) {
      this.userName = localStorage.getItem('userName') || 'User';
      this.fetchDashboardData();
    }
  }

  ngOnDestroy(): void {
    this.stopAutoSlide();
  }

  fetchDashboardData(): void {
    this.imagesLoading = true;

    // Cerem un pageSize mai generos (doar metadate JSON, fara poze incarcate aici),
    // ca sa putem calcula corect totalurile pe status si sa alegem ultimele
    // 5 rapoarte cu poza. Am redus de la 100 la 30 pentru ca un pageSize prea
    // mare parea sa incetineasca / blocheze request-ul catre backend.
    this.reportsService.getReports({ page: 1, pageSize: 30, sortBy: 'latest' }).subscribe({
      next: (response: any) => {
        const reportsArray: any[] = Array.isArray(response) ? response : (response.items ?? response.Items ?? []);
        this.processReports(reportsArray);
        this.imagesLoading = false;
      },
      error: () => {
        this.statCards = this.getEmptyStats();
        this.recentReports = [];
        this.imagesLoading = false;
      }
    });
  }

  private processReports(reportsArray: any[]): void {
    // Siguranta suplimentara: sortam local dupa data descrescator, in caz ca
    // backend-ul nu respecta strict sortBy=latest.
    const sorted = [...reportsArray].sort((a, b) => {
      const dateA = new Date(a.createdAt ?? 0).getTime();
      const dateB = new Date(b.createdAt ?? 0).getTime();
      return dateB - dateA;
    });
    this.recentReports.forEach(report => {
    const img = new Image();
    img.src = report.mainImageUrl;
    });

    const total = sorted.length;
    const awaitingAction = sorted.filter(r => r.status === 'Submitted').length;
    const inProgress = sorted.filter(r => r.status === 'InProgress').length;
    const resolved = sorted.filter(r => r.status === 'Resolved').length;

    this.statCards = [
      { label: 'Total Reports', value: total, icon: 'assignment', iconClass: 'blue-box' },
      { label: 'In Progress', value: inProgress, icon: 'schedule', iconClass: 'orange-box' },
      { label: 'Resolved', value: resolved, icon: 'check_circle', iconClass: 'green-box' },
      { label: 'Awaiting Action', value: awaitingAction, icon: 'error_outline', iconClass: 'purple-box' },
    ];

    this.recentReports = sorted
      .filter(r => !!r.mainImageUrl)
      .slice(0, 5)
      .map(r => ({
        id: r.id,
        title: r.title,
        description: r.description,
        location: r.location,
        createdAt: r.createdAt,
        commentsCount: r.commentsCount ?? 0,
        category: r.category,
        status: r.status,
        mainImageUrl: r.mainImageUrl
      }));

    this.currentSlide = 0;
    const first = new Image();
    first.src = this.recentReports[0].mainImageUrl;

    first.onload = () => {
    this.startAutoSlide();
    this.cdr.detectChanges();
  };
  }

  private getEmptyStats(): StatCard[] {
    return [
      { label: 'Total Reports', value: 0, icon: 'assignment', iconClass: 'blue-box' },
      { label: 'In Progress', value: 0, icon: 'schedule', iconClass: 'orange-box' },
      { label: 'Resolved', value: 0, icon: 'check_circle', iconClass: 'green-box' },
      { label: 'Awaiting Action', value: 0, icon: 'error_outline', iconClass: 'purple-box' },
    ];
  }

  categoryInfo(category: string) {
    return CATEGORY_LABELS[category] ?? { label: category ?? 'Other', icon: 'category' };
  }

  statusInfo(status: string) {
    return STATUS_LABELS[status] ?? { label: status ?? 'Unknown', cssClass: 'status-submitted' };
  }

  // --- Slideshow (o singura poza mare, cu sageti + puncte de navigare) ---

  startAutoSlide(): void {
    this.isSlideshowPaused = false;
    if (!this.isBrowser || this.recentReports.length <= 1) return;
    this.stopAutoSlideInterval();
    this.slideInterval = setInterval(() => this.nextSlide(), 2500);
  }

  stopAutoSlide(): void {
    this.isSlideshowPaused = true;
    this.stopAutoSlideInterval();
  }

  private stopAutoSlideInterval(): void {
    if (this.slideInterval) {
      clearInterval(this.slideInterval);
      this.slideInterval = null;
    }
  }

  nextSlide(): void {
    if (this.recentReports.length === 0) return;
    this.currentSlide = (this.currentSlide + 1) % this.recentReports.length;
  }

  prevSlide(): void {
    if (this.recentReports.length === 0) return;
    this.currentSlide = (this.currentSlide - 1 + this.recentReports.length) % this.recentReports.length;
  }

  goToSlide(index: number): void {
    this.currentSlide = index;
  }
}