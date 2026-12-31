import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { apiGet, AUTH_LOST_EVENT, ensureFreshSession } from '@/lib/api/http'
import { tokenStore, type AuthTokens } from '@/lib/api/tokenStore'

const tokens = (accessToken: string): AuthTokens => ({
  accessToken,
  refreshToken: `refresh-of-${accessToken}`,
  expiresIn: 1,
  refreshTokenExpiresIn: 1,
  issuedAt: 0,
  userId: 1,
  userName: 'ada',
  userType: 1 as AuthTokens['userType'],
})

const json = (status: number, body: unknown) => new Response(JSON.stringify(body), { status })
const expired = () => json(419, { isSuccess: false, messages: [{ key: 'SessionTimeout', message: 'Expired' }] })
const isRefresh = (url: unknown) => String(url).includes('/Account/login/refresh')

describe('session renewal', () => {
  const onLost = vi.fn()

  beforeEach(() => {
    onLost.mockReset()
    tokenStore.set(tokens('old'))
    window.addEventListener(AUTH_LOST_EVENT, onLost)
  })

  afterEach(() => {
    window.removeEventListener(AUTH_LOST_EVENT, onLost)
    tokenStore.clear()
    vi.unstubAllGlobals()
  })

  const respondToRefresh = (refresh: () => Promise<Response>) => {
    const fetchMock = vi.fn((url: string, init: RequestInit) => {
      if (isRefresh(url)) {
        return refresh()
      }
      const sent = (init.headers as Record<string, string>)['Authorization']
      return Promise.resolve(sent === 'Bearer old' ? expired() : json(200, { isSuccess: true, data: 'ok' }))
    })
    vi.stubGlobal('fetch', fetchMock)
    return fetchMock
  }

  it('renews the session once and repeats the requests', async () => {
    const fetchMock = respondToRefresh(() =>
      Promise.resolve(json(200, { isSuccess: true, data: { id: 1, token: { accessToken: 'new', refreshToken: 'r2' } } })),
    )

    await expect(Promise.all([apiGet('/a'), apiGet('/b')])).resolves.toEqual(['ok', 'ok'])
    expect(fetchMock.mock.calls.filter(([url]) => isRefresh(url))).toHaveLength(1)
    expect(tokenStore.get()?.accessToken).toBe('new')
  })

  it.each([
    ['the connection is cut', () => Promise.reject(new TypeError('Failed to fetch'))],
    ['the API answers 500', () => Promise.resolve(json(500, { isSuccess: false }))],
    ['a proxy answers with a page', () => Promise.resolve(new Response('<html></html>', { status: 502 }))],
    ['a proxy has no route during a deploy', () => Promise.resolve(new Response('404 page not found', { status: 404 }))],
  ])('keeps the session when %s', async (_, refresh) => {
    respondToRefresh(refresh)

    await expect(apiGet('/a')).rejects.toMatchObject({ statusCode: 503 })
    expect(tokenStore.get()?.accessToken).toBe('old')
    expect(onLost).not.toHaveBeenCalled()
  })

  it('signs out when the API refuses the renewal', async () => {
    respondToRefresh(() => Promise.resolve(json(401, { isSuccess: false, messages: [{ key: 'Unauthorized', message: 'No' }] })))

    await expect(apiGet('/a')).rejects.toMatchObject({ statusCode: 419 })
    expect(tokenStore.get()).toBeNull()
    expect(onLost).toHaveBeenCalledOnce()
  })

  it('keeps the session when the renewal before an anonymous call gets no answer', async () => {
    respondToRefresh(() => Promise.reject(new TypeError('Failed to fetch')))

    await expect(ensureFreshSession()).rejects.toMatchObject({ statusCode: 503 })
    expect(tokenStore.get()?.accessToken).toBe('old')
    expect(onLost).not.toHaveBeenCalled()
  })

  it('signs out when the API refuses the renewal before an anonymous call', async () => {
    respondToRefresh(() => Promise.resolve(json(401, { isSuccess: false, messages: [{ key: 'Unauthorized', message: 'No' }] })))

    await ensureFreshSession()
    expect(tokenStore.get()).toBeNull()
    expect(onLost).toHaveBeenCalledOnce()
  })

  it('uses the token another tab has just renewed', async () => {
    const fetchMock = respondToRefresh(() => Promise.reject(new Error('must not be called')))
    vi.stubGlobal('navigator', {
      language: 'en-US',
      locks: {
        request: (_: string, run: () => Promise<unknown>) => {
          tokenStore.set(tokens('from-other-tab'))
          return run()
        },
      },
    })

    await expect(apiGet('/a')).resolves.toBe('ok')
    expect(fetchMock.mock.calls.some(([url]) => isRefresh(url))).toBe(false)
  })
})
