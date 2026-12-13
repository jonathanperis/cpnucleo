import { afterEach, describe, expect, it, vi } from 'vitest';
import { createAccountClient } from './account-client';

afterEach(() => vi.restoreAllMocks());

describe('account client', () => {
  it('unwraps profile results and submits name and password updates', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(new Response(JSON.stringify({ result: { id: 'u-1', name: 'Ana', login: 'ana@cpnucleo.test' } }), { status: 200 }))
      .mockResolvedValueOnce(new Response(JSON.stringify({ success: true }), { status: 200 }))
      .mockResolvedValueOnce(new Response(JSON.stringify({ success: true }), { status: 200 }));

    const client = createAccountClient('http://example.test/api/');
    await expect(client.getProfile()).resolves.toEqual({ id: 'u-1', name: 'Ana', login: 'ana@cpnucleo.test' });
    await client.updateName('Ana Silva');
    await client.changePassword('Old!1234', 'New!1234');

    expect(fetchMock).toHaveBeenNthCalledWith(1, 'http://example.test/api/me', expect.anything());
    expect(fetchMock.mock.calls[1][0]).toBe('http://example.test/api/me');
    expect(JSON.parse(String(fetchMock.mock.calls[1][1]?.body))).toEqual({ name: 'Ana Silva' });
    expect(fetchMock.mock.calls[2][0]).toBe('http://example.test/api/me/password');
    expect(JSON.parse(String(fetchMock.mock.calls[2][1]?.body))).toEqual({ currentPassword: 'Old!1234', newPassword: 'New!1234' });
  });
});
