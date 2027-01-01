/**
 * Formats an exchange rate with enough decimals to stay meaningful at any size:
 * 1,734.50 (USD/MWK), 1.0854 (EUR/USD), 0.000577 (MWK/USD).
 * Pass exact for values the user typed, so that no digits are dropped.
 */
export const formatRate = (rate: number | null | undefined, exact = false): string => {
  if (rate === null || rate === undefined) return '–';
  const size = Math.abs(rate);
  const decimals = size >= 100 || size === 0 ? 2 : size < 0.1 ? 6 : 4;
  return rate.toLocaleString('en-US', {
    minimumFractionDigits: Math.min(decimals, 4),
    maximumFractionDigits: exact ? 6 : decimals,
  });
};

/** Direction of a change as the user sees it: anything that rounds to 0.00% is flat. */
export const trend = (change: number | null | undefined): 'up' | 'down' | 'flat' => {
  const rounded = Number((change ?? 0).toFixed(2));
  return rounded > 0 ? 'up' : rounded < 0 ? 'down' : 'flat';
};

/** Formats a percentage change, e.g. "▲ 0.42%". No arrow when nothing moved. */
export const formatChange = (change: number | null | undefined): string => {
  const arrow = { up: '▲ ', down: '▼ ', flat: '' }[trend(change)];
  return `${arrow}${Math.abs(change ?? 0).toFixed(2)}%`;
};

export const trendTextClass = (change: number | null | undefined): string =>
  ({ up: 'text-green-700', down: 'text-red-600', flat: 'text-blueprint-text-secondary' })[trend(change)];

const CONDITIONS: Record<string, 1 | 2 | 3> = {
  '1': 1, '2': 2, '3': 3, GreaterThan: 1, LessThan: 2, EqualTo: 3,
};

/** The API returns conditions by name or number; the form and requests use the number. */
export const conditionNumber = (condition: string | number): 1 | 2 | 3 => CONDITIONS[String(condition)] ?? 1;

export const formatCondition = (condition: string | number): string =>
  ({ 1: 'Above', 2: 'Below', 3: 'Equal to' })[conditionNumber(condition)];

/** How the current rate compares with an alert's target. */
export const compareToTarget = (condition: string | number, target: number, current: number | undefined) => {
  if (!current || !target) return null;
  const kind = conditionNumber(condition);
  const gap = (Math.abs(target - current) / target) * 100;
  const met = kind === 1 ? current > target : kind === 2 ? current < target : gap < 0.01;
  return {
    met,
    text: met ? 'Target reached' : `${gap < 0.01 ? '<0.01' : gap.toFixed(2)}% ${target > current ? 'below' : 'above'} target`,
  };
};

/**
 * Formats a date string to a human-readable relative or absolute format
 */
export const formatDate = (dateString: string): string => {
  const date = new Date(dateString);
  const now = new Date();
  const diffMs = now.getTime() - date.getTime();
  const diffMins = Math.floor(diffMs / 60000);
  const diffHours = Math.floor(diffMs / 3600000);
  const diffDays = Math.floor(diffMs / 86400000);

  if (diffMins < 1) return 'Just now';
  if (diffMins < 60) return `${diffMins}m ago`;
  if (diffHours < 24) return `${diffHours}h ago`;
  if (diffDays < 7) return `${diffDays}d ago`;
  
  return date.toLocaleDateString();
};

export const isToday = (dateString: string | null | undefined): boolean =>
  !!dateString && new Date(dateString).toDateString() === new Date().toDateString();
