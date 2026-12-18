import { Component, inject, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';

interface WeatherEntry {
  date: string;
  minTemperature: number | null;
  maxTemperature: number | null;
  precipitation: number | null;
  status: 'success' | 'error';
  error?: string;
}

@Component({
  selector: 'app-root',
  imports: [],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
  private readonly http = inject(HttpClient);
  protected readonly entries = signal<WeatherEntry[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal('');
  protected readonly ascending = signal(false);
  protected readonly selected = signal<WeatherEntry | null>(null);

  constructor() {
    this.loadWeather();
  }

  private loadWeather(): void {
    this.loading.set(true);
    this.error.set('');
    this.http.get<WeatherEntry[]>('http://localhost:5125/api/weather').subscribe({
      next: entries => {
        this.entries.set(entries);
        this.loading.set(false);
      },
      error: (error: HttpErrorResponse) => {
        console.error('Weather API request failed:', error);
        this.error.set(error.status === 0
          ? 'The browser could not complete the request. Check the browser Console for a CORS, network, or certificate error.'
          : `Weather API request failed with HTTP ${error.status}: ${error.message}`);
        this.loading.set(false);
      }
    });
  }

  protected toggleSort(): void {
    this.ascending.update(value => !value);
    const direction = this.ascending() ? 1 : -1;
    this.entries.update(items => [...items].sort((a, b) =>
      a.date.localeCompare(b.date) * direction));
  }

  protected selectEntry(entry: WeatherEntry): void {
    this.selected.set(entry);
  }

  protected formatValue(value: number | null | undefined, unit: string): string {
    return value == null ? 'N/A' : `${value.toFixed(1)} ${unit}`;
  }
}
