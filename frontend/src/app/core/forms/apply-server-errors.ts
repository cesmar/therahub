import { AbstractControl } from '@angular/forms';

/**
 * Sets the API validation errors on the matching controls, as `errors.server`.
 *
 * The `server` error disappears on the next value change of the control, because its
 * validators run again and replace the errors.
 *
 * @param form Root of the form that was submitted.
 * @param fieldErrors Messages by field key, e.g. `members[0].roleId`.
 * @returns The messages whose key matched no control, to show as a general message.
 */
export function applyServerErrors(
  form: AbstractControl,
  fieldErrors: Record<string, string[]>,
): string[] {
  const unmatched: string[] = [];

  for (const [key, messages] of Object.entries(fieldErrors)) {
    const control = form.get(toPath(key));

    if (control) {
      control.setErrors({ ...control.errors, server: messages[0] });
      control.markAsTouched();
    } else {
      unmatched.push(...messages);
    }
  }

  return unmatched;
}

/** `members[0].roleId` becomes `['members', 0, 'roleId']`. */
function toPath(key: string): (string | number)[] {
  return key
    .split(/[.[\]]+/)
    .filter(Boolean)
    .map((segment) => (/^\d+$/.test(segment) ? Number(segment) : segment));
}
