import { Pipe, PipeTransform } from '@angular/core';
import { parseLocation } from './location';

@Pipe({
  name: 'locationAddress',
  standalone: true
})
export class LocationAddressPipe implements PipeTransform {
  transform(value: string | null | undefined): string {
    if (!value) return '';
    return parseLocation(value).address;
  }
}
