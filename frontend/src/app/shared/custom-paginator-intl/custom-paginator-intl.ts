import { Injectable } from '@angular/core';
import { MatPaginatorIntl } from '@angular/material/paginator';

@Injectable()
export class CustomPaginatorIntl extends MatPaginatorIntl {

  //override itemsPerPageLabel = 'Items per page:';
  override nextPageLabel = 'Next page';
  override previousPageLabel = 'Previous page';

  override getRangeLabel = (page: number, pageSize: number, length: number): string => {
    if (length === 0 || pageSize === 0) {
      return 'Page 1 of 1';
    }

    const totalPages = Math.max(Math.ceil(length / pageSize), 1);
    const currentPage = page + 1; 

    return `Page ${currentPage} of ${totalPages}`;
  };

}