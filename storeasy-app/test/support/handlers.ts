import { HttpResponse, http, type HttpHandler } from 'msw'
import { UserType } from '@/lib/api/types'
import { asset, loginResponse } from './factories'
import { preReviewRow } from './preReview'
import { testState } from './state'

const BASE = '*/api/v1.0'

/** The id POST register answers. */
export const TEST_NEW_USER_ID = 42

/** The presigned storage the asset handlers point at; tests answer its PUTs themselves. */
export const STORAGE_URL = 'https://storage.test/bucket'

/** The API's success envelope (Response<T>), camelCase on the wire like the real API. */
export function envelope<T>(data: T, statusCode = 200) {
  return { IsSuccess: true, StatusCode: statusCode, Messages: [], Data: data }
}

/** The paged list envelope (ListResponse<T>), what apiPatchList reads. */
export function listEnvelope<T>(data: T[], page = 1, total = data.length, pageCount = 1) {
  return {
    IsSuccess: true,
    StatusCode: 200,
    Messages: [],
    Data: data,
    CurrentPageNumber: page,
    TotalPageCount: pageCount,
    TotalDataCount: total,
  }
}

/** The failure envelope with a real HTTP status, exactly as the backend answers: a key, a localized message, the status. */
export function errorResponse(key: string, message: string, status = 400, headers?: Record<string, string>) {
  return HttpResponse.json(
    { IsSuccess: false, StatusCode: status, Messages: [{ Key: key, Message: message, Type: 3 }], Data: null },
    { status, headers },
  )
}

async function readBody(request: Request): Promise<unknown> {
  const text = await request.text().catch(() => '')
  if (!text) {
    return null
  }
  try {
    return JSON.parse(text)
  } catch {
    return text
  }
}

type Method = 'get' | 'post' | 'put' | 'patch' | 'delete'
type Resolver = (args: { request: Request; url: URL; body: unknown }) => Response | Promise<Response>

/**
 * Registers one endpoint and records every call into testState.requests, so a test asserts what the app sent without a
 * handler of its own. Tests that need a different answer keep the recording: server.use(endpoint('post', '/x', ...)).
 */
export function endpoint(method: Method, path: string, resolver: Resolver): HttpHandler {
  return http[method](`${BASE}${path}`, async ({ request }) => {
    const url = new URL(request.url)
    const body = method === 'get' ? null : await readBody(request.clone())
    testState.requests.push({
      method: method.toUpperCase(),
      path: url.pathname.replace(/^.*\/api\/v1\.0/, ''),
      body,
      query: Object.fromEntries(url.searchParams),
      headers: Object.fromEntries(request.headers),
    })
    return resolver({ request, url, body })
  })
}

const json = (data: unknown) => HttpResponse.json(data as Record<string, unknown>)

/**
 * Default answers for every endpoint in src/lib/api/endpoints.ts; method, path and envelope mirror the API controllers.
 * The data comes from testState. apiContract.test.ts fails when an endpoint the app calls has no handler here.
 */
