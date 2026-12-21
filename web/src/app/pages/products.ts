import { CurrencyPipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AuthService } from '../core/auth';
import { Paged, ProductRow } from '../core/models';
import { Pager } from './pager';

@Component({
  selector: 'app-products',
  imports: [FormsModule, CurrencyPipe, Pager],
  template: `
  <header class="mb-6"><h1 class="text-2xl font-semibold">Products & stock</h1>
    <p class="text-sm text-slate-500">Edit prices and stock levels. Every change is written to the audit log.</p></header>
  <div class="card">
    <div class="flex flex-wrap items-center gap-3 border-b border-slate-200 p-4">
      <input class="input w-64" placeholder="Search SKU or name" [(ngModel)]="search" (keyup.enter)="load(1)" />
      <select class="input" [(ngModel)]="categoryId" (change)="load(1)">
        <option [ngValue]="null">All categories</option>
        @for (c of categories(); track c.id) { <option [ngValue]="c.id">{{ c.name }}</option> }
      </select>
      <label class="flex items-center gap-2 text-sm"><input type="checkbox" [(ngModel)]="lowOnly" (change)="load(1)" /> Low stock only</label>
    </div>
    <table class="w-full">
      <thead class="border-b border-slate-200 bg-slate-50"><tr>
        <th class="th">SKU</th><th class="th">Name</th><th class="th">Category</th><th class="th text-right">Price</th>
        <th class="th text-right">Stock</th><th class="th text-right">Reorder at</th><th class="th"></th></tr></thead>
      <tbody>
        @for (p of data()?.items; track p.id) {
          <tr class="border-b border-slate-100">
            <td class="td font-mono text-xs">{{ p.sku }}</td><td class="td">{{ p.name }}</td><td class="td">{{ p.category }}</td>
            @if (editing()?.id === p.id) {
              <td class="td text-right"><input class="input w-24 text-right" type="number" [(ngModel)]="form.unitPrice" /></td>
              <td class="td text-right"><input class="input w-20 text-right" type="number" [(ngModel)]="form.stockQuantity" /></td>
              <td class="td text-right"><input class="input w-20 text-right" type="number" [(ngModel)]="form.reorderLevel" /></td>
              <td class="td text-right whitespace-nowrap"><button class="btn-primary" (click)="save(p)">Save</button> <button class="btn-ghost" (click)="editing.set(null)">Cancel</button></td>
            } @else {
              <td class="td text-right">{{ p.unitPrice | currency:'USD' }}</td>
              <td class="td text-right">
                @if (p.lowStock) { <span class="badge bg-amber-100 text-amber-800">{{ p.stockQuantity }} low</span> } @else { {{ p.stockQuantity }} }
              </td>
              <td class="td text-right">{{ p.reorderLevel }}</td>
              <td class="td text-right">@if (auth.canEdit()) { <button class="text-sm text-indigo-600 hover:underline" (click)="edit(p)">Edit</button> }</td>
            }
          </tr>
        }
      </tbody>
    </table>
    @if (error()) { <p class="px-4 py-2 text-sm text-rose-600">{{ error() }}</p> }
    @if (data(); as d) { <app-pager [page]="d.page" [size]="d.pageSize" [total]="d.totalCount" [pages]="d.totalPages" (go)="load($event)" /> }
  </div>`,
})
export class ProductsPage implements OnInit {
  private http = inject(HttpClient);
  auth = inject(AuthService);
  data = signal<Paged<ProductRow> | null>(null);
  categories = signal<{ id: number; name: string }[]>([]);
  editing = signal<ProductRow | null>(null);
  error = signal('');
  search = ''; categoryId: number | null = null; lowOnly = false;
  form = { unitPrice: 0, stockQuantity: 0, reorderLevel: 0, isActive: true };

  ngOnInit() {
    this.http.get<{ id: number; name: string }[]>('/api/products/categories').subscribe(c => this.categories.set(c));
    this.load(1);
  }
  load(page: number) {
    let p = new HttpParams().set('page', page).set('pageSize', 12);
    if (this.search) p = p.set('search', this.search);
    if (this.categoryId) p = p.set('categoryId', this.categoryId);
    if (this.lowOnly) p = p.set('lowStock', true);
    this.http.get<Paged<ProductRow>>('/api/products', { params: p }).subscribe(d => this.data.set(d));
  }
  edit(p: ProductRow) { this.form = { unitPrice: p.unitPrice, stockQuantity: p.stockQuantity, reorderLevel: p.reorderLevel, isActive: p.isActive }; this.editing.set(p); }
  save(p: ProductRow) {
    this.error.set('');
    this.http.put(`/api/products/${p.id}`, this.form).subscribe({
      next: () => { this.editing.set(null); this.load(this.data()?.page ?? 1); },
      error: () => this.error.set('Price must be positive and quantities cannot be negative.'),
    });
  }
}
