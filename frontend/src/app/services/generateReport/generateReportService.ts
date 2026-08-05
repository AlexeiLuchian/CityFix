// src/app/services/pdf-export.service.ts
import { Injectable } from '@angular/core';
import jsPDF from 'jspdf';
import autoTable from 'jspdf-autotable';
import { NOTO_SANS_REGULAR_BASE64, NOTO_SANS_BOLD_BASE64 } from './nato-sans';

export interface ReportDetailData {
  report: any;
  reporterName: string;
  history: any[];
  images: any[];
  commentCount: number;
  categoryMeta: { [key: string]: { icon: string; label: string } };
  statusMeta: { [key: string]: { label: string; className: string } };
}

@Injectable({ providedIn: 'root' }) // singleton
export class GenerateReportService {

  async generateReportDetail(data: ReportDetailData, fileHandle?: any): Promise<void> {
    const doc = new jsPDF();

    // Register a font that actually has glyphs for Romanian diacritics
    // (ă â î ș ț). jsPDF's built-in 'helvetica' silently falls back to
    // missing/incorrect glyph widths for these characters, which is what
    // causes autoTable to mis-measure lines -> stretched spacing and
    // text getting cut off.
    doc.addFileToVFS('NotoSans-Regular.ttf', NOTO_SANS_REGULAR_BASE64);
    doc.addFont('NotoSans-Regular.ttf', 'NotoSans', 'normal');
    doc.addFileToVFS('NotoSans-Bold.ttf', NOTO_SANS_BOLD_BASE64);
    doc.addFont('NotoSans-Bold.ttf', 'NotoSans', 'bold');
    doc.setFont('NotoSans', 'normal');
    const pageWidth = doc.internal.pageSize.getWidth();
    const pageHeight = doc.internal.pageSize.getHeight();
    const r = data.report;
    const now = new Date().toLocaleString('ro-RO');

    const categoryLabel = data.categoryMeta[r.category]?.label ?? r.category ?? '-';
    const statusLabel   = data.statusMeta[r.status]?.label   ?? r.status   ?? '-';

    // --- Header banner ---
    doc.setFillColor(79, 70, 229);
    doc.rect(0, 0, pageWidth, 28, 'F');
    doc.setTextColor(255, 255, 255);
    doc.setFontSize(16);
    doc.setFont('NotoSans', 'bold');
    doc.text('CityFix - Report Summary', 14, 12);
    doc.setFontSize(9);
    doc.setFont('NotoSans', 'normal');
    doc.text(`Generated: ${now}`, 14, 21);

    // --- Report title ---
    doc.setTextColor(15, 23, 42);
    doc.setFontSize(15);
    doc.setFont('NotoSans', 'bold');
    doc.text(r.title ?? r.Title ?? 'Untitled Report', 14, 40);

    // --- Core details table ---
    autoTable(doc, {
      startY: 46,
      theme: 'plain',
      styles: {
        font: 'NotoSans',
        fontSize: 10,
        cellPadding: 3,
        overflow: 'linebreak',
        halign: 'left',
        lineColor: [226, 232, 240],
        lineWidth: 0.1,
      },
      columnStyles: {
        0: {
          fontStyle: 'bold',
          textColor: [100, 116, 139],
          cellWidth: 35,
          halign: 'left',
        },
        1: {
          textColor: [15, 23, 42],
          cellWidth: pageWidth - 35 - 28,
          halign: 'left',
        },
      },
      body: [
        ['Report ID',   r.id              ?? '-'],
        ['Category',    categoryLabel],
        ['Status',      statusLabel],
        ['Location',    r.location        ?? r.Location     ?? '-'],
        ['Reporter',    data.reporterName],
        ['Submitted',   this.formatDate(r.createdAt         ?? r.CreatedAt)],
        ['Description', r.description     ?? r.Description  ?? '-'],
        ['Photos',      data.images.length.toString()],
        ['Comments',    data.commentCount.toString()],
      ],
      margin: { left: 14, right: 14 },
    });

    let yPos = (doc as any).lastAutoTable.finalY + 10;

    // --- Status timeline ---
    if (data.history.length > 0) {
      doc.setFontSize(11);
      doc.setFont('NotoSans', 'bold');
      doc.setTextColor(79, 70, 229);
      doc.text('Status Timeline', 14, yPos);
      yPos += 4;

      autoTable(doc, {
        startY: yPos,
        head: [['Status', 'Date']],
        headStyles: { fillColor: [79, 70, 229], font: 'NotoSans', fontStyle: 'bold' },
        body: data.history.map((h: any) => [
          data.statusMeta[h.status]?.label ?? h.status ?? '-',
          this.formatDate(h.changedAt),
        ]),
        theme: 'striped',
        styles: { font: 'NotoSans', fontSize: 10, halign: 'left' },
        margin: { left: 14, right: 14 },
      });

      yPos = (doc as any).lastAutoTable.finalY + 10;
    }

    // --- Images section ---
    if (data.images.length > 0) {
      // fetch all images as base64 in parallel
      const base64Images: (string | null)[] = await Promise.all(
        data.images.map((img: any) => this.loadImageAsBase64(img.path))
      );


      // section heading
      const validImages = base64Images.filter(b => b !== null) as string[];

      if (validImages.length > 0) {
        // check if we need a new page for the heading + at least one image
        if (yPos > pageHeight - 80) {
          doc.addPage();
          yPos = 20;
        }

        doc.setFontSize(11);
        doc.setFont('NotoSans', 'bold');
        doc.setTextColor(79, 70, 229);
        doc.text('Photos', 14, yPos);
        yPos += 8;

        const imgWidth = (pageWidth - 14 - 14 - 6) / 2; // two columns, 6px gap
        const imgHeight = imgWidth * 0.65;               // ~3:2 aspect ratio

        for (let i = 0; i < validImages.length; i++) {
          const col = i % 2;                      // 0 = left, 1 = right
          const xPos = col === 0 ? 14 : 14 + imgWidth + 6;

          // start new row: check if it fits on current page
          if (col === 0 && yPos + imgHeight > pageHeight - 20) {
            doc.addPage();
            yPos = 20;
          }

          try {
            doc.addImage(validImages[i], 'JPEG', xPos, yPos, imgWidth, imgHeight);

            // subtle border around image
            doc.setDrawColor(226, 232, 240);
            doc.setLineWidth(0.3);
            doc.rect(xPos, yPos, imgWidth, imgHeight);

            // caption
            doc.setFontSize(8);
            doc.setFont('NotoSans', 'normal');
            doc.setTextColor(100, 116, 139);
            doc.text(`Photo ${i + 1}`, xPos, yPos + imgHeight + 4);
          } catch {
            // if a single image fails, skip it silently
          }

          // advance yPos after every second image (end of row)
          if (col === 1 || i === validImages.length - 1) {
            yPos += imgHeight + 10;
          }

          // Give the browser a chance to breathe every few images instead of
          // embedding all of them in one uninterrupted synchronous block.
          if (i % 4 === 3) {
            await new Promise(resolve => setTimeout(resolve, 0));
          }
        }
      }
    }

    // --- Page number footer ---
    const totalPages = doc.getNumberOfPages();
    for (let i = 1; i <= totalPages; i++) {
      doc.setPage(i);
      doc.setFontSize(8);
      doc.setTextColor(150);
      doc.text(
        `Page ${i} of ${totalPages}  •  CityFix`,
        pageWidth / 2,
        pageHeight - 8,
        { align: 'center' }
      );
    }

    const safeTitle = (r.title ?? r.Title ?? 'report')
      .replace(/[^a-z0-9]/gi, '-')
      .toLowerCase();

    if (fileHandle) {
      // We already have a writable location secured (grabbed at click-time,
      // while user activation was still fresh). Write directly to it instead
      // of letting doc.save() trigger its own browser download flow, which
      // is unreliable once the original click's activation has expired.
      const blob = doc.output('blob');
      const writable = await fileHandle.createWritable();
      await writable.write(blob);
      await writable.close();
      return;
    }

    // Fallback for browsers without the File System Access API
    // (Firefox, Safari) - normal download flow.
    doc.save(`cityfix-${safeTitle}-${r.id}.pdf`);
  }

