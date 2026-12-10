export interface StockEntryDto {
  productId: string;
  batchNumber: string;
  quantity: number;
  expirationDate: string; // ISO DateTime
  observation?: string;
}

export interface StockOutputDto {
  productId: string;
  quantity: number;
  observation?: string;
}

export type StockMovementType = 'ENTRY' | 'OUTPUT' | 'ADJUSTMENT' | 'DISPOSAL';

export interface StockMovement {
  id: string;
  type: StockMovementType;
  productId: string;
  productName: string;
  sku: string;
  quantity: number;
  date: string;
  batchNumber?: string;
  observation?: string;
  userName?: string;
}

export interface StockMovementListResponse {
  data: StockMovement[];
  totalCount: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
}
