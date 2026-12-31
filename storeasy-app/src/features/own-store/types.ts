import type { IsoDateTime } from '@/lib/api/types'

// Storeasy.Application.Dtos.StorefrontDtos and StorefrontVisibility: the organization's own Android store.

export const StorefrontVisibility = { Public: 1, Link: 2, Members: 3 } as const
export type StorefrontVisibility = (typeof StorefrontVisibility)[keyof typeof StorefrontVisibility]

// Storeasy.Domain.Storefronts.StorefrontRules.
export const STOREFRONT_LIMITS = {
  slugMin: 3,
  slugMax: 40,
  title: 100,
  summary: 120,
  text: 4000,
  screenshots: 8,
} as const

export interface StorefrontDto {
  Slug: string
  Title: string
  Description?: string | null
  IsOpen: boolean
  Url: string
}

export interface StorefrontReleaseDto {
  Id: number
  SessionId: number
  VersionName?: string | null
  VersionCode: number
  MinSdk?: number | null
  Size: number
  Sha256: string
  // The SHA-256 of the signing certificate.
  Signer?: string | null
  Notes?: string | null
  PublishedDate: IsoDateTime
  PublishedByUserName?: string | null
  IsCurrent: boolean
  Downloads: number
}

// An uploaded and checked package that is not published yet.
export interface StorefrontPackageDto {
  SessionId: number
  FileName: string
  Size: number
  PackageName?: string | null
  VersionName?: string | null
  VersionCode?: string | null
  UploadedDate: IsoDateTime
}

export interface StorefrontScreenshotDto {
  AssetId: number
  Url: string
}

export interface StorefrontAppDto {
  Id: number
  AppId: number
  Name: string
  Slug: string
  Visibility: StorefrontVisibility
  // The address to share; with the key for an app shown to people with the link.
  Url: string
  ShareKey?: string | null
  Summary?: string | null
  Description?: string | null
  IconUrl?: string | null
  HasOwnIcon: boolean
  Screenshots: StorefrontScreenshotDto[]
  PackageName?: string | null
  Current?: StorefrontReleaseDto | null
  Downloads: number
  // The last 30 days.
  RecentDownloads: number
  Waiting?: StorefrontPackageDto | null
}

export interface StorefrontOverviewDto {
  Store?: StorefrontDto | null
  CanCreate: boolean
  SuggestedSlug?: string | null
  Apps: StorefrontAppDto[]
}

export interface StorefrontAppDetailDto {
  App: StorefrontAppDto
  Releases: StorefrontReleaseDto[]
  Packages: StorefrontPackageDto[]
}

export interface StorefrontInput {
  Slug: string
  Title: string
  Description?: string
  IsOpen: boolean
}

export interface StorefrontAppInput {
  // Empty for a new listing.
  StorefrontAppId?: number
  // The storeasy app a new listing is for; empty for an app that is in no other store.
  AppId?: number
  Name: string
  Summary?: string
  Description?: string
  Visibility: StorefrontVisibility
  IconAssetId?: number
  RemoveIcon?: boolean
  ScreenshotAssetIds?: number[]
}

// ---- the store page visitors open ----
export interface StorefrontPageAppDto {
  Slug: string
  Name: string
  Summary?: string | null
  IconUrl?: string | null
  Visibility: StorefrontVisibility
  VersionName?: string | null
  MinSdk?: number | null
  Size: number
  PublishedDate: IsoDateTime
}

export interface StorefrontPageDto {
  Title: string
  Description?: string | null
  LogoUrl?: string | null
  IsOpen: boolean
  IsMember: boolean
  Apps: StorefrontPageAppDto[]
}

export interface StorefrontPageAppDetailDto extends StorefrontPageAppDto {
  StoreTitle: string
  StoreLogoUrl?: string | null
  // Whether this visitor may open the store's list.
  IsStoreListed: boolean
  IsMember: boolean
  Description?: string | null
  Screenshots: string[]
  PackageName: string
  VersionCode: number
  Sha256: string
  Signer?: string | null
  Releases: Array<{ VersionName?: string | null; Notes?: string | null; PublishedDate: IsoDateTime }>
}

export interface StorefrontDownloadDto {
  Url: string
  FileName: string
  Size: number
  Sha256: string
}
