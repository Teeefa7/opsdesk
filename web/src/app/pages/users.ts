import { HttpClient } from '@angular/common/http';
import { Component, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';

interface User { id: string; email: string; fullName: string; roles: string[]; }

@Component({
  selector: 'app-users',
  imports: [FormsModule],
  template: `
  <header class="mb-6"><h1 class="text-2xl font-semibold">Users & roles</h1>
    <p class="text-sm text-slate-500">Role-based access: Admin manages users, Manager edits data, Viewer reads only.</p></header>
  <div class="grid grid-cols-3 gap-4">
    <div class="card col-span-2">
      <table class="w-full">
        <thead class="border-b border-slate-200 bg-slate-50"><tr><th class="th">Name</th><th class="th">Email</th><th class="th">Role</th></tr></thead>
        <tbody>
          @for (u of users(); track u.id) {
            <tr class="border-b border-slate-100"><td class="td font-medium">{{ u.fullName }}</td><td class="td">{{ u.email }}</td>
              <td class="td"><select class="input" [ngModel]="u.roles[0]" (ngModelChange)="setRole(u, $event)">
                @for (r of roles; track r) { <option [value]="r">{{ r }}</option> }
              </select></td></tr>
          }
        </tbody>
      </table>
    </div>
    <div class="card p-5 text-sm">
      <div class="mb-3 font-medium">What each role can do</div>
      <table class="w-full text-left">
        <thead><tr class="text-xs text-slate-500"><th class="py-1">Permission</th><th>Admin</th><th>Manager</th><th>Viewer</th></tr></thead>
        <tbody>
          @for (p of matrix; track p[0]) { <tr class="border-t border-slate-100"><td class="py-2">{{ p[0] }}</td><td>{{ p[1] }}</td><td>{{ p[2] }}</td><td>{{ p[3] }}</td></tr> }
        </tbody>
      </table>
    </div>
  </div>`,
})
export class UsersPage implements OnInit {
  private http = inject(HttpClient);
  users = signal<User[]>([]);
  roles = ['Admin', 'Manager', 'Viewer'];
  matrix = [['View dashboard & data', '✓', '✓', '✓'], ['Edit orders & stock', '✓', '✓', '–'], ['Export reports', '✓', '✓', '–'], ['Manage users', '✓', '–', '–'], ['View audit log', '✓', '–', '–']];
  ngOnInit() { this.load(); }
  load() { this.http.get<User[]>('/api/admin/users').subscribe(u => this.users.set(u)); }
  setRole(u: User, role: string) { this.http.put(`/api/admin/users/${u.id}/role`, { role }).subscribe(() => this.load()); }
}
