import type { SupabaseClient, User } from '@supabase/supabase-js';

import { appRoutes } from '@/frontend/services/app-routes';

export function isStaffRole(role?: string | null) {
  return role === 'platform_admin' || role === 'org_admin' || role === 'org_staff';
}

export async function getRoleHomePath(role?: string | null) {
  return await readAuthRedirectPath(`/api/auth/home-path?role=${encodeURIComponent(role ?? 'registrant')}`, isStaffRole(role) ? appRoutes.staffDashboard : appRoutes.registrantOnboarding);
}

export async function sanitizeNextPath(nextPath: string | null | undefined, fallback: string) {
  if (!nextPath) {
    return fallback;
  }

  return await readAuthRedirectPath(
    `/api/auth/sanitize-next?nextPath=${encodeURIComponent(nextPath)}&fallback=${encodeURIComponent(fallback)}`,
    localSanitizeNextPath(nextPath, fallback),
  );
}

export function localSanitizeNextPath(nextPath: string | null | undefined, fallback: string) {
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

export async function resolveSessionLandingPath(supabase: SupabaseClient, user: User) {
  const { data: { session } } = await supabase.auth.getSession();

  if (!session?.access_token) {
    return await getRoleHomePath(user.user_metadata?.role ?? 'registrant');
  }

  try {
    const response = await fetch('/api/auth/session-home-path', {
      headers: {
        Authorization: `Bearer ${session.access_token}`,
      },
    });

    if (response.ok) {
      const payload = (await response.json()) as { path?: string };
      if (payload.path) {
        return payload.path;
      }
    }
  } catch {
    // Fall back to the metadata-based redirect below.
  }

  return await getRoleHomePath(user.user_metadata?.role ?? 'registrant');
}

export async function getDefaultRedirectForPath(pathname: string) {
  return await readAuthRedirectPath(
    `/api/auth/default-redirect?pathname=${encodeURIComponent(pathname)}`,
    localDefaultRedirectForPath(pathname),
  );
}

function localDefaultRedirectForPath(pathname: string) {
  if (pathname.startsWith('/staff')) {
    return appRoutes.staffDashboard;
  }

  return appRoutes.registrantOnboarding;
}

async function readAuthRedirectPath(path: string, fallback: string) {
  try {
    const response = await fetch(path);
    if (!response.ok) {
      return fallback;
    }

    const payload = (await response.json()) as { path?: string };
    return payload.path ?? fallback;
  } catch {
    return fallback;
  }
}
