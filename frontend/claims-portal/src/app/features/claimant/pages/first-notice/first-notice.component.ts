import {
  ChangeDetectionStrategy,
  Component,
  inject,
  signal
} from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import {
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';

import { AuthService } from '../../../../core/auth/services/auth.service';
import { ClaimsApiService } from '../../../../core/claims/services/claims-api.service';
import {
  FirstNoticeClaimInput,
  IncidentResult,
  RegisterIncidentWithClaimsRequest
} from '../../../../core/claims/models/claim.models';

@Component({
  selector: 'app-first-notice',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './first-notice.component.html',
  styleUrl: './first-notice.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class FirstNoticeComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly claimsApi = inject(ClaimsApiService);

  readonly today = this.getLocalDate();
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');
  readonly apiValidationErrors = signal<string[]>([]);
  readonly result = signal<IncidentResult | null>(null);

  readonly form = this.fb.group({
    includeMotor: this.fb.nonNullable.control(true),
    includeProperty: this.fb.nonNullable.control(false),

    claimantName: this.fb.nonNullable.control('', [
      Validators.required,
      Validators.maxLength(150)
    ]),
    claimantEmail: this.fb.nonNullable.control('', [
      Validators.required,
      Validators.email,
      Validators.maxLength(254)
    ]),
    claimantPhone: this.fb.nonNullable.control('', [
      Validators.required,
      Validators.maxLength(30)
    ]),

    incidentDate: this.fb.nonNullable.control('', Validators.required),
    location: this.fb.nonNullable.control('', [
      Validators.required,
      Validators.maxLength(300)
    ]),
    description: this.fb.nonNullable.control('', [
      Validators.required,
      Validators.maxLength(2000)
    ]),

    motor: this.fb.group({
      policyNumber: this.fb.nonNullable.control('', Validators.required),
      policyholderName: this.fb.nonNullable.control('', Validators.required),
      coverageStartDate: this.fb.nonNullable.control('', Validators.required),
      coverageEndDate: this.fb.nonNullable.control('', Validators.required),
      insuredAmount: this.fb.nonNullable.control(50000, [
        Validators.required,
        Validators.min(0.01)
      ]),
      currencyCode: this.fb.nonNullable.control('MYR', [
        Validators.required,
        Validators.pattern(/^[A-Za-z]{3}$/)
      ]),
      vehicleRegistrationNumber: this.fb.nonNullable.control('', Validators.required),
      vehicleMake: this.fb.nonNullable.control(''),
      vehicleModel: this.fb.nonNullable.control('')
    }),

    property: this.fb.group({
      policyNumber: this.fb.nonNullable.control('', Validators.required),
      policyholderName: this.fb.nonNullable.control('', Validators.required),
      coverageStartDate: this.fb.nonNullable.control('', Validators.required),
      coverageEndDate: this.fb.nonNullable.control('', Validators.required),
      insuredAmount: this.fb.nonNullable.control(300000, [
        Validators.required,
        Validators.min(0.01)
      ]),
      currencyCode: this.fb.nonNullable.control('MYR', [
        Validators.required,
        Validators.pattern(/^[A-Za-z]{3}$/)
      ]),
      propertyAddress: this.fb.nonNullable.control('', Validators.required),
      propertyType: this.fb.nonNullable.control('Residential', Validators.required),
      damageDescription: this.fb.nonNullable.control('', Validators.required)
    })
  });

  constructor() {
    const user = this.authService.currentUser;
    if (user) {
      this.form.patchValue({
        claimantName: user.fullName,
        claimantEmail: user.email
      });
      this.form.controls.motor.controls.policyholderName.setValue(user.fullName);
      this.form.controls.property.controls.policyholderName.setValue(user.fullName);
    }
    this.applyProductValidators();
  }

  get motorSelected(): boolean {
    return this.form.controls.includeMotor.value;
  }

  get propertySelected(): boolean {
    return this.form.controls.includeProperty.value;
  }

  onProductSelectionChange(): void {
    this.applyProductValidators();
    this.errorMessage.set('');
    this.apiValidationErrors.set([]);
  }

  submit(): void {
    if (!this.motorSelected && !this.propertySelected) {
      this.errorMessage.set('Select at least one affected insurance product.');
      return;
    }

    this.applyProductValidators();

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.errorMessage.set('Please complete the required information before submitting.');
      return;
    }

    const coverageError = this.validateSelectedCoverage();
    if (coverageError) {
      this.errorMessage.set(coverageError);
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    this.apiValidationErrors.set([]);
    this.result.set(null);

    this.claimsApi.submitFirstNotice(this.buildRequest())
      .pipe(finalize(() => this.isSubmitting.set(false)))
      .subscribe({
        next: response => this.result.set(response),
        error: (error: unknown) => this.handleSubmissionError(error)
      });
  }

  private applyProductValidators(): void {
    this.setGroupValidators(this.form.controls.motor, this.motorSelected);
    this.setGroupValidators(this.form.controls.property, this.propertySelected);
    this.form.updateValueAndValidity({ emitEvent: false });
  }

  private setGroupValidators(group: FormGroup, required: boolean): void {
    Object.values(group.controls).forEach(control => {
      control.setValidators(required ? this.validatorsFor(control) : []);
      control.updateValueAndValidity({ emitEvent: false });
    });
  }

  private validatorsFor(control: import('@angular/forms').AbstractControl) {
    // Preserve the correct rules for each field when a product is selected.
    const key = Object.entries(this.form.controls.motor.controls)
      .find(([, candidate]) => candidate === control)?.[0]
      ?? Object.entries(this.form.controls.property.controls)
        .find(([, candidate]) => candidate === control)?.[0];

    if (key === 'insuredAmount') {
      return [Validators.required, Validators.min(0.01)];
    }
    if (key === 'currencyCode') {
      return [Validators.required, Validators.pattern(/^[A-Za-z]{3}$/)];
    }
    if (key === 'vehicleMake' || key === 'vehicleModel') {
      return [];
    }
    return [Validators.required];
  }

  private validateSelectedCoverage(): string | null {
    const incidentDate = this.form.controls.incidentDate.value;

    for (const [label, group, selected] of [
      ['Motor', this.form.controls.motor, this.motorSelected],
      ['Property', this.form.controls.property, this.propertySelected]
    ] as const) {
      if (!selected) continue;

      const start = group.controls.coverageStartDate.value;
      const end = group.controls.coverageEndDate.value;

      if (start > end) {
        return `${label}: policy coverage end date must be after its start date.`;
      }
      if (incidentDate < start || incidentDate > end) {
        return `${label}: incident date must fall within this policy's coverage period.`;
      }
    }

    if (incidentDate > this.today) {
      return 'Incident date cannot be in the future.';
    }

    return null;
  }

  private buildRequest(): RegisterIncidentWithClaimsRequest {
    const value = this.form.getRawValue();
    const claims: FirstNoticeClaimInput[] = [];

    if (value.includeMotor) {
      claims.push({
        claimType: 'motor',
        policyDetails: {
          policyNumber: value.motor.policyNumber.trim(),
          policyholderName: value.motor.policyholderName.trim(),
          coverageStartDate: value.motor.coverageStartDate,
          coverageEndDate: value.motor.coverageEndDate,
          insuredAmount: value.motor.insuredAmount,
          currencyCode: value.motor.currencyCode.trim().toUpperCase()
        },
        motorDetails: {
          vehicleRegistrationNumber: value.motor.vehicleRegistrationNumber.trim(),
          vehicleMake: value.motor.vehicleMake.trim(),
          vehicleModel: value.motor.vehicleModel.trim()
        }
      });
    }

    if (value.includeProperty) {
      claims.push({
        claimType: 'property',
        policyDetails: {
          policyNumber: value.property.policyNumber.trim(),
          policyholderName: value.property.policyholderName.trim(),
          coverageStartDate: value.property.coverageStartDate,
          coverageEndDate: value.property.coverageEndDate,
          insuredAmount: value.property.insuredAmount,
          currencyCode: value.property.currencyCode.trim().toUpperCase()
        },
        propertyDetails: {
          propertyAddress: value.property.propertyAddress.trim(),
          propertyType: value.property.propertyType.trim(),
          damageDescription: value.property.damageDescription.trim()
        }
      });
    }

    return {
      claimantName: value.claimantName.trim(),
      claimantEmail: value.claimantEmail.trim(),
      claimantPhone: value.claimantPhone.trim(),
      incidentDate: value.incidentDate,
      location: value.location.trim(),
      description: value.description.trim(),
      claims
    };
  }

  private handleSubmissionError(error: unknown): void {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 400) {
        const response = error.error as {
          title?: string;
          detail?: string;
          errors?: Record<string, string[]>;
        };
        const messages = Object.values(response?.errors ?? {}).flat();
        this.apiValidationErrors.set(messages);
        this.errorMessage.set(
          messages.length
            ? 'Please review the validation errors below.'
            : response?.detail || response?.title || 'The incident could not be submitted.'
        );
        return;
      }

      if (error.status === 0) {
        this.errorMessage.set('Unable to connect to the server. Please try again.');
        return;
      }
    }

    this.errorMessage.set('An unexpected error occurred while submitting the incident.');
  }

  private getLocalDate(): string {
    const now = new Date();
    return [
      now.getFullYear(),
      String(now.getMonth() + 1).padStart(2, '0'),
      String(now.getDate()).padStart(2, '0')
    ].join('-');
  }
}
