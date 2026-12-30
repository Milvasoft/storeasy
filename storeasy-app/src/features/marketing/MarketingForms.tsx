import { useId, useState, type FormEvent, type ReactNode } from 'react'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { Callout } from '@/components/ui/Feedback'
import { Modal } from '@/components/ui/Modal'
import { Select } from '@/components/ui/Select'
import { Button, Field, Input, PasswordInput } from '@/components/ui/primitives'
import { apiErrorMessage } from '@/lib/api/http'
import { useI18n } from '@/lib/i18n/I18nContext'
import { showToast } from '@/lib/toast/toast'
import { marketingApi, marketingKeys, useOpenPanelProjects } from './api'
import { useMarketingText } from './i18n'
import { siteHost } from './labels'
import type { MarketingSiteDto, OpenPanelConnectionDto } from './types'

// The two forms of the marketing screen, each in a drawer: the OpenPanel connection, and a site with its OpenPanel project.

function FormDrawer({
  title,
  description,
  tour,
  saving,
  saveLabel,
  error,
  onSubmit,
  onClose,
  children,
}: {
  title: string
  description?: string
  tour: string
  saving: boolean
  saveLabel: string
  error: string | null
  onSubmit: () => void
  onClose: () => void
  children: ReactNode
}) {
  const { t: base } = useI18n()
  const formId = useId()
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = event.currentTarget
    onSubmit()
    // Once the errors are drawn, the first field with one gets the focus.
    requestAnimationFrame(() => form.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus())
  }
  return (
    <Modal
      open
      variant="drawer"
      onClose={onClose}
      title={title}
      description={description}
      footer={
        <>
          <Button variant="ghost" onClick={onClose}>
            {base.common.cancel}
          </Button>
          <Button type="submit" form={formId} variant="primary" loading={saving} data-tour={`${tour}-save`}>
            {saveLabel}
          </Button>
        </>
      }
    >
      <form id={formId} className="grid gap-4" noValidate data-tour-scope={tour} onSubmit={submit}>
        {children}
        {error ? (
          <div role="alert">
            <Callout tone="danger">{error}</Callout>
          </div>
        ) : null}
      </form>
    </Modal>
  )
}

/** Connects OpenPanel, or changes the connection (an empty secret keeps the saved one). */
export function ConnectionForm({
  organizationId,
  connection,
  onClose,
}: {
  organizationId: number
  connection: OpenPanelConnectionDto | null
  onClose: () => void
}) {
  const t = useMarketingText()
  const { t: base } = useI18n()
  const queryClient = useQueryClient()
  const [baseUrl, setBaseUrl] = useState(connection?.BaseUrl ?? '')
  const [clientId, setClientId] = useState(connection?.ClientId ?? '')
  const [secret, setSecret] = useState('')
  const [tried, setTried] = useState(false)
  // The saved secret belongs to the saved address and client.
  const keepsSecret = connection != null && baseUrl.trim() === connection.BaseUrl && clientId.trim() === connection.ClientId
  const missing = { baseUrl: !baseUrl.trim(), clientId: !clientId.trim(), secret: !secret.trim() && !keepsSecret }
  const save = useMutation({
    mutationFn: () =>
      marketingApi.saveConnection(organizationId, {
        BaseUrl: baseUrl.trim(),
        ClientId: clientId.trim(),
        ClientSecret: secret.trim() || undefined,
      }),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(t.connectionForm.saved, 'success')
      void queryClient.invalidateQueries({ queryKey: marketingKeys.all })
      void queryClient.invalidateQueries({ queryKey: marketingKeys.projects(organizationId) })
      onClose()
    },
  })
  const required = (empty: boolean) => (tried && empty ? t.required : undefined)

  return (
    <FormDrawer
      title={t.connectionForm.title}
      description={t.connectionForm.description}
      tour="marketing-connection"
      saving={save.isPending}
      saveLabel={t.connectionForm.save}
      error={save.isError ? apiErrorMessage(save.error, base.common.error) : null}
      onSubmit={() => {
        setTried(true)
        if (!Object.values(missing).some(Boolean)) {
          save.mutate()
        }
      }}
      onClose={onClose}
    >
      <Field label={t.connectionForm.address} info={t.connectionForm.addressInfo} error={required(missing.baseUrl)}>
        <Input
          type="url"
          inputMode="url"
          autoComplete="off"
          spellCheck={false}
          value={baseUrl}
          placeholder={t.connectionForm.addressPlaceholder}
          data-tour="marketing-connection-address"
          onChange={(event) => setBaseUrl(event.target.value)}
        />
      </Field>
      <Field label={t.connectionForm.clientId} info={t.connectionForm.clientIdInfo} error={required(missing.clientId)}>
        <Input
          mono
          autoComplete="off"
          spellCheck={false}
          value={clientId}
          data-tour="marketing-connection-client"
          onChange={(event) => setClientId(event.target.value)}
        />
      </Field>
      <Field label={t.connectionForm.clientSecret} info={t.connectionForm.clientSecretInfo} error={required(missing.secret)}>
        <PasswordInput
          autoComplete="new-password"
          value={secret}
          placeholder={keepsSecret ? t.connectionForm.secretKept : undefined}
          data-tour="marketing-connection-secret"
          onChange={(event) => setSecret(event.target.value)}
        />
      </Field>
    </FormDrawer>
  )
}

