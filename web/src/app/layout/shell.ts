import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth';

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  template: `
  <div class="flex h-screen">
    <aside class="flex w-60 flex-col bg-slate-900 text-slate-300">
      <div class="flex items-center gap-2 px-5 py-5 text-lg font-semibold text-white">
        <span class="grid h-8 w-8 place-items-center rounded-lg bg-indigo-500 text-sm">OD</span> OpsDesk
      </div>
      <nav class="flex flex-1 flex-col gap-1 px-3 text-sm">
        @for (l of links(); track l.path) {
          <a [routerLink]="l.path" routerLinkActive="bg-slate-800 text-white" [routerLinkActiveOptions]="{ exact: l.path === '/' }"
             class="rounded-lg px-3 py-2 hover:bg-slate-800 hover:text-white">{{ l.label }}</a>
        }
      </nav>
      <div class="border-t border-slate-800 px-5 py-4 text-xs">
        <div class="font-medium text-white">{{ auth.session()?.fullName }}</div>
        <div class="text-slate-400">{{ auth.session()?.email }}</div>
        <span class="mt-2 inline-block rounded bg-indigo-500/20 px-2 py-0.5 text-indigo-200">{{ auth.role() }}</span>
        <button class="mt-3 block text-slate-400 hover:text-white" (click)="logout()">Sign out</button>
      </div>
    </aside>
    <main class="flex-1 overflow-y-auto p-8"><router-outlet /></main>
  </div>`,
})
export class Shell {
  auth = inject(AuthService);
  private router = inject(Router);
  links = () => [
    { path: '/', label: 'Dashboard' },
    { path: '/orders', label: 'Orders' },
    { path: '/products', label: 'Products' },
    ...(this.auth.canEdit() ? [{ path: '/reports', label: 'Reports' }] : []),
    ...(this.auth.isAdmin() ? [{ path: '/users', label: 'Users & roles' }, { path: '/audit', label: 'Audit log' }] : []),
  ];
  logout() { this.auth.logout(); this.router.navigate(['/login']); }
}
