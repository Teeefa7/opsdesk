import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';

interface Row { category: string; orders: number; units: number; revenue: number; }

@Component({
  selector: 'app-reports',
  imports: [FormsModule, CurrencyPipe, DecimalPipe],
  template: `
  <header class="mb-6"><h1 class="text-2xl font-semibold">Reports</h1>
    <p class="text-sm text-slate-500">Sales by category. Download as Excel, PDF, or both in one ZIP.</p></header>
  <div class="card p-5">
    <div class="flex flex-wrap items-end gap-3">
      <label class="text-sm">From<input class="input ml-2" type="date" [(ngModel)]="from" /></label>
      <label class="text-sm">To<input class="input ml-2" type="date" [(ngModel)]="to" /></label>
      <button class="btn-primary" (click)="preview()">Preview</button>
      <span class="flex-1"></span>
      <button class="btn-ghost" (click)="download('xlsx')">Excel</button>
      <button class="btn-ghost" (click)="download('pdf')">PDF</button>
      <button class="btn-ghost" (click)="download('zip')">ZIP (both)</button>
    </div>
    @if (message()) { <p class="mt-3 text-sm text-emerald-700">{{ message() }}</p> }
  </div>
  <div class="card mt-4">
    <table class="w-full">
      <thead class="border-b border-slate-200 bg-slate-50"><tr><th class="th">Category</th><th class="th text-right">Orders</th><th class="th text-right">Units</th><th class="th text-right">Revenue</th><th class="th w-1/3">Share</th></tr></thead>
      <tbody>
        @for (r of rows(); track r.category) {
          <tr class="border-b border-slate-100"><td class="td font-medium">{{ r.category }}</td><td class="td text-right">{{ r.orders | number }}</td><td class="td text-right">{{ r.units | number }}</td><td class="td text-right">{{ r.revenue | currency:'USD' }}</td>
            <td class="td"><div class="h-2 rounded bg-slate-100"><div class="h-2 rounded bg-indigo-500" [style.width.%]="r.revenue / max() * 100"></div></div></td></tr>
        }
      </tbody>
    </table>
  </div>`,
})
export class ReportsPage implements OnInit {
  private http = inject(HttpClient);
  rows = signal<Row[]>([]);
  message = signal('');
  to = new Date().toISOString().slice(0, 10);
  from = new Date(Date.now() - 90 * 864e5).toISOString().slice(0, 10);
  max = () => Math.max(1, ...this.rows().map(r => r.revenue));

  ngOnInit() { this.preview(); }
  private params() { return new HttpParams().set('from', this.from).set('to', this.to); }
  preview() { this.http.get<Row[]>('/api/reports/sales-by-category', { params: this.params() }).subscribe(r => this.rows.set(r)); }
  download(fmt: string) {
    this.http.get(`/api/reports/sales-by-category/${fmt}`, { params: this.params(), responseType: 'blob', observe: 'response' }).subscribe(res => {
      const name = /filename="?([^";]+)/.exec(res.headers.get('Content-Disposition') ?? '')?.[1] ?? `report.${fmt}`;
      const a = document.createElement('a');
      a.href = URL.createObjectURL(res.body!); a.download = name; a.click();
      URL.revokeObjectURL(a.href);
      this.message.set(`Downloaded ${name}`);
    });
  }
}
