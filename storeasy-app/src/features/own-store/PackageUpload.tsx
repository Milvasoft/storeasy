import { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { FileDrop } from '@/components/ui/FileDrop'
import { Progress } from '@/components/ui/Progress'
import { Button, Spinner } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { UploadAbortedError } from '@/lib/assets/upload'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { showToast } from '@/lib/toast/toast'
import { intakeApi, intakeKeys } from '@/features/intake/api'
import { ArtifactSessionStatus } from '@/features/intake/types'
import { uploadArtifact } from '@/features/intake/upload'
import { ownStoreKeys } from './api'
import { useOwnStoreText } from './i18n'

const DEFAULT_MAX_BYTES = 4 * 1024 * 1024 * 1024
const POLL_MS = 2500

const FINAL: readonly ArtifactSessionStatus[] = [
  ArtifactSessionStatus.Held,
  ArtifactSessionStatus.Delivered,
  ArtifactSessionStatus.Rejected,
  ArtifactSessionStatus.Failed,
  ArtifactSessionStatus.Duplicate,
]

type UploadState =
  | { kind: 'idle'; error: string | null }
  | { kind: 'hashing'; file: File }
  | { kind: 'uploading'; file: File; loaded: number; total: number }
  | { kind: 'failed'; file: File; message: string }
  // settled: the checks ended and the lists were read again.
  | { kind: 'checking'; fileName: string; sessionId: number; settled: boolean }

/**
 * Uploads an APK for an app of the own store and follows its checks. A package that passed appears among the ones ready to
 * publish; one that did not says so here, with the way to its findings.
 */
export function PackageUpload({
  organizationId,
  appId,
  knownSessionIds,
}: {
  organizationId: number
  appId: number
  // The packages the app already lists, ready or published.
  knownSessionIds: number[]
}) {
  const t = useOwnStoreText()
  const { t: base } = useI18n()
  const format = useFormat()
  const queryClient = useQueryClient()
  const [state, setState] = useState<UploadState>({ kind: 'idle', error: null })
  const controller = useRef<AbortController | null>(null)
  const settings = useQuery({ queryKey: intakeKeys.settings(organizationId), queryFn: () => intakeApi.settings(organizationId) })
  const maxBytes = settings.data?.MaxArtifactBytes ?? DEFAULT_MAX_BYTES
  const sessionId = state.kind === 'checking' ? state.sessionId : null
  const session = useQuery({
    queryKey: ['own-store-upload', organizationId, sessionId],
    queryFn: () => intakeApi.session(organizationId, sessionId as number),
    enabled: sessionId !== null,
    refetchInterval: (query) => (query.state.data && FINAL.includes(query.state.data.Status) ? false : POLL_MS),
  })
  const status = session.data?.Status
  const finished = status !== undefined && FINAL.includes(status)
  const listed = sessionId !== null && knownSessionIds.includes(sessionId)

  useEffect(() => () => controller.current?.abort(), [])

  // The checks ended: once the lists are read again, they show the package if it can be published.
  useEffect(() => {
    if (!finished) {
      return
    }
    let active = true
    void queryClient.invalidateQueries({ queryKey: ownStoreKeys.all }).then(() => {
      if (active) {
        setState((current) => (current.kind === 'checking' ? { ...current, settled: true } : current))
      }
    })
    return () => {
      active = false
    }
  }, [finished, queryClient])

  useEffect(() => {
    if (listed) {
      setState({ kind: 'idle', error: null })
    }
  }, [listed])

  const start = async (file: File) => {
    const abort = new AbortController()
    controller.current = abort
    setState({ kind: 'hashing', file })
    try {
      // Held: read and checked, then it waits here instead of going to another store.
      const result = await uploadArtifact(organizationId, appId, file, {
        hold: true,
        signal: abort.signal,
        onHashed: () => setState({ kind: 'uploading', file, loaded: 0, total: file.size }),
        onProgress: ({ loaded, total }) => setState({ kind: 'uploading', file, loaded, total }),
      })
      if (result.duplicate) {
        showToast(t.detail.duplicate, 'info')
      }
      setState({ kind: 'checking', fileName: file.name, sessionId: result.originalSessionId ?? result.sessionId, settled: false })
    } catch (error) {
      if (error instanceof UploadAbortedError) {
        setState({ kind: 'idle', error: null })
      } else {
        setState({ kind: 'failed', file, message: apiErrorMessage(error, t.detail.uploadFailed) })
      }
    } finally {
      controller.current = null
    }
  }

  if (state.kind === 'hashing') {
    return (
      <div className="drop up" role="status">
        <span className="flex items-center gap-2 text-[13px]">
          <Spinner size={16} />
          <b className="truncate">{state.file.name}</b>
        </span>
        <span className="text-xs text-fg3">{t.detail.uploadHashing}</span>
      </div>
    )
  }

  if (state.kind === 'uploading') {
    return (
      <div className="drop up">
        <div className="flex min-w-0 justify-between gap-3 text-[13px]">
          <b className="truncate">{state.file.name}</b>
          <span className="mono flex-none text-fg2">
            {interpolate(t.detail.uploadProgress, { done: format.bytes(state.loaded), total: format.bytes(state.total) })}
          </span>
        </div>
        <Progress value={state.loaded} max={state.total || 1} label={state.file.name} />
        <button type="button" className="lnk justify-self-start text-xs" onClick={() => controller.current?.abort()}>
          {base.upload.cancel}
        </button>
      </div>
    )
  }

  if (state.kind === 'failed') {
    return (
      <div className="drop rej" role="alert">
        <b>{t.detail.uploadFailed}</b>
        <span className="err-t">
          {state.file.name} · {state.message}
        </span>
        <span className="flex gap-2">
          <Button size="sm" onClick={() => void start(state.file)}>
            {base.upload.retry}
          </Button>
          <Button size="sm" variant="ghost" onClick={() => setState({ kind: 'idle', error: null })}>
            {base.common.cancel}
          </Button>
        </span>
      </div>
    )
  }

  if (state.kind === 'checking') {
    return state.settled && !listed ? (
      <div className="drop rej" role="alert">
        <b>{t.detail.checkFailed}</b>
        <span className="text-xs text-fg2">{state.fileName}</span>
        <span className="flex flex-wrap gap-2">
          <Link className="btn sm" to={`/intake/sessions/${state.sessionId}`}>
            {t.detail.checkOpen}
          </Link>
          <Button size="sm" variant="ghost" onClick={() => setState({ kind: 'idle', error: null })}>
            {base.common.close}
          </Button>
        </span>
      </div>
    ) : (
      <div className="drop up" role="status">
        <span className="flex items-center gap-2 text-[13px]">
          <Spinner size={16} />
          <span className="truncate">{interpolate(t.detail.checking, { file: state.fileName })}</span>
        </span>
      </div>
    )
  }

  return (
    <FileDrop
      label={t.detail.uploadFile}
      accept={['.apk']}
      maxBytes={maxBytes}
      hint={interpolate(t.detail.uploadHint, { size: format.bytes(maxBytes) })}
      error={state.error}
      onFile={(file) => void start(file)}
      onReject={(file, reason) =>
        setState({
          kind: 'idle',
          error:
            reason === 'type'
              ? t.detail.uploadUnsupported
              : interpolate(t.detail.uploadTooLarge, { size: format.bytes(file.size), max: format.bytes(maxBytes) }),
        })
      }
    />
  )
}