const NO_APP = 0

/** Adds a site, or changes the name, address, app or OpenPanel project of one. */
export function SiteForm({
  organizationId,
  site,
  appId,
  apps,
  onClose,
}: {
  organizationId: number
  site?: MarketingSiteDto
  // The app a new site is added for.
  appId?: number
  apps: Array<{ id: number; name: string }>
  onClose: () => void
}) {
  const t = useMarketingText()
  const { t: base } = useI18n()
  const queryClient = useQueryClient()
  const projects = useOpenPanelProjects(organizationId, true)
  const [projectId, setProjectId] = useState(site?.ProjectId ?? '')
  const [app, setApp] = useState(site ? (site.AppId ?? NO_APP) : (appId ?? NO_APP))
  const [name, setName] = useState(site?.Name ?? '')
  const [url, setUrl] = useState(site?.Url ?? '')
  const [tried, setTried] = useState(false)
  const projectChanged = site != null && projectId !== site.ProjectId
  const save = useMutation({
    mutationFn: () =>
      marketingApi.saveSite(organizationId, {
        SiteId: site?.Id,
        AppId: app === NO_APP ? undefined : app,
        Name: name.trim(),
        Url: url.trim() || undefined,
        ProjectId: projectId,
      }),
    meta: { silentError: true },
    onSuccess: () => {
      showToast(!site || projectChanged ? t.siteForm.savedReading : t.siteForm.saved, 'success')
      void queryClient.invalidateQueries({ queryKey: marketingKeys.all })
      void queryClient.invalidateQueries({ queryKey: marketingKeys.projects(organizationId) })
      onClose()
    },
  })

  // Projects of other sites are left out; the site's own stays in the list even when OpenPanel cannot be read.
  const free = (projects.data ?? []).filter((project) => project.SiteId == null || project.SiteId === site?.Id)
  const options = free.map((project) => ({
    value: project.Id,
    label: project.Name,
    description: project.Url ? siteHost(project.Url) : undefined,
  }))
  if (site && !options.some((option) => option.value === site.ProjectId)) {
    options.unshift({ value: site.ProjectId, label: site.ProjectName ?? site.ProjectId, description: undefined })
  }
  const appOptions = [{ value: NO_APP, label: t.siteForm.noApp }, ...apps.map((item) => ({ value: item.id, label: item.name }))]
  if (app !== NO_APP && !apps.some((item) => item.id === app)) {
    appOptions.push({ value: app, label: t.sources.hiddenApp })
  }

  // The project's name and address fill the fields the user left empty.
  const pickProject = (id: string) => {
    const project = free.find((item) => item.Id === id)
    const previous = free.find((item) => item.Id === projectId)
    setProjectId(id)
    if (project && (!name.trim() || name === previous?.Name)) {
      setName(project.Name)
    }
    if (project && (!url.trim() || url === previous?.Url)) {
      setUrl(project.Url ?? '')
    }
  }

  return (
    <FormDrawer
      title={site ? t.siteForm.editTitle : t.siteForm.addTitle}
      tour="marketing-site"
      saving={save.isPending}
      saveLabel={t.siteForm.save}
      error={save.isError ? apiErrorMessage(save.error, base.common.error) : null}
      onSubmit={() => {
        setTried(true)
        if (projectId && name.trim()) {
          save.mutate()
        }
      }}
      onClose={onClose}
    >
      {projects.isError ? (
        <div role="alert">
          <Callout tone="warning">{apiErrorMessage(projects.error, base.common.error)}</Callout>
        </div>
      ) : null}
      {projects.isSuccess && options.length === 0 ? <Callout tone="info">{t.siteForm.noProjects}</Callout> : null}
      <Field label={t.siteForm.project} info={t.siteForm.projectInfo} error={tried && !projectId ? t.required : undefined}>
        <Select<string>
          value={projectId || null}
          options={options}
          searchable={options.length > 8}
          disabled={options.length === 0}
          placeholder={projects.isLoading ? t.siteForm.projectsLoading : t.siteForm.projectPlaceholder}
          aria-label={t.siteForm.project}
          data-tour="marketing-site-project"
          onChange={pickProject}
        />
      </Field>
      {projectChanged ? <Callout tone="warning">{t.siteForm.projectChanged}</Callout> : null}
      <Field label={t.siteForm.app} info={t.siteForm.appInfo}>
        <Select<number>
          value={app}
          options={appOptions}
          searchable={appOptions.length > 8}
          aria-label={t.siteForm.app}
          data-tour="marketing-site-app"
          onChange={setApp}
        />
      </Field>
      <Field label={t.siteForm.name} error={tried && !name.trim() ? t.required : undefined}>
        <Input
          maxLength={100}
          autoComplete="off"
          value={name}
          data-tour="marketing-site-name"
          onChange={(event) => setName(event.target.value)}
        />
      </Field>
      <Field label={t.siteForm.url} optional>
        <Input
          type="url"
          inputMode="url"
          autoComplete="off"
          spellCheck={false}
          value={url}
          placeholder={t.siteForm.urlPlaceholder}
          data-tour="marketing-site-url"
          onChange={(event) => setUrl(event.target.value)}
        />
      </Field>
    </FormDrawer>
  )
}
