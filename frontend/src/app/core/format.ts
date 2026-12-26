export function formatWhen(value: string | null | undefined): string {
  if (!value) {
    return '—';
  }
  return new Intl.DateTimeFormat('en-GB', {
    day: '2-digit',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit'
  }).format(new Date(value));
}

export function formatMoney(value: number | null | undefined): string {
  if (value === null || value === undefined) {
    return '—';
  }
  return new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD', maximumFractionDigits: 0 }).format(value);
}

export function slaLabel(state: string | null | undefined): string {
  switch (state) {
    case 'healthy':
      return 'On track';
    case 'approaching':
      return 'Approaching';
    case 'breached':
      return 'Breached';
    case 'completed':
      return 'Met';
    case 'completed-late':
      return 'Met late';
    default:
      return 'Idle';
  }
}
