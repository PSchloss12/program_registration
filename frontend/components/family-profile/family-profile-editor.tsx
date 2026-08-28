'use client';

import { useEffect, useState } from 'react';

import { Button } from '@/frontend/components/shared/button';
import { Card, CardContent, CardDescription, CardFooter, CardHeader, CardTitle } from '@/frontend/components/shared/card';
import { Input } from '@/frontend/components/shared/input';
import { Label } from '@/frontend/components/shared/label';
import { FamilyMemberRow } from '@/frontend/components/family-profile/family-member-row';
import {
  createEmptyFamilyMember,
  createEmptyFamilyProfile,
  loadFamilyProfileForUser,
  removeFamilyMember,
  saveFamilyProfile,
  type FamilyMemberInput,
  type FamilyProfileInput,
} from '@/frontend/services/family-profile';
import { createBrowserSupabaseClient } from '@/frontend/services/supabase-client';

type FamilyProfileEditorProps = {
  userId: string;
};

export function FamilyProfileEditor({ userId }: FamilyProfileEditorProps) {
  const [family, setFamily] = useState<FamilyProfileInput>(createEmptyFamilyProfile());
  const [members, setMembers] = useState<FamilyMemberInput[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [notice, setNotice] = useState<string | null>(null);

  useEffect(() => {
    void (async () => {
      setIsLoading(true);
      const supabase = createBrowserSupabaseClient();
      const { family: loadedFamily, members: loadedMembers, error } = await loadFamilyProfileForUser(supabase, userId);

      if (error) {
        setNotice(error.message);
      } else {
        setFamily(loadedFamily ?? createEmptyFamilyProfile());
        setMembers(
          loadedMembers.length > 0
            ? loadedMembers
            : [
                {
                  ...createEmptyFamilyMember(userId),
                  role: 'guardian',
                  is_primary_contact: true,
                  person_type: 'adult',
                  first_name: '',
                  last_name: '',
                },
              ],
        );
      }

      setIsLoading(false);
    })();
  }, [userId]);

  const updateMember = (index: number, nextMember: FamilyMemberInput) => {
    setMembers((currentMembers) => currentMembers.map((member, memberIndex) => (memberIndex === index ? nextMember : member)));
  };

  const addMember = () => {
    setMembers((currentMembers) => [...currentMembers, createEmptyFamilyMember(userId)]);
  };

  const removeMember = async (index: number) => {
    const member = members[index];
    if (!member) {
      return;
    }

    if (member.id || member.person_id) {
      const supabase = createBrowserSupabaseClient();
      const familyId = family.id;
      if (familyId) {
        const error = await removeFamilyMember(supabase, familyId, member.id ?? null, member.person_id ?? null);
        if (error) {
          setNotice(error.message);
          return;
        }
      }
    }

    setMembers((currentMembers) => currentMembers.filter((_, memberIndex) => memberIndex !== index));
    setNotice('Family member removed.');
  };

  const handleSave = async () => {
    const nextMembers = members.filter((member) => member.first_name.trim() || member.last_name.trim() || member.email.trim() || member.phone.trim());

    if (nextMembers.length === 0) {
      setNotice('Add at least one family member before saving.');
      return;
    }

    const needsPrimaryContact = nextMembers.every((member) => !member.is_primary_contact);
    if (needsPrimaryContact) {
      nextMembers[0].is_primary_contact = true;
    }

    const primaryCount = nextMembers.filter((member) => member.is_primary_contact).length;
    if (primaryCount > 1) {
      for (let index = 1; index < nextMembers.length; index += 1) {
        nextMembers[index].is_primary_contact = false;
      }
    }

    const nextFamily = {
      ...family,
      org_id: family.org_id ?? null,
      primary_contact_id: family.primary_contact_id ?? nextMembers[0]?.person_id ?? null,
      address: family.address,
      city: family.city,
      province_state: family.province_state,
      postal_zip: family.postal_zip,
    };

    setIsSaving(true);
    const supabase = createBrowserSupabaseClient();
    const result = await saveFamilyProfile(supabase, userId, nextFamily, nextMembers);

    if (result.error) {
      setNotice(result.error.message);
      setIsSaving(false);
      return;
    }

    setFamily(result.family ?? nextFamily);
    setMembers(result.members.length > 0 ? result.members : nextMembers);
    setNotice('Family profile saved.');
    setIsSaving(false);
  };

  if (isLoading) {
    return (
      <Card>
        <CardContent>
          <p className="text-sm text-text-secondary">Loading your family profile...</p>
        </CardContent>
      </Card>
    );
  }

  return (
    <Card className="overflow-hidden">
      <CardHeader>
        <CardTitle>Family profile</CardTitle>
        <CardDescription>Store the shared address, guardians, children, and emergency contacts for this household.</CardDescription>
      </CardHeader>

      <CardContent className="space-y-6">
        {notice ? (
          <div className="rounded-xl border border-teal-200 bg-teal-50 px-4 py-3 text-sm text-teal-800">
            {notice}
          </div>
        ) : null}

        <div className="grid gap-4 md:grid-cols-2">
          <div className="space-y-2 md:col-span-2">
            <Label htmlFor="org-id">Organization ID</Label>
            <Input
              id="org-id"
              value={family.org_id ?? ''}
              onChange={(event) => setFamily((currentFamily) => ({ ...currentFamily, org_id: event.target.value || null }))}
              placeholder="Optional until the family is connected to an organization"
            />
          </div>

          <div className="space-y-2 md:col-span-2">
            <Label htmlFor="family-address">Address</Label>
            <Input
              id="family-address"
              value={family.address}
              onChange={(event) => setFamily((currentFamily) => ({ ...currentFamily, address: event.target.value }))}
              placeholder="123 Main Street"
            />
          </div>

          <div className="space-y-2">
            <Label htmlFor="family-city">City</Label>
            <Input
              id="family-city"
              value={family.city}
              onChange={(event) => setFamily((currentFamily) => ({ ...currentFamily, city: event.target.value }))}
              placeholder="Victoria"
            />
          </div>

          <div className="space-y-2">
            <Label htmlFor="family-state">Province or state</Label>
            <Input
              id="family-state"
              value={family.province_state}
              onChange={(event) => setFamily((currentFamily) => ({ ...currentFamily, province_state: event.target.value }))}
              placeholder="British Columbia"
            />
          </div>

          <div className="space-y-2 md:col-span-2">
            <Label htmlFor="family-postal">Postal or ZIP code</Label>
            <Input
              id="family-postal"
              value={family.postal_zip}
              onChange={(event) => setFamily((currentFamily) => ({ ...currentFamily, postal_zip: event.target.value }))}
              placeholder="V8V 1A1"
            />
          </div>
        </div>

        <div className="space-y-4">
          {members.map((member, index) => (
            <FamilyMemberRow
              key={`${member.id ?? member.person_id ?? 'member'}-${index}`}
              member={member}
              onChange={(nextMember) => updateMember(index, nextMember)}
              onRemove={() => void removeMember(index)}
            />
          ))}
        </div>

        <div className="flex justify-end">
          <Button variant="secondary" onClick={addMember}>
            Add family member
          </Button>
        </div>
      </CardContent>

      <CardFooter className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <p className="text-sm text-text-secondary">This editor keeps family and person changes aligned with the existing Supabase RLS boundaries.</p>
        <Button onClick={() => void handleSave()} disabled={isSaving}>
          {isSaving ? 'Saving...' : 'Save family profile'}
        </Button>
      </CardFooter>
    </Card>
  );
}
