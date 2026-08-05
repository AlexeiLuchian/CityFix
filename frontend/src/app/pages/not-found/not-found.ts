import { Component } from '@angular/core';
import { CommonModule, Location } from '@angular/common';


@Component({
  selector: 'app-not-found',
  imports: [CommonModule],
  templateUrl: './not-found.html',
  styleUrl: './not-found.scss',
})
export class NotFound {
  constructor(private location: Location) { }

  goBack() {
    this.location.back();
  }
}
