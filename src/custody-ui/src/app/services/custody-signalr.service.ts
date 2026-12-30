import { Injectable, signal } from '@angular/core';
import * as signalR from '@microsoft/signalr';

export interface CustodialAccount {
  id: string;
  accountNumber: string;
  clientCode: string;
  currency: string;
  balance: number;
}

export interface SettlementInstruction {
  id: string;
  messageId: string;
  isin: string;
  currency: string;
  expectedAmount: number;
  custodianConfirmedAmount?: number;
  status: number;
  breakReason?: string;
}

export interface CustodyStateChangedNotification {
  eventType: string;
  settlement?: SettlementInstruction;
  updatedAccounts?: CustodialAccount[];
  occurredAt: string;
}

@Injectable({ providedIn: 'root' })
export class CustodySignalRService {
  private hubConnection?: signalR.HubConnection;

  connectionState = signal<'Connected' | 'Reconnecting' | 'Disconnected'>('Disconnected');
  lastEvent = signal<CustodyStateChangedNotification | null>(null);

  async start(hubUrl: string, onNotification: (msg: CustodyStateChangedNotification) => void): Promise<void> {
    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(hubUrl)
      .withAutomaticReconnect([0, 1000, 3000, 5000])
      .configureLogging(signalR.LogLevel.Warning)
      .build();

    this.hubConnection.on('OnCustodyStateChanged', (payload: CustodyStateChangedNotification) => {
      this.lastEvent.set(payload);
      onNotification(payload);
    });

    this.hubConnection.onreconnecting(() => this.connectionState.set('Reconnecting'));
    this.hubConnection.onreconnected(() => this.connectionState.set('Connected'));
    this.hubConnection.onclose(() => this.connectionState.set('Disconnected'));

    try {
      await this.hubConnection.start();
      this.connectionState.set('Connected');
    } catch (err) {
      this.connectionState.set('Disconnected');
      console.error('SignalR connection failed:', err);
    }
  }

  async stop(): Promise<void> {
    if (this.hubConnection) {
      await this.hubConnection.stop();
    }
  }
}
