import { Component, OnInit, Inject, PLATFORM_ID, signal } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { BaseChartDirective } from 'ng2-charts';
import { ChartConfiguration, ChartData } from 'chart.js';

import { AdminService } from '../../../services/admin';

@Component({
  selector: 'app-admin-stats',
  standalone: true,
  imports: [
    CommonModule,
    MatCardModule,
    MatIconModule,
    MatProgressSpinnerModule,
    BaseChartDirective,
  ],
  templateUrl: './admin-stats.html',
  styleUrl: './admin-stats.scss',
})
export class AdminStatsComponent implements OnInit {
  isBrowser = false;
  loading = signal(false);
  stats = signal<any>(null);

  private readonly STATUS_COLORS: Record<string, string> = {
    Submitted: '#1d4ed8',
    InProgress: '#d97706',
    Resolved: '#059669',
  };

  statusData = signal<ChartData<'doughnut'>>({ labels: [], datasets: [] });
  categoryData = signal<ChartData<'bar'>>({ labels: [], datasets: [] });
  overTimeData = signal<ChartData<'line'>>({ labels: [], datasets: [] });

  donutOptions: ChartConfiguration<'doughnut'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { position: 'bottom' } },
  };

  barOptions: ChartConfiguration<'bar'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: { y: { beginAtZero: true, ticks: { precision: 0 } } },
  };

  lineOptions: ChartConfiguration<'line'>['options'] = {
    responsive: true,
    maintainAspectRatio: false,
    plugins: { legend: { display: false } },
    scales: { y: { beginAtZero: true, ticks: { precision: 0 } } },
  };

  constructor(
    private adminService: AdminService,
    @Inject(PLATFORM_ID) private platformId: Object,
  ) {}

  ngOnInit(): void {
    this.isBrowser = isPlatformBrowser(this.platformId);
    if (this.isBrowser) {
      this.loadStats();
    }
  }

  loadStats(): void {
    this.loading.set(true);
    this.adminService.getStats().subscribe({
      next: (data) => {
        this.stats.set(data);
        this.buildCharts(data);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
      },
    });
  }

  private buildCharts(data: any): void {
    const status = data?.byStatus ?? {};
    const statusLabels = Object.keys(status);
    this.statusData.set({
      labels: statusLabels.map((s) => this.prettyStatus(s)),
      datasets: [
        {
          data: statusLabels.map((s) => status[s]),
          backgroundColor: statusLabels.map((s) => this.STATUS_COLORS[s] ?? '#64748b'),
          borderWidth: 0,
        },
      ],
    });

    const category = data?.byCategory ?? {};
    const categoryLabels = Object.keys(category);
    this.categoryData.set({
      labels: categoryLabels,
      datasets: [
        {
          data: categoryLabels.map((c) => category[c]),
          backgroundColor: '#2563eb',
          borderRadius: 6,
        },
      ],
    });

    const overTime = data?.overTime ?? [];
    this.overTimeData.set({
      labels: overTime.map((p: any) => p.month),
      datasets: [
        {
          data: overTime.map((p: any) => p.count),
          borderColor: '#4f46e5',
          backgroundColor: 'rgba(79, 70, 229, 0.12)',
          fill: true,
          tension: 0.3,
          pointBackgroundColor: '#4f46e5',
        },
      ],
    });
  }

  private prettyStatus(s: string): string {
    return s === 'InProgress' ? 'In Progress' : s;
  }
}
