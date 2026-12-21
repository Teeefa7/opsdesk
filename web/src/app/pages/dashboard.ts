import { CurrencyPipe, DecimalPipe } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { AfterViewInit, Component, ElementRef, inject, OnDestroy, signal, viewChild } from '@angular/core';
import { Chart, registerables } from 'chart.js';
import { Summary } from '../core/models';

Chart.register(...registerables);

@Component({
  selector: 'app-dashboard',
  imports: [CurrencyPipe, DecimalPipe],
  template: `
  <header class="mb-6">
    <h1 class="text-2xl font-semibold">Dashboard</h1>
    <p class="text-sm text-slate-500">Last 30 days compared with the 30 days before</p>
  </header>
  @if (s(); as s) {
    <div class="grid grid-cols-4 gap-4">
      <div class="card p-5"><div class="text-sm text-slate-500">Revenue</div>
        <div class="mt-1 text-2xl font-semibold">{{ s.revenue30 | currency:'USD':'symbol':'1.0-0' }}</div>
        <div class="mt-1 text-xs" [class]="s.revenueChangePct >= 0 ? 'text-emerald-600' : 'text-rose-600'">{{ s.revenueChangePct >= 0 ? '▲' : '▼' }} {{ s.revenueChangePct }}%</div></div>
      <div class="card p-5"><div class="text-sm text-slate-500">Orders</div>
        <div class="mt-1 text-2xl font-semibold">{{ s.orders30 | number }}</div>
        <div class="mt-1 text-xs text-slate-500">Avg {{ s.avgOrderValue | currency:'USD':'symbol':'1.0-0' }}</div></div>
      <div class="card p-5"><div class="text-sm text-slate-500">Open orders</div>
        <div class="mt-1 text-2xl font-semibold">{{ s.openOrders }}</div>
        <div class="mt-1 text-xs text-slate-500">Pending or processing</div></div>
      <div class="card p-5"><div class="text-sm text-slate-500">Low stock items</div>
        <div class="mt-1 text-2xl font-semibold text-amber-600">{{ s.lowStock }}</div>
        <div class="mt-1 text-xs text-slate-500">At or below reorder level</div></div>
    </div>
  }
  <div class="mt-4 grid grid-cols-3 gap-4">
    <div class="card col-span-2 p-5"><div class="mb-3 font-medium">Revenue, last 12 months</div><div class="h-72"><canvas #revenue></canvas></div></div>
    <div class="card p-5"><div class="mb-3 font-medium">Orders by status (30 days)</div><div class="h-72"><canvas #status></canvas></div></div>
  </div>
  @if (s(); as s) {
    <div class="card mt-4">
      <div class="px-5 pt-5 font-medium">Top products (30 days)</div>
      <table class="mt-2 w-full">
        <thead class="border-b border-slate-200"><tr><th class="th">Product</th><th class="th text-right">Units</th><th class="th text-right">Revenue</th></tr></thead>
        <tbody>
          @for (p of s.topProducts; track p.name) {
            <tr class="border-b border-slate-100 last:border-0"><td class="td">{{ p.name }}</td><td class="td text-right">{{ p.units }}</td><td class="td text-right">{{ p.revenue | currency:'USD' }}</td></tr>
          }
        </tbody>
      </table>
    </div>
  }`,
})
export class DashboardPage implements AfterViewInit, OnDestroy {
  private http = inject(HttpClient);
  s = signal<Summary | null>(null);
  revenue = viewChild.required<ElementRef<HTMLCanvasElement>>('revenue');
  status = viewChild.required<ElementRef<HTMLCanvasElement>>('status');
  private charts: Chart[] = [];

  ngAfterViewInit() {
    this.http.get<Summary>('/api/dashboard/summary').subscribe(s => {
      this.s.set(s);
      this.charts.push(new Chart(this.revenue().nativeElement, {
        type: 'bar',
        data: { labels: s.months.map(m => m.label), datasets: [{ label: 'Revenue (USD)', data: s.months.map(m => m.revenue), backgroundColor: '#6366f1', borderRadius: 4 }] },
        options: { maintainAspectRatio: false, plugins: { legend: { display: false } }, scales: { y: { ticks: { callback: v => '$' + (+v / 1000) + 'k' } } } },
      }));
      const colors: Record<string, string> = { Pending: '#f59e0b', Processing: '#0ea5e9', Shipped: '#6366f1', Delivered: '#10b981', Cancelled: '#f43f5e' };
      this.charts.push(new Chart(this.status().nativeElement, {
        type: 'doughnut',
        data: { labels: s.byStatus.map(x => x.status), datasets: [{ data: s.byStatus.map(x => x.count), backgroundColor: s.byStatus.map(x => colors[x.status]) }] },
        options: { maintainAspectRatio: false, plugins: { legend: { position: 'bottom' } } },
      }));
    });
  }
  ngOnDestroy() { this.charts.forEach(c => c.destroy()); }
}
