import { Component, input, output } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { describe, expect, it, vi } from 'vitest';
import { Map, type MapPin } from '../../../../shared/ui/map/map';
import { PlayerPositionMap } from './player-position-map';

@Component({ selector: 'app-map', template: '' })
class MapStub {
  readonly pins = input.required<readonly MapPin[]>();
  readonly selectionEnabled = input(false);
  readonly showSelectionPin = input(false);
  readonly locationSelected = output<MapPin>();
}

describe('PlayerPositionMap', () => {
  const point = { latitude: 45.25, longitude: 19.84 };
  const other = { latitude: 45.26, longitude: 19.85 };

  function setup(save: (position: MapPin) => Promise<void>) {
    TestBed.overrideComponent(PlayerPositionMap, {
      remove: { imports: [Map] },
      add: { imports: [MapStub] },
    });
    const fixture = TestBed.createComponent(PlayerPositionMap);
    fixture.componentRef.setInput('savePosition', save);
    fixture.detectChanges();
    const map = fixture.debugElement.query(By.directive(MapStub)).componentInstance as MapStub;
    const saved = vi.fn();
    fixture.componentInstance.saved.subscribe(saved);
    return { fixture, map, saved };
  }

  it('saves the clicked coordinates once while a save is pending', async () => {
    let finish!: () => void;
    const save = vi.fn(
      () =>
        new Promise<void>((resolve) => {
          finish = resolve;
        }),
    );
    const { fixture, map, saved } = setup(save);

    map.locationSelected.emit(point);
    map.locationSelected.emit(other);
    fixture.detectChanges();

    expect(save).toHaveBeenCalledExactlyOnceWith(point);
    expect(map.selectionEnabled()).toBe(false);
    expect(saved).not.toHaveBeenCalled();

    finish();
    await fixture.whenStable();
    fixture.detectChanges();
    expect(saved).toHaveBeenCalledExactlyOnceWith(point);
    expect(fixture.nativeElement.textContent).toContain('Pozicija je sačuvana.');
  });

  it('retains the selected point and retries it after an error', async () => {
    const save = vi.fn<(position: MapPin) => Promise<void>>()
      .mockRejectedValueOnce(new Error('Offline'))
      .mockResolvedValueOnce(undefined);
    const { fixture, map, saved } = setup(save);

    map.locationSelected.emit(point);
    await fixture.whenStable();
    expect(saved).not.toHaveBeenCalled();
    expect(map.pins()).toEqual([point]);
    expect(fixture.nativeElement.querySelector('[role="alert"]').textContent)
      .toContain('Poziciju nije moguće sačuvati.');

    fixture.nativeElement.querySelector('button').click();
    await fixture.whenStable();
    expect(save).toHaveBeenCalledTimes(2);
    expect(save).toHaveBeenLastCalledWith(point);
    expect(saved).toHaveBeenCalledExactlyOnceWith(point);
  });
});
