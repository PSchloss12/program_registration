import { createBrowserSupabaseClient } from '@/frontend/services/supabase-client';

type AuthResult = {
  error: string | null;
};

function resultFromError(error: { message: string } | null | undefined): AuthResult {
  return { error: error?.message ?? null };
}

export async function signInWithPassword(email: string, password: string) {
  const supabase = createBrowserSupabaseClient();
  const { error } = await supabase.auth.signInWithPassword({ email, password });
  return resultFromError(error);
}

export async function signUpWithPassword(input: { email: string; password: string; displayName?: string; nextPath?: string }) {
  const supabase = createBrowserSupabaseClient();
  const { error } = await supabase.auth.signUp({
    email: input.email,
    password: input.password,
    options: {
      emailRedirectTo: input.nextPath,
      data: input.displayName ? { display_name: input.displayName } : undefined,
    },
  });

  return resultFromError(error);
}

export async function sendMagicLink(email: string, nextPath: string) {
  const supabase = createBrowserSupabaseClient();
  const { error } = await supabase.auth.signInWithOtp({ email, options: { emailRedirectTo: nextPath } });
  return resultFromError(error);
}

export async function sendPasswordReset(email: string, nextPath: string) {
  const supabase = createBrowserSupabaseClient();
  const { error } = await supabase.auth.resetPasswordForEmail(email, { redirectTo: nextPath });
  return resultFromError(error);
}

export async function signInWithGoogle(nextPath: string) {
  const supabase = createBrowserSupabaseClient();
  const { error } = await supabase.auth.signInWithOAuth({
    provider: 'google',
    options: { redirectTo: nextPath },
  });

  return resultFromError(error);
}

export async function updatePassword(password: string) {
  const supabase = createBrowserSupabaseClient();
  const { error } = await supabase.auth.updateUser({ password });
  return resultFromError(error);
}

export async function acceptInviteWithPassword(input: {
  email: string;
  password: string;
  token: string;
  orgSlug?: string;
  orgName?: string;
  nextPath: string;
}) {
  const supabase = createBrowserSupabaseClient();
  const { error } = await supabase.auth.signUp({
    email: input.email,
    password: input.password,
    options: {
      emailRedirectTo: input.nextPath,
      data: {
        invite_token: input.token,
        invite_org_slug: input.orgSlug,
        invite_org_name: input.orgName,
        invite_role: 'org_staff',
      },
    },
  });

  return resultFromError(error);
}
