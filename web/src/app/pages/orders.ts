import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../core/auth';
import { OrderRow, Paged, STATUSES, statusClass } from '../core/models';
import { Pager } from './pager';

@Component({
  selector: 'app-orders',
  imports: [FormsModule, CurrencyPipe, DatePipe, Pager],
  template: `
  <header class="mb-6"><h1 class="text-2xl font-semibold">Orders</h1>
    <p class="text-sm text-slate-500">Server-side paging, filtering and sorting</p></header>
  <div class="card">
    <div class="flex flex-wrap items-end gap-3 border-b border-slate-200 p-4">
      <input class="input w-64" placeholder="Search order # or customer" [(ngModel)]="search" (keyup.enter)="load(1)" />
      <select class="input" [(ngModel)]="status" (change)="load(1)">
        <option value="">All statuses</option>
        @for (s of statuses; track s) { <option [value]="s">{{ s }}</option> }
      </select>
      <label class="text-xs text-slate-500">From<input class="input ml-1" type="date" [(ngModel)]="from" (change)="load(1)" /></label>
      <label class="text-xs text-slate-500">To<input class="input ml-1" type="date" [(ngModel)]="to" (change)="load(1)" /></label>
      <button class="btn-primary" (click)="load(1)">Apply</button>
    </div>
    <table class="w-full">
      <thead class="border-b border-slate-200 bg-slate-50"><tr>
        <th class="th">Order</th>
        <th class="th cursor-pointer" (click)="sortBy('date')">Date {{ arrow('date') }}</th>
        <th class="th cursor-pointer" (click)="sortBy('customer')">Customer {{ arrow('customer') }}</th>
        <th class="th">Country</th>
        <th class="th cursor-pointer" (click)="sortBy('status')">Status {{ arrow('status') }}</th>
        <th class="th cursor-pointer text-right" (click)="sortBy('total')">Total {{ arrow('total') }}</th>
      </tr></thead>
      <tbody>
        @for (o of data()?.items; track o.id) {
          <tr class="cursor-pointer border-b border-slate-100 hover:bg-indigo-50/40" (click)="open(o.id)">
            <td class="td font-medium text-indigo-700">{{ o.orderNumber }}</td>
            <td class="td">{{ o.orderDate | date:'dd MMM yyyy, HH:mm' }}</td>
            <td class="td">{{ o.customer }}</td>
            <td class="td">{{ o.country }}</td>
            <td class="td"><span class="badge" [class]="cls[o.status]">{{ o.status }}</span></td>
            <td class="td text-right">{{ o.total | currency:'USD' }}</td>
          </tr>
        }
      </tbody>
    </table>
    @if (data(); as d) { <app-pager [page]="d.page" [size]="d.pageSize" [total]="d.totalCount" [pages]="d.totalPages" (go)="load($event)" /> }
  </div>

  @if (detail(); as d) {
    <div class="fixed inset-0 z-10 flex justify-end bg-slate-900/30" (click)="detail.set(null)">
      <div class="h-full w-[28rem] overflow-y-auto bg-white p-6 shadow-xl" (click)="$event.stopPropagation()">
        <div class="flex items-start justify-between">
          <div><div class="text-xs text-slate-500">Order</div><h2 class="text-xl font-semibold">{{ d.orderNumber }}</h2></div>
          <button class="text-slate-400 hover:text-slate-700" (click)="detail.set(null)">✕</button>
        </div>
        <div class="mt-4 text-sm">
          <div class="font-medium">{{ d.customer.name }}</div>
          <div class="text-slate-500">{{ d.customer.email }} · {{ d.customer.city }}, {{ d.customer.country }}</div>
          <div class="mt-1 text-slate-500">{{ d.orderDate | date:'medium' }}</div>
        </div>
        <table class="mt-4 w-full text-sm">
          <thead><tr class="border-b"><th class="py-2 text-left">Item</th><th class="text-right">Qty</th><th class="text-right">Price</th></tr></thead>
          <tbody>
            @for (l of d.lines; track l.sku) { <tr class="border-b border-slate-100"><td class="py-2">{{ l.name }}<div class="text-xs text-slate-400">{{ l.sku }}</div></td><td class="text-right">{{ l.quantity }}</td><td class="text-right">{{ l.unitPrice | currency:'USD' }}</td></tr> }
          </tbody>
        </table>
        <div class="mt-3 text-right font-semibold">Total {{ d.total | currency:'USD' }}</div>
        <div class="mt-6">
          <label class="mb-1 block text-sm font-medium">Status</label>
          <div class="flex gap-2">
            <select class="input flex-1" [(ngModel)]="newStatus" [disabled]="!auth.canEdit()">
              @for (s of statuses; track s) { <option [value]="s">{{ s }}</option> }
            </select>
            <button class="btn-primary" [disabled]="!auth.canEdit() || newStatus === d.status" (click)="saveStatus(d.id)">Save</button>
          </div>
          @if (!auth.canEdit()) { <p class="mt-2 text-xs text-slate-500">Your role is read-only.</p> }
        </div>
      </div>
    </div>
  }`,
})
export class OrdersPage implements OnInit {
  private http = inject(HttpClient);
  auth = inject(AuthService);
  statuses = STATUSES; cls = statusClass;
  data = signal<Paged<OrderRow> | null>(null);
  detail = signal<any>(null);
  search = ''; status = ''; from = ''; to = ''; sort = 'date'; dir = 'desc'; newStatus = '';

  ngOnInit() { this.load(1); }
  load(page: number) {
    let p = new HttpParams().set('page', page).set('pageSize', 12).set('sort', this.sort).set('dir', this.dir);
    if (this.search) p = p.set('search', this.search);
    if (this.status) p = p.set('status', this.status);
    if (this.from) p = p.set('from', this.from);
    if (this.to) p = p.set('to', this.to);
    this.http.get<Paged<OrderRow>>('/api/orders', { params: p }).subscribe(d => this.data.set(d));
  }
  sortBy(col: string) { this.dir = this.sort === col && this.dir === 'desc' ? 'asc' : 'desc'; this.sort = col; this.load(1); }
  arrow(col: string) { return this.sort === col ? (this.dir === 'desc' ? '↓' : '↑') : ''; }
  open(id: number) { this.http.get<any>(`/api/orders/${id}`).subscribe(d => { this.detail.set(d); this.newStatus = d.status; }); }
  saveStatus(id: number) {
    this.http.put(`/api/orders/${id}/status`, { status: this.newStatus }).subscribe(() => {
      this.detail.update(d => ({ ...d, status: this.newStatus }));
      this.load(this.data()?.page ?? 1);
    });
  }
}
