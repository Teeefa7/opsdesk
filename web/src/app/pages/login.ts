import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth';

@Component({
  selector: 'app-login',
  imports: [FormsModule],
  template: `
  <div class="grid min-h-screen place-items-center bg-gradient-to-br from-slate-900 to-indigo-900 p-6">
    <form class="card w-full max-w-sm p-8" (ngSubmit)="submit()">
      <div class="mb-6 flex items-center gap-2 text-xl font-semibold">
        <span class="grid h-9 w-9 place-items-center rounded-lg bg-indigo-600 text-sm text-white">OD</span> OpsDesk
      </div>
      <h1 class="text-lg font-semibold">Sign in</h1>
      <p class="mb-6 text-sm text-slate-500">Back office for orders, stock and reports</p>
      <label class="mb-1 block text-sm font-medium">Email</label>
      <input class="input mb-4 w-full" name="email" [(ngModel)]="email" autocomplete="username" />
      <label class="mb-1 block text-sm font-medium">Password</label>
      <input class="input mb-2 w-full" type="password" name="password" [(ngModel)]="password" autocomplete="current-password" />
      @if (error()) { <p class="mb-2 text-sm text-rose-600">{{ error() }}</p> }
      <button class="btn-primary mt-4 w-full justify-center" [disabled]="busy()">Sign in</button>
      <div class="mt-6 rounded-lg bg-slate-50 p-3 text-xs text-slate-500">
        Demo accounts (password <code>Demo#2026</code>):
        @for (d of demos; track d) { <button type="button" class="mt-1 block text-indigo-600 hover:underline" (click)="email = d">{{ d }}</button> }
      </div>
    </form>
  </div>`,
})
export class LoginPage {
  private auth = inject(AuthService);
  private router = inject(Router);
  demos = ['admin@opsdesk.demo', 'manager@opsdesk.demo', 'viewer@opsdesk.demo'];
  email = 'admin@opsdesk.demo';
  password = '';
  busy = signal(false);
  error = signal('');
  submit() {
    this.busy.set(true); this.error.set('');
    this.auth.login(this.email, this.password).subscribe({
      next: () => this.router.navigate(['/']),
      error: () => { this.error.set('Email or password is incorrect.'); this.busy.set(false); },
    });
  }
}
