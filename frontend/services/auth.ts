import type { SupabaseClient, User } from '@supabase/supabase-js';

import { appRoutes } from '@/frontend/services/app-routes';

export type ProfileRole = 'platform_admin' | 'org_admin' | 'org_staff' | 'registrant';

export type ProfileRecord = {
  id: string;
  org_id: string | null;
  role: ProfileRole;
  first_name: string | null;
  last_name: string | null;
};

export function isStaffRole(role?: ProfileRole | null) {
  return role === 'platform_admin' || role === 'org_admin' || role === 'org_staff';
}

export function getRoleHomePath(role?: ProfileRole | null) {
  return isStaffRole(role) ? appRoutes.staffDashboard : appRoutes.registrantOnboarding;
}

export function sanitizeNextPath(nextPath: string | null | undefined, fallback: string) {
  if (!nextPath) {
    return fallback;
  }

  if (!nextPath.startsWith('/')) {
    return fallback;
  }

  if (nextPath.startsWith('//')) {
    return fallback;
  }

  return nextPath;
}

export async function readCurrentProfile(supabase: SupabaseClient, userId: string) {
  const { data, error } = await supabase.from('profiles').select('id, org_id, role, first_name, last_name').eq('id', userId).maybeSingle();

  if (error) {
    return { profile: null as ProfileRecord | null, error };
  }

  return { profile: data as ProfileRecord | null, error: null };
}

export async function resolveSessionLandingPath(supabase: SupabaseClient, user: User) {
  const { profile } = await readCurrentProfile(supabase, user.id);

  return getRoleHomePath(profile?.role ?? user.user_metadata?.role ?? 'registrant');
}

export function getDefaultRedirectForPath(pathname: string) {
  if (pathname.startsWith('/staff')) {
    return appRoutes.staffDashboard;
  }

  return appRoutes.registrantOnboarding;
}
