import {
  Banknote,
  Boxes,
  ClipboardCheck,
  FileText,
  Flame,
  FlaskConical,
  Globe,
  Grid2x2,
  Hammer,
  Images,
  LayoutDashboard,
  ListChecks,
  ListTodo,
  MessageSquare,
  MessageSquareText,
  Rocket,
  ScanSearch,
  Scale,
  Search,
  ShieldX,
  SlidersHorizontal,
  Terminal,
  TrendingUp,
  type LucideIcon,
} from 'lucide-react'
import { StoreKind } from '@/lib/api/types'
import { storesWith } from '@/lib/stores/channels'

// The sections of one app, as data: the groups of its menu, each section's address, icon and fixed name for the guided
// tour and Klavoz, the stores it exists for, and its sub parts. AppFrame draws the menu from it.

/** The sections AppDetailPage draws; the rest are workspace sections (AppWorkspace). */
export type AppTab = 'overview' | 'builds' | 'jobs' | 'eas'

export type WorkspaceSection =
  | 'readiness'
  | 'preReview'
  | 'listing'
  | 'keywords'
  | 'experiments'
  | 'media'
  | 'release'
  | 'reviews'
  | 'storePerformance'
  | 'rejections'
  | 'money'
  | 'answers'
  | 'assisted'
  | 'compliance'
  | 'profile'
  | 'microsoft'
  | 'winget'
  | 'chrome'
  | 'firefox'

export type AppSection = AppTab | WorkspaceSection

export type WorkspaceSub =
  | 'texts'
  | 'details'
  | 'category'
  | 'ageRating'
  | 'pricing'
  | 'screenshots'
  | 'previews'
  | 'versions'
  | 'testers'
  | 'reviewInfo'
  | 'subscriptions'
  | 'iap'
  | 'purchaseSettings'
  | 'testflight'
  | 'performance'
  | 'impact'

export interface SubItem {
  key: WorkspaceSub
  path: string
  stores: StoreKind[]
  tour: string
}

export interface SectionItem {
  key: AppSection
  // The address under /apps/:appId/ ('' is the overview).
  path: string
  icon: LucideIcon
  tour: string
  // Only for apps with a record in one of these stores; missing: every app.
  stores?: StoreKind[]
}

export type SectionGroupKey = 'app' | 'storePage' | 'publish' | 'results' | 'info' | 'stores'

const APPLE = [StoreKind.Apple]
const GOOGLE = [StoreKind.Google]
const BOTH = [StoreKind.Apple, StoreKind.Google]
// Store page performance needs store metrics (winget has none).
const METRICS = storesWith('hasMetrics')

export const SECTION_GROUPS: Array<{ key: SectionGroupKey; items: SectionItem[] }> = [
  {
    key: 'app',
    items: [
      { key: 'overview', path: '', icon: LayoutDashboard, tour: 'app-menu-overview' },
      { key: 'builds', path: 'builds', icon: Boxes, tour: 'app-menu-builds' },
      { key: 'jobs', path: 'jobs', icon: ListChecks, tour: 'app-menu-jobs' },
      { key: 'eas', path: 'eas', icon: Hammer, tour: 'app-menu-eas' },
    ],
  },
  {
    key: 'storePage',
    items: [
      { key: 'listing', path: 'listing/texts', icon: FileText, tour: 'app-menu-listing' },
      { key: 'keywords', path: 'keywords', icon: Search, tour: 'app-menu-keywords', stores: BOTH },
      { key: 'media', path: 'listing/screenshots', icon: Images, tour: 'app-menu-media' },
      { key: 'experiments', path: 'experiments', icon: FlaskConical, tour: 'app-menu-experiments' },
    ],
  },
  {
    key: 'publish',
    items: [
      { key: 'readiness', path: 'readiness', icon: ClipboardCheck, tour: 'app-menu-readiness' },
      { key: 'preReview', path: 'pre-review', icon: ScanSearch, tour: 'app-menu-pre-review' },
      { key: 'release', path: 'release/versions', icon: Rocket, tour: 'app-menu-release' },
      { key: 'rejections', path: 'rejections', icon: ShieldX, tour: 'app-menu-rejections' },
    ],
  },
  {
    key: 'results',
    items: [
      { key: 'storePerformance', path: 'store-performance', icon: TrendingUp, tour: 'app-menu-store-performance', stores: METRICS },
      { key: 'reviews', path: 'reviews', icon: MessageSquare, tour: 'app-menu-reviews' },
      { key: 'money', path: 'money/subscriptions', icon: Banknote, tour: 'app-menu-money', stores: BOTH },
    ],
  },
  {
    key: 'info',
    items: [
      { key: 'profile', path: 'settings/profile', icon: SlidersHorizontal, tour: 'app-menu-profile' },
      { key: 'answers', path: 'answers', icon: MessageSquareText, tour: 'app-menu-answers' },
      { key: 'assisted', path: 'assisted', icon: ListTodo, tour: 'app-menu-assisted' },
      { key: 'compliance', path: 'compliance', icon: Scale, tour: 'app-menu-compliance' },
    ],
  },
  {
    key: 'stores',
    items: [
      { key: 'microsoft', path: 'ms/product', icon: Grid2x2, tour: 'app-menu-microsoft', stores: [StoreKind.Microsoft] },
      { key: 'winget', path: 'winget', icon: Terminal, tour: 'app-menu-winget', stores: [StoreKind.Winget] },
      { key: 'chrome', path: 'chrome', icon: Globe, tour: 'app-menu-chrome', stores: [StoreKind.Chrome] },
      { key: 'firefox', path: 'firefox', icon: Flame, tour: 'app-menu-firefox', stores: [StoreKind.Firefox] },
    ],
  },
]

