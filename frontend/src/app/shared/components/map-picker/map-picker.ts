import { Component, ElementRef, ViewChild, afterNextRender, input, output } from '@angular/core';
import type * as L from 'leaflet';

@Component({
  selector: 'app-map-picker',
  standalone: true,
  template: `<div #mapContainer class="map-container"></div>`,
  styles: [`
    .map-container {
      width: 100%;
      height: 400px;
      border-radius: 8px;
    }
  `]
})
export class MapPickerComponent {
  @ViewChild('mapContainer') mapContainer!: ElementRef<HTMLDivElement>;

  initialLat = input<number | null>(null);
  initialLng = input<number | null>(null);

  locationPicked = output<{ lat: number; lng: number }>();

  private readonly DEFAULT_LAT = 47.1585;
  private readonly DEFAULT_LNG = 27.6014;

  private readonly SOUTH = 47.0848;
  private readonly NORTH = 47.2280;
  private readonly WEST = 27.4765;
  private readonly EAST = 27.6922;

  private map: L.Map | null = null;
  private marker: L.Marker | null = null;
  private leaflet: typeof L | null = null;

  constructor() {
    afterNextRender(() => {
      this.initMap();
    });
  }

  private async initMap(): Promise<void> {
    const leaflet = await import('leaflet');
    this.leaflet = leaflet;

    const lat = this.initialLat();
    const lng = this.initialLng();
    const hasInitial = lat !== null && lng !== null;

    const bounds = leaflet.latLngBounds(
      [this.SOUTH, this.WEST],
      [this.NORTH, this.EAST]
    );

    this.map = leaflet.map(this.mapContainer.nativeElement, {
      maxBounds: bounds,
      maxBoundsViscosity: 1.0,
      minZoom: 12
    }).setView(
      [hasInitial ? lat : this.DEFAULT_LAT, hasInitial ? lng : this.DEFAULT_LNG],
      hasInitial ? 16 : 13
    );

    leaflet.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
      attribution: '&copy; OpenStreetMap contributors',
      maxZoom: 19,
      bounds
    }).addTo(this.map);

    if (hasInitial) {
      this.placeMarker(lat, lng);
    }

    this.map.on('click', (e: L.LeafletMouseEvent) => {
      this.placeMarker(e.latlng.lat, e.latlng.lng);
      this.locationPicked.emit({ lat: e.latlng.lat, lng: e.latlng.lng });
    });
  }

  private placeMarker(lat: number, lng: number): void {
    if (!this.leaflet || !this.map) return;

    if (this.marker) {
      this.marker.setLatLng([lat, lng]);
    } else {
      const pinStyle = [
        'width:24px',
        'height:24px',
        'border-radius:50% 50% 50% 0',
        'background:#2563eb',
        'border:2px solid #ffffff',
        'transform:rotate(-45deg)',
        'box-shadow:0 2px 5px rgba(0,0,0,0.4)'
      ].join(';');

      const icon = this.leaflet.divIcon({
        className: '',
        html: `<div style="${pinStyle}"></div>`,
        iconSize: [24, 24],
        iconAnchor: [12, 24]
      });
      this.marker = this.leaflet.marker([lat, lng], { icon }).addTo(this.map);
    }
  }
}