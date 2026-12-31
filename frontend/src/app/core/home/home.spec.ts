import { describe, expect, it } from 'vitest';
import { routes } from '../app.routes';
import { REEL_PLACES, SAMPLE_TOURS } from './tour-reel/sample-tours';

describe('Explorer Home', () => {
  it('opens at the empty path and is loaded only when needed', () => {
    const home = routes.find(({ path }) => path === '');
    expect(home?.loadComponent).toBeTypeOf('function');
  });

  it('stops the reel only at places it contains', () => {
    for (const { place } of SAMPLE_TOURS) expect(REEL_PLACES).toContain(place);
  });
});
