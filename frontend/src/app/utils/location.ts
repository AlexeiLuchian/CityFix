export interface ParsedLocation {
  address: string;
  lat: number | null;
  lng: number | null;
}

const MAX_TOTAL = 150;
const COORDS_BUDGET = 25;

export function parseLocation(raw: string): ParsedLocation {
  const [address = '', coords = ''] = (raw ?? '').split('|');
  const [latText, lngText] = coords.split(',');
  const lat = Number(latText);
  const lng = Number(lngText);
  const hasCoords = coords.trim() !== '' && Number.isFinite(lat) && Number.isFinite(lng);

  return {
    address: address.trim(),
    lat: hasCoords ? lat : null,
    lng: hasCoords ? lng : null
  };
}

export function buildLocation(address: string, lat: number, lng: number): string {
  const trimmed = address.trim().slice(0, MAX_TOTAL - COORDS_BUDGET);
  return `${trimmed}|${lat.toFixed(6)},${lng.toFixed(6)}`;
}