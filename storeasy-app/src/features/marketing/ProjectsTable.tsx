import { Link } from 'react-router-dom'
import { Globe, Plus } from 'lucide-react'
import { AppAvatar } from '@/components/apps/AppAvatar'
import { Button } from '@/components/ui/primitives'
import { useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { ChangeBadge } from '@/features/store-metrics/RangeControls'
import { useMarketingText } from './i18n'
import { DAILY_METRICS, formatDaily, projectParam, siteHost } from './labels'
import type { MarketingProjectDto, ProjectKey } from './types'

function keyOf(project: MarketingProjectDto): ProjectKey {
  return project.AppId != null ? { AppId: project.AppId } : { SiteId: project.SiteId as number }
}

/** The app's icon, or a globe for a site without an app. */
export function ProjectIcon({ project }: { project: MarketingProjectDto }) {
  return project.AppId != null ? (
    <AppAvatar app={{ Id: project.AppId, Name: project.Name, IconUrl: project.IconUrl }} size="s" />
  ) : (
    <span className="grid h-7 w-7 shrink-0 place-items-center rounded-sm bg-bg2 text-fg2">
      <Globe className="h-4 w-4" aria-hidden />
    </span>
  )
}

/** Every project side by side: an app with its sites, or a site without an app. */
export function ProjectsTable({
  projects,
  currency,
  onAddSite,
}: {
  projects: MarketingProjectDto[]
  currency: string
  // Not given while a site cannot be added (no connection, or no permission).
  onAddSite?: (appId: number) => void
}) {
  const t = useMarketingText()
  const { lang } = useI18n()
  return (
    <section className="grid gap-2" aria-label={t.projects.title}>
      <h2 className="h3">{t.projects.title}</h2>
      <div className="tbl-w relative !overflow-x-auto" tabIndex={0} role="region" aria-label={t.projects.title}>
        <table className="tbl min-w-[640px]">
          <thead>
            <tr>
              <th scope="col">{t.projects.project}</th>
              {DAILY_METRICS.map((metric) => (
                <th key={metric} scope="col" className="text-right">
                  {t.metric[metric]}
                </th>
              ))}
            </tr>
          </thead>
          <tbody>
            {projects.map((project) => {
              const key = keyOf(project)
              const hosts = project.Sites.flatMap((site) => (site.Url ? [siteHost(site.Url)] : [])).join(', ')
              return (
                <tr key={projectParam(key)}>
                  <th scope="row" className="font-normal">
                    <span className="flex items-center gap-2.5">
                      <ProjectIcon project={project} />
                      <span className="grid min-w-0 justify-items-start gap-0.5">
                        <Link
                          className="lnk"
                          to={{ search: `?project=${projectParam(key)}` }}
                          aria-label={interpolate(t.projects.open, { name: project.Name })}
                        >
                          {project.Name}
                        </Link>
                        {project.Sites.length > 0 ? (
                          <span className="text-xs text-fg3">{hosts || t.projects.siteOnly}</span>
                        ) : onAddSite && project.AppId != null ? (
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
                          <span className="text-xs text-fg3">{t.projects.noSite}</span>
                        )}
                      </span>
                    </span>
                  </th>
                  {DAILY_METRICS.map((metric) => (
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
