import * as React from 'react';

import { cn } from '@/frontend/components/shared/utils';

export function Label({ className, ...props }: React.LabelHTMLAttributes<HTMLLabelElement>) {
  return <label className={cn('text-sm font-medium text-text-primary', className)} {...props} />;
}
