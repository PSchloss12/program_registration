import * as React from 'react';

import { cn } from '@/frontend/components/shared/utils';

export function Separator({ className, ...props }: React.HTMLAttributes<HTMLHRElement>) {
  return <hr className={cn('border-border', className)} {...props} />;
}
