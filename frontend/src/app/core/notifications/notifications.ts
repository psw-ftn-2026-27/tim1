import { HttpClient } from '@angular/common/http';
import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { firstValueFrom } from 'rxjs';
import { Auth } from '../auth/auth';
import { NotificationDto, UnreadSummaryDto } from './hub-messages';

const HUB_URL = '/hubs/notifications';
const NORMAL_TOAST_MS = 5000;
const NO_UNREAD: UnreadSummaryDto = { count: 0, hasHigh: false };

// Okvir aplikacije za notifikacije: drži vezu sa hubom i stanje koje vide zvono i toastovi.
// Hub samo šalje; jedina radnja ovde je označavanje kao pročitano klikom na toast, preko REST-a.
@Injectable({ providedIn: 'root' })
export class Notifications {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(Auth);
  private readonly summary = signal<UnreadSummaryDto>(NO_UNREAD);
  private readonly shownToasts = signal<NotificationDto[]>([]);
  private readonly receivedCount = signal(0);
  private connection: HubConnection | null = null;

  readonly unreadCount = computed(() => this.summary().count);
  readonly hasUnreadHigh = computed(() => this.summary().hasHigh);
  // Notifikacije stigle uživo koje se trenutno prikazuju kao toast, najstarija prva
  readonly toasts = computed(() => this.shownToasts());
  // Koliko je notifikacija stiglo uživo od prijave; stranica liste se po njemu osvežava
  readonly received = computed(() => this.receivedCount());

  constructor() {
    // effect: prijava i odjava otvaraju i zatvaraju vezu sa hubom, a veza živi van stabla
    // komponenti. Nova prijava (drugi korisnik) zatvara staru vezu i otvara novu.
    effect(() => {
      const user = this.auth.user();
      if (user === null) {
        void this.disconnect();
      } else {
        void this.connect();
      }
    });
  }

  // Klik na toast: toast nestaje, a notifikacija postaje pročitana. Link otvara routerLink.
  async openToast(toast: NotificationDto): Promise<void> {
    this.closeToast(toast);
    try {
      await firstValueFrom(this.http.post<void>(`/api/notifications/${toast.id}/read`, {}));
    } catch {
      // Broj na zvonu ostaje onakav kakav server javi; korisnik ne vidi poruku
    }
  }

  closeToast(toast: NotificationDto): void {
    this.shownToasts.set(this.shownToasts().filter((shown) => shown !== toast));
  }

  private async connect(): Promise<void> {
    await this.disconnect();
    const connection = new HubConnectionBuilder()
      .withUrl(HUB_URL, { accessTokenFactory: () => this.auth.accessToken() ?? '' })
      .withAutomaticReconnect()
      .build();
    connection.on('unreadCountChanged', (summary: UnreadSummaryDto) => this.summary.set(summary));
    connection.on('notificationReceived', (notification: NotificationDto) => {
      this.receivedCount.set(this.receivedCount() + 1);
      this.showToast(notification);
    });
    // Dok veze nije bilo, događaji su propušteni, pa se broj uzima ponovo preko REST-a
    connection.onreconnected(() => void this.loadSummary(connection));
    this.connection = connection;

    try {
      await connection.start();
    } catch {
      // Bez veze nema isporuke uživo; broj na zvonu ipak stiže preko REST-a
    }
    await this.loadSummary(connection);
  }

  private async disconnect(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    this.summary.set(NO_UNREAD);
    this.shownToasts.set([]);
    this.receivedCount.set(0);
    if (connection !== null) {
      await connection.stop();
    }
  }

  private async loadSummary(connection: HubConnection): Promise<void> {
    try {
      const summary = await firstValueFrom(
        this.http.get<UnreadSummaryDto>('/api/notifications/unread-summary'),
      );
      // Odgovor za vezu koja je u međuvremenu zatvorena (odjava) se odbacuje
      if (this.connection === connection) {
        this.summary.set(summary);
      }
    } catch {
      // Korisnik ne vidi poruku; broj se osvežava pri sledećem događaju ili ponovnom povezivanju
    }
  }

  // Spojena notifikacija ima isti id kao ranije stigla, pa zamenjuje njen toast.
  // Normal nestaje posle 5 sekundi, High ostaje dok ga korisnik ne zatvori.
  private showToast(notification: NotificationDto): void {
    this.shownToasts.set([
      ...this.shownToasts().filter((shown) => shown.id !== notification.id),
      notification,
    ]);
    if (notification.priority === 'Normal') {
      setTimeout(() => this.closeToast(notification), NORMAL_TOAST_MS);
    }
  }
}
