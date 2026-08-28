import { localSanitizeNextPath } from '@/frontend/services/auth';

export type InviteAcceptanceDraft = {
  token: string;
  email: string;
  orgSlug?: string;
  orgName?: string;
  role?: 'admin' | 'staff';
};

export function normalizeInviteToken(token: string | null | undefined) {
  return token?.trim() ?? '';
}

export function buildInviteAcceptanceDraft(input: InviteAcceptanceDraft) {
  return {
    token: normalizeInviteToken(input.token),
    email: input.email.trim().toLowerCase(),
    orgSlug: input.orgSlug?.trim().toLowerCase() || undefined,
    orgName: input.orgName?.trim() || undefined,
    role: input.role ?? 'staff',
  } satisfies InviteAcceptanceDraft;
}

export function getInviteSuccessPath(nextPath: string | null | undefined) {
  return localSanitizeNextPath(nextPath, '/staff/accept-invite');
}
