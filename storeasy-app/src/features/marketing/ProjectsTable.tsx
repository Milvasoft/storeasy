import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Combine, Globe, Package, Plus } from 'lucide-react'
import { AppAvatar } from '@/components/apps/AppAvatar'
import { Button, Chip } from '@/components/ui/primitives'
import { useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { registryLabel } from '@/features/registries/rules'
import { ChangeBadge } from '@/features/store-metrics/RangeControls'
import { useMarketingText, type MarketingDictionary } from './i18n'
import { formatDaily, keyOf, projectParam, siteHost, type DailyMetric } from './labels'
import type { MarketingProjectDto } from './types'

/** The icon of its app, or a globe for a website and a box for a package. */
export function ProjectIcon({ project }: { project: MarketingProjectDto }) {
  const app = project.Apps.find((item) => item.IconUrl === project.IconUrl) ?? project.Apps[0]
  if (app) {
    return <AppAvatar app={app} size="s" />
  }
  const Icon = project.Sites.length === 0 && project.Packages.length > 0 ? Package : Globe
  return (
    <span className="grid h-7 w-7 shrink-0 place-items-center rounded-sm bg-bg2 text-fg2">
      <Icon className="h-4 w-4" aria-hidden />
    </span>
  )
}

/** What a project consists of, in a line: "mola.example, 2 apps, 3 packages (npm, NuGet)". */
function contents(project: MarketingProjectDto, t: MarketingDictionary): string {
  const hosts = project.Sites.map((site) => (site.Url ? siteHost(site.Url) : site.Name))
  const registries = [...new Set(project.Packages.map((item) => registryLabel(item.Registry)))].join(', ')
  const { length: apps } = project.Apps
  const { length: packages } = project.Packages
  return [
    ...(hosts.length > 3 ? [interpolate(t.projects.sites, { count: hosts.length })] : hosts),
    ...(project.ProjectId != null && apps > 0 ? [interpolate(apps === 1 ? t.projects.oneApp : t.projects.apps, { count: apps })] : []),
    ...(project.PackageId != null
      ? [registries]
      : packages > 0
        ? [interpolate(packages === 1 ? t.projects.onePackage : t.projects.packages, { count: packages, registries })]
        : []),
  ].join(', ')
}

const FILTERS = ['Sites', 'Apps', 'Packages'] as const

/** Every project side by side, whatever it is: a website, an app, a package, or several of them together. */
export function ProjectsTable({
  projects,
  metrics,
  currency,
  onAddSite,
  onCombine,
}: {
  projects: MarketingProjectDto[]
  metrics: DailyMetric[]
  currency: string
  // Not given while a site cannot be added (no connection, or no permission).
  onAddSite?: (appId: number) => void
  // Not given without the permission.
  onCombine?: () => void
}) {
  const t = useMarketingText()
  const { lang } = useI18n()
  const [picked, setPicked] = useState<(typeof FILTERS)[number] | null>(null)
  const filters = FILTERS.map((kind) => ({ kind, count: projects.filter((project) => project[kind].length > 0).length })).filter(
    (item) => item.count > 0,
  )
  const filter = filters.length > 1 && filters.some((item) => item.kind === picked) ? picked : null
  const shown = filter ? projects.filter((project) => project[filter].length > 0) : projects
  return (
    <section className="grid grid-cols-1 gap-2" aria-label={t.projects.title}>
      <div className="flex flex-wrap items-center gap-x-3 gap-y-2">
        <h2 className="h3">{t.projects.title}</h2>
        {filters.length > 1 ? (
          <div className="flex flex-wrap gap-1.5 max-sm:order-last max-sm:w-full" role="group" aria-label={t.projects.filter}>
            <Chip selected={filter == null} onClick={() => setPicked(null)}>
              {t.projects.all} <span className="tabular-nums">{projects.length}</span>
            </Chip>
            {filters.map((item) => (
              <Chip key={item.kind} selected={filter === item.kind} onClick={() => setPicked(item.kind)}>
                {t.projects.with[item.kind]} <span className="tabular-nums">{item.count}</span>
              </Chip>
            ))}
          </div>
        ) : null}
        {onCombine ? (
          <Button size="sm" className="ml-auto" data-tour="marketing-project-create" onClick={onCombine}>
            <Combine aria-hidden />
            {t.projects.combine}
          </Button>
        ) : null}
      </div>
      <div className="tbl-w relative !overflow-x-auto" tabIndex={0} role="region" aria-label={t.projects.title}>
        <table className="tbl min-w-[640px]">
          <thead>
            <tr>
              <th scope="col">{t.projects.project}</th>
              {metrics.map((metric) => (
                <th key={metric} scope="col" className="text-right">
                  {t.metric[metric]}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {shown.map((project) => {
              const key = projectParam(keyOf(project))
              return (
                <tr key={key}>
                  <th scope="row" className="font-normal">
                    <span className="flex items-center gap-2.5">
                      <ProjectIcon project={project} />
                      <span className="grid min-w-0 justify-items-start gap-0.5 max-sm:w-[132px] max-sm:whitespace-normal max-sm:[overflow-wrap:anywhere]">
                        <Link
                          className="lnk"
                          to={{ search: `?project=${key}` }}
                          aria-label={interpolate(t.projects.open, { name: project.Name })}
                        >
                          {project.Name}
                        </Link>
                        {onAddSite && project.AppId != null && project.Sites.length === 0 ? (
                          <Button
                            size="sm"
                            variant="ghost"
                            className="-ml-2"
                            aria-label={interpolate(t.projects.linkSiteLabel, { name: project.Name })}
                            onClick={() => onAddSite(project.AppId as number)}
                          >
                            <Plus aria-hidden />
                            {t.projects.linkSite}
                          </Button>
                        ) : (
                          <span className="whitespace-normal text-xs text-fg3">{contents(project, t) || t.projects.noSite}</span>
                        )}
                      </span>
                    </span>
                  </th>
                  {metrics.map((metric) => (
                    <td key={metric} className="whitespace-nowrap text-right">
                      <span className="grid justify-items-end gap-0.5">
                        <span className="tabular-nums">{formatDaily(metric, project.Figures[metric].Value, currency, lang)}</span>
                        {project.Figures[metric].Value != null ? <ChangeBadge change={project.Figures[metric].Change} /> : null}
                      </span>
                    </td>
                  ))}
                </tr>
              )
            })}
          </tbody>
        </table>
      </div>
    </section>
  )
}
