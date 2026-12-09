import { Component, computed, input, output } from '@angular/core';
import { FieldTree, FormField } from '@angular/forms/signals';

import { BookingDraft } from '../../booking-draft';

@Component({
  selector: 'app-booking-form',
  imports: [FormField],
  templateUrl: './booking-form.html',
})
export class BookingForm {
  readonly form = input.required<FieldTree<BookingDraft>>();
  readonly roomName = input<string>();
  readonly paid = input(false);
  readonly priceEur = input<string>();
  readonly error = input<string>();
  readonly success = input<string>();

  readonly submitted = output();

  protected readonly state = computed(() => this.form()());
  protected readonly submitDisabled = computed(
    () => this.state().invalid() || this.state().submitting(),
  );

  protected showErrors(field: FieldTree<string>): boolean {
    const state = field();
    return state.touched() && state.invalid();
  }

  protected submit(event: Event): void {
    event.preventDefault();
    this.submitted.emit();
  }
}
