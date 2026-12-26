import { formatMoney, slaLabel } from './format';

describe('format helpers', () => {
  it('labels SLA states for the dashboard', () => {
    expect(slaLabel('healthy')).toBe('On track');
    expect(slaLabel('approaching')).toBe('Approaching');
    expect(slaLabel('breached')).toBe('Breached');
  });

  it('formats missing money as an em dash', () => {
    expect(formatMoney(null)).toBe('—');
    expect(formatMoney(18400)).toContain('18,400');
  });
});
