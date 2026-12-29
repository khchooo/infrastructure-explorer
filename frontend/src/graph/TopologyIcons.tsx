import { memo } from 'react';

interface TopologyIconProps {
  category?: string;
  objectTypeKey?: string;
  objectKey?: string;
  size?: number;
}

/**
 * Crisp local inline SVG icons for infrastructure categories and object types.
 * Zero two-letter text abbreviations and zero external CDN icon fonts.
 */
export const TopologyIcon = memo(function TopologyIcon({
  category = '',
  objectTypeKey = '',
  objectKey = '',
  size = 16,
}: TopologyIconProps) {
  const cat = category.toLowerCase();
  const type = objectTypeKey.toLowerCase();
  const key = objectKey.toUpperCase();

  // Hardware / GPU / Compute
  if (type === 'hardware' || key.startsWith('HW-') || key.includes('GPU')) {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.9"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <rect x="6" y="6" width="12" height="12" rx="2" />
        <rect x="9.5" y="9.5" width="5" height="5" rx="0.8" />
        <path d="M9 2v4M15 2v4M9 18v4M15 18v4M2 9h4M2 15h4M18 9h4M18 15h4" />
      </svg>
    );
  }

  // Backup / Vault / Archive
  if (cat === 'backup' || key.includes('BACKUP') || key.includes('VAULT')) {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.9"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <path d="M4 7h16v12a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V7Z" />
        <path d="M3 4h18v3H3z" />
        <path d="M9.5 13h5" />
      </svg>
    );
  }

  // Storage / NFS / NVMe / Registry
  if (type === 'storage' || cat === 'storage' || key.startsWith('STO-') || key.includes('NVME')) {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.9"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <rect x="3" y="4" width="18" height="6" rx="1.5" />
        <rect x="3" y="14" width="18" height="6" rx="1.5" />
        <circle cx="7" cy="7" r="0.8" fill="currentColor" />
        <circle cx="7" cy="17" r="0.8" fill="currentColor" />
        <path d="M12 7h5M12 17h5" />
      </svg>
    );
  }

  // Database
  if (type === 'database' || cat === 'data' || key.startsWith('DB-')) {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.9"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <ellipse cx="12" cy="5.5" rx="7.5" ry="3" />
        <path d="M4.5 5.5v13c0 1.66 3.36 3 7.5 3s7.5-1.34 7.5-3v-13" />
        <path d="M4.5 12c0 1.66 3.36 3 7.5 3s7.5-1.34 7.5-3" />
      </svg>
    );
  }

  // Identity / Auth / Security Guardrail
  if (cat === 'auth' || key.includes('AUTH') || key.includes('MFA') || key.includes('GUARDRAIL')) {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.9"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <path d="M12 3 5 6v6c0 4.5 3 7.8 7 9 4-1.2 7-4.5 7-9V6l-7-3Z" />
        <path d="M9.5 12.2 11.3 14l3.5-3.8" />
      </svg>
    );
  }

  // Monitoring / Telemetry
  if (cat === 'monitoring' || key.includes('TELEMETRY') || key.includes('MONITOR')) {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.9"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <path d="M3 12h4l2.5-6 4 12 2.5-6H21" />
      </svg>
    );
  }

  // Replication
  if (cat === 'replication' || key.includes('REPLICAT')) {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.9"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <path d="M4 9h14l-3.5-3.5M20 15H6l3.5 3.5" />
      </svg>
    );
  }

  // Queue / Events
  if (type === 'queue' || cat === 'events' || key.startsWith('QUE-')) {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.9"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <path d="m12 3 8.5 4.8L12 12.6 3.5 7.8 12 3Z" />
        <path d="m3.5 12.4 8.5 4.8 8.5-4.8" />
        <path d="m3.5 16.8 8.5 4.8 8.5-4.8" />
      </svg>
    );
  }

  // Gateway / Network / Proxy / WAF
  if (type === 'gateway' || cat === 'access' || key.startsWith('GW-')) {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.9"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <circle cx="12" cy="12" r="8.5" />
        <path d="M3.5 12h17M12 3.5a13 13 0 0 1 0 17M12 3.5a13 13 0 0 0 0 17" />
      </svg>
    );
  }

  // System / Data Center / Cluster
  if (type === 'system' || key.startsWith('SYS-')) {
    return (
      <svg
        width={size}
        height={size}
        viewBox="0 0 24 24"
        fill="none"
        stroke="currentColor"
        strokeWidth="1.9"
        strokeLinecap="round"
        strokeLinejoin="round"
        aria-hidden="true"
      >
        <rect x="4" y="3" width="16" height="6" rx="1.5" />
        <rect x="4" y="10.5" width="16" height="5" rx="1.5" />
        <rect x="4" y="17" width="16" height="4" rx="1.2" />
        <circle cx="8" cy="6" r="0.7" fill="currentColor" />
        <circle cx="8" cy="13" r="0.7" fill="currentColor" />
      </svg>
    );
  }

  // Application / Service (default)
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.9"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
    >
      <rect x="3.5" y="4.5" width="17" height="15" rx="2.2" />
      <path d="M3.5 9h17" />
      <path d="M8.5 13.5h7M8.5 16.5h4.5" />
    </svg>
  );
});
