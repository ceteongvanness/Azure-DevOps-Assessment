/** Mirrors the API's CampaignDto / EventDto. Dates arrive as ISO-8601 UTC strings. */
export interface Campaign {
  id: number;
  name: string;
  startDate: string;
  endDate: string;
  events: CampaignEvent[];
}

export interface CampaignEvent {
  id: number;
  eventType: string;
  timestamp: string;
}

/** Body of POST /api/campaigns. */
export interface CreateCampaignRequest {
  name: string;
  startDate: string;
  endDate: string;
}

/** RFC 7807 validation response returned by the API on 400. */
export interface ValidationProblem {
  title?: string;
  errors?: Record<string, string[]>;
}
