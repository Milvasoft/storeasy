import type { ReactNode } from 'react'
import { useFormat, useI18n } from '@/lib/i18n/I18nContext'
import { interpolate } from '@/lib/i18n/interpolate'
import { ChangeBadge } from '@/features/store-metrics/RangeControls'
import { useDashboardText } from './i18n'
import { formatCount, formatMoney, formatShare } from './labels'
import type { SubscriptionFiguresDto, SubscriptionProductDto } from './types'

// Apple's own subscription reports: how many subscriptions, trials and offers are active and what happened to them in the
// period. Kept apart from the store revenue and from RevenueCat, because all three describe the same purchases.

function Tiles({ items }: { items: Array<{ key: string; label: string; value: string; hint?: string; note?: ReactNode }> }) {
  return (
    <dl className="m-0 grid grid-cols-2 gap-3 md:grid-cols-3 xl:grid-cols-6">
      {items.map((item) => (
        <div key={item.key} className="grid content-start gap-0.5">
          <dt className="text-xs text-fg2" title={item.hint}>
            {item.label}
          </dt>
          <dd className="m-0 grid gap-0.5">
            <span className="text-lg font-semibold tabular-nums">{item.value}</span>
            {item.note}
          </dd>
        </div>
      ))}
    </dl>
  )
}

