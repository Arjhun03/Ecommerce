import { Component, OnInit, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { API_BASE_URL } from '../../core/services/api-config.service';

interface HealthResponse {
  status: string;
  database: string;
  message: string;
}

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [],
  templateUrl: './home.html',
  styleUrl: './home.scss'
})
export class Home implements OnInit {
  private readonly http = inject(HttpClient);

  healthMessage = 'Checking API connection...';
  databaseStatus = 'Checking...';
  isConnected = false;

  ngOnInit(): void {
    this.checkApiConnection();
  }

  checkApiConnection(): void {
    this.http.get<HealthResponse>(`${API_BASE_URL}/health`)
      .subscribe({
        next: response => {
          this.healthMessage = response.message;
          this.databaseStatus = response.database;
          this.isConnected = response.status === 'Healthy';
        },
        error: () => {
          this.healthMessage = 'Unable to connect to the API.';
          this.databaseStatus = 'Unknown';
          this.isConnected = false;
        }
      });
  }
}
