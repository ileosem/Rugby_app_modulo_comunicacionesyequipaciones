export type ProtoIconName =
  | 'home'
  | 'calendar'
  | 'news'
  | 'user'
  | 'card'
  | 'users'
  | 'shirt'
  | 'megaphone'
  | 'bag'
  | 'receipt'
  | 'pin'
  | 'settings'
  | 'bell'
  | 'check'
  | 'x'
  | 'alert'
  | 'info'
  | 'next'
  | 'back';

interface ProtoIconProps {
  name: ProtoIconName;
  className?: string;
}

export function ProtoIcon({ name, className = '' }: ProtoIconProps) {
  return (
    <svg
      className={`ic ${className}`.trim()}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth={1.9}
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      {name === 'home' && (
        <>
          <path d="M3 10.5 12 3l9 7.5" />
          <path d="M5 9.5V21h14V9.5" />
          <path d="M9.5 21v-6h5v6" />
        </>
      )}
      {name === 'calendar' && (
        <>
          <rect x="3" y="4.5" width="18" height="16.5" rx="3" />
          <path d="M3 9.5h18M8 3v3M16 3v3" />
        </>
      )}
      {name === 'news' && (
        <>
          <path d="M5 4h11a2 2 0 0 1 2 2v14H7a2 2 0 0 1-2-2z" />
          <path d="M18 9h2v9a2 2 0 0 1-2 2M8.5 8.5h6M8.5 12h6M8.5 15.5h4" />
        </>
      )}
      {name === 'user' && (
        <>
          <circle cx="12" cy="8" r="4" />
          <path d="M4 21c0-4.2 3.6-7 8-7s8 2.8 8 7" />
        </>
      )}
      {name === 'card' && (
        <>
          <rect x="2.5" y="5" width="19" height="14" rx="3" />
          <path d="M2.5 10h19M6.5 15h4" />
        </>
      )}
      {name === 'users' && (
        <>
          <circle cx="9" cy="8" r="3.5" />
          <path d="M2.5 20c0-3.6 2.9-6 6.5-6s6.5 2.4 6.5 6" />
          <path d="M16 4.7a3.5 3.5 0 0 1 0 6.6M18 14.3c2.2.7 3.5 2.6 3.5 5.7" />
        </>
      )}
      {name === 'shirt' && (
        <path d="M8.5 3 3 6l2 4.5 2.5-1V21h9V9.5l2.5 1L21 6l-5.5-3a3.6 3.6 0 0 1-7 0z" />
      )}
      {name === 'megaphone' && (
        <>
          <path d="M3 10v4a1 1 0 0 0 1 1h3l8 5V4L7 9H4a1 1 0 0 0-1 1z" />
          <path d="M19 9a4 4 0 0 1 0 6" />
        </>
      )}
      {name === 'bag' && (
        <>
          <path d="M5 8h14l-1 12H6z" />
          <path d="M9 8V6.5a3 3 0 0 1 6 0V8" />
        </>
      )}
      {name === 'receipt' && (
        <>
          <path d="M6 3h12v18l-3-2-3 2-3-2-3 2z" />
          <path d="M9 8h6M9 12h6" />
        </>
      )}
      {name === 'pin' && (
        <>
          <path d="M12 21s7-6.2 7-11.5a7 7 0 0 0-14 0C5 14.8 12 21 12 21z" />
          <circle cx="12" cy="9.5" r="2.5" />
        </>
      )}
      {name === 'settings' && (
        <>
          <path d="M4 7h10M18 7h2M4 17h2M10 17h10" />
          <circle cx="16" cy="7" r="2" />
          <circle cx="8" cy="17" r="2" />
        </>
      )}
      {name === 'bell' && (
        <>
          <path d="M6 16V11a6 6 0 0 1 12 0v5l1.5 2h-15z" />
          <path d="M10 21h4" />
        </>
      )}
      {name === 'check' && <path d="m5 12.5 4.5 4.5L19 7.5" />}
      {name === 'x' && <path d="M6 6l12 12M18 6 6 18" />}
      {name === 'alert' && (
        <>
          <path d="M12 3.5 22 20H2z" />
          <path d="M12 10v4.5M12 17.4h.01" />
        </>
      )}
      {name === 'info' && (
        <>
          <circle cx="12" cy="12" r="9" />
          <path d="M12 11v5.5M12 7.6h.01" />
        </>
      )}
      {name === 'next' && <path d="m9 5 7 7-7 7" />}
      {name === 'back' && <path d="m15 5-7 7 7 7" />}
    </svg>
  );
}