// What each sub part supports; a sub part is offered only for the stores its API covers.
export const SUBS: Partial<Record<AppSection, SubItem[]>> = {
  listing: [
    { key: 'texts', path: 'listing/texts', stores: BOTH, tour: 'app-menu-texts' },
    { key: 'details', path: 'listing/details', stores: GOOGLE, tour: 'app-menu-details' },
    { key: 'category', path: 'listing/category', stores: APPLE, tour: 'app-menu-category' },
    { key: 'ageRating', path: 'listing/age-rating', stores: APPLE, tour: 'app-menu-age-rating' },
    { key: 'pricing', path: 'listing/pricing', stores: APPLE, tour: 'app-menu-pricing' },
  ],
  media: [
    { key: 'screenshots', path: 'listing/screenshots', stores: BOTH, tour: 'app-menu-screenshots' },
    { key: 'previews', path: 'listing/previews', stores: APPLE, tour: 'app-menu-previews' },
  ],
  release: [
    { key: 'versions', path: 'release/versions', stores: BOTH, tour: 'app-menu-versions' },
    { key: 'testers', path: 'release/testers', stores: GOOGLE, tour: 'app-menu-testers' },
    { key: 'testflight', path: 'release/testflight', stores: APPLE, tour: 'app-menu-testflight' },
    { key: 'reviewInfo', path: 'release/review-info', stores: APPLE, tour: 'app-menu-review-info' },
  ],
  storePerformance: [
    { key: 'performance', path: 'store-performance', stores: METRICS, tour: 'app-menu-performance' },
    { key: 'impact', path: 'store-performance/impact', stores: METRICS, tour: 'app-menu-impact' },
  ],
  money: [
    { key: 'subscriptions', path: 'money/subscriptions', stores: BOTH, tour: 'app-menu-subscriptions' },
    { key: 'iap', path: 'money/iap', stores: BOTH, tour: 'app-menu-iap' },
    { key: 'purchaseSettings', path: 'money/settings', stores: BOTH, tour: 'app-menu-purchase-settings' },
  ],
}

/** The groups an app with records in these stores has; a group with nothing to show is left out. */
export function shownGroups(stores: StoreKind[], easEnabled: boolean) {
  return SECTION_GROUPS.map((group) => ({
    ...group,
    items: group.items.filter(
      (item) => (item.key !== 'eas' || easEnabled) && (!item.stores || item.stores.some((store) => stores.includes(store))),
    ),
  })).filter((group) => group.items.length > 0)
}

/** The store a link to the section carries: the selected one, or the first the section exists for. */
export function storeForSection(item: SectionItem, stores: StoreKind[], selected: StoreKind | null): StoreKind | null {
  if (!item.stores || (selected !== null && item.stores.includes(selected))) {
    return selected
  }
  return stores.find((store) => item.stores?.includes(store)) ?? selected
}