export const defaultHandlers: HttpHandler[] = [
  // ---- account ------------------------------------------------------------
  endpoint('post', '/Account/login', ({ body }) => {
    const credentials = body as { Password?: string } | null
    if (credentials?.Password === 'wrong-password') {
      return errorResponse('Unauthorized', 'E-posta veya şifre hatalı.', 401)
    }
    return json(envelope(loginResponse()))
  }),
  endpoint('post', '/Account/login/refresh', () => json(envelope(loginResponse()))),
  endpoint('post', '/Account/logout', () => json(envelope(null))),
  endpoint('get', '/Account/detail', () => json(envelope(testState.account))),
  endpoint('put', '/Account/password/change', () => json(envelope(null))),
  endpoint('post', '/Account/login/google/start', () =>
    json(envelope({ AuthorizationUrl: 'https://accounts.google.test/o/oauth2/v2/auth?state=google-state', State: 'google-state' })),
  ),
  endpoint('post', '/Account/login/google', ({ body }) => {
    const input = body as { State?: string } | null
    if (input?.State === 'used-state') {
      return errorResponse('GoogleSignInStateInvalid', 'Google ile giriş isteği geçersiz ya da süresi dolmuş.', 400)
    }
    return json(envelope(loginResponse()))
  }),
  endpoint('put', '/Account/profile', () => json(envelope(testState.account.Id))),
  endpoint('put', '/Account/tour-prompt-seen', () => {
    testState.account = { ...testState.account, TourPromptSeenDate: testState.account.TourPromptSeenDate ?? '2026-11-21T09:00:00Z' }
    return json(envelope(testState.account.Id))
  }),
  endpoint('get', '/Account/sessions', () => json(envelope(testState.sessions))),
  endpoint('delete', '/Account/session', ({ body }) => json(envelope((body as { Id: number }).Id))),
  endpoint('delete', '/Account/sessions/others', () => json(envelope(testState.sessions.filter((session) => !session.IsCurrent).length))),
  endpoint('get', '/Account/push/subscriptions', () => json(envelope(testState.pushSubscriptions))),
  endpoint('post', '/Account/push/subscription', () => json(envelope(91))),
  endpoint('delete', '/Account/push/subscription', () => json(envelope(91))),
  endpoint('post', '/Account/push/test', () => json(envelope(testState.pushSubscriptions.length))),

  // ---- system -------------------------------------------------------------
  endpoint('get', '/System/public-settings', () => json(envelope(testState.publicSettings))),
  // The first run setup of a single team instance signs the new administrator in.
  endpoint('post', '/System/setup', () => json(envelope(loginResponse({ UserType: UserType.Manager })))),
  endpoint('get', '/System/feature-flags', () => json(envelope(testState.featureFlags))),

  // ---- account: registration and recovery ---------------------------------
  endpoint('post', '/Account/register', () => json(envelope(TEST_NEW_USER_ID))),
  endpoint('post', '/Account/email/verify', () => json(envelope(null))),
  endpoint('post', '/Account/email/verify/resend', () => json(envelope(null))),
  endpoint('post', '/Account/password/forgot', () => json(envelope(null))),
  endpoint('post', '/Account/password/reset', () => json(envelope(null))),

  // ---- organizations ------------------------------------------------------
  endpoint('get', '/Organizations/mine', () => json(envelope(testState.organizations))),
  endpoint('post', '/Organizations/organization', () => json(envelope(42))),
  endpoint('put', '/Organizations/organization', () => json(envelope(testState.organizations[0]?.Id ?? 0))),
  endpoint('post', '/Organizations/logo/upload', () =>
    json(envelope({ AssetId: 601, UploadUrl: `${STORAGE_URL}/logo`, PartSize: null, Parts: [], ExpiryDate: '2026-11-18T11:00:00Z' })),
  ),
  endpoint('put', '/Organizations/logo', () => json(envelope(`${STORAGE_URL}/org/7/logo/new.png`))),
  endpoint('delete', '/Organizations/logo', () => json(envelope(testState.organizations[0]?.Id ?? 0))),
  endpoint('get', '/Organizations/members', () => json(envelope(testState.members))),
  endpoint('post', '/Organizations/invitation', ({ body }) =>
    json(envelope({ Id: 77, Token: `token-for-${(body as { Email?: string }).Email}`, ExpiryDate: '2026-11-25T12:00:00Z' })),
  ),
  endpoint('delete', '/Organizations/invitation', () => json(envelope(31))),
  endpoint('get', '/Organizations/invitation/preview', () =>
    testState.invitationPreview
      ? json(envelope(testState.invitationPreview))
      : errorResponse('InvitationInvalid', 'Davet bulunamadı.', 404),
  ),
  endpoint('get', '/Organizations/roles', () => json(envelope(testState.orgRoles))),
  endpoint('post', '/Organizations/role', () => json(envelope(14))),
  endpoint('put', '/Organizations/role', ({ body }) => json(envelope((body as { RoleId: number }).RoleId))),
  endpoint('delete', '/Organizations/role', ({ body }) => json(envelope((body as { RoleId: number }).RoleId))),
  endpoint('get', '/Organizations/settings', () => json(envelope(testState.orgSettings))),
  endpoint('put', '/Organizations/settings', () => json(envelope(testState.organizations[0]?.Id ?? 0))),
  endpoint('get', '/Organizations/ai-settings', () => json(envelope(testState.aiSettings))),
  endpoint('put', '/Organizations/ai-settings/key', ({ body }) => {
    const key = (body as { ApiKey: string }).ApiKey
    if (key.includes('rejected')) {
      return errorResponse('AiKeyRejected', 'Anthropic API anahtarını reddetti.', 409)
    }
    testState.aiSettings = {
      HasApiKey: true,
      ApiKeyLastFour: key.slice(-4),
      ApiKeySetDate: '2026-11-19T10:00:00Z',
      ApiKeySetByUserName: 'Test Kullanıcı',
      Model: 'claude-haiku-5-5',
    }
    return json(envelope({ ...testState.aiSettings, ApiKeyVerified: !key.includes('offline') }))
  }),
  endpoint('put', '/Organizations/ai-settings/models', ({ body }) => {
    if (!testState.aiSettings.HasApiKey) {
      return errorResponse('AiKeyNotSet', 'Bu organizasyon için Anthropic API anahtarı girilmemiş.', 409)
    }
    const input = body as { ReplyDraftModel?: string | null; PreReviewModel?: string | null }
    testState.aiSettings = {
      ...testState.aiSettings,
      ReplyDraftModel: input.ReplyDraftModel ?? testState.aiSettings.ReplyDraftModel,
      PreReviewModel: input.PreReviewModel ?? testState.aiSettings.PreReviewModel,
    }
    testState.aiSettings.Model = testState.aiSettings.ReplyDraftModel
    return json(envelope(testState.aiSettings))
  }),
  endpoint('get', '/pre-reviews', ({ url }) =>
    json(
      envelope(
        testState.preReviews
          .filter(
            (report) => String(report.AppId) === url.searchParams.get('AppId') && String(report.Store) === url.searchParams.get('Store'),
          )
          .map(preReviewRow),
      ),
    ),
  ),
  endpoint('get', '/pre-reviews/pre-review', ({ url }) => {
    const report = testState.preReviews.find((item) => String(item.Id) === url.searchParams.get('Id'))
    return report ? json(envelope(report)) : errorResponse('PreReviewNotFound', 'Ön inceleme bulunamadı.', 404)
  }),
  endpoint('post', '/pre-reviews/pre-review', ({ body }) => {
    if (!testState.aiSettings.HasApiKey) {
      return errorResponse('AiKeyNotSet', 'Bu organizasyon için Anthropic API anahtarı girilmemiş.', 409)
    }
    const input = body as { AppId: number; Store: 1 | 2 | 3 }
    const finished = { ...testState.nextPreReview, AppId: input.AppId, Store: input.Store }
    // The job "runs" at once: the start answers Queued, the next read finds the report.
    testState.preReviews = [finished, ...testState.preReviews]
    return json(
      envelope({ ...finished, Status: 1, Verdict: null, ApprovalLikelihood: null, Summary: null, Findings: [], CompletedDate: null }),
    )
  }),
  endpoint('delete', '/Organizations/ai-settings/key', () => {
    testState.aiSettings = { HasApiKey: false, Model: 'claude-haiku-5-5' }
    return json(envelope(testState.organizations[0]?.Id ?? 0))
  }),
  endpoint('post', '/Reviews/reply-draft/generate', ({ body }) =>
    testState.aiSettings.HasApiKey
      ? json(
          envelope({
            ReviewId: (body as { ReviewId: number }).ReviewId,
            Body: testState.aiDraft,
            Shortened: false,
            Model: 'claude-haiku-5-5',
          }),
        )
      : errorResponse('AiKeyNotSet', 'Bu organizasyon için Anthropic API anahtarı girilmemiş.', 409),
  ),
  endpoint('post', '/Organizations/invitation/accept', () => json(envelope(8))),
  endpoint('put', '/Organizations/member/role', () => json(envelope(2))),
  endpoint('delete', '/Organizations/member', () => json(envelope(2))),
  endpoint('patch', '/Organizations/audit-logs', () => json(listEnvelope(testState.auditLogs))),

  // ---- store connections --------------------------------------------------
  endpoint('get', '/StoreConnections', () => json(envelope(testState.connections))),
  endpoint('post', '/StoreConnections/connection', () => json(envelope(55))),
  endpoint('post', '/StoreConnections/connection/verify', ({ body }) => {
    const id = (body as { ConnectionId: number }).ConnectionId
    const known = testState.connections.find((item) => item.Id === id) ?? { ...testState.connections[0], Id: id }
    return json(envelope({ ...known, Status: 2, LastVerifiedDate: '2026-11-18T10:00:00Z' }))
  }),
  endpoint('put', '/StoreConnections/connection', ({ body }) => {
    const input = body as { ConnectionId: number; Name: string; Icon: string | null }
    const known = testState.connections.find((item) => item.Id === input.ConnectionId) ?? {
      ...testState.connections[0],
      Id: input.ConnectionId,
    }
    return json(envelope({ ...known, Name: input.Name, Icon: input.Icon }))
  }),
  endpoint('put', '/StoreConnections/connection/key', ({ body }) => {
    const input = body as { ConnectionId: number; Secret: string }
    const known = testState.connections.find((item) => item.Id === input.ConnectionId) ?? {
      ...testState.connections[0],
      Id: input.ConnectionId,
    }
    const secret = JSON.parse(input.Secret) as Record<string, string>
    const fingerprint = secret.keyId
      ? { KeyId: secret.keyId, IssuerIdSuffix: secret.issuerId.slice(-4) }
      : { ServiceAccountEmail: secret.client_email, ProjectId: secret.project_id }
    return json(envelope({ ...known, Fingerprint: fingerprint, Status: 2, LastVerifiedDate: '2026-11-18T10:00:00Z' }))
  }),
  endpoint('delete', '/StoreConnections/connection', () => json(envelope(11))),

  // ---- apps and builds ----------------------------------------------------
  endpoint('patch', '/Apps', ({ body }) => {
    const {
      Store: store,
      Hidden: hidden,
      IncludeHidden: includeHidden,
    } = (body ?? {}) as { Store?: number; Hidden?: boolean; IncludeHidden?: boolean }
    const visible = testState.apps.filter((item) => includeHidden || !!item.HiddenDate === !!hidden)
    return json(listEnvelope(store ? visible.filter((item) => item.Stores?.some((record) => record.Store === store)) : visible))
  }),
  endpoint('delete', '/Apps/app', ({ body }) => json(envelope((body as { AppId: number }).AppId))),
  endpoint('post', '/Apps/app/hidden', ({ body }) => json(envelope((body as { AppId: number }).AppId))),
  endpoint('post', '/Apps/app/alerts-muted', ({ body }) => json(envelope((body as { AppId: number }).AppId))),
  endpoint('post', '/Apps/app/order', ({ body }) => {
    // The listed apps come first in the asked order, so the list read after the change follows it.
    const ids = (body as { AppIds: number[] }).AppIds
    const placed = ids.flatMap((id) => testState.apps.filter((item) => item.Id === id))
    testState.apps = [...placed, ...testState.apps.filter((item) => !ids.includes(item.Id))]
    return json(envelope(ids.length))
  }),
  endpoint('get', '/Apps/app', ({ url }) =>
    Number(url.searchParams.get('AppId')) === testState.appDetail.Id
      ? json(envelope(testState.appDetail))
      : errorResponse('AppNotFound', 'Uygulama bulunamadı.', 404),
  ),
  endpoint('post', '/Apps/google', () => json(envelope({ AppId: 103, StoreAppId: 230, JobId: 48400 }))),
  endpoint('post', '/Apps/app/link', ({ body }) => json(envelope((body as { AppId: number }).AppId))),
  endpoint('post', '/Apps/app/unlink', () => json(envelope(104))),
  endpoint('post', '/Apps/sync', () => json(envelope(testState.syncJobIds))),

  // ---- store jobs ---------------------------------------------------------
  endpoint('patch', '/StoreJobs', () => json(listEnvelope(testState.jobs))),
  endpoint('get', '/StoreJobs/job', ({ url }) =>
    Number(url.searchParams.get('JobId')) === testState.jobDetail.Id
      ? json(envelope(testState.jobDetail))
      : errorResponse('StoreJobNotFound', 'İş bulunamadı.', 404),
  ),
  endpoint('post', '/StoreJobs/job/cancel', () => json(envelope(5))),
  endpoint('get', '/StoreJobs/board', () => json(envelope(testState.board))),

  // ---- assets -------------------------------------------------------------
  endpoint('post', '/Assets/upload', () =>
    json(envelope({ AssetId: 501, UploadUrl: `${STORAGE_URL}/single`, PartSize: null, Parts: [], ExpiryDate: '2026-11-18T11:00:00Z' })),
  ),
  endpoint('post', '/Assets/asset/complete', () => json(envelope(asset()))),
  endpoint('get', '/Builds/download-url', ({ url }) =>
    json(
      envelope({
        BuildId: Number(url.searchParams.get('BuildId')),
        SessionId: 77,
        Url: `${STORAGE_URL}/halka-2.3.0-412.ipa`,
        ExpiryDate: '2026-11-18T11:00:00Z',
        FileName: 'halka-2.3.0-412.ipa',
        Size: 1024,
        Sha256: 'a'.repeat(64),
      }),
    ),
  ),
  endpoint('get', '/Assets/asset/download-url', () =>
    json(envelope({ Url: `${STORAGE_URL}/download`, ExpiryDate: '2026-11-18T11:00:00Z' })),
  ),
]

