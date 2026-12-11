import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { AbstractControl, NonNullableFormBuilder, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { ValidationProblem } from '../campaign.model';
import { CampaignService } from '../campaign.service';

/** Cross-field rule, mirrored on the server: EndDate must be after StartDate. */
export const endAfterStart: ValidatorFn = (group: AbstractControl): ValidationErrors | null => {
  const start = group.get('startDate')?.value;
  const end = group.get('endDate')?.value;
  return start && end && new Date(end) <= new Date(start) ? { endBeforeStart: true } : null;
};

@Component({
  selector: 'app-campaign-form',
  imports: [ReactiveFormsModule],
  templateUrl: './campaign-form.html',
})
export class CampaignForm {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly campaigns = inject(CampaignService);
  private readonly router = inject(Router);

  protected readonly submitting = signal(false);
  protected readonly serverErrors = signal<string[]>([]);

  // Client-side checks are for user experience only; the API re-validates everything.
  protected readonly form = this.fb.group(
    {
      name: ['', [Validators.required, Validators.maxLength(200)]],
      startDate: ['', Validators.required],
      endDate: ['', Validators.required],
    },
    { validators: endAfterStart },
  );

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { name, startDate, endDate } = this.form.getRawValue();
    this.submitting.set(true);
    this.serverErrors.set([]);

    this.campaigns
      .createCampaign({
        name: name.trim(),
        // datetime-local gives local time with no zone; send it to the API as UTC.
        startDate: new Date(startDate).toISOString(),
        endDate: new Date(endDate).toISOString(),
      })
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: (created) => this.router.navigate(['/campaigns', created.id]),
        error: (err: HttpErrorResponse) => this.serverErrors.set(toMessages(err)),
      });
  }
}

function toMessages(err: HttpErrorResponse): string[] {
  const problem = err.error as ValidationProblem | null;
  if (err.status === 400 && problem?.errors) {
    return Object.values(problem.errors).flat();
  }
  return ['The campaign could not be saved. Please try again.'];
}
