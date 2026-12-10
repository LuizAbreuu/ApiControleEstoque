import { api } from '@/lib/axios';
import { StockEntryDto, StockOutputDto, StockMovement, StockMovementListResponse } from '../types/stock';

export const stockService = {
  registerEntry: async (data: StockEntryDto) => {
    const response = await api.post('/stock/entry', data);
    return response.data;
  },

  registerOutput: async (data: StockOutputDto) => {
    const response = await api.post('/stock/output', data);
    return response.data;
  },

  /** Movimentações mais recentes primeiro. */
  getHistory: async (pageNumber: number = 1, pageSize: number = 50): Promise<StockMovement[]> => {
    const response = await api.get<StockMovementListResponse>('/stock/movements', {
      params: { pageNumber, pageSize },
    });
    return response.data.data;
  },
};
