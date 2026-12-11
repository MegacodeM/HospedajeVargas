import type { SVGProps } from 'react'
type IconName = 'bed' | 'arrow' | 'users' | 'menu' | 'close' | 'pin' | 'mail' | 'phone' | 'user' | 'spark' | 'logout' | 'shield' | 'chevron'
const paths: Record<IconName, string> = {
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
