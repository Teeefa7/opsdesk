import { Component, input, output } from '@angular/core';

@Component({
  selector: 'app-pager',
  template: `
  <div class="flex items-center justify-between border-t border-slate-200 px-4 py-3 text-sm text-slate-600">
    <span>{{ total() === 0 ? 0 : (page() - 1) * size() + 1 }}–{{ min(page() * size(), total()) }} of {{ total() }}</span>
    <div class="flex gap-2">
      <button class="btn-ghost" [disabled]="page() <= 1" (click)="go.emit(page() - 1)">Previous</button>
      <span class="px-2 py-2">Page {{ page() }} of {{ pages() || 1 }}</span>
      <button class="btn-ghost" [disabled]="page() >= pages()" (click)="go.emit(page() + 1)">Next</button>
    </div>
  </div>`,
})
export class Pager {
  page = input.required<number>(); size = input.required<number>(); total = input.required<number>(); pages = input.required<number>();
  go = output<number>();
  min = Math.min;
}
