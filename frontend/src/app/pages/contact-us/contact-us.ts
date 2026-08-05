import { Component } from '@angular/core';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { MatIconModule } from '@angular/material/icon';
import { NgClass } from '@angular/common';

@Component({
  selector: 'app-contact-us',
  standalone: true,
  imports: [
    MatIconModule,
    NgClass,
  ],
  templateUrl: './contact-us.html',
  styleUrl: './contact-us.scss'
})
export class ContactUsComponent {
  formUrl: SafeResourceUrl;

  submitting = false;

  constructor(private sanitizer: DomSanitizer) {
    this.formUrl = this.sanitizer.bypassSecurityTrustResourceUrl(
      'https://docs.google.com/forms/d/e/1FAIpQLSeUwaSvS4K_fFB2LojUT4cepofim76o-kZ2LIymha77Yk5AVA/viewform?embedded=true'
    );
  }
}
