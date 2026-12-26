import { Injectable, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr';
import { AuthService } from './auth.service';
import { RequestDetail, SlaAlert } from './models';

@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly auth = inject(AuthService);
  private connection: HubConnection | null = null;

  readonly connected = signal(false);
  readonly lastAlert = signal<SlaAlert | null>(null);
  readonly lastRequest = signal<RequestDetail | null>(null);
  readonly inboxTick = signal(0);

  async connect(): Promise<void> {
    if (!this.auth.token() || this.connection?.state === HubConnectionState.Connected) {
      return;
    }

    this.connection = new HubConnectionBuilder()
      .withUrl('/hubs/workflows', { accessTokenFactory: () => this.auth.token() ?? '' })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    this.connection.on('requestUpdated', (request: RequestDetail) => this.lastRequest.set(request));
    this.connection.on('slaAlert', (alert: SlaAlert) => this.lastAlert.set(alert));
    this.connection.on('inboxChanged', () => this.inboxTick.update((value) => value + 1));
    this.connection.onreconnected(() => this.connected.set(true));
    this.connection.onclose(() => this.connected.set(false));

    await this.connection.start();
    this.connected.set(true);
  }

  async joinRequest(requestId: string): Promise<void> {
    if (this.connection?.state === HubConnectionState.Connected) {
      await this.connection.invoke('JoinRequest', requestId);
    }
  }

  async leaveRequest(requestId: string): Promise<void> {
    if (this.connection?.state === HubConnectionState.Connected) {
      await this.connection.invoke('LeaveRequest', requestId);
    }
  }

  async disconnect(): Promise<void> {
    if (this.connection) {
      await this.connection.stop();
      this.connection = null;
      this.connected.set(false);
    }
  }
}
