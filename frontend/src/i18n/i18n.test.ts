import { describe, expect, it } from 'vitest';
import { SUPPORTED_LOCALES, TRANSLATIONS } from './locales';
import { enCatalog } from './translations/en';
import { hyCatalog } from './translations/hy';
import { ruCatalog } from './translations/ru';

function flattenKeys(obj: Record<string, Record<string, string>>): string[] {
  const keys: string[] = [];
  for (const [section, entries] of Object.entries(obj)) {
    for (const key of Object.keys(entries)) {
      keys.push(`${section}.${key}`);
    }
  }
  return keys.sort();
}

function allValues(obj: Record<string, Record<string, string>>): string[] {
  return Object.values(obj).flatMap((section) => Object.values(section));
}

describe('EN / HY / RU translation catalogs (NFR-13)', () => {
  it('supports en, hy, and ru with identical section and key parity', () => {
    expect(SUPPORTED_LOCALES.map((l) => l.code)).toEqual(['en', 'hy', 'ru']);

    const enKeys = flattenKeys(enCatalog);
    const hyKeys = flattenKeys(hyCatalog);
    const ruKeys = flattenKeys(ruCatalog);

    expect(enKeys.length).toBeGreaterThan(100);
    expect(hyKeys).toEqual(enKeys);
    expect(ruKeys).toEqual(enKeys);
  });

  it('has zero empty or whitespace-only values across all locales', () => {
    for (const locale of SUPPORTED_LOCALES) {
      const values = allValues(TRANSLATIONS[locale.code]);
      for (const value of values) {
        expect(value.trim().length).toBeGreaterThan(0);
      }
    }
  });

  it('uses native Armenian script in hy and Cyrillic script in ru', () => {
    const hyJoined = allValues(hyCatalog).join(' ');
    const ruJoined = allValues(ruCatalog).join(' ');
    expect(/[\u0530-\u058F]/.test(hyJoined)).toBe(true);
    expect(/[\u0400-\u04FF]/.test(ruJoined)).toBe(true);
  });

  it('never introduces a default Healthy operational status badge in any locale', () => {
    const forbidden = /\bhealthy\b|առողջ|здоров/i;
    for (const locale of SUPPORTED_LOCALES) {
      for (const value of allValues(TRANSLATIONS[locale.code])) {
        expect(forbidden.test(value)).toBe(false);
      }
    }
  });
});
