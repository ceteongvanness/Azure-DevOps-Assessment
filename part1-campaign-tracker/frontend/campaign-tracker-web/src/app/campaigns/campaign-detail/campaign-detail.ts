import { HttpErrorResponse } from '@angular/common/http';
import { AsyncPipe, DatePipe } from '@angular/common';
import { Component, inject, input } from '@angular/core';
import { toObservable } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { catchError, map, Observable, of, startWith, switchMap } from 'rxjs';
import { Campaign } from '../campaign.model';
import { CampaignService } from '../campaign.service';

type DetailState =
  | { status: 'loading' }
  | { status: 'loaded'; campaign: Campaign }
  | { status: 'not-found' }
  | { status: 'error' };

@Component({
  selector: 'app-campaign-detail',
  imports: [AsyncPipe, DatePipe, RouterLink],
  templateUrl: './campaign-detail.html',
})
export class CampaignDetail {
  private readonly campaigns = inject(CampaignService);

  /** Bound from the ':id' route parameter (withComponentInputBinding). */
  readonly id = input.required<string>();

  // switchMap cancels the previous request if the id changes while one is in flight.
  protected readonly state$: Observable<DetailState> = toObservable(this.id).pipe(
    switchMap((id) =>
      this.campaigns.getCampaign(Number(id)).pipe(
        map((campaign): DetailState => ({ status: 'loaded', campaign })),
        catchError((err: HttpErrorResponse) =>
          of<DetailState>({ status: err.status === 404 ? 'not-found' : 'error' }),
        ),
        startWith<DetailState>({ status: 'loading' }),
      ),
    ),
  );
}
