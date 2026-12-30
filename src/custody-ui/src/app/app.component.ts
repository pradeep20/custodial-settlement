import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import {
  CustodialAccount,
  CustodySignalRService,
  CustodyStateChangedNotification,
  SettlementInstruction
} from './services/custody-signalr.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div style="max-width: 1200px; margin: 0 auto;">
      <header style="display:flex; justify-content:space-between; align-items:center; margin-bottom:24px;">
        <div>
          <div style="display:flex; align-items:center; gap:12px;">
            <h1 style="margin:0; font-size:22px; color:#34d399;">Institutional Custody & Settlement Workbench</h1>
            <span class="live-pill" [class.disconnected]="signalR.connectionState() !== 'Connected'">
              <span class="dot"></span>
              SignalR: {{ signalR.connectionState() }}
            </span>
          </div>
          <p style="margin:4px 0 0; color:#94a3b8; font-size:13px;">
            ISO 20022 (sese.023 / camt.053) Real-Time Push Reconciliation & Double-Entry Ledger
          </p>
        </div>
        <div>
          <button (click)="triggerSim('clean-match')">Simulate Clean Match</button>
          <button class="warn" (click)="triggerSim('penny-break')">Inject Penny Break</button>
          <button class="danger" (click)="triggerSim('duplicate-storm')">Inject Duplicate Storm</button>
        </div>
      </header>

      @if (signalR.lastEvent(); as evt) {
        <div style="background:#0f172a; border:1px solid #1e293b; border-left:4px solid #34d399; padding:10px 14px; border-radius:6px; margin-bottom:18px; font-size:13px; color:#cbd5e1;">
          <strong>Live Stream Event:</strong> {{ evt.eventType }}
          @if (evt.settlement) { — <span>{{ evt.settlement.messageId }}</span> }
          <span style="float:right; color:#64748b;">{{ evt.occurredAt | date:'HH:mm:ss.SSS' }}</span>
        </div>
      }

      <div class="card">
        <h2 style="margin:0; font-size:16px;">Multi-Currency Custodial Balances</h2>
        <table>
          <thead>
            <tr><th>Account</th><th>Client</th><th>CCY</th><th>Balance</th></tr>
          </thead>
          <tbody>
            @for (acc of accounts(); track acc.id) {
              <tr>
                <td><strong>{{ acc.accountNumber }}</strong></td>
                <td>{{ acc.clientCode }}</td>
                <td>{{ acc.currency }}</td>
                <td>{{ acc.balance | number:'1.4-4' }}</td>
              </tr>
            }
          </tbody>
        </table>
      </div>

      <div class="card">
        <h2 style="margin:0; font-size:16px;">Settlement & Reconciliation Queue</h2>
        <table>
          <thead>
            <tr><th>ISO Msg ID</th><th>ISIN</th><th>Expected</th><th>Custodian</th><th>Status</th><th>Break Detail</th><th>Action</th></tr>
          </thead>
          <tbody>
            @for (s of settlements(); track s.id) {
              <tr>
                <td>{{ s.messageId }}</td>
                <td>{{ s.isin }}</td>
                <td>{{ s.expectedAmount | number:'1.4-4' }} {{ s.currency }}</td>
                <td>{{ s.custodianConfirmedAmount ? (s.custodianConfirmedAmount | number:'1.4-4') : '—' }}</td>
                <td>
                  @if (s.status === 3) { <span class="badge settled">Settled</span> }
                  @else if (s.status === 4) { <span class="badge break">Break: Mismatch</span> }
                  @else { <span class="badge pending">Pending</span> }
                </td>
                <td style="color:#fca5a5;">{{ s.breakReason || '—' }}</td>
                <td>
                  @if (s.status === 4) {
                    <button class="warn" (click)="resolveBreak(s.id)">Force Match & Settle</button>
                  }
                </td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    </div>
  `
})
export class AppComponent implements OnInit, OnDestroy {
  private http = inject(HttpClient);
  protected signalR = inject(CustodySignalRService);

  private api = 'http://localhost:5000/api';
  private hubUrl = 'http://localhost:5000/hubs/custody';

  accounts = signal<CustodialAccount[]>([]);
  settlements = signal<SettlementInstruction[]>([]);

  async ngOnInit() {
    this.loadInitialSnapshot();
    await this.signalR.start(this.hubUrl, (evt) => this.applyRealtimePatch(evt));
  }

  async ngOnDestroy() {
    await this.signalR.stop();
  }

  private loadInitialSnapshot() {
    this.http.get<CustodialAccount[]>(`${this.api}/accounts`).subscribe(data => this.accounts.set(data));
    this.http.get<SettlementInstruction[]>(`${this.api}/settlements`).subscribe(data => this.settlements.set(data));
  }

  private applyRealtimePatch(evt: CustodyStateChangedNotification) {
    if (evt.settlement) {
      const incoming = evt.settlement;
      this.settlements.update(list => {
        const exists = list.some(s => s.id === incoming.id);
        return exists
          ? list.map(s => (s.id === incoming.id ? incoming : s))
          : [incoming, ...list];
      });
    }

    if (evt.updatedAccounts && evt.updatedAccounts.length > 0) {
      const patchMap = new Map(evt.updatedAccounts.map(a => [a.id, a]));
      this.accounts.update(list => list.map(acc => patchMap.get(acc.id) ?? acc));
    }
  }

  triggerSim(scenario: string) {
    this.http.post(`${this.api}/simulator/run?scenario=${scenario}`, {}).subscribe();
  }

  resolveBreak(settlementId: string) {
    this.http.post(`${this.api}/settlements/resolve-break`, {
      settlementId,
      operatorId: 'OPS-LEAD-01',
      resolutionNote: 'Approved custodian FX/fee tolerance variance',
      forceApproveCustodianAmount: true
    }).subscribe();
  }
}
