import { z } from 'zod';

const publicEnvSchema = z.object({
  NEXT_PUBLIC_APP_URL: z.string().url().default('http://localhost:3000'),
  NEXT_PUBLIC_SUPABASE_URL: z.string().url().default('https://example.supabase.co'),
  NEXT_PUBLIC_SUPABASE_ANON_KEY: z.string().min(1).default('development-anon-key'),
  NEXT_PUBLIC_SUPABASE_CALLBACK_URL: z.string().url().default('http://localhost:3000/callback'),
  NEXT_PUBLIC_SUPABASE_INVITE_CALLBACK_URL: z.string().url().default('http://localhost:3000/staff/accept-invite'),
});

export const publicEnv = publicEnvSchema.parse(process.env);

export type PublicEnv = z.infer<typeof publicEnvSchema>;
