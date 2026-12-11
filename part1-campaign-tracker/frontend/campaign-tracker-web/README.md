# campaign-tracker-web

Minimal Angular client for the Campaign Tracker API.

| Route | Component | Purpose |
|---|---|---|
| `/campaigns/new` | `CampaignForm` | Reactive form that creates a campaign (client checks mirror server rules) |
| `/campaigns/:id` | `CampaignDetail` | Shows a campaign and its events (`:id` bound via `withComponentInputBinding`) |

`CampaignService` (`src/app/campaigns/campaign.service.ts`) wraps `HttpClient` and returns `Observable`s.

```bash
npm install
npm start        # http://localhost:4200, proxies /api -> http://localhost:5080 (proxy.conf.json)
npm test         # Vitest unit tests (service + date validator)
npm run build
```
