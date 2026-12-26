import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { RealtimeService } from '../core/realtime.service';

@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './shell.component.html',
  styleUrl: './shell.component.scss'
})
export class ShellComponent implements OnInit, OnDestroy {
  readonly auth = inject(AuthService);
  readonly realtime = inject(RealtimeService);

  async ngOnInit(): Promise<void> {
    await this.realtime.connect();
  }

  async ngOnDestroy(): Promise<void> {
    await this.realtime.disconnect();
  }

  logout(): void {
    void this.auth.logout();
  }
}
