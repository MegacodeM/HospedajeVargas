import type { SVGProps } from 'react'
type IconName = 'bed' | 'arrow' | 'users' | 'menu' | 'close' | 'pin' | 'mail' | 'phone' | 'user' | 'spark' | 'logout' | 'shield' | 'chevron' | 'home' | 'grid' | 'calendar' | 'search' | 'wifi' | 'bell' | 'info' | 'broom' | 'notification' | 'guestPlus' | 'calendarPlus' | 'card' | 'chart' | 'globe' | 'settings' | 'window'
const paths: Record<IconName, string> = {
  card: 'M2 5h20v14H2zM2 10h20M6 15h4',
  chart: 'M3 3v18h18M7 17V9m5 8V5m5 12v-6',
  globe: 'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0ZM2 12h20M12 2c-6 5-6 15 0 20 6-5 6-15 0-20Z',
  settings: 'm9 3 1-1h4l1 3 3 1 2-1 2 4-2 2v3l2 2-2 3-3-1-2 1-1 3h-4l-1-3-3-1-2 1-2-3 2-2v-3L2 9l2-4 3 1 2-1zM15 12a3 3 0 1 1-6 0 3 3 0 1 1 6 0Z',
  window: 'M3 4h18v16H3zM3 9h18M6 6.5h1m2 0h1',
  broom: 'm14 11 6-8a1.6 1.6 0 0 1 2 2l-7 8M10 10l7 5-2 4-9-6zM6 13l9 6-3 3H3l-1-2zM5 21l3-4m1 5 2-3',
  notification: 'M5 10a7 7 0 0 1 14 0v4l2 4H3l2-4zM9 21a3 3 0 0 0 6 0',
  guestPlus: 'M18 21H2a8 8 0 0 1 16 0ZM10 12a4.5 4.5 0 1 0 0-9 4.5 4.5 0 0 0 0 9ZM20 9v6m-3-3h6',
  calendarPlus: 'M12 21H3V5h17v6M3 10h17M7 3v4m9-4v4m2 7v8m-4-4h8',
  home: 'm3 10 9-8 9 8m-2-1v12h-5v-7h-4v7H5V9',
  grid: 'M3 3h7v7H3zM14 3h7v7h-7zM3 14h7v7H3zM14 14h7v7h-7z',
  calendar: 'M4 5h16v16H4zM4 10h16M8 3v4m8-4v4',
  search: 'M16 16l5 5M18 10a8 8 0 1 1-16 0 8 8 0 1 1 16 0Z',
  wifi: 'M2 8a16 16 0 0 1 20 0M5 12a11 11 0 0 1 14 0M8 16a6 6 0 0 1 8 0M12 20h.01',
  bell: 'M3 17h18M5 15a7 7 0 0 1 14 0M12 6V4m-2 0h4M2 20h20',
  info: 'M22 12a10 10 0 1 1-20 0 10 10 0 1 1 20 0ZM12 11v6m0-10h.01',
  bed: 'M3 18v-7h18v7M3 14h18M5 11V7a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v4M6 18v2m12-2v2M7 11V9h4v2m2 0V9h4v2',
  arrow: 'M5 12h14m-5-5 5 5-5 5', users: 'M16 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2M10.5 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8Zm8-6a4 4 0 0 1 0 7m2 9v-2a4 4 0 0 0-2-3.46',
  menu: 'M4 6h16M4 12h16M4 18h16', close: 'M5 5l14 14M19 5 5 19', pin: 'M20 10c0 5-8 11-8 11S4 15 4 10a8 8 0 1 1 16 0ZM12 12a2 2 0 1 0 0-4 2 2 0 0 0 0 4Z',
  mail: 'M3 6h18v12H3zM3 7l9 6 9-6', phone: 'M6 3h3l2 5-2 2a14 14 0 0 0 5 5l2-2 5 2v3a3 3 0 0 1-3 3C10 20 4 14 3 6a3 3 0 0 1 3-3Z',
  user: 'M20 21a8 8 0 0 0-16 0M12 13a5 5 0 1 0 0-10 5 5 0 0 0 0 10Z', spark: 'M12 3l1.6 5.4L19 10l-5.4 1.6L12 17l-1.6-5.4L5 10l5.4-1.6L12 3ZM19 16l.6 2.4L22 19l-2.4.6L19 22l-.6-2.4L16 19l2.4-.6L19 16Z',
  logout: 'M10 4H4v16h6m4-4 4-4-4-4m4 4H8', shield: 'M12 3 4 6v5c0 5 3.4 8 8 10 4.6-2 8-5 8-10V6l-8-3Z', chevron: 'm9 18 6-6-6-6',
}
export function Icon({ name, ...props }: { name: IconName } & SVGProps<SVGSVGElement>) {
  return <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.7" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true" {...props}><path d={paths[name]} /></svg>
}
