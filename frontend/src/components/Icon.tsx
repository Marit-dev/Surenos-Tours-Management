const paths = {
  wallet: 'M3 6h17v15H3ZM3 6V3h14v3M15 11h7v6h-7ZM18 14h.01',
  folder: 'M3 6V3h7l3 3h8v15H3Z',
  moneyIn: 'M19 5 5 19M5 9v10h10M3 3h5M21 21h-5',
  moneyOut: 'M5 19 19 5M9 5h10v10M3 3h5M21 21h-5',
  vehicle: 'M3 6h18v12H3ZM6 6V3h12v3M3 11h18M7 14h.01M17 14h.01M6 18v3M18 18v3',
  home: 'M3 10 12 3l9 7M5 9v12h5v-7h4v7h5V9',
  users: 'M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2M16 3a4 4 0 0 1 0 8M22 21v-2a4 4 0 0 0-3-3.87',
  user: 'M20 21v-2a7 7 0 0 0-14 0v2',
  shield: 'M12 3 3 7v5c0 5 9 9 9 9s9-4 9-9V7l-9-4ZM8 12l3 3 5-6',
  lock: 'M6 11h12v10H6ZM8 11V7a4 4 0 0 1 8 0v4',
  logout: 'M9 5H4v14h5M14 8l4 4-4 4M8 12h10',
  plus: 'M12 5v14M5 12h14',
  search: 'm21 21-5-5',
  edit: 'm16 3 5 5-12 12-6 1 1-6L16 3ZM14 5l5 5',
  eye: 'M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12Z',
  eyeOff: 'm3 3 18 18M10.6 5.1A11.2 11.2 0 0 1 12 5c6 0 10 7 10 7a18 18 0 0 1-3.3 4M6.1 6.1A21 21 0 0 0 2 12s4 7 10 7c1.9 0 3.6-.7 5.1-1.7',
  close: 'm6 6 12 12M6 18 18 6',
  chevron: 'm9 5 7 7-7 7',
  down: 'm6 9 6 6 6-6',
  check: 'm5 12 4 4L19 6',
  alert: 'M12 8v5m0 4v.01M12 3 2 21h20L12 3Z',
  menu: 'M3 6h18M3 12h18M3 18h18',
  globe: 'M21 12a9 9 0 1 1-18 0 9 9 0 0 1 18 0ZM3 12h18M12 3a18 18 0 0 1 0 18 18 18 0 0 1 0-18Z',
  mail: 'M3 5h18v14H3Zm0 0 9 8 9-8',
  refresh: 'M20 7v5h-5M4 17v-5h5M5 7a8 8 0 0 1 13-2l2 2M4 17l2 2a8 8 0 0 0 13-2',
  calendar: 'M4 5h16v16H4ZM8 3v4M16 3v4M4 10h16',
  settings: 'M4 7h16M4 17h16M8 4v6M16 14v6',
  back: 'm14 5-7 7 7 7',
} as const

export type IconName = keyof typeof paths

export function Icon({ name, className = '' }: { name: IconName; className?: string }) {
  return <svg className={'icon ' + className} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
    <path d={paths[name]} />
    {name === 'users' && <circle cx="9" cy="7" r="4" />}
    {name === 'user' && <circle cx="13" cy="7" r="4" />}
    {name === 'search' && <circle cx="10" cy="10" r="6" />}
    {name === 'eye' && <circle cx="12" cy="12" r="3" />}
  </svg>
}
