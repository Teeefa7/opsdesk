export interface Paged<T> { items: T[]; page: number; pageSize: number; totalCount: number; totalPages: number; }
export interface Session { token: string; email: string; fullName: string; roles: string[]; }
export interface OrderRow { id: number; orderNumber: string; orderDate: string; status: string; total: number; customer: string; country: string; lines: number; }
export interface ProductRow { id: number; sku: string; name: string; category: string; unitPrice: number; stockQuantity: number; reorderLevel: number; isActive: boolean; lowStock: boolean; }
export interface Summary {
  revenue30: number; revenueChangePct: number; orders30: number; avgOrderValue: number; openOrders: number; lowStock: number;
  months: { label: string; revenue: number; orders: number }[];
  byStatus: { status: string; count: number }[];
  topProducts: { name: string; units: number; revenue: number }[];
}
export const STATUSES = ['Pending', 'Processing', 'Shipped', 'Delivered', 'Cancelled'];
export const statusClass: Record<string, string> = {
  Pending: 'bg-amber-100 text-amber-800', Processing: 'bg-sky-100 text-sky-800', Shipped: 'bg-indigo-100 text-indigo-800',
  Delivered: 'bg-emerald-100 text-emerald-800', Cancelled: 'bg-rose-100 text-rose-800',
};
