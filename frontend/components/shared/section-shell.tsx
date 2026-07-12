import type { ReactNode } from 'react';

import { Badge } from '@/frontend/components/shared/badge';

type SectionShellProps = {
  badge: string;
  title: string;
  description: string;
  children: ReactNode;
};

export function SectionShell({ badge, title, description, children }: SectionShellProps) {
  return (
    <main className="mx-auto flex min-h-screen w-full max-w-7xl items-center px-4 py-10 sm:px-6 lg:px-8">
      <section className="w-full rounded-[24px] border border-border bg-surface/90 p-6 shadow-card backdrop-blur-sm lg:p-10">
        <div className="mb-6 space-y-3">
          <Badge className="w-fit">{badge}</Badge>
          <div className="space-y-2">
            <h1 className="font-display text-4xl leading-tight text-text-primary">{title}</h1>
            <p className="max-w-3xl text-base leading-7 text-text-secondary">{description}</p>
          </div>
        </div>
        {children}
      </section>
    </main>
  );
}
