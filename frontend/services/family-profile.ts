import type { PostgrestError, SupabaseClient } from '@supabase/supabase-js';

import { createBrowserSupabaseClient } from '@/frontend/services/supabase-client';

export type FamilyMemberRole = 'guardian' | 'child' | 'other';
export type FamilyPersonType = 'adult' | 'child';

export type FamilyProfileInput = {
  id?: string | null;
  org_id: string | null;
  primary_contact_id?: string | null;
  address: string;
  city: string;
  province_state: string;
  postal_zip: string;
};

export type FamilyMemberInput = {
  id?: string | null;
  person_id?: string | null;
  user_id?: string | null;
  first_name: string;
  last_name: string;
  email: string;
  phone: string;
  date_of_birth: string | null;
  person_type: FamilyPersonType;
  role: FamilyMemberRole;
  is_primary_contact: boolean;
  is_emergency_contact: boolean;
  emergency_priority: number | null;
};

export type FamilyProfileLoadResult = {
  family: FamilyProfileInput | null;
  members: FamilyMemberInput[];
  primaryContactId: string | null;
  error: PostgrestError | Error | null;
};

export function createEmptyFamilyProfile(): FamilyProfileInput {
  return {
    org_id: null,
    primary_contact_id: null,
    address: '',
    city: '',
    province_state: '',
    postal_zip: '',
  };
}

export function createEmptyFamilyMember(userId?: string | null): FamilyMemberInput {
  return {
    user_id: userId ?? null,
    first_name: '',
    last_name: '',
    email: '',
    phone: '',
    date_of_birth: null,
    person_type: 'adult',
    role: 'guardian',
    is_primary_contact: false,
    is_emergency_contact: false,
    emergency_priority: null,
  };
}

export async function loadFamilyProfileForUser(
  supabase: SupabaseClient,
  userId: string,
): Promise<FamilyProfileLoadResult> {
  const session = await getCurrentSession(supabase);
  if (!session?.user) {
    return { family: null, members: [], primaryContactId: null, error: new Error('Sign in to load your family profile.') };
  }

  if (session.user.id !== userId) {
    return { family: null, members: [], primaryContactId: null, error: new Error('The active session does not match the requested user.') };
  }

  const response = await fetch('/api/family-profile', {
    headers: await getBackendHeaders(session.access_token),
  });

  return await readFamilyProfileLoadResult(response);
}

export async function saveFamilyProfile(
  supabase: SupabaseClient,
  userId: string,
  family: FamilyProfileInput,
  members: FamilyMemberInput[],
): Promise<{ family: FamilyProfileInput | null; members: FamilyMemberInput[]; error: PostgrestError | Error | null }> {
  const session = await getCurrentSession(supabase);
  if (!session?.user) {
    return { family: null, members: [], error: new Error('Sign in to save your family profile.') };
  }

  if (session.user.id !== userId) {
    return { family: null, members: [], error: new Error('The active session does not match the requested user.') };
  }

  const response = await fetch('/api/family-profile', {
    method: 'POST',
    headers: await getBackendHeaders(session.access_token),
    body: JSON.stringify({ family, members }),
  });

  const result = await readFamilyProfileSaveResult(response);
  return { family: result.family, members: result.members, error: result.error };
}

export async function removeFamilyMember(
  supabase: SupabaseClient,
  familyId: string,
  memberId: string | null | undefined,
  personId: string | null | undefined,
): Promise<Error | null> {
  const session = await getCurrentSession(supabase);
  if (!session?.user) {
    return new Error('Sign in to remove a family member.');
  }

  const response = await fetch('/api/family-profile/remove-member', {
    method: 'POST',
    headers: await getBackendHeaders(session.access_token),
    body: JSON.stringify({ familyId, memberId, personId }),
  });

  if (response.ok) {
    return null;
  }

  const errorText = await readErrorMessage(response);
  return new Error(errorText ?? 'Unable to remove the family member.');
}

async function getCurrentSession(supabase: SupabaseClient) {
  const { data: { session } } = await supabase.auth.getSession();
  return session;
}

async function getBackendHeaders(accessToken: string) {
  return {
    'Content-Type': 'application/json',
    Authorization: `Bearer ${accessToken}`,
  };
}

async function readFamilyProfileLoadResult(response: Response): Promise<FamilyProfileLoadResult> {
  if (!response.ok) {
    return { family: null, members: [], primaryContactId: null, error: new Error((await readErrorMessage(response)) ?? 'Unable to load your family profile.') };
  }

  const result = (await response.json()) as {
    family?: FamilyProfileInput | null;
    members?: FamilyMemberInput[];
    primaryContactId?: string | null;
    error?: string | null;
  };
  return {
    family: result.family ?? null,
    members: result.members ?? [],
    primaryContactId: result.primaryContactId ?? null,
    error: result.error ? new Error(result.error) : null,
  };
}

async function readFamilyProfileSaveResult(response: Response): Promise<{ family: FamilyProfileInput | null; members: FamilyMemberInput[]; error: Error | null }> {
  if (!response.ok) {
    return { family: null, members: [], error: new Error((await readErrorMessage(response)) ?? 'Unable to save your family profile.') };
  }

  const result = (await response.json()) as { family?: FamilyProfileInput | null; members?: FamilyMemberInput[]; error?: string | null };
  return {
    family: result.family ?? null,
    members: result.members ?? [],
    error: result.error ? new Error(result.error) : null,
  };
}

async function readErrorMessage(response: Response) {
  try {
    const payload = (await response.json()) as { error?: string };
    return payload.error ?? null;
  } catch {
    return null;
  }
}