function ProductTable({ products, currency }: { products: SubscriptionProductDto[]; currency: string }) {
  const t = useDashboardText()
  const { lang } = useI18n()
  return (
    <div className="tbl-w">
      <table className="tbl" aria-label={t.subscriptions.products}>
        <thead>
          <tr>
            <th scope="col">{t.subscriptions.product}</th>
            <th scope="col">{t.subscriptions.duration}</th>
            <th scope="col" className="text-right">
              {t.subscriptions.active}
            </th>
            <th scope="col" className="text-right">
              {t.subscriptions.trials}
            </th>
            <th scope="col" className="text-right">
              {t.subscriptions.paidOffers}
            </th>
            <th scope="col" className="text-right" title={t.subscriptions.mrrProceedsHint}>
              {t.subscriptions.mrrProceeds}
            </th>
          </tr>
        </thead>
        <tbody>
          {products.map((product) => (
            <tr key={product.Id}>
              <th scope="row" className="font-normal">
                {product.Name || product.Id}
              </th>
              <td>{product.Duration || '-'}</td>
              <td className="text-right tabular-nums">{formatCount(product.ActiveSubscriptions, lang)}</td>
              <td className="text-right tabular-nums">{formatCount(product.ActiveTrials, lang)}</td>
              <td className="text-right tabular-nums">{formatCount(product.PaidOffers, lang)}</td>
              <td className="text-right tabular-nums">{formatMoney(product.MrrProceeds, currency, lang)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

/** Each app's subscriptions in one row, for the organization's dashboard. */
function AppTable({ apps, currency }: { apps: Array<{ id: number; name: string; figures: SubscriptionFiguresDto }>; currency: string }) {
  const t = useDashboardText()
  const { lang } = useI18n()
  return (
    <div className="tbl-w">
      <table className="tbl" aria-label={t.subscriptions.byApp}>
        <thead>
          <tr>
            <th scope="col">{t.apps.app}</th>
            <th scope="col" className="text-right">
              {t.subscriptions.active}
            </th>
            <th scope="col" className="text-right">
              {t.subscriptions.trials}
            </th>
            <th scope="col" className="text-right" title={t.subscriptions.trialConversionHint}>
              {t.subscriptions.trialConversion}
            </th>
            <th scope="col" className="text-right" title={t.subscriptions.churnHint}>
              {t.subscriptions.churn}
            </th>
            <th scope="col" className="text-right" title={t.subscriptions.mrrProceedsHint}>
              {t.subscriptions.mrrProceeds}
            </th>
          </tr>
        </thead>
        <tbody>
          {apps.map(({ id, name, figures }) => (
            <tr key={id}>
              <th scope="row" className="font-normal">
                {name}
              </th>
              <td className="text-right tabular-nums">{formatCount(figures.ActiveSubscriptions, lang)}</td>
              <td className="text-right tabular-nums">{formatCount(figures.ActiveTrials, lang)}</td>
              <td className="text-right tabular-nums">{formatShare(figures.TrialConversion, lang)}</td>
              <td className="text-right tabular-nums">{formatShare(figures.Churn, lang)}</td>
              <td className="text-right tabular-nums">{formatMoney(figures.MrrProceeds, currency, lang)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

/** The App Store subscriptions card: the total's counts, its products and Apple's events, and each app's row when given. */
export function SubscriptionsCard({
  figures,
  currency,
  heading: Heading,
  apps = [],
}: {
  figures: SubscriptionFiguresDto
  currency: string
  heading: 'h2' | 'h3'
  apps?: Array<{ id: number; name: string; figures: SubscriptionFiguresDto }>
}) {
  const t = useDashboardText()
  const { lang } = useI18n()
  const format = useFormat()
  const before = figures.PreviousActiveSubscriptions
  const count = (value: number) => formatCount(value, lang)
  const uncovered = figures.ActiveSubscriptions - figures.MrrSubscriptions

  return (
    <section className="card" aria-label={t.subscriptions.title}>
      <div className="card-h flex flex-wrap items-center gap-2">
        <Heading className="h3">{t.subscriptions.title}</Heading>
        <span className="text-xs text-fg3">{t.subscriptions.apart}</span>
      </div>
      <div className="card-b grid gap-4">
        {figures.Date ? (
          <Tiles
            items={[
              {
                key: 'active',
                label: t.subscriptions.active,
                hint: t.subscriptions.activeHint,
                value: count(figures.ActiveSubscriptions),
                note: before ? <ChangeBadge change={(figures.ActiveSubscriptions - before) / before} /> : null,
              },
              { key: 'trials', label: t.subscriptions.trials, value: count(figures.ActiveTrials) },
              { key: 'offers', label: t.subscriptions.paidOffers, hint: t.subscriptions.paidOffersHint, value: count(figures.PaidOffers) },
              {
                key: 'billing',
                label: t.subscriptions.billing,
                hint: t.subscriptions.billingHint,
                value: `${count(figures.BillingRetry)} / ${count(figures.GracePeriod)}`,
              },
              {
                key: 'mrrProceeds',
                label: t.subscriptions.mrrProceeds,
                hint: t.subscriptions.mrrProceedsHint,
                value: formatMoney(figures.MrrProceeds, currency, lang),
              },
              {
                key: 'mrrSales',
                label: t.subscriptions.mrrSales,
                hint: t.subscriptions.mrrSalesHint,
                value: formatMoney(figures.MrrSales, currency, lang),
              },
            ]}
          />
        ) : null}
        <Tiles
          items={[
            { key: 'new', label: t.subscriptions.newSubscriptions, value: count(figures.NewSubscriptions) },
            { key: 'trialStarts', label: t.subscriptions.trialStarts, value: count(figures.TrialStarts) },
            {
              key: 'trialConversion',
              label: t.subscriptions.trialConversion,
              hint: t.subscriptions.trialConversionHint,
              value: formatShare(figures.TrialConversion, lang),
              note: (
                <span className="text-xs text-fg3">
                  {interpolate(t.subscriptions.conversions, { count: count(figures.TrialConversions) })}
                </span>
              ),
            },
            { key: 'renewals', label: t.subscriptions.renewals, value: count(figures.Renewals) },
            {
              key: 'churn',
              label: t.subscriptions.churn,
              hint: t.subscriptions.churnHint,
              value: formatShare(figures.Churn, lang),
              note: (
                <span className="text-xs text-fg3">
                  {interpolate(t.subscriptions.cancellations, { count: count(figures.Cancellations) })}
                </span>
              ),
            },
            {
              key: 'refunds',
              label: t.subscriptions.refunds,
              value: `${count(figures.Reactivations)} / ${count(figures.Refunds)}`,
            },
          ]}
        />
        <span className="text-xs text-fg3">
          {t.source.subscriptions}
          {figures.Date ? ` · ${interpolate(t.revenueCat.asOf, { date: format.date(figures.Date) })}` : null}
          {figures.MrrProceeds != null && uncovered > 0
            ? ` · ${interpolate(t.subscriptions.uncovered, { count: count(uncovered) })}`
            : null}
        </span>
        {apps.length > 1 ? <AppTable apps={apps} currency={currency} /> : null}
        {figures.Products.length > 0 ? <ProductTable products={figures.Products} currency={currency} /> : null}
        {figures.Events.length > 0 ? (
          <div className="grid gap-1">
            <span className="text-[13px] font-medium">{t.subscriptions.events}</span>
            <ul className="m-0 grid list-none gap-x-6 gap-y-1 p-0 md:grid-cols-2" aria-label={t.subscriptions.events}>
              {figures.Events.map((event) => (
                <li key={event.Name} className="flex justify-between gap-2 text-xs text-fg2">
                  <span lang="en">{event.Name}</span>
                  <span className="tabular-nums">{count(event.Quantity)}</span>
                </li>
              ))}
            </ul>
          </div>
        ) : null}
      </div>
    </section>
  )
}
