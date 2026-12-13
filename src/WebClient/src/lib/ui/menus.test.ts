// @vitest-environment jsdom
import { afterEach, describe, expect, it } from 'vitest';
import { installMenuBehavior } from './menus';

afterEach(() => { document.body.replaceChildren(); });

describe('menu popover behavior', () => {
  it('closes on outside click, Escape with focus return, and when another menu opens', () => {
    installMenuBehavior();
    document.body.innerHTML = `
      <details class="menu" data-one><summary>One</summary><button type="button" data-item>Action</button></details>
      <details class="menu" data-two><summary>Two</summary></details>
      <button type="button" data-outside>Outside</button>
    `;
    const one = document.querySelector<HTMLDetailsElement>('[data-one]')!;
    const two = document.querySelector<HTMLDetailsElement>('[data-two]')!;
    const item = document.querySelector<HTMLButtonElement>('[data-item]')!;

    one.open = true;
    two.open = true;
    two.dispatchEvent(new Event('toggle'));
    expect(one.open).toBe(false);

    two.open = false;
    one.open = true;
    item.focus();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }));
    expect(one.open).toBe(false);
    expect(document.activeElement).toBe(one.querySelector('summary'));

    one.open = true;
    document.querySelector<HTMLButtonElement>('[data-outside]')!.click();
    expect(one.open).toBe(false);
  });
});