/**
 * Endpoints of the feature screens the shell itself calls on every page (the notification bell), answered empty by
 * default; test/support/phase4.ts answers them with data. Kept apart from defaultHandlers, which mirror endpoints.ts. The
 * connections page also shows the Expo connection section (test/support/eas.ts answers the EAS screens with data). The
 * home route is the dashboard and every app's store performance tab shows its revenue, so those reads answer an empty
 * organization by default (test/support/dashboard.ts answers them with data).
 */
const NO_FIGURE = { Value: null, Previous: null, Change: null }

export const shellHandlers: HttpHandler[] = [
  endpoint('get', '/dashboard/summary', () =>
    json(
      envelope({
        From: '2026-11-01',
        To: '2026-11-30',
        PreviousFrom: '2026-10-02',
        PreviousTo: '2026-10-31',
        Currency: 'USD',
        Revenue: NO_FIGURE,
        Units: NO_FIGURE,
        Downloads: NO_FIGURE,
        PageViews: NO_FIGURE,
        Conversion: NO_FIGURE,
        AverageRating: NO_FIGURE,
        NewReviews: NO_FIGURE,
        RevenueCat: null,
        Subscriptions: null,
        RevenueEstimated: false,
        Unconverted: [],
        HasRevenueSource: false,
        Daily: [],
        Apps: [],
        Attention: [],
      }),
    ),
  ),
  endpoint('get', '/dashboard/revenue', () =>
    json(
      envelope({
        From: '2026-11-01',
        To: '2026-11-30',
        Currency: 'USD',
        Proceeds: 0,
        PreviousProceeds: 0,
        ProceedsChange: null,
        Sales: 0,
        Units: 0,
        Estimated: false,
        Unconverted: [],
        Daily: [],
        ByCountry: [],
        ByProductType: [],
        ByApp: [],
        ByStore: [],
        PreviousByApp: [],
        PreviousUnits: 0,
        RevenueCat: null,
        RevenueCatByApp: {},
        Subscriptions: null,
        SubscriptionsByApp: {},
      }),
    ),
  ),
  endpoint('get', '/dashboard/revenue/sources', () =>
    json(
      envelope({
        ReportingCurrency: 'USD',
        ReportingCurrencies: ['USD', 'EUR', 'TRY'],
        Feeds: [],
        RevenueCat: null,
        RevenueCatConnections: [],
        RevenueCatLinks: [],
        RatesDate: null,
      }),
    ),
  ),
  endpoint('get', '/eas/connection', () => json(envelope(null))),
  endpoint('patch', '/Account/notifications', () => json(listEnvelope([]))),
  endpoint('put', '/Account/notifications/seen', () => json(envelope(null))),
  endpoint('delete', '/Account/notifications', () => json(envelope(null))),
]
