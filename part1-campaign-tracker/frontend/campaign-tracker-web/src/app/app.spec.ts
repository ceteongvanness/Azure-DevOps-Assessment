import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { FormControl, FormGroup } from '@angular/forms';
import { TestBed } from '@angular/core/testing';
import { endAfterStart } from './campaigns/campaign-form/campaign-form';
import { CampaignService } from './campaigns/campaign.service';

describe('CampaignService', () => {
  let service: CampaignService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CampaignService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('GETs a campaign by id', () => {
    let name = '';
    service.getCampaign(1).subscribe((c) => (name = c.name));

    const req = http.expectOne('/api/campaigns/1');
    expect(req.request.method).toBe('GET');
    req.flush({ id: 1, name: 'Spring', startDate: '', endDate: '', events: [] });

    expect(name).toBe('Spring');
  });

  it('POSTs a new campaign', () => {
    const body = { name: 'X', startDate: '2026-01-01T00:00:00.000Z', endDate: '2026-01-02T00:00:00.000Z' };
    service.createCampaign(body).subscribe();

    const req = http.expectOne('/api/campaigns');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(body);
    req.flush({ ...body, id: 2, events: [] });
  });
});

describe('endAfterStart validator', () => {
  const group = (start: string, end: string) =>
    new FormGroup({ startDate: new FormControl(start), endDate: new FormControl(end) });

  it('passes when end is after start', () => {
    expect(endAfterStart(group('2026-01-01T00:00', '2026-01-02T00:00'))).toBeNull();
  });

  it('fails when end is equal to or before start', () => {
    expect(endAfterStart(group('2026-01-02T00:00', '2026-01-02T00:00'))).toEqual({ endBeforeStart: true });
    expect(endAfterStart(group('2026-01-03T00:00', '2026-01-02T00:00'))).toEqual({ endBeforeStart: true });
  });
});
