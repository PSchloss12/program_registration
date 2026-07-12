export const appRoutes = {
  home: '/',
  signIn: '/sign-in',
  signUp: '/sign-up',
  magicLink: '/magic-link',
  resetPassword: '/reset-password',
  oauth: '/oauth',
  invite: '/invite',
  callback: '/callback',
  registrantOnboarding: '/onboarding',
  staffDashboard: '/staff/dashboard',
  staffAcceptInvite: '/staff/accept-invite',
} as const;

export type AppRoute = (typeof appRoutes)[keyof typeof appRoutes];

export const protectedPrefixes = [appRoutes.registrantOnboarding, '/staff'];

export const authPrefixes = [
  appRoutes.signIn,
  appRoutes.signUp,
  appRoutes.magicLink,
  appRoutes.resetPassword,
  appRoutes.oauth,
  appRoutes.invite,
  appRoutes.callback,
] as const;
