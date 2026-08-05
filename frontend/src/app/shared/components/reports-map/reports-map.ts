import { Component, ElementRef, ViewChild, afterNextRender, effect, input, output } from '@angular/core';
import type * as L from 'leaflet';
import { parseLocation } from '../../../utils/location';

@Component({
  selector: 'app-reports-map',
  standalone: true,
  template: `<div #mapContainer class="reports-map-container"></div>`,
  styles: [`
    .reports-map-container {
      width: 100%;
      height: 370px;
      border-radius: 12px;
    }
  `]
})
export class ReportsMapComponent {
  @ViewChild('mapContainer') mapContainer!: ElementRef<HTMLDivElement>;

  reports = input<any[]>([]);
  reportClicked = output<string>();

  private readonly SOUTH = 47.0848;
  private readonly NORTH = 47.2280;
  private readonly WEST = 27.4765;
  private readonly EAST = 27.6922;

  private readonly STATUS_COLORS: Record<string, string> = {
    Submitted: '#1d4ed8',
    InProgress: '#d97706',
    Resolved: '#059669'
  };

  private map: L.Map | null = null;
  private leaflet: typeof L | null = null;
  private markerLayer: L.LayerGroup | null = null;

  constructor() {
    afterNextRender(() => this.initMap());

    effect(() => {
      const list = this.reports();
      if (this.map) {
        this.plotMarkers(list);
      }
    });
  }

  private async initMap(): Promise<void> {
    const leaflet = await import('leaflet');
    this.leaflet = leaflet;

    const bounds = leaflet.latLngBounds([this.SOUTH, this.WEST], [this.NORTH, this.EAST]);

    this.map = leaflet.map(this.mapContainer.nativeElement, {
      maxBounds: bounds,
      maxBoundsViscosity: 1.0,
      minZoom: 12
    }).setView([47.1585, 27.6014], 12);

    leaflet.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap contributors',
      maxZoom: 19,
      bounds
    }).addTo(this.map);

    this.markerLayer = leaflet.layerGroup().addTo(this.map);
    this.plotMarkers(this.reports());
  }

  private plotMarkers(reports: any[]): void {
    if (!this.leaflet || !this.map || !this.markerLayer) return;

    this.markerLayer.clearLayers();

    for (const report of reports) {
      const { lat, lng } = parseLocation(report.location);
      if (lat === null || lng === null) continue;

      const color = this.STATUS_COLORS[report.status] ?? '#64748b';
      const icon = this.leaflet.divIcon({
        className: '',
        html: `<div style="width:22px;height:22px;border-radius:50% 50% 50% 0;background:${color};border:2px solid #fff;transform:rotate(-45deg);box-shadow:0 2px 4px rgba(0,0,0,0.4)"></div>`,
        iconSize: [22, 22],
        iconAnchor: [11, 22]
      });

      const marker = this.leaflet.marker([lat, lng], { icon }).addTo(this.markerLayer);
      marker.bindTooltip(report.title, { direction: 'top', offset: [0, -20] });
      marker.on('click', () => this.reportClicked.emit(report.id));
    }
  }
}
