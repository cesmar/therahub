import { FormArray, FormControl, FormGroup, Validators } from '@angular/forms';
import { applyServerErrors } from './apply-server-errors';

describe('applyServerErrors', () => {
  function createForm() {
    return new FormGroup({
      name: new FormControl('Ana', { nonNullable: true, validators: Validators.required }),
      members: new FormArray([new FormGroup({ roleId: new FormControl(1) })]),
    });
  }

  it('marks the matching control as invalid and touched', () => {
    const form = createForm();

    const unmatched = applyServerErrors(form, { name: ['Nombre repetido.'] });

    expect(unmatched).toEqual([]);
    expect(form.controls.name.invalid).toBe(true);
    expect(form.controls.name.touched).toBe(true);
    expect(form.controls.name.errors).toEqual({ server: 'Nombre repetido.' });
  });

  it('finds a nested control inside a FormArray', () => {
    const form = createForm();

    applyServerErrors(form, { 'members[0].roleId': ['Rol no válido.'] });

    const roleId = form.controls.members.at(0).controls.roleId;
    expect(roleId.invalid).toBe(true);
    expect(roleId.errors).toEqual({ server: 'Rol no válido.' });
  });

  it('returns the messages of keys without a control', () => {
    const form = createForm();

    const unmatched = applyServerErrors(form, {
      unknown: ['Primero.', 'Segundo.'],
      '': ['General.'],
    });

    expect(unmatched).toEqual(['Primero.', 'Segundo.', 'General.']);
    expect(form.valid).toBe(true);
  });

  it('keeps the existing errors of the control', () => {
    const form = createForm();
    form.controls.name.setValue('');

    applyServerErrors(form, { name: ['Nombre repetido.'] });

    expect(form.controls.name.errors).toEqual({ required: true, server: 'Nombre repetido.' });
  });

  it('drops the server error on the next value change', () => {
    const form = createForm();
    applyServerErrors(form, { name: ['Nombre repetido.'] });

    form.controls.name.setValue('Luis');

    expect(form.controls.name.errors).toBeNull();
  });
});