  // Fetches an image URL and returns it as a base64 data URL
private loadImageAsBase64(url: string): Promise<string | null> {
  const blobName = url.split('/').pop() ?? '';
  const proxied = `https://localhost:7294/api/Images/${encodeURIComponent(blobName)}`;

  const controller = new AbortController();
  const timeout = setTimeout(() => controller.abort(), 10000);

  return fetch(proxied, { credentials: 'include', signal: controller.signal })
    .then(res => {
      clearTimeout(timeout);
      if (!res.ok) return null;
      return res.blob();
    })
    .then(blob => {
      if (!blob) return null;
      return new Promise<string | null>((resolve) => {
        const img = new Image();
        const objectUrl = URL.createObjectURL(blob);

        img.onload = () => {
          // resize to max 800px wide before embedding - keeps file size small
          const maxWidth = 800;
          const scale = Math.min(1, maxWidth / img.naturalWidth);
          const canvas = document.createElement('canvas');
          canvas.width = img.naturalWidth * scale;
          canvas.height = img.naturalHeight * scale;

          const ctx = canvas.getContext('2d')!;
          ctx.drawImage(img, 0, 0, canvas.width, canvas.height);

          URL.revokeObjectURL(objectUrl);
          resolve(canvas.toDataURL('image/jpeg', 0.6)); // 0.6 quality keeps it light
        };

        img.onerror = () => {
          URL.revokeObjectURL(objectUrl);
          resolve(null);
        };

        img.src = objectUrl;
      });
    })
    .catch(() => {
      clearTimeout(timeout);
      return null;
    });
}



  private formatDate(value: string | null | undefined): string {
    if (!value) return '-';
    return new Date(value).toLocaleString('ro-RO');
  }
}
