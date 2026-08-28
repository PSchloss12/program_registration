'use client';

import { Button } from '@/frontend/components/shared/button';
import { Input } from '@/frontend/components/shared/input';
import { Label } from '@/frontend/components/shared/label';
import type { FamilyMemberInput } from '@/frontend/services/family-profile';

type FamilyMemberRowProps = {
  member: FamilyMemberInput;
  onChange: (nextMember: FamilyMemberInput) => void;
  onRemove: () => void;
};

export function FamilyMemberRow({ member, onChange, onRemove }: FamilyMemberRowProps) {
  return (
    <div className="rounded-2xl border border-border bg-page p-4">
      <div className="mb-4 flex items-center justify-between gap-3">
        <div>
          <p className="text-sm font-semibold uppercase tracking-[0.14em] text-text-secondary">Family member</p>
          <p className="mt-1 text-sm text-text-secondary">Update each person connected to this family.</p>
        </div>
        <Button variant="ghost" size="sm" onClick={onRemove} className="text-text-secondary hover:text-text-primary">
          Remove
        </Button>
      </div>

      <div className="grid gap-4 md:grid-cols-2">
        <div className="space-y-2">
          <Label htmlFor={`member-first-name-${member.id ?? member.person_id ?? 'new'}`}>First name</Label>
          <Input
            id={`member-first-name-${member.id ?? member.person_id ?? 'new'}`}
            value={member.first_name}
            onChange={(event) => onChange({ ...member, first_name: event.target.value })}
            placeholder="Jordan"
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor={`member-last-name-${member.id ?? member.person_id ?? 'new'}`}>Last name</Label>
          <Input
            id={`member-last-name-${member.id ?? member.person_id ?? 'new'}`}
            value={member.last_name}
            onChange={(event) => onChange({ ...member, last_name: event.target.value })}
            placeholder="Smith"
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor={`member-email-${member.id ?? member.person_id ?? 'new'}`}>Email</Label>
          <Input
            id={`member-email-${member.id ?? member.person_id ?? 'new'}`}
            type="email"
            value={member.email}
            onChange={(event) => onChange({ ...member, email: event.target.value })}
            placeholder="name@example.com"
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor={`member-phone-${member.id ?? member.person_id ?? 'new'}`}>Phone</Label>
          <Input
            id={`member-phone-${member.id ?? member.person_id ?? 'new'}`}
            value={member.phone}
            onChange={(event) => onChange({ ...member, phone: event.target.value })}
            placeholder="(555) 123-4567"
          />
        </div>

        <div className="space-y-2">
          <Label htmlFor={`member-role-${member.id ?? member.person_id ?? 'new'}`}>Relationship</Label>
          <select
            id={`member-role-${member.id ?? member.person_id ?? 'new'}`}
            value={member.role}
            onChange={(event) => onChange({ ...member, role: event.target.value as FamilyMemberInput['role'] })}
            className="flex h-11 w-full rounded-xl border border-border bg-surface px-4 py-2 text-sm text-text-primary shadow-sm transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-teal-400/30 focus-visible:ring-offset-2 focus-visible:ring-offset-page"
          >
            <option value="guardian">Guardian</option>
            <option value="child">Child</option>
            <option value="other">Other</option>
          </select>
        </div>

        <div className="space-y-2">
          <Label htmlFor={`member-type-${member.id ?? member.person_id ?? 'new'}`}>Person type</Label>
          <select
            id={`member-type-${member.id ?? member.person_id ?? 'new'}`}
            value={member.person_type}
            onChange={(event) => onChange({ ...member, person_type: event.target.value as FamilyMemberInput['person_type'] })}
            className="flex h-11 w-full rounded-xl border border-border bg-surface px-4 py-2 text-sm text-text-primary shadow-sm transition focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-teal-400/30 focus-visible:ring-offset-2 focus-visible:ring-offset-page"
          >
            <option value="adult">Adult</option>
            <option value="child">Child</option>
          </select>
        </div>

        <div className="space-y-2 md:col-span-2">
          <Label htmlFor={`member-birthdate-${member.id ?? member.person_id ?? 'new'}`}>Date of birth</Label>
          <Input
            id={`member-birthdate-${member.id ?? member.person_id ?? 'new'}`}
            type="date"
            value={member.date_of_birth ?? ''}
            onChange={(event) => onChange({ ...member, date_of_birth: event.target.value || null })}
          />
        </div>
      </div>

      <div className="mt-4 flex flex-wrap items-center gap-3">
        <label className="flex items-center gap-2 text-sm text-text-secondary">
          <input
            type="checkbox"
            checked={member.is_primary_contact}
            onChange={(event) => onChange({ ...member, is_primary_contact: event.target.checked })}
          />
          Primary contact
        </label>
        <label className="flex items-center gap-2 text-sm text-text-secondary">
          <input
            type="checkbox"
            checked={member.is_emergency_contact}
            onChange={(event) => onChange({ ...member, is_emergency_contact: event.target.checked })}
          />
          Emergency contact
        </label>
      </div>
    </div>
  );
}
