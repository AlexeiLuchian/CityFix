import { Component, Inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatDialogRef, MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { ImageCropperComponent, ImageCroppedEvent } from 'ngx-image-cropper';

export interface ImageEditorData {
  file: File;
}

@Component({
  selector: 'app-image-editor-dialog',
  standalone: true,
  imports: [CommonModule, MatDialogModule, MatButtonModule, MatIconModule, ImageCropperComponent],
  templateUrl: './image-editor-dialog.html',
  styleUrl: './image-editor-dialog.scss'
})
export class ImageEditorDialogComponent {
  canvasRotation = 0;
  private croppedBlob: Blob | null = null;

  constructor(
    private dialogRef: MatDialogRef<ImageEditorDialogComponent>,
    @Inject(MAT_DIALOG_DATA) public data: ImageEditorData
  ) {}

  rotateLeft(): void {
    this.canvasRotation--;
  }

  rotateRight(): void {
    this.canvasRotation++;
  }

  onImageCropped(event: ImageCroppedEvent): void {
    this.croppedBlob = event.blob ?? null;
  }

  apply(): void {
    if (!this.croppedBlob) {
      this.dialogRef.close(null);
      return;
    }
    const editedFile = new File(
      [this.croppedBlob],
      this.data.file.name.replace(/\.(png|jpe?g)$/i, '.jpg'),
      { type: 'image/jpeg' }
    );
    this.dialogRef.close(editedFile);
  }

  cancel(): void {
    this.dialogRef.close(null);
  }
}