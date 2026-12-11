import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Campaign, CreateCampaignRequest } from './campaign.model';

@Injectable({ providedIn: 'root' })
export class CampaignService {
  private readonly http = inject(HttpClient);

  // Relative URL: the dev server proxies /api to the backend (proxy.conf.json), and in
  // production the SPA and API share an origin, so no CORS configuration is needed.
  private readonly baseUrl = '/api/campaigns';

  getCampaign(id: number): Observable<Campaign> {
    return this.http.get<Campaign>(`${this.baseUrl}/${id}`);
  }

  createCampaign(request: CreateCampaignRequest): Observable<Campaign> {
    return this.http.post<Campaign>(this.baseUrl, request);
  }
}
