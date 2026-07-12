import type { ReactNode } from 'react';

import { Badge } from '@/frontend/components/shared/badge';
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from '@/frontend/components/shared/card';

type AuthPanelProps = {
  badge: string;
  title: string;
  description: string;
  children: ReactNode;
  footer?: ReactNode;
};

export function AuthPanel({ badge, title, description, children, footer }: AuthPanelProps) {
  return (
    <Card className="max-w-form overflow-hidden bg-surface/95 backdrop-blur-sm">
      <CardHeader className="space-y-4 pb-4">
        <Badge className="w-fit">{badge}</Badge>
        <div className="space-y-2">
          <CardTitle>{title}</CardTitle>
          <CardDescription>{description}</CardDescription>
        </div>
      </CardHeader>
      <CardContent className="space-y-5">{children}</CardContent>
      {footer ? <div className="border-t border-border px-6 py-4 text-sm text-text-secondary">{footer}</div> : null}
    </Card>
  );
}
