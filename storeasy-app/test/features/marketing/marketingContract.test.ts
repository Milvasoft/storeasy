import { readFileSync, readdirSync } from 'node:fs'
import { resolve } from 'node:path'
import { describe, expect, it } from 'vitest'
import { marketingHandlers } from '../../support/marketing'

const HELPER_METHOD: Record<string, string> = { apiGet: 'GET', apiPost: 'POST', apiPut: 'PUT', apiDelete: 'DELETE' }

function calledEndpoints(): Set<string> {
  const source = readFileSync(resolve(process.cwd(), 'src/features/marketing/api.ts'), 'utf-8')
  const calls = new Set<string>()
  for (const match of source.matchAll(/(api(?:Get|Post|Put|Delete))(?:<[^>]*(?:<[^<>]*>)?[^>]*>)?\(\s*'(\/[^']+)'/g)) {
    calls.add(`${HELPER_METHOD[match[1]]} ${match[2]}`)
  }
  return calls
}

function stubbed(): Set<string> {
  return new Set(
    marketingHandlers.map(
      (handler) => `${String(handler.info.method).toUpperCase()} ${String(handler.info.path).replace('*/api/v1.0', '')}`,
    ),
  )
}

describe('marketing api contract', () => {
  it('finds the endpoints of MarketingController the screen calls', () => {
    expect(calledEndpoints().size).toBe(12)
  })

  it('answers every endpoint the screen calls, and nothing else', () => {
    expect([...stubbed()].sort()).toEqual([...calledEndpoints()].sort())
  })
})

describe('tour map', () => {
  it('names only controls the screens have', () => {
    const map = JSON.parse(readFileSync(resolve(process.cwd(), 'klavoz.map.json'), 'utf-8')) as {
      places: Array<{ tour: string; open?: string[] }>
    }
    // The screens tagged so far; a place on another screen adds its folder here.
    const source = ['src/features/marketing', 'src/features/own-store', 'src/features/common', 'src/pages/apps', 'src/components/layout']
      .map((folder) => resolve(process.cwd(), folder))
      .flatMap((folder) =>
        readdirSync(folder)
          .filter((file) => /\.tsx?$/.test(file))
          .map((file) => readFileSync(resolve(folder, file), 'utf-8')),
      )
      .join('\n')
    const names = map.places.map((place) => place.tour)
    for (const place of map.places) {
      if (!place.tour.startsWith('nav-')) {
        // Written on the control, or given to the menu that writes it.
        expect(source).toMatch(new RegExp(`(data-tour="|tour: '|\\[')${place.tour}['"]`))
      }
      expect(names).toEqual(expect.arrayContaining(place.open ?? []))
    }
  })
})
