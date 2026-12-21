import { DatePipe } from '@angular/common';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { Paged } from '../core/models';
import { Pager } from './pager';

interface Entry { id: number; timestamp: string; userName: string; action: string; entityType: string; entityId: string; details?: string; }

@Component({
  selector: 'app-audit',
  imports: [DatePipe, Pager],
  template: `
  <header class="mb-6"><h1 class="text-2xl font-semibold">Audit log</h1>
    <p class="text-sm text-slate-500">Who changed what, and when</p></header>
  <div class="card">
    <table class="w-full">
      <thead class="border-b border-slate-200 bg-slate-50"><tr><th class="th">When (UTC)</th><th class="th">User</th><th class="th">Action</th><th class="th">Record</th><th class="th">Details</th></tr></thead>
      <tbody>
        @for (e of data()?.items; track e.id) {
          <tr class="border-b border-slate-100"><td class="td whitespace-nowrap">{{ e.timestamp | date:'dd MMM yyyy, HH:mm':'UTC' }}</td><td class="td">{{ e.userName }}</td>
            <td class="td"><span class="badge bg-slate-100 text-slate-700">{{ e.action }}</span></td><td class="td">{{ e.entityType }} {{ e.entityId }}</td><td class="td text-slate-500">{{ e.details }}</td></tr>
        }
      </tbody>
    </table>
    @if (data(); as d) { <app-pager [page]="d.page" [size]="d.pageSize" [total]="d.totalCount" [pages]="d.totalPages" (go)="load($event)" /> }
  </div>`,
})
export class AuditPage implements OnInit {
  private http = inject(HttpClient);
  data = signal<Paged<Entry> | null>(null);
  ngOnInit() { this.load(1); }
  load(page: number) { this.http.get<Paged<Entry>>('/api/admin/audit', { params: new HttpParams().set('page', page).set('pageSize', 15) }).subscribe(d => this.data.set(d)); }
}
